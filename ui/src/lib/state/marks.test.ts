import { expect, test } from 'vitest'
import { addRepeat, EMPTY_REPEATS, sanitizeRepeats } from '../calendar/repeats'
import { addHabit, EMPTY_HABITS, removeHabit, sanitizeHabits, toggleDay } from '../habits/habits'
import { mark } from './marks'

test('changed habits get a time and removed ones leave a trace that survives the disk', () => {
  let s = mark(EMPTY_HABITS, addHabit(EMPTY_HABITS, 'Spor', 1), 10)
  s = mark(s, addHabit(s, 'Kitap', 2), 20)
  const [spor, kitap] = s.items
  const done = mark(s, toggleDay(s, spor.id, '2026-12-28', '2026-12-28'), 30)
  expect(done.items.map((h) => h.updatedAt)).toEqual([30, 20])
  expect(done.items[1]).toBe(kitap)
  const gone = mark(done, removeHabit(done, spor.id), 40)
  expect(gone.deleted).toEqual({ [spor.id]: 40 })
  expect(sanitizeHabits(JSON.parse(JSON.stringify(gone)))).toEqual(gone)
  const r = mark(EMPTY_REPEATS, addRepeat(EMPTY_REPEATS, 'Kira', 'month', '2026-12-18', '2026-12-28', 1), 5)
  expect(sanitizeRepeats(JSON.parse(JSON.stringify(r)))).toEqual(r)
  expect(sanitizeHabits({ items: [], deleted: { a: 'x' } })).toEqual(EMPTY_HABITS)
})
