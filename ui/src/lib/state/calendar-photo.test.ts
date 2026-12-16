import { fireEvent, render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest'
import { fakeHost, flush } from '../../test/fakeHost'
import CalendarModule from '../../components/CalendarModule.svelte'
import NetworkModule from '../../components/NetworkModule.svelte'
import TimerModule from '../../components/TimerModule.svelte'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

let app: AppState | null = null
beforeEach(() => vi.useFakeTimers({ now: new Date('2026-12-16T12:00:00'), toFake: ['Date'] }))
afterEach(() => {
  vi.useRealTimers()
  app?.destroy()
  app = null
})

async function started(stored: object = {}) {
  const host = fakeHost({ settings: { firstRunDone: true, modulesVersion: 7 }, ...stored })
  app = createAppState(host.bridge, createPersist(host.bridge, 0))
  await app.start()
  await flush()
  return { host, app }
}

describe('takvim', () => {
  test('a_monthly_task_is_added_from_a_day_and_shown_on_later_months', async () => {
    const { app } = await started()
    const view = render(CalendarModule, { app, size: 'm', layout: 'full' })
    await fireEvent.click(view.getByLabelText('18 Aralık Cuma'))
    await fireEvent.click(view.getByLabelText('Bu güne görev ekle'))
    await fireEvent.input(view.getByLabelText('Yeni tarihli görev'), { target: { value: 'Kira günü' } })
    await fireEvent.click(view.getByText('Her ay'))
    await fireEvent.keyDown(view.getByLabelText('Yeni tarihli görev'), { key: 'Enter' })
    expect(app.state.repeats.items).toMatchObject([{ text: 'Kira günü', every: 'month', start: '2026-12-18' }])
    expect(app.state.cards.items).toHaveLength(0)
    await fireEvent.click(view.getByLabelText('Sonraki ay'))
    expect(view.getByLabelText('18 Ocak Pazartesi, 1 görev')).toBeTruthy()
    // Silmek iki tik ister.
    await fireEvent.click(view.getByTitle('Tekrarı sil'))
    expect(app.state.repeats.items).toHaveLength(1)
    await fireEvent.click(view.getByTitle('Tekrarı sil'))
    expect(app.state.repeats.items).toHaveLength(0)
  })

  test('a_repeat_due_while_the_panel_was_closed_is_a_task_after_start', async () => {
    const items = [{ id: 'r', text: 'Kira', every: 'month', start: '2026-01-15', last: '2026-11-15' }]
    const { app } = await started({ repeats: { items } })
    expect(app.state.cards.items).toMatchObject([{ text: 'Kira', column: 'today', due: '2026-12-15' }])
    expect(app.state.repeats.items[0].last).toBe('2026-12-15')
  })

  test('a_repeat_starting_today_becomes_a_task_at_once', async () => {
    const { app } = await started()
    app.repeats.add('Çöp', 'week', '2026-12-16')
    expect(app.state.cards.items).toMatchObject([{ text: 'Çöp', column: 'today' }])
  })

  test('search_jumps_to_the_day', async () => {
    const { app } = await started()
    const view = render(CalendarModule, { app, size: 'm', layout: 'full' })
    await fireEvent.click(view.getByLabelText('Takvimde ara'))
    const input = view.getByLabelText('Gün ya da görev ara')
    await fireEvent.input(input, { target: { value: '31 temmuz' } })
    await fireEvent.keyDown(input, { key: 'Enter' })
    expect(view.getByTitle('Bugüne dön').textContent).toBe('Temmuz 2027')
    expect(view.getByLabelText('31 Temmuz Cumartesi').getAttribute('aria-pressed')).toBe('true')
  })
})

test('special_days_are_shown_by_default_and_can_be_turned_off', async () => {
  vi.setSystemTime(new Date('2026-12-31T12:00:00'))
  const { app } = await started()
  const view = render(CalendarModule, { app, size: 'm', layout: 'full' })
  // Bugun ve yarin, gun secilmeden de yazar.
  expect([...view.container.querySelectorAll('.soon .text')].map((e) => e.textContent)).toEqual(['Yılbaşı gecesi', 'Yılbaşı'])
  await fireEvent.click(view.getByLabelText('1 Ocak Cuma, Yılbaşı'))
  expect(view.getByText('resmî tatil')).toBeTruthy()
  expect(view.queryByText('Görev yok.')).toBeNull()
  app.updateSettings({ specialDays: false })
  flushSync()
  expect(view.getByLabelText('1 Ocak Cuma')).toBeTruthy()
  expect(view.getByText('Görev yok.')).toBeTruthy()
})

describe('fotograf konumlama', () => {
  const [A, B, C] = ['a', 'b', 'c'].map((c) => c.repeat(24))

  test('new_photos_are_framed_one_by_one_and_old_ones_are_not', async () => {
    const { host, app } = await started()
    host.emit('photos.list', { ids: [A] })
    expect(app.state.photos.framing).toEqual([])
    app.photos.pick()
    host.emit('photos.list', { ids: [A, B, C] })
    expect(app.state.photos.framing).toEqual([B, C])
    expect(app.state.settings.photoId).toBe(B)
    app.photos.framed(B, { x: 0, y: 1, zoom: 2 })
    expect(app.state.settings.photoFrames[B]).toEqual({ x: 0, y: 1, zoom: 2 })
    expect(app.state.settings.photoId).toBe(C)
    app.photos.framed(C, null)
    expect(app.state.photos.framing).toEqual([])
    expect(app.state.settings.photoFrames[C]).toBeUndefined()
    app.photos.remove(B)
    expect(app.state.settings.photoFrames).toEqual({})
  })
})

test('small_network_and_timer_use_the_empty_space', async () => {
  const { host, app } = await started()
  host.emit('network.stats', { gatewayMs: 1, internetMs: 5, internetAvgMs: 6, internetLoss: 0, downBps: 22000, upBps: 22000 } as never)
  flushSync()
  const net = render(NetworkModule, { app, size: 's', layout: 'full' })
  for (const t of ['Modem', 'Kayıp', '↓', '↑']) expect(net.getByText(t)).toBeTruthy()
  const timer = render(TimerModule, { app, size: 's', layout: 'full' })
  for (const t of ['5 dk', '15 dk', '30 dk', '60 dk']) expect(timer.getByText(t)).toBeTruthy()
})
