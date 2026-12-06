import { afterEach, describe, expect, test } from 'vitest'
import { fakeHost, flush, notification } from '../../test/fakeHost'
import { cardKey } from '../notifications/board'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

const T0 = Date.parse('2026-10-26T14:00:00Z')
const HOUR = 3_600_000
let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
  document.documentElement.className = ''
})

async function started(clock: { now: number }) {
  const host = fakeHost()
  app = createAppState(host.bridge, createPersist(host.bridge, 0), () => clock.now)
  await app.start()
  await flush()
  return { host, app }
}

describe('app state', () => {
  test('startup sends placement, perf mode, hotkeys and tray profiles', async () => {
    const { host } = await started({ now: T0 })

    expect(host.sent('ui.ready')).toHaveLength(1)
    expect(host.sent('shell.apply').at(-1)?.data).toEqual({ screenId: 'yan', layout: 'full', edge: 'right', width: 400 })
    expect(host.sent('perf.setMode').at(-1)?.data).toEqual({ mode: 'normal' })
    expect(host.sent('hotkeys.set')).toHaveLength(1)
    expect(host.sent('game.setExceptions')).toHaveLength(0) // oyun algilama yok
    expect(host.sent('tray.setProfiles').at(-1)?.data.activeId).toBe('calisma')
    // Ilk acilis bitmeden Windows ile baslama yazilmaz.
    expect(host.sent('autostart.set')).toHaveLength(0)
  })

  test('notifications older than 24 h in the startup snapshot never show (review M5)', async () => {
    const { host, app } = await started({ now: T0 })

    host.emit('notifications.snapshot', {
      items: [notification(1, 'Eski', 'dun', T0 - 25 * HOUR), notification(2, 'Yeni', 'simdi', T0 - 60_000)],
    })

    expect(app.visibleCards().map((c) => c.conversation)).toEqual(['Yeni'])
  })

  test('new message cancels snooze and card returns', async () => {
    const clock = { now: T0 }
    const { host, app } = await started(clock)
    host.emit('notifications.tick', { added: [notification(1, 'Ahmet', 'ilk', T0)], removed: [] })
    const key = cardKey('WhatsApp', 'Ahmet')

    app.snooze(key, '1h')
    expect(app.visibleCards().some((c) => c.key === key)).toBe(false)

    host.emit('notifications.tick', { added: [notification(2, 'Ahmet', 'yeni', T0 + 60_000)], removed: [1] })

    const card = app.visibleCards().find((c) => c.key === key)
    expect(card?.count).toBe(2)
    expect(app.state.reminders.pending).toHaveLength(0)
  })

  test('app.exiting flushes pending saves before answering (review M6)', async () => {
    const host = fakeHost()
    app = createAppState(host.bridge, createPersist(host.bridge, 60_000), () => T0)
    await app.start()
    await flush()
    app.setPriority(cardKey('WhatsApp', 'Ali'), 'important')
    expect(host.sent('store.save')).toHaveLength(0)

    host.emit('app.exiting', {})
    await flush()

    const types = host.posted.map((p) => p.type)
    const lastSave = types.lastIndexOf('store.save')
    expect(lastSave).toBeGreaterThanOrEqual(0)
    expect(types.indexOf('app.exitReady')).toBeGreaterThan(lastSave)
  })

  test('power.resumed re-evaluates due snoozes', async () => {
    const clock = { now: T0 }
    const { host, app } = await started(clock)
    host.emit('notifications.tick', { added: [notification(1, 'Ahmet', 'ilk', T0)], removed: [] })
    app.snooze(cardKey('WhatsApp', 'Ahmet'), '1h')

    clock.now = T0 + 10 * HOUR
    host.emit('power.resumed', {})

    expect(app.state.reminders.due.map((s) => s.conversation)).toEqual(['Ahmet'])
  })

  test('game mode is manual: toggle and tray switch profile, shell and perf mode', async () => {
    const { host, app } = await started({ now: T0 })

    app.toggleGameMode()
    expect(app.gameModeOn()).toBe(true)
    expect(app.state.profiles?.activeId).toBe('oyun')
    expect(host.sent('shell.apply').at(-1)?.data).toEqual({ screenId: 'yan', layout: 'strip', edge: 'right', width: 400 })
    expect(host.sent('perf.setMode').at(-1)?.data).toEqual({ mode: 'game' })

    host.emit('tray.action', { action: 'gameMode', id: null })
    expect(app.state.profiles?.activeId).toBe('calisma')
    expect(host.sent('perf.setMode').at(-1)?.data).toEqual({ mode: 'normal' })
  })

  test('perf.mode game sets game-mode class on root', async () => {
    const { host } = await started({ now: T0 })

    host.emit('perf.mode', { mode: 'game' })
    expect(document.documentElement.classList.contains('game-mode')).toBe(true)

    host.emit('perf.mode', { mode: 'normal' })
    expect(document.documentElement.classList.contains('game-mode')).toBe(false)
  })

  test('hidden hotkey toggles hidden mode and syncs tray', async () => {
    const { host, app } = await started({ now: T0 })

    host.emit('hotkey.pressed', { action: 'hidden' })

    expect(app.state.hidden).toBe(true)
    expect(host.sent('tray.setHidden').at(-1)?.data).toEqual({ on: true })
  })

  test('shell.dropped updates the active profile screen and edge', async () => {
    const { host, app } = await started({ now: T0 })

    host.emit('shell.dropped', { screenId: 'ana', edge: 'left' })

    const active = app.state.profiles!.items.find((p) => p.id === app!.state.profiles!.activeId)!
    expect(active).toMatchObject({ screenId: 'ana', edge: 'left' })
  })
})
