import { expect, test } from 'vitest'
import { findDay, searchCalendar } from './search'

const T = '2026-12-16' // carsamba

test.each([
  ['18', '2026-12-18'],
  ['15', '2027-01-15'],
  ['31 temmuz', '2027-07-31'],
  ['31 Tem', '2027-07-31'],
  ['31.07', '2027-07-31'],
  ['31/7/2026', '2026-07-31'],
  ['31 temmuz 2026', '2026-07-31'],
  ['ŞUBAT', '2027-02-01'],
  ['aralık', '2026-12-01'],
  ['29 şubat', '2028-02-29'],
  ['cuma', '2026-12-18'],
  ['cumartesi', '2026-12-19'],
  ['çarş', '2026-12-16'],
  ['yarın', '2026-12-17'],
  ['31 şubat', null],
  ['45', null],
  ['32.01', null],
  ['kira', null],
  ['', null],
])('finds the day for "%s"', (q, day) => expect(findDay(q, T)).toBe(day))

test('tasks are found by name, upcoming first', () => {
  const tasks = [{ text: 'Kira günü', due: '2026-11-18' }, { text: 'KİRA', due: '2027-01-18' }, { text: 'Kira', due: '2026-12-18' }, { text: 'Spor', due: T }]
  expect(searchCalendar('kira', T, tasks).map((h) => h.day)).toEqual(['2026-12-18', '2027-01-18', '2026-11-18'])
  expect(searchCalendar('18', T, tasks)[0].day).toBe('2026-12-18')
  expect(searchCalendar(' ', T, tasks)).toEqual([])
})
