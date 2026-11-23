import type { Bridge } from '../bridge/client'
import type { StoreKey } from '../bridge/types'

export type LoadResult<T> = { value: T | null; restoredFromBackup: boolean }

export type Persist = {
  load<T>(key: StoreKey): Promise<LoadResult<T>>
  save(key: StoreKey, value: unknown): void
}

// Depo anahtarlarini cekirdek uzerinden okur/yazar; yazmalar anahtar basina debounceMs geciktirilir (son deger kazanir).
export function createPersist(bridge: Bridge, debounceMs = 500): Persist {
  const timers = new Map<StoreKey, ReturnType<typeof setTimeout>>()

  return {
    load<T>(key: StoreKey) {
      return new Promise<LoadResult<T>>((resolve) => {
        const off = bridge.on('store.data', (data) => {
          if (data.key !== key) return
          off()
          let value: T | null = null
          if (data.json !== null) {
            try {
              value = JSON.parse(data.json) as T
            } catch {
              value = null
            }
          }
          resolve({ value, restoredFromBackup: data.restoredFromBackup })
        })
        bridge.send('store.load', { key })
      })
    },
    save(key, value) {
      const pending = timers.get(key)
      if (pending) clearTimeout(pending)
      timers.set(
        key,
        setTimeout(() => {
          timers.delete(key)
          bridge.send('store.save', { key, json: JSON.stringify(value) })
        }, debounceMs),
      )
    },
  }
}
