import type { CommandMap, EventMap } from './types'

// Iki yonde de JSON metni tasir: WebView2'de cekirdek PostWebMessageAsString, arayuz postMessage(string) kullanir.
export interface Transport {
  post(json: string): void
  subscribe(cb: (json: string) => void): () => void
}

export interface Bridge {
  on<K extends keyof EventMap>(type: K, handler: (data: EventMap[K]) => void): () => void
  send<K extends keyof CommandMap>(type: K, data: CommandMap[K]): void
}

export function createBridge(transport: Transport): Bridge {
  const handlers = new Map<string, Set<(data: unknown) => void>>()

  transport.subscribe((json) => {
    let message: unknown
    try {
      message = JSON.parse(json)
    } catch {
      return
    }
    if (typeof message !== 'object' || message === null || Array.isArray(message)) return
    const { type, data } = message as { type?: unknown; data?: unknown }
    if (typeof type !== 'string') return
    handlers.get(type)?.forEach((handler) => handler(data ?? {}))
  })

  return {
    on(type, handler) {
      const set = handlers.get(type) ?? new Set()
      const wrapped = handler as (data: unknown) => void
      set.add(wrapped)
      handlers.set(type, set)
      return () => {
        set.delete(wrapped)
      }
    },
    send(type, data) {
      transport.post(JSON.stringify({ type, data }))
    },
  }
}
