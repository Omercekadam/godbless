import { afterEach, describe, expect, test, vi } from 'vitest'
import { createBridge, type Transport } from '../bridge/client'
import { createPersist } from './persist'
import { DEFAULT_SETTINGS, withDefaults } from './settings'

function fakeBridge(respond?: (key: string) => { json: string | null; restoredFromBackup: boolean }) {
  let listener: ((json: string) => void) | null = null
  const posted: { type: string; data: Record<string, unknown> }[] = []
  const transport: Transport = {
    post: (json) => {
      const m = JSON.parse(json)
      posted.push(m)
      if (m.type === 'store.load' && respond) {
        const r = respond(m.data.key)
        queueMicrotask(() => listener?.(JSON.stringify({ type: 'store.data', data: { key: m.data.key, ...r } })))
      }
    },
    subscribe: (cb) => {
      listener = cb
      return () => (listener = null)
    },
  }
  return { bridge: createBridge(transport), posted }
}

afterEach(() => vi.useRealTimers())

describe('persist', () => {
  test('persist debounces saves per key', () => {
    vi.useFakeTimers()
    const { bridge, posted } = fakeBridge()
    const persist = createPersist(bridge, 500)

    persist.save('settings', { v: 1 })
    persist.save('settings', { v: 2 })
    persist.save('settings', { v: 3 })
    persist.save('rules', { r: 1 })
    vi.advanceTimersByTime(499)
    expect(posted).toHaveLength(0)

    vi.advanceTimersByTime(1)
    expect(posted).toEqual([
      { type: 'store.save', data: { key: 'settings', json: '{"v":3}' } },
      { type: 'store.save', data: { key: 'rules', json: '{"r":1}' } },
    ])
  })

  test('flush sends pending saves at once and cancels their timers (M6)', () => {
    vi.useFakeTimers()
    const { bridge, posted } = fakeBridge()
    const persist = createPersist(bridge, 500)

    persist.save('settings', { v: 1 })
    persist.save('rules', { r: 1 })
    persist.flush()
    expect(posted.map((p) => p.data.key)).toEqual(['settings', 'rules'])

    vi.advanceTimersByTime(1000)
    expect(posted).toHaveLength(2)
    persist.flush()
    expect(posted).toHaveLength(2)
  })

  test('persist load parses stored json', async () => {
    const { bridge } = fakeBridge(() => ({ json: '{"a":1}', restoredFromBackup: false }))

    await expect(createPersist(bridge).load('settings')).resolves.toEqual({ value: { a: 1 }, restoredFromBackup: false })
  })

  test('persist load returns null on corrupt json and passes backup flag', async () => {
    const { bridge } = fakeBridge(() => ({ json: '{bozuk', restoredFromBackup: true }))

    await expect(createPersist(bridge).load('settings')).resolves.toEqual({ value: null, restoredFromBackup: true })
  })

  test('persist load returns null when nothing stored', async () => {
    const { bridge } = fakeBridge(() => ({ json: null, restoredFromBackup: false }))

    await expect(createPersist(bridge).load('rules')).resolves.toEqual({ value: null, restoredFromBackup: false })
  })
})

describe('settings', () => {
  test('withDefaults fills missing fields from defaults', () => {
    const s = withDefaults({ keywords: ['Ömer'], unknown: 1 })

    expect(s.keywords).toEqual(['Ömer'])
    expect(s.hotkeys).toEqual(DEFAULT_SETTINGS.hotkeys)
    expect(s.thresholds).toEqual(DEFAULT_SETTINGS.thresholds)
    expect('unknown' in s).toBe(false)
  })

  test('defaults match spec', () => {
    expect(DEFAULT_SETTINGS).toMatchObject({
      skeleton: 'sakin',
      eveningHour: 19,
      autostart: false,
      firstRunDone: false,
      hotkeys: { hidden: 'Ctrl+Alt+H', nextProfile: 'Ctrl+Alt+P', focusPanel: 'Ctrl+Alt+G' },
      gameExceptions: ['opera', 'chrome', 'msedge', 'firefox', 'brave', 'vlc', 'mpv', 'mpc-hc64', 'explorer'],
    })
  })
})
