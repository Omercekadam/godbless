import type { Transport } from './client'
import type { EventMap, EventType } from './types'

// Yalnizca gelistirme: tarayicida (WebView2 disinda) arayuzu ornek verilerle calistirir.
// Isimler ve mesajlar uydurmadir.
export function mockTransport(): Transport {
  const listeners = new Set<(json: string) => void>()
  const emit = <K extends EventType>(type: K, data: EventMap[K]) => {
    const json = JSON.stringify({ type, data })
    setTimeout(() => listeners.forEach((l) => l(json)), 0)
  }
  const now = Date.now()
  const iso = (minutesAgo: number) => new Date(now - minutesAgo * 60_000).toISOString()
  const wa = '5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App'
  const dc = 'com.squirrel.Discord.Discord'

  return {
    post(json) {
      const { type, data } = JSON.parse(json) as { type: string; data: { key?: string } }
      console.debug('[mock] komut', type, data)
      if (type === 'ui.ready') {
        emit('display.changed', {
          screens: [
            { id: 'yan', index: 1, name: 'DISPLAY2', bounds: { x: -1920, y: 357, width: 1920, height: 1080 }, workArea: { x: -1920, y: 357, width: 1920, height: 1080 }, primary: false, scale: 1 },
            { id: 'ana', index: 2, name: 'DISPLAY1', bounds: { x: 0, y: 0, width: 2560, height: 1440 }, workArea: { x: 0, y: 0, width: 2560, height: 1392 }, primary: true, scale: 1 },
          ],
        })
        emit('notifications.access', { status: 'allowed' })
        emit('notifications.snapshot', {
          items: [
            { id: 1, aumid: wa, app: 'WhatsApp', template: 'ToastGeneric', texts: ['Annem', 'Akşam yemeğe geliyor musun?'], createdAt: iso(0) },
            { id: 2, aumid: wa, app: 'WhatsApp', template: 'ToastGeneric', texts: ['Ahmet', 'dosyayı attın mı'], createdAt: iso(12) },
            { id: 3, aumid: dc, app: 'Discord', template: 'ToastGeneric', texts: ['⁨kullanici⁩ (⁨#duyurular⁩, ⁨Sunucu⁩)', '⁨@Ömer⁩ stand listesi hazır mı'], createdAt: iso(40) },
          ],
        })
        emit('media.state', { sessionId: 'Spotify.exe', app: 'Spotify', title: 'Şarkı adı', artist: 'Sanatçı', status: 'playing', positionMs: 60_000, durationMs: 200_000, isCurrent: true })
        emit('game.state', { active: false, process: null })
        emit('perf.mode', { mode: 'normal' })
        emit('auto.paused', { paused: false })
      } else if (type === 'store.load' && data.key) {
        emit('store.data', { key: data.key as EventMap['store.data']['key'], json: null, restoredFromBackup: false })
      }
    },
    subscribe(cb) {
      listeners.add(cb)
      return () => listeners.delete(cb)
    },
  }
}
