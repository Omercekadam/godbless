// Yerel takvim gunleri "YYYY-MM-DD" metniyle tutulur: karsilastirma ve siralama metin olarak dogrudur, saat dilimi
// ve yaz saati kaymasi gunu degistirmez.

export type DayKey = string

const pad = (n: number, width = 2) => String(n).padStart(width, '0')
const key = (d: Date): DayKey => `${pad(d.getFullYear(), 4)}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`

export const dayKey = (at: number): DayKey => key(new Date(at))

// Ogle saati: yaz saati gecisinde gun kaymasin.
export function toDate(day: DayKey): Date {
  const [y, m, d] = day.split('-').map(Number)
  return new Date(y, m - 1, d, 12)
}

export function addDays(day: DayKey, n: number): DayKey {
  const d = toDate(day)
  d.setDate(d.getDate() + n)
  return key(d)
}

// Pazartesi 0, pazar 6.
export const weekdayIndex = (day: DayKey) => (toDate(day).getDay() + 6) % 7

export const isDayKey = (v: unknown): v is DayKey => typeof v === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(v) && key(toDate(v)) === v

// Ayin 6 haftalik izgarasi (pazartesi baslar); month: "YYYY-MM".
export function monthGrid(month: string): DayKey[] {
  const first = `${month}-01`
  const start = addDays(first, -weekdayIndex(first))
  return Array.from({ length: 42 }, (_, i) => addDays(start, i))
}

export function addMonths(month: string, n: number): string {
  const [y, m] = month.split('-').map(Number)
  return key(new Date(y, m - 1 + n, 1, 12)).slice(0, 7)
}

const short = new Intl.DateTimeFormat('tr-TR', { day: 'numeric', month: 'short' })
const long = new Intl.DateTimeFormat('tr-TR', { day: 'numeric', month: 'long', weekday: 'long' })
export const shortDay = (day: DayKey) => short.format(toDate(day))
export const longDay = (day: DayKey) => long.format(toDate(day))
