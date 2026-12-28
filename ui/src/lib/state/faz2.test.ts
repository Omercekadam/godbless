import { afterEach, describe, expect, test } from 'vitest'
import { fakeHost, flush, notification } from '../../test/fakeHost'
import { cardKey } from '../notifications/board'
import { createPersist } from '../settings/persist'
import { createAppState, LOCAL_AUMID, type AppState } from './app.svelte'

const T0 = Date.parse('2026-12-06T10:00:00Z')
let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
})

async function started(stored: Parameters<typeof fakeHost>[0] = {}, clock = { now: T0 }) {
  const host = fakeHost(stored)
  app = createAppState(host.bridge, createPersist(host.bridge, 0), () => clock.now)
  await app.start()
  await flush()
  return { host, app, clock }
}

const sys = (cpu: number) => ({ cpu, ramUsedMb: 8000, ramTotalMb: 32000, gpu: null, uptimeSec: 60, top: null })

describe('faz 2 state', () => {
  test('asks the core only for monitors of visible modules', async () => {
    const { host, app } = await started()

    expect(host.sent('monitor.set').at(-1)?.data).toEqual({ system: true, top: false, network: true, privacy: true, claude: true, claudeUsage: true, antigravity: false })

    app.toggleModule('network')
    expect(host.sent('monitor.set').at(-1)?.data).toMatchObject({ network: false })
  })

  test('top processes are requested only after the cpu threshold holds', async () => {
    const { host, clock } = await started()
    const before = host.sent('monitor.set').length

    host.emit('system.stats', sys(95))
    clock.now += 5_000
    host.emit('system.stats', sys(95))
    expect(host.sent('monitor.set')).toHaveLength(before)

    clock.now += 5_000
    host.emit('system.stats', sys(95))
    expect(host.sent('monitor.set').at(-1)?.data).toMatchObject({ top: true })
    expect(app!.state.cpuHigh).toBe(true)
  })

  test('faz 1 profiles get the new modules once', async () => {
    const profiles = {
      activeId: 'a',
      gameProfileId: 'a',
      previousId: null,
      items: [{ id: 'a', name: 'A', perfMode: 'normal', layout: 'full', screenId: 'yan', edge: 'right', width: 400, modules: [{ id: 'clock', size: 's' }] }],
    }
    const { app, host } = await started({ settings: { firstRunDone: true }, profiles })

    expect(app.state.profiles!.items[0].modules.map((m) => m.id)).toEqual(['clock', 'system', 'network', 'timer', 'cards', 'spectrum', 'audio', 'shortcuts', 'notes', 'claude', 'habits', 'calendar'])
    expect(app.state.settings.modulesVersion).toBe(7)
    await flush()
    expect(host.sent('store.save').some((m) => m.data.key === 'settings')).toBe(true)
  })

  test('godbless notify becomes a card that opens nothing', async () => {
    const { host, app } = await started()

    host.emit('local.notify', { title: 'Derleme', text: 'bitti', app: 'build' })
    const card = app.visibleCards()[0]
    expect(card).toMatchObject({ app: 'build', conversation: 'Derleme', aumid: LOCAL_AUMID })

    app.openCard(card.key)
    expect(host.sent('app.focus')).toHaveLength(0)
    expect(app.visibleCards()).toHaveLength(0)
  })

  test('notification → task keeps the conversation, not the message', async () => {
    const { host, app } = await started()
    host.emit('notifications.snapshot', { items: [notification(1, 'Ahmet', 'gizli mesaj', T0)] })

    app.cardToTask(cardKey('WhatsApp', 'Ahmet'))

    expect(app.state.cards.items.map((c) => [c.text, c.column])).toEqual([['Cevap ver: Ahmet (WhatsApp)', 'today']])
    await flush()
    const saved = host.sent('store.save').filter((m) => m.data.key === 'cards').at(-1)
    expect(String(saved?.data.json)).not.toContain('gizli mesaj')
  })

  test('quick note hotkey opens the box; hotkeys include quick note', async () => {
    const { host, app } = await started()

    expect(host.sent('hotkeys.set').at(-1)?.data).toMatchObject({ quickNote: 'Ctrl+Alt+N' })
    host.emit('hotkey.pressed', { action: 'quickNote' })
    expect(app.state.quickNote).toBe(true)
  })

  test('dismissed claude session returns when it waits again', async () => {
    const { host, app } = await started()
    const s = { id: 'x', project: 'godbless', status: 'idle' as const, since: 1 }
    host.emit('claude.sessions', { items: [s] })
    app.dismissClaude(s)
    expect(app.claudeItems()).toHaveLength(0)

    host.emit('claude.sessions', { items: [{ ...s, since: 2 }] })
    expect(app.claudeItems()).toHaveLength(1)
  })

  test('running timer survives a reload and finishes', async () => {
    const clock = { now: T0 }
    const timer = { version: 1, status: 'running', label: '', durationMs: 60_000, endsAt: T0 + 1000, remainingMs: 60_000, pomodoro: null, finishedAt: null }
    const { app } = await started({ timer }, clock)
    expect(app.state.timer.status).toBe('running')

    clock.now = T0 + 2000
    await new Promise((r) => setTimeout(r, 1100))
    expect(app.state.timer.status).toBe('done')
  })
})
