import { cleanDeleted, cleanTime, type Deleted } from '../state/marks'
import { addDays, isDayKey, weekdayIndex, type DayKey } from '../calendar/days'

// Gunluk takip: "zinciri kirma". Her aliskanlik yapildigi gunleri tutar; seri ve grafik bunlardan hesaplanir.

export const HABIT_COLORS = ['accent', 'ok', 'warn', 'important'] as const
export type HabitColor = (typeof HABIT_COLORS)[number]

export type Habit = { id: string; name: string; color: HabitColor; createdAt: number; days: DayKey[]; updatedAt?: number }
export type HabitsState = { version: 1; items: Habit[]; deleted?: Deleted }

export const EMPTY_HABITS: HabitsState = { version: 1, items: [] }
export const MAX_HABITS = 12
export const MAX_HABIT_NAME = 40
// Kac gun saklanir: seri bir yili asabilsin diye uc yil.
export const MAX_DAYS = 1100
// Bugun ve onceki 6 gun isaretlenebilir (aksam isaretlemeyi unutmak zinciri bozmasin).
export const WEEK = 7
export const WEEKS = 26

let counter = 0
const clip = (name: string) => name.replace(/\s+/g, ' ').trim().slice(0, MAX_HABIT_NAME)

export function addHabit(s: HabitsState, name: string, now: number): HabitsState {
  const n = clip(name)
  if (!n || s.items.length >= MAX_HABITS) return s
  const id = `h${now.toString(36)}${(counter++ % 1296).toString(36).padStart(2, '0')}`
  return { ...s, items: [...s.items, { id, name: n, color: HABIT_COLORS[s.items.length % HABIT_COLORS.length], createdAt: now, days: [] }] }
}

export function renameHabit(s: HabitsState, id: string, name: string): HabitsState {
  const n = clip(name)
  return n ? { ...s, items: s.items.map((h) => (h.id === id ? { ...h, name: n } : h)) } : s
}

export const removeHabit = (s: HabitsState, id: string): HabitsState => ({ ...s, items: s.items.filter((h) => h.id !== id) })

export function toggleDay(s: HabitsState, id: string, day: DayKey, today: DayKey): HabitsState {
  if (day > today || day <= addDays(today, -WEEK)) return s
  return {
    ...s,
    items: s.items.map((h) =>
      h.id !== id ? h : { ...h, days: h.days.includes(day) ? h.days.filter((d) => d !== day) : [...h.days, day].sort().slice(-MAX_DAYS) },
    ),
  }
}

export const lastWeek = (today: DayKey): DayKey[] => Array.from({ length: WEEK }, (_, i) => addDays(today, i - WEEK + 1))

// Bugun henuz isaretlenmediyse seri kirilmis sayilmaz: dunden geriye sayilir.
export function streak(days: readonly DayKey[], today: DayKey): number {
  const done = new Set(days)
  let d = done.has(today) ? today : addDays(today, -1)
  let n = 0
  while (done.has(d)) {
    n++
    d = addDays(d, -1)
  }
  return n
}

export function longestStreak(days: readonly DayKey[]): number {
  let best = 0
  let run = 0
  let previous = ''
  for (const d of days) {
    run = previous && addDays(previous, 1) === d ? run + 1 : 1
    best = Math.max(best, run)
    previous = d
  }
  return best
}

export type Cell = { day: DayKey; count: number; level: 0 | 1 | 2 | 3 | 4 } | null

// GitHub tarzi grafik: sutunlar hafta (pazartesi ustte), son sutun bu hafta; gelecek gunler bos.
// Tek aliskanlikta yapilan gun tam renk; hepsinde renk, o gun yapilanlarin oranidir.
export function heatmap(items: readonly Habit[], today: DayKey, weeks = WEEKS): Cell[][] {
  const counts = new Map<DayKey, number>()
  for (const h of items) for (const d of h.days) counts.set(d, (counts.get(d) ?? 0) + 1)
  const start = addDays(today, -weekdayIndex(today) - (weeks - 1) * 7)
  return Array.from({ length: weeks }, (_, w) =>
    Array.from({ length: 7 }, (_, i): Cell => {
      const day = addDays(start, w * 7 + i)
      if (day > today) return null
      const count = counts.get(day) ?? 0
      return { day, count, level: (count === 0 ? 0 : Math.max(1, Math.ceil((count / items.length) * 4))) as 0 | 1 | 2 | 3 | 4 }
    }),
  )
}

const isObject = (v: unknown): v is Record<string, unknown> => typeof v === 'object' && v !== null && !Array.isArray(v)

export function sanitizeHabits(value: unknown): HabitsState {
  if (!isObject(value) || !Array.isArray(value.items)) return EMPTY_HABITS
  const seen = new Set<string>()
  const items: Habit[] = []
  for (const raw of value.items) {
    if (!isObject(raw) || typeof raw.id !== 'string' || !raw.id || seen.has(raw.id) || typeof raw.name !== 'string') continue
    const name = clip(raw.name)
    if (!name) continue
    seen.add(raw.id)
    items.push({
      id: raw.id.slice(0, 32),
      name,
      color: HABIT_COLORS.includes(raw.color as HabitColor) ? (raw.color as HabitColor) : 'accent',
      createdAt: typeof raw.createdAt === 'number' && Number.isFinite(raw.createdAt) ? raw.createdAt : 0,
      days: Array.isArray(raw.days) ? [...new Set(raw.days.filter(isDayKey))].sort().slice(-MAX_DAYS) : [],
      ...cleanTime(raw.updatedAt),
    })
    if (items.length >= MAX_HABITS) break
  }
  return { version: 1, items, ...cleanDeleted(value.deleted) }
}
