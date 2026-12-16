import { expect, test } from 'vitest'
import { EMPTY_CARDS, moveCard } from '../cards/cards'
import { addRepeat, EMPTY_REPEATS, nextOn, repeatsOn, rollRepeats, sanitizeRepeats } from './repeats'

const T = '2026-12-16'

test('next occurrence for weekly, monthly and yearly', () => {
  expect(nextOn({ every: 'month', start: '2026-12-18' }, T)).toBe('2026-12-18')
  expect(nextOn({ every: 'month', start: '2026-12-18' }, '2026-12-19')).toBe('2027-01-18')
  expect(nextOn({ every: 'year', start: '2026-07-31' }, T)).toBe('2027-07-31')
  expect(nextOn({ every: 'week', start: '2026-12-14' }, T)).toBe('2026-12-21')
  expect(nextOn({ every: 'month', start: '2027-03-05' }, T)).toBe('2027-03-05')
})

test('days missing from a short month fall on its last day', () => {
  expect(nextOn({ every: 'month', start: '2026-12-31' }, '2027-02-01')).toBe('2027-02-28')
  expect(nextOn({ every: 'month', start: '2026-12-31' }, '2027-03-01')).toBe('2027-03-31')
  expect(nextOn({ every: 'year', start: '2028-02-29' }, '2028-03-01')).toBe('2029-02-28')
})

test('becomes a task on its day, once', () => {
  const s = addRepeat(EMPTY_REPEATS, ' Kira ', 'month', '2026-12-18', T, 0)
  expect(rollRepeats(s, EMPTY_CARDS, '2026-12-17', 0)).toEqual({ repeats: s, cards: EMPTY_CARDS })
  const a = rollRepeats(s, EMPTY_CARDS, '2026-12-18', 0)
  expect(a.cards.items).toMatchObject([{ text: 'Kira', column: 'today', due: '2026-12-18', repeatId: s.items[0].id }])
  expect(rollRepeats(a.repeats, a.cards, '2026-12-18', 0).cards).toBe(a.cards)
})

test('missed days produce only the latest one and an open task is not doubled', () => {
  const s = addRepeat(EMPTY_REPEATS, 'Kira', 'month', '2026-12-18', T, 0)
  const a = rollRepeats(s, EMPTY_CARDS, '2027-03-20', 0)
  expect(a.cards.items.map((c) => c.due)).toEqual(['2027-03-18'])
  const b = rollRepeats(a.repeats, a.cards, '2027-04-18', 0)
  expect(b.cards.items).toHaveLength(1)
  const done = moveCard(b.cards, b.cards.items[0].id, 'done', 0)
  expect(rollRepeats(b.repeats, done, '2027-05-18', 0).cards.items).toHaveLength(2)
})

test('a birthday already passed this year does not create a late task', () => {
  const s = addRepeat(EMPTY_REPEATS, 'Doğum günü', 'year', '2026-07-31', T, 0)
  expect(rollRepeats(s, EMPTY_CARDS, T, 0).cards.items).toHaveLength(0)
  expect(repeatsOn(s, '2027-07-31', T).map((r) => r.text)).toEqual(['Doğum günü'])
  expect(repeatsOn(s, '2026-07-31', T)).toEqual([])
})

test('broken data is dropped', () => {
  const good = { id: 'a', text: 'Kira', every: 'month', start: T, last: T }
  expect(sanitizeRepeats({ items: [good, good, { ...good, id: 'b', every: 'gün' }, { ...good, id: 'c', start: '0001-01-01' }, null] }).items).toEqual([good])
  expect(sanitizeRepeats('x')).toEqual(EMPTY_REPEATS)
})
