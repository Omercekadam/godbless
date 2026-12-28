import { dayKey } from '../calendar/days'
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

  // Onizleme: ?tema=carplay|cam ilk acilis ekranini atlar ve o temayla acar; ornek arka plan svg gradyandir.
  const query = new URLSearchParams(globalThis.location?.search ?? '')
  const preview = query.get('tema')
  const photoSample = (id: string) => {
    const hue = parseInt(id[0], 16) * 37
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="${id[0] === 'c' ? 2200 : 1000}"><defs><linearGradient id="g" x2="1" y2="1"><stop stop-color="hsl(${hue} 60% 55%)"/><stop offset="1" stop-color="hsl(${hue + 60} 60% 25%)"/></linearGradient></defs><rect width="100%" height="100%" fill="url(#g)"/><circle cx="1100" cy="400" r="220" fill="hsl(${hue + 30} 80% 75%)"/></svg>`
    return id[0] === 'a' ? busyBg(0) : id[0] === 'b' ? sampleBg(4) : `data:image/svg+xml,${encodeURIComponent(svg)}`
  }
  const sampleBg = (blur: number) =>
    'data:image/svg+xml;base64,' +
    btoa(
      `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 160 90" preserveAspectRatio="none"><filter id="b"><feGaussianBlur stdDeviation="${blur}"/></filter>` +
        '<rect width="160" height="90" fill="#1a2a8c"/><g filter="url(#b)"><circle cx="25" cy="20" r="40" fill="#ff8c28"/>' +
        '<circle cx="130" cy="70" r="45" fill="#1ec8dc"/><circle cx="90" cy="10" r="30" fill="#8c3ce6"/><circle cx="45" cy="80" r="32" fill="#fa5a3c"/></g></svg>',
    )
  // ?gorsel=karisik: acik ve keskin desenli gorsel; cam saydamligi ve okunurluk buna karsi denenir.
  const busyBg = (blur: number) =>
    'data:image/svg+xml;base64,' +
    btoa(
      `<svg xmlns="http://www.w3.org/2000/svg" width="1920" height="1080" viewBox="0 0 160 90"><filter id="b"><feGaussianBlur stdDeviation="${blur}"/></filter>` +
        '<rect width="160" height="90" fill="#dfe9f2"/><g filter="url(#b)">' +
        Array.from({ length: 160 }, (_, i) => {
          const x = (i * 37) % 160
          const y = (i * 53) % 90
          return `<rect x="${x}" y="${y}" width="${3 + (i % 7)}" height="${2 + (i % 5)}" fill="${['#ffffff', '#2b4a6f', '#e0a458', '#7fb069', '#c8553d'][i % 5]}"/>`
        }).join('') +
        '</g></svg>',
    )
  const busy = query.get('gorsel') === 'karisik'
  // ?takvim: bagli iki ornek takvim.
  let feeds: EventMap['calendar.feeds']['items'] = query.has('takvim')
    ? [
        { id: 'g'.repeat(12), source: 'google', name: 'Dersler', color: 0, status: 'ok', updatedAt: now },
        { id: 'a'.repeat(12), source: 'apple', name: 'Ev', color: 1, status: 'ok', updatedAt: now },
      ]
    : []
  const sendCalendar = () => {
    const day = (n: number) => dayKey(now + n * 86_400_000)
    const [first, second] = [feeds[0]?.id, feeds[1]?.id]
    const e = (feed: string | undefined, n: number, start: string | null, end: string | null, title: string, place: string | null = null, days = 0) =>
      feed ? [{ feed, day: day(n), endDay: day(n + days), start, end, title, place }] : []
    emit('calendar.feeds', { items: feeds })
    emit('calendar.events', {
      items: [0, 7, 14].flatMap((w) => [
        ...e(first, w, '23:00', '23:50', 'Fizik', 'B blok 204'),
        ...e(first, w + 1, '09:00', '10:40', 'Matematik', 'Amfi 3'),
        ...e(second, w + 1, '19:00', '21:00', 'Akşam yemeği'),
        ...e(second, w + 3, null, null, 'Gezi', null, 2),
      ]),
    })
  }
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
        // Ornek senkron sozler (uydurma metin): her 4 sn'de bir satir.
        emit('media.lyrics', {
          title: 'Şarkı adı',
          artist: 'Sanatçı',
          status: 'ok',
          plain: null,
          lines: Array.from({ length: 60 }, (_, i) => ({ t: i * 4000, text: i % 9 === 8 ? '' : `Örnek söz satırı ${i + 1}` })),
        })
        // Soz karti isigi: ornek vurus (500 ms) ve yavas degisen seviye.
        emit('media.beatSource', { status: 'listening' })
        // Ornek spektrum: gezen uc yumusak tepe.
        setInterval(() => {
          const t = Date.now() / 1000
          const hill = (i: number, at: number, w: number, h: number) => h * Math.exp(-(((i - at) / w) ** 2))
          const bars = Array.from({ length: 40 }, (_, i) =>
            Math.round(Math.min(100, hill(i, 6 + 2 * Math.sin(t), 3, 60 + 35 * Math.sin(t * 6)) + hill(i, 19 + 4 * Math.sin(t * 0.7), 4, 45 + 30 * Math.sin(t * 4)) + hill(i, 32, 3, 25 + 20 * Math.sin(t * 5)))),
          )
          emit('media.spectrum', { bars })
        }, 33)
        sendCalendar()
        emit('photos.list', { ids: query.has('foto') ? [...'abcdef012'].map((c) => c.repeat(24)) : [] })
        let beats = 0
        setInterval(() => {
          beats++
          emit('media.beat', { strength: beats % 4 === 0 ? 0.9 : 0.4 })
          if (beats % 2 === 0) emit('media.level', { level: 0.35 + 0.3 * Math.sin(beats / 20) })
        }, 500)
        emit('perf.mode', { mode: 'normal' })
        emit('theme.background', busy ? { image: busyBg(0), blurred: busyBg(2.66), luminance: 0.7 } : { image: sampleBg(12), blurred: sampleBg(30), luminance: 0.4 })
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
        const hours = (h: number) => Math.round(now / 1000) + h * 3600
        emit('claude.usage', { fiveHour: { usedPercentage: 34, resetsAt: hours(2.2) }, sevenDay: { usedPercentage: 52, resetsAt: hours(70) }, receivedAt: now })
        // ?antigravity: ikinci kullanim kaynagi; ?guncelleme: hazir bekleyen surum.
        emit('antigravity.usage', {
          installed: query.has('antigravity'),
          groups: query.has('antigravity')
            ? [
                { name: 'Gemini', fiveHour: { usedPercentage: 23, resetsAt: hours(3.7) }, sevenDay: { usedPercentage: 21, resetsAt: hours(28) } },
                { name: 'Claude ve GPT', fiveHour: { usedPercentage: 84, resetsAt: hours(1.1) }, sevenDay: { usedPercentage: 41, resetsAt: hours(90) } },
              ]
            : [],
          receivedAt: now,
          error: null,
        })
        emit('ai.status', { status: 'on' })
        if (query.has('guncelleme'))
          emit('update.state', { status: 'ready', current: '1.5.0', next: '1.6.0', notes: '## 1.6.0 (1 Şubat 2027)\n\n- **Telefon uygulaması:** Örnek açıklama.' })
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
      } else if (type === 'store.load' && data.key === 'settings' && preview) {
        emit('store.data', { key: 'settings', json: JSON.stringify({ firstRunDone: true, skeleton: preview, glassClarity: Number(query.get('cam') ?? 0), weatherCity: query.get('sehir') ?? '', aiRead: query.has('claude'), aiWrite: query.has('claude'), seenVersion: '1.5.0' }), restoredFromBackup: false })
      } else if (type === 'calendar.add') {
        const ok = /\.ics$|webcal:/.test((data as { url: string }).url)
        if (ok) feeds = [...feeds, { id: `${feeds.length}`.repeat(12), source: 'google', name: 'Google Takvim', color: feeds.length % 6, status: 'ok', updatedAt: Date.now() }]
        if (ok) sendCalendar()
        emit('calendar.addResult', { error: ok ? null : 'address' })
      } else if (type === 'calendar.remove') {
        feeds = feeds.filter((f) => f.id !== (data as { id: string }).id)
        sendCalendar()
      } else if (type === 'photos.get' || type === 'photos.thumb') {
        const id = (data as { id: string }).id
        emit(type === 'photos.get' ? 'photos.data' : 'photos.thumb', { id, dataUrl: photoSample(id) })
      } else if (type === 'store.load' && preview && data.key === 'repeats') {
        const items = [
          { id: 'r1', text: 'Kira günü', every: 'month', start: '2026-01-18', last: dayKey(now) },
          { id: 'r2', text: 'Doğum günü', every: 'year', start: '2026-07-31', last: dayKey(now) },
          { id: 'r3', text: 'Çöpü çıkar', every: 'month', start: dayKey(now + 86_400_000), last: dayKey(now) },
        ]
        emit('store.data', { key: 'repeats', json: JSON.stringify({ items }), restoredFromBackup: false })
      } else if (type === 'store.load' && preview && (data.key === 'habits' || data.key === 'cards')) {
        const day = (n: number) => dayKey(now + n * 86_400_000)
        const chain = (length: number, skip: number) => Array.from({ length }, (_, i) => i).filter((i) => i % skip !== skip - 1 || i < 5).map((i) => day(-i - 1)).reverse()
        const sample =
          data.key === 'habits'
            ? {
                items: [
                  { id: 'a', name: 'Kitap oku', color: 'accent', createdAt: 0, days: [...chain(150, 9), day(0)] },
                  { id: 'b', name: 'Spor', color: 'ok', createdAt: 0, days: chain(90, 3) },
                  { id: 'c', name: '2 litre su iç', color: 'warn', createdAt: 0, days: chain(40, 12) },
                ],
              }
            : {
                items: [
                  { id: 'k1', text: 'Sunumu bitir', column: 'today', due: day(0) },
                  { id: 'k2', text: 'Fatura öde', column: 'next', due: day(3) },
                  { id: 'k3', text: 'Kargoyu al', column: 'done', due: day(-2), doneAt: now },
                  { id: 'k4', text: 'Yedek al', column: 'today', due: day(-1), owner: 'claude' },
                  { id: 'n1', title: 'Stand listesi', color: 'warn', pinnedAt: 1, by: 'claude', aiAt: now, text: 'Cumaya kadar:\n- [x] Uzatma kablosu\n- [ ] Sticker baskısı\n- [ ] Masa örtüsü\n- [ ] İsim kartları' },
                  { id: 'n2', title: 'Film listesi', color: 'accent', text: '- [x] Örnek film bir\n- [ ] Örnek film iki\n- [ ] Örnek film üç' },
                  { id: 'n3', title: '', color: 'plain', text: 'Toplantıda konuşulacaklar\nBütçe, tarih ve yer. Salonun boş günlerini sormayı unutma.' },
                  { id: 'n4', title: 'Hediye fikirleri', color: 'ok', hiddenFromAi: true, text: 'Kulaklık ya da kitap' },
                  { id: 'c1', title: 'Eski not', color: 'plain', text: 'Çöpteki örnek not', deletedAt: now - 4 * 86_400_000 },
                ],
              }
        emit('store.data', { key: data.key, json: JSON.stringify(sample), restoredFromBackup: false })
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
