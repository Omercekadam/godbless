import { addDays, shortDay, type DayKey } from './days'

// Bagli takvimlerden gelen etkinlikler (salt okunur). C# tarafi tekrarlari acar, gunleri ve saatleri yerel verir.

export type FeedSource = 'google' | 'apple' | 'outlook'
export type CalendarFeed = { id: string; source: FeedSource; name: string; color: number; status: 'ok' | 'loading' | 'gone' | 'network'; updatedAt: number | null }
// start bos: tum gun. endDay dahil.
export type CalendarEvent = { feed: string; day: DayKey; endDay: DayKey; start: string | null; end: string | null; title: string; place: string | null }

// C# CalendarFeeds.Colors ile ayni sayida.
export const FEED_COLORS = ['#5ac8fa', '#ff9f43', '#b08cff', '#4cd97b', '#ff6b9d', '#ffd54a']

// Cok gunluk etkinlik her gunune yazilir (en fazla 62 gun). Gun icinde once tum gun olanlar, sonra saat sirasi.
export function groupByDay(events: CalendarEvent[]): Map<DayKey, CalendarEvent[]> {
  const map = new Map<DayKey, CalendarEvent[]>()
  for (const e of events)
    for (let d = e.day, n = 0; d <= e.endDay && n < 62; d = addDays(d, 1), n++) {
      const list = map.get(d)
      if (list) list.push(e)
      else map.set(d, [e])
    }
  const at = (e: CalendarEvent, d: DayKey) => (e.start === null || e.day < d ? '' : e.start)
  for (const [d, list] of map) list.sort((a, b) => at(a, d).localeCompare(at(b, d)))
  return map
}

// Etkinligin o gunku saati.
export function timeOn(e: CalendarEvent, day: DayKey): string {
  if (e.start === null || (e.day < day && e.endDay > day)) return 'tüm gün'
  if (e.day < day) return e.end ? `–${e.end}` : 'tüm gün'
  return e.day === e.endDay && e.end ? `${e.start}–${e.end}` : e.start
}

// Gece yarisinda biten etkinlik gun boyunca bitmemis sayilir.
function over(e: CalendarEvent, today: DayKey, time: string): boolean {
  if (e.endDay !== today || e.start === null) return e.endDay < today
  const end = e.end ?? e.start
  return end !== '00:00' && end <= time
}

export type Coming = { key: string; text: string; due: DayKey; time: string; when: string; color: string }

// Bitmemis etkinlikler; bugun dahil days gun.
export function comingEvents(events: CalendarEvent[], colorOf: (feed: string) => string, today: DayKey, time: string, days: number): Coming[] {
  const last = addDays(today, days - 1)
  const tomorrow = addDays(today, 1)
  return events
    .filter((e) => e.day <= last && !over(e, today, time))
    .map((e, i) => {
      const running = e.day < today || (e.day === today && e.start !== null && e.start <= time)
      const due = e.day < today ? today : e.day
      const day = due === today ? '' : due === tomorrow ? 'yarın' : shortDay(due)
      const when = running && e.start !== null ? 'şimdi' : [day, e.start].filter(Boolean).join(' ') || 'bugün'
      return { key: `${e.feed}|${e.day}|${e.start}|${i}`, text: e.title, due, time: running ? '' : (e.start ?? ''), when, color: colorOf(e.feed) }
    })
}

// Her etkinlik adinin bundan sonraki ilk gunu (arama icin).
export function nextEvents(events: CalendarEvent[], today: DayKey): { text: string; due: DayKey }[] {
  const seen = new Map<string, DayKey>()
  for (const e of events) {
    if (e.endDay < today) continue
    const due = e.day < today ? today : e.day
    const known = seen.get(e.title)
    if (!known || due < known) seen.set(e.title, due)
  }
  return [...seen].map(([text, due]) => ({ text, due }))
}

export type AddError = 'address' | 'duplicate' | 'full' | 'gone' | 'network' | 'content' | 'busy'

// Yanlis adreste ne yapilacagini soyler; en sik hata tarayicinin adres cubugundakini kopyalamak.
export function addErrorText(error: AddError, url: string): string {
  if (error === 'address') {
    if (/google\.com/i.test(url)) return 'Bu, takvimin sayfa adresi. “iCal biçimindeki gizli adres” kutusundakini kopyala; .ics ile biter.'
    if (/icloud\.com/i.test(url)) return 'Bu, iCloud sayfasının adresi. Takvimi herkese açınca çıkan bağlantıyı kopyala; webcal:// ile başlar.'
    return 'Yalnızca Google, Apple ve Outlook takvim adresleri eklenebilir.'
  }
  if (error === 'gone')
    return /\/public\/basic\.ics/i.test(url)
      ? 'Takvim herkese açık değil. Altındaki “iCal biçimindeki gizli adres”i kopyala.'
      : 'Bu adreste takvim bulunamadı. Adresin tamamını kopyaladığını ve paylaşımın açık olduğunu kontrol et.'
  return {
    duplicate: 'Bu takvim zaten bağlı.',
    full: 'En fazla 8 takvim bağlanabilir.',
    network: 'Takvime ulaşılamadı. İnternetini kontrol edip yeniden dene.',
    busy: 'Bu herkese açık adres başlıkları vermiyor, her etkinlik “Busy” görünür. Sayfada biraz aşağıdaki “iCal biçimindeki gizli adres”i kopyala; içinde /private- geçer.',
    content: 'Adres açıldı ama içinde takvim yok. Bağlantıyı yeniden kopyala.',
  }[error]
}
