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
        emit('privacy.inUse', { microphone: ['Discord'], webcam: [] })
        emit('audio.state', {
          outputs: [
            { id: 'kulaklik', name: 'Kulaklık (USB Audio)', isDefault: true },
            { id: 'monitor', name: 'Hoparlör (NVIDIA High Definition Audio)', isDefault: false },
          ],
          output: { id: 'kulaklik', name: 'Kulaklık (USB Audio)', volume: 0.42, muted: false },
          input: { id: 'mik', name: 'Mikrofon (USB Audio)', volume: 0.8, muted: false },
          apps: [
            { id: '101', name: 'Discord', volume: 0.7, muted: false },
            { id: '202', name: 'Spotify', volume: 0.35, muted: false },
          ],
        })
        emit('shortcuts.list', {
          items: [
            { id: 'k1', name: 'Spotify', kind: 'app', detail: 'Spotify.exe' },
            { id: 'k2', name: 'İndirilenler', kind: 'folder', detail: 'Downloads' },
            { id: 'k3', name: 'github.com', kind: 'site', detail: 'github.com' },
            { id: 'k4', name: 'Yedekle', kind: 'script', detail: 'yedek.ps1' },
            { id: 'k5', name: 'Kilitle', kind: 'action', detail: '' },
            { id: 'k6', name: 'Beach Game', kind: 'group', detail: 'Unity Hub + GitHub + Claude' },
          ],
        })
        emit('claude.sessions', { items: [{ id: 'ornek', project: 'godbless', status: 'idle', since: now - 7 * 60_000 }] })
        let cpu = 18
        const tick = () => {
          cpu = Math.max(3, Math.min(97, cpu + (Math.random() - 0.5) * 12))
          emit('system.stats', {
            cpu: Math.round(cpu * 10) / 10,
            ramUsedMb: 14_200,
            ramTotalMb: 32_700,
            gpu: { load: 41, tempC: 62, vramUsedMb: 3_900, vramTotalMb: 12_288 },
            uptimeSec: 5 * 3600 + 12 * 60,
            top: null,
          })
          emit('network.stats', { gatewayMs: 2, internetMs: 18, internetAvgMs: 19.4, internetLoss: 0, downBps: 2_400_000, upBps: 180_000 })
        }
        tick()
        setInterval(tick, 1000)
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
