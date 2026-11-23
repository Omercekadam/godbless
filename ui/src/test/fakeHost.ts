import { createBridge, type Transport } from '../lib/bridge/client'
import type { EventMap, RawNotification, Screen, StoreKey } from '../lib/bridge/types'

// Testlerde C# cekirdegin yerine gecen sahte ev sahibi: komutlari kaydeder, ui.ready ve store.load'a cevap verir.

export const SIDE: Screen = {
  id: 'yan',
  index: 1,
  name: 'DISPLAY2',
  bounds: { x: -1920, y: 357, width: 1920, height: 1080 },
  workArea: { x: -1920, y: 357, width: 1920, height: 1032 },
  primary: false,
  scale: 1,
}

export const MAIN: Screen = {
  id: 'ana',
  index: 2,
  name: 'DISPLAY1',
  bounds: { x: 0, y: 0, width: 2560, height: 1440 },
  workArea: { x: 0, y: 0, width: 2560, height: 1392 },
  primary: true,
  scale: 1,
}

export function fakeHost(stored: Partial<Record<StoreKey, unknown>> = {}, screens: Screen[] = [MAIN, SIDE]) {
  let listener: ((json: string) => void) | null = null
  const posted: { type: string; data: Record<string, unknown> }[] = []
  const emit = <K extends keyof EventMap>(type: K, data: EventMap[K]) => listener?.(JSON.stringify({ type, data }))

  const transport: Transport = {
    post(json) {
      const m = JSON.parse(json)
      posted.push(m)
      if (m.type === 'ui.ready') queueMicrotask(() => emit('display.changed', { screens }))
      if (m.type === 'store.load') {
        const key = m.data.key as StoreKey
        const value = stored[key]
        queueMicrotask(() =>
          emit('store.data', { key, json: value === undefined ? null : JSON.stringify(value), restoredFromBackup: false }),
        )
      }
    },
    subscribe(cb) {
      listener = cb
      return () => (listener = null)
    },
  }

  return {
    bridge: createBridge(transport),
    posted,
    emit,
    sent: (type: string) => posted.filter((p) => p.type === type),
  }
}

export function notification(id: number, title: string, text: string, at: number, app = 'WhatsApp'): RawNotification {
  return {
    id,
    aumid: app === 'WhatsApp' ? '5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App' : `${app}!App`,
    app,
    template: 'ToastGeneric',
    texts: [title, text],
    createdAt: new Date(at).toISOString(),
  }
}

export const flush = () => new Promise((r) => setTimeout(r, 0))
