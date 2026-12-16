import { fireEvent, render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, describe, expect, test } from 'vitest'
import { fakeHost, flush, notification } from '../../test/fakeHost'
import ClaudeUsageModule from '../../components/ClaudeUsageModule.svelte'
import NotesModule from '../../components/NotesModule.svelte'
import SystemModule from '../../components/SystemModule.svelte'
import TimerModule from '../../components/TimerModule.svelte'
import { addNote, dropEmptyNote, EMPTY_CARDS, noteTitle, sanitizeCards, updateNote } from '../cards/cards'
import { activeProfile, columnCount, columnOf, defaultProfiles, placeModule } from '../profiles/profiles'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

const T0 = Date.parse('2026-12-06T10:00:00Z')
let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
})

async function started(clock = { now: T0 }) {
  const host = fakeHost()
  app = createAppState(host.bridge, createPersist(host.bridge, 0), () => clock.now)
  await app.start()
  await flush()
  return { host, app, clock }
}

describe('notes', () => {
  test('title falls back to the first sentence', () => {
    expect(noteTitle({ title: '', text: 'Market listesi. süt, yumurta' })).toBe('Market listesi.')
    expect(noteTitle({ title: '', text: 'ilk satir\nikinci' })).toBe('ilk satir')
    expect(noteTitle({ title: 'Başlık', text: 'x' })).toBe('Başlık')
    expect(noteTitle({ title: '', text: '  ' })).toBe('Başlıksız not')
  })

  test('notes keep line breaks; empty note is dropped on close', () => {
    let s = addNote(EMPTY_CARDS, '', '', T0, 'plain', true)
    const id = s.items[0].id
    expect(dropEmptyNote(s, id).items).toHaveLength(0)
    s = updateNote(s, id, { text: 'a\nb\r\nc' })
    expect(s.items[0].text).toBe('a\nb\nc')
    expect(dropEmptyNote(s, id)).toBe(s)
    expect(sanitizeCards(JSON.parse(JSON.stringify(s))).items[0].text).toBe('a\nb\nc')
  })

  test('note wall opens the notebook view', async () => {
    const { app } = await started()
    app.notes.add('Fikir', 'detay')
    const view = render(NotesModule, { app, size: 'm', layout: 'full' })
    flushSync()

    await fireEvent.click(view.getByText('Fikir'))
    expect(app.state.openNote).toBe(app.state.cards.items[0].id)
  })
})

describe('layout', () => {
  test('columns depend on width and modules default to their column', () => {
    expect([columnCount(1900), columnCount(1000), columnCount(400)]).toEqual([3, 2, 1])
    expect(columnOf({ id: 'media' }, 3)).toBe(2)
    expect(columnOf({ id: 'media' }, 2)).toBe(1)
    expect(columnOf({ id: 'media', col: 0 }, 3)).toBe(0)
  })

  test('placing a module moves it before the target and into its column', () => {
    const p = defaultProfiles([])!.items[0]
    const moved = placeModule(p, 'clock', 0, 'notifications')
    expect(moved.modules[0]).toEqual({ id: 'clock', size: 'm', col: 0 })
    const strip = placeModule(p, 'clock', -1, 'notifications')
    expect(strip.modules[0]).toEqual({ id: 'clock', size: 'm', col: 1 })
  })

  test('layout toggle switches the active profile between strip and full', async () => {
    const { app, host } = await started()
    app.toggleLayout()
    expect(activeProfile(app.state.profiles!).layout).toBe('strip')
    expect(host.sent('shell.apply').at(-1)?.data).toMatchObject({ layout: 'strip' })
    expect(activeProfile(app.state.profiles!).perfMode).toBe('normal')
  })
})

describe('faz 4 extras', () => {
  test('app icons are requested once per app and shown', async () => {
    const { host, app } = await started()
    host.emit('notifications.tick', { added: [notification(1, 'Ali', 'a', T0), notification(2, 'Ayşe', 'b', T0)], removed: [] })
    expect(host.sent('app.icon')).toHaveLength(1)
    host.emit('app.icon', { aumid: '5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App', dataUrl: 'data:image/png;base64,AA==' })
    expect(Object.keys(app.state.icons)).toHaveLength(1)
  })

  test('system card opens task manager', async () => {
    const { host, app } = await started()
    host.emit('system.stats', { cpu: 5, ramUsedMb: 1, ramTotalMb: 2, gpu: null, uptimeSec: 1, top: null })
    const view = render(SystemModule, { app, size: 's', layout: 'full' })
    flushSync()
    await fireEvent.click(view.getByTitle("Görev Yöneticisi'ni aç"))
    expect(host.sent('system.openTaskManager')).toHaveLength(1)
  })

  test('custom timer duration of 2 hours', async () => {
    const { app } = await started()
    const view = render(TimerModule, { app, size: 'm', layout: 'full' })
    await fireEvent.click(view.getByText('Özel'))
    await fireEvent.input(view.getByLabelText('Saat'), { target: { value: '2' } })
    await fireEvent.input(view.getByLabelText('Dakika'), { target: { value: '0' } })
    await fireEvent.click(view.getByText('Başlat'))
    expect(app.state.timer).toMatchObject({ status: 'running', durationMs: 2 * 3_600_000 })
  })

  test('claude usage shows percentages, reset time and warning', async () => {
    const { host, app } = await started()
    host.emit('claude.usage', {
      fiveHour: { usedPercentage: 86, resetsAt: Math.floor(T0 / 1000) + 3600 },
      sevenDay: { usedPercentage: 20, resetsAt: Math.floor(T0 / 1000) - 10 },
      receivedAt: T0,
    })
    const view = render(ClaudeUsageModule, { app, size: 'm', layout: 'full' })
    flushSync()
    expect(view.getByText(/%86/).textContent).toContain('▲')
    expect(view.getByText('sıfırlandı')).toBeTruthy()
    expect(view.getByText(/sıfırlanır/)).toBeTruthy()
  })
  test('claude usage login error is shown and the poller follows module visibility', async () => {
    const { host, app } = await started()
    host.emit('claude.usage', { fiveHour: null, sevenDay: null, receivedAt: 0, error: 'login' })
    const view = render(ClaudeUsageModule, { app, size: 'm', layout: 'full' })
    flushSync()
    expect(view.getByText(/otomatik yenilenemedi/)).toBeTruthy()
    const sets = host.sent('monitor.set')
    expect(sets.length).toBeGreaterThan(0)
    expect(sets.at(-1)!.data).toHaveProperty('claudeUsage')
  })
})
