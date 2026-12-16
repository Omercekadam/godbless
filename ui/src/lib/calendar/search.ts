import { addDays, isDayKey, longDay, weekdayIndex, type DayKey } from './days'
import { dayIn } from './repeats'

// Takvimde arama: "18", "31 temmuz", "31.07.2027", "temmuz", "cuma", "yarın" ya da bir gorevin adi.
// Yil yazilmazsa bugunden sonraki ilk gun bulunur.

const MONTHS = ['ocak', 'subat', 'mart', 'nisan', 'mayis', 'haziran', 'temmuz', 'agustos', 'eylul', 'ekim', 'kasim', 'aralik']
const WEEKDAYS = ['pazartesi', 'sali', 'carsamba', 'persembe', 'cuma', 'cumartesi', 'pazar']
const FROM = 'çğışöüâî'
const TO = 'cgisouai'

export const fold = (s: string) =>
  [...s.toLocaleLowerCase('tr').trim()].map((c) => TO[FROM.indexOf(c)] ?? c).join('').replace(/\s+/g, ' ')

// Tam ad ya da en az 3 harflik basi; "paz" pazar, "cum" cuma (kisa olan) sayilir.
function nameIndex(names: string[], q: string): number {
  if (q.length < 3) return -1
  const hits = names.filter((n) => n.startsWith(q)).sort((a, b) => a.length - b.length)
  return hits.length ? names.indexOf(hits[0]) : -1
}

export function findDay(query: string, today: DayKey): DayKey | null {
  const q = fold(query)
  const relative = { dun: -1, bugun: 0, yarin: 1 }[q]
  if (relative !== undefined) return addDays(today, relative)
  if (isDayKey(q)) return q

  const weekday = nameIndex(WEEKDAYS, q)
  if (weekday >= 0) return addDays(today, (weekday - weekdayIndex(today) + 7) % 7)

  const year = Number(today.slice(0, 4))
  if (/^\d{1,2}$/.test(q)) {
    const day = Number(q)
    if (day < 1 || day > 31) return null
    // Ayin o gunu olan ilk ay ("31": 30 ceken ay atlanir).
    for (let i = 0; i < 12; i++) {
      const found = dayIn(year, Number(today.slice(5, 7)) + i, day)
      if (found >= today && Number(found.slice(8)) === day) return found
    }
    return null
  }

  const numeric = /^(\d{1,2})[./-](\d{1,2})(?:[./-](\d{4}))?$/.exec(q)
  const named = /^(?:(\d{1,2}) ?)?([a-z]+)(?: (\d{4}))?$/.exec(q)
  const month = numeric ? Number(numeric[2]) : named ? nameIndex(MONTHS, named[2]) + 1 : 0
  if (month < 1 || month > 12) return null
  const dayText = numeric ? numeric[1] : named?.[1]
  const day = dayText ? Number(dayText) : 1
  const wanted = numeric?.[3] ?? named?.[3]
  if (day < 1) return null
  const at = (y: number) => {
    const found = dayIn(y, month, day)
    return Number(found.slice(8)) === day ? found : null
  }
  if (wanted) return at(Number(wanted))
  // Yalnizca ay adi: icinde bulundugumuz ay da sayilir.
  for (let y = year; y <= year + 8; y++) {
    const found = at(y)
    if (found && (dayText ? found >= today : found.slice(0, 7) >= today.slice(0, 7))) return found
  }
  return null
}

export type Hit = { day: DayKey; label: string }
type Named = { text: string; due: DayKey }

export function searchCalendar(query: string, today: DayKey, tasks: Named[]): Hit[] {
  const q = fold(query)
  if (!q) return []
  const day = findDay(query, today)
  const named = q.length < 2 ? [] : tasks.filter((t) => fold(t.text).includes(q))
  // Once yaklasanlar (yakindan uzaga), sonra gecmistekiler (yeniden eskiye).
  named.sort((a, b) => (a.due >= today !== b.due >= today ? (a.due >= today ? -1 : 1) : a.due >= today ? a.due.localeCompare(b.due) : b.due.localeCompare(a.due)))
  return [...(day ? [{ day, label: longDay(day) }] : []), ...named.map((t) => ({ day: t.due, label: t.text }))].slice(0, 6)
}
