import { expect, test } from 'vitest'
import { addDays, addMonths, dayKey, isDayKey, monthGrid, shortDay, weekdayIndex } from './days'

test('day keys follow local midnight', () => {
  expect(dayKey(new Date(2026, 11, 16, 0, 0, 1).getTime())).toBe('2026-12-16')
  expect(dayKey(new Date(2026, 11, 15, 23, 59, 59).getTime())).toBe('2026-12-15')
})

test('adding days crosses months, leap days and daylight saving', () => {
  expect(addDays('2026-12-31', 1)).toBe('2027-01-01')
  expect(addDays('2028-02-28', 1)).toBe('2028-02-29')
  let d = '2026-01-01'
  for (let i = 0; i < 365; i++) d = addDays(d, 1)
  expect(d).toBe('2027-01-01')
  expect(addMonths('2026-12', 1)).toBe('2027-01')
  expect(addMonths('2026-01', -1)).toBe('2025-12')
})

test('month grid starts on monday and holds the whole month', () => {
  const g = monthGrid('2026-12')
  expect(g).toHaveLength(42)
  expect(g[0]).toBe('2026-11-30')
  expect(weekdayIndex(g[0])).toBe(0)
  expect(g).toContain('2026-12-31')
  expect(monthGrid('2027-02')[0]).toBe('2027-02-01')
})

test('only real days are keys', () => {
  expect(['2026-12-16', '2026-02-30', '2026-13-01', '16.12.2026', null].map(isDayKey)).toEqual([true, false, false, false, false])
  expect(shortDay('2026-12-19')).toBe('19 Ara')
})
