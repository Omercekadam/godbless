import { addDated, MAX_TEXT, type CardsState } from '../cards/cards'
import { cleanDeleted, cleanTime, type Deleted } from '../state/marks'
import { addDays, isDayKey, weekdayIndex, type DayKey } from './days'

// Tekrarlanan gorevler ("ayin 18'i kira", "31 Temmuz dogum gunu"). Gunu gelince gorev olarak Bugun'e duser
// (panel o gun kapaliysa sonraki acilista, gecikmis tarihle); gelecekteki gunler takvimde onceden gorunur.

export const EVERY = ['week', 'month', 'year'] as const
export type Every = (typeof EVERY)[number]
export const EVERY_NAMES: Record<Every, string> = { week: 'Her hafta', month: 'Her ay', year: 'Her yıl' }

// last: islenen son gun (gorevi olusturulmus ya da atlanmis); bir gun iki kez dusmez.
export type Repeat = { id: string; text: string; every: Every; start: DayKey; last: DayKey; updatedAt?: number }
export type RepeatsState = { version: 1; items: Repeat[]; deleted?: Deleted }

export const EMPTY_REPEATS: RepeatsState = { version: 1, items: [] }
export const MAX_REPEATS = 60

let counter = 0
const clip = (text: string) => text.replace(/\s+/g, ' ').trim().slice(0, MAX_TEXT)
const pad = (n: number) => String(n).padStart(2, '0')

// Ayin 31'i kisa aylarda ayin son gunudur; 29 Subat da diger yillarda 28'ine duser.
export function dayIn(year: number, month: number, day: number): DayKey {
  const first = new Date(year, month - 1, 1, 12)
  const end = new Date(first.getFullYear(), first.getMonth() + 1, 0, 12).getDate()
  return `${first.getFullYear()}-${pad(first.getMonth() + 1)}-${pad(Math.min(day, end))}`
}

// from gunu dahil, ondan sonraki ilk tekrar.
export function nextOn(r: Pick<Repeat, 'every' | 'start'>, from: DayKey): DayKey {
  const at = from > r.start ? from : r.start
  if (r.every === 'week') return addDays(at, (weekdayIndex(r.start) - weekdayIndex(at) + 7) % 7)
  const [y, m] = at.split('-').map(Number)
  const [, month, day] = r.start.split('-').map(Number)
  const [here, next] = r.every === 'month' ? [dayIn(y, m, day), dayIn(y, m + 1, day)] : [dayIn(y, month, day), dayIn(y + 1, month, day)]
  return here >= at ? here : next
}

// Gecmis bir gune eklenen tekrar (ör. bu yil gecmis dogum gunu) geriye donuk gorev olusturmaz.
export function addRepeat(s: RepeatsState, text: string, every: Every, start: DayKey, today: DayKey, now: number): RepeatsState {
  const t = clip(text)
  if (!t || s.items.length >= MAX_REPEATS) return s
  const id = `r${now.toString(36)}${(counter++ % 1296).toString(36).padStart(2, '0')}`
  return { ...s, items: [...s.items, { id, text: t, every, start, last: addDays(today, -1) }] }
}

export const removeRepeat = (s: RepeatsState, id: string): RepeatsState => ({ ...s, items: s.items.filter((r) => r.id !== id) })

// Yarin ve sonrasi: bugune kadar olanlar artik panodaki gorevlerdir.
export const repeatsOn = (s: RepeatsState, day: DayKey, today: DayKey) => (day <= today ? [] : s.items.filter((r) => nextOn(r, day) === day))

// Gunu gelenleri goreve cevirir. Birden fazla gun kacirildiysa yalnizca sonuncusu duser; oncekinin gorevi hala
// aciksa ikincisi eklenmez. Degisiklik yoksa ayni nesneler doner.
export function rollRepeats(s: RepeatsState, cards: CardsState, today: DayKey, now: number): { repeats: RepeatsState; cards: CardsState } {
  let next = cards
  let changed = false
  const items = s.items.map((r) => {
    let due: DayKey | null = null
    for (let d = nextOn(r, addDays(r.last, 1)); d <= today; d = nextOn(r, addDays(d, 1))) due = d
    if (due === null) return r
    if (!next.items.some((c) => c.repeatId === r.id && c.deletedAt === undefined && c.column !== null && c.column !== 'done')) {
      const added = addDated(next, r.text, due, today, now, r.id)
      if (added === next) return r // pano dolu: sonra yeniden denenir
      next = added
    }
    changed = true
    return { ...r, last: due }
  })
  return { repeats: changed ? { ...s, items } : s, cards: next }
}

export function sanitizeRepeats(value: unknown): RepeatsState {
  const raw = typeof value === 'object' && value !== null ? (value as { items?: unknown }).items : null
  if (!Array.isArray(raw)) return EMPTY_REPEATS
  const seen = new Set<string>()
  const items: Repeat[] = []
  for (const r of raw as Record<string, unknown>[]) {
    if (typeof r !== 'object' || r === null || typeof r.id !== 'string' || !r.id || seen.has(r.id)) continue
    const text = typeof r.text === 'string' ? clip(r.text) : ''
    // 2000 oncesi: elle bozulmus dosya haftalik donguyu uzatmasin.
    const ok = (d: unknown): d is DayKey => isDayKey(d) && d >= '2000-01-01'
    if (!text || !EVERY.includes(r.every as Every) || !ok(r.start) || !ok(r.last)) continue
    seen.add(r.id)
    items.push({ id: r.id.slice(0, 32), text, every: r.every as Every, start: r.start, last: r.last, ...cleanTime(r.updatedAt) })
    if (items.length >= MAX_REPEATS) break
  }
  return { version: 1, items, ...cleanDeleted((value as { deleted?: unknown }).deleted) }
}
