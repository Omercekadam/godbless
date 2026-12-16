import { fireEvent, render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { fakeHost, flush } from '../../test/fakeHost'
import CalendarModule from '../../components/CalendarModule.svelte'
import Settings from '../../components/Settings.svelte'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

let app: AppState | null = null
beforeEach(() => vi.useFakeTimers({ now: new Date('2026-12-16T12:00:00'), toFake: ['Date'] }))
afterEach(() => {
  vi.useRealTimers()
  app?.destroy()
  app = null
})

async function started() {
  const host = fakeHost({ settings: { firstRunDone: true, modulesVersion: 7 } })
  app = createAppState(host.bridge, createPersist(host.bridge, 0))
  await app.start()
  await flush()
  return { host, app }
}
const feed = { id: 'a'.repeat(12), source: 'google', name: 'Dersler', color: 2, status: 'ok', updatedAt: 0 } as const
const lesson = { feed: feed.id, day: '2026-12-16', endDay: '2026-12-16', start: '14:00', end: '15:30', title: 'Fizik', place: 'B 204' }

test('events_show_on_the_day_below_the_calendar_and_in_search', async () => {
  const { host, app } = await started()
  const view = render(CalendarModule, { app, size: 'm', layout: 'full' })
  expect(view.getByText('Bağla')).toBeTruthy()
  host.emit('calendar.feeds', { items: [feed] })
  host.emit('calendar.events', {
    items: [{ ...lesson, title: 'Bitti', place: null, start: '09:00', end: '10:00' }, lesson, { ...lesson, day: '2026-12-17', endDay: '2026-12-17' }],
  })
  flushSync()
  expect(view.queryByText('Bağla')).toBeNull()
  const rows = () => [...view.container.querySelectorAll('.soon')].map((e) => `${e.querySelector('.text')?.textContent} ${e.querySelector('.when')?.textContent}`)
  expect(rows()).toEqual(['Fizik 14:00', 'Fizik yarın 14:00'])
  await fireEvent.click(view.getByLabelText('16 Aralık Çarşamba, 2 etkinlik'))
  expect(view.getByText('14:00–15:30')).toBeTruthy()
  expect(view.getByText('B 204')).toBeTruthy()
  expect(view.queryByText('Görev yok.')).toBeNull()
  await fireEvent.click(view.getByLabelText('Takvimde ara'))
  await fireEvent.input(view.getByLabelText('Gün ya da görev ara'), { target: { value: 'fiz' } })
  expect(rows()).toEqual(['Fizik bugün'])
})

test('setup_opens_the_guide_reports_errors_and_closes_when_connected', async () => {
  const { host, app } = await started()
  app.calendar.setup()
  expect(app.state.view).toBe('settings')
  const view = render(Settings, { app })
  flushSync()
  await fireEvent.click(view.getByText('Google Takvim ayarlarını aç'))
  expect(host.sent('calendar.openSite')[0].data).toEqual({ source: 'google' })
  await fireEvent.input(view.getByLabelText('Takvim adresi'), { target: { value: ' https://calendar.google.com/calendar/u/0/r ' } })
  await fireEvent.click(view.getByText('Bağla'))
  expect(host.sent('calendar.add')[0].data).toEqual({ url: 'https://calendar.google.com/calendar/u/0/r' })
  expect((view.getByText('Okunuyor…') as HTMLButtonElement).disabled).toBe(true)
  host.emit('calendar.addResult', { error: 'address' })
  flushSync()
  expect(view.getByRole('alert').textContent).toContain('.ics ile biter')
  host.emit('calendar.feeds', { items: [feed] })
  host.emit('calendar.addResult', { error: null })
  flushSync()
  expect(view.queryByLabelText('Takvim adresi')).toBeNull()
  expect(view.getByText('Dersler')).toBeTruthy()
  // Silmek iki tik ister.
  await fireEvent.click(view.container.querySelector('.feed .link')!)
  expect(host.sent('calendar.remove')).toHaveLength(0)
  await fireEvent.click(view.getByText('Silinsin mi?'))
  expect(host.sent('calendar.remove')[0].data).toEqual({ id: feed.id })
})
