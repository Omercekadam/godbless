import { describe, expect, test } from 'vitest'
import { addHabit, EMPTY_HABITS, heatmap, lastWeek, longestStreak, MAX_HABITS, sanitizeHabits, streak, toggleDay, type Habit } from './habits'

// Carsamba.
const TODAY = '2026-12-16'
const habit = (days: string[], id = 'a'): Habit => ({ id, name: id, color: 'accent', createdAt: 0, days })

describe('gunluk takip', () => {
  test('unmarked_today_does_not_break_the_chain', () => {
    expect(streak(['2026-12-14', '2026-12-15'], TODAY)).toBe(2)
    expect(streak(['2026-12-14', '2026-12-15', TODAY], TODAY)).toBe(3)
    expect(streak(['2026-12-13', '2026-12-14'], TODAY)).toBe(0)
    expect(streak([], TODAY)).toBe(0)
  })

  test('longest_streak_crosses_months', () => {
    expect(longestStreak(['2026-11-29', '2026-11-30', '2026-12-01', '2026-12-10', '2026-12-11'])).toBe(3)
    expect(longestStreak([])).toBe(0)
  })

  test('only_the_last_week_can_be_toggled', () => {
    const s = { version: 1 as const, items: [habit([])] }
    const on = toggleDay(s, 'a', TODAY, TODAY)
    expect(on.items[0].days).toEqual([TODAY])
    expect(toggleDay(on, 'a', TODAY, TODAY).items[0].days).toEqual([])
    expect(toggleDay(s, 'a', '2026-12-10', TODAY).items[0].days).toEqual(['2026-12-10'])
    expect(toggleDay(s, 'a', '2026-12-09', TODAY)).toBe(s)
    expect(toggleDay(s, 'a', '2026-12-17', TODAY)).toBe(s)
    expect(lastWeek(TODAY)).toHaveLength(7)
    expect(lastWeek(TODAY)[0]).toBe('2026-12-10')
  })

  test('heatmap_ends_this_week_and_scales_by_share', () => {
    const g = heatmap([habit([TODAY, '2026-12-15']), habit([TODAY], 'b')], TODAY, 4)
    expect(g).toHaveLength(4)
    expect(g[0][0]?.day).toBe('2026-11-23')
    expect(g[3][1]).toEqual({ day: '2026-12-15', count: 1, level: 2 })
    expect(g[3][2]).toEqual({ day: TODAY, count: 2, level: 4 })
    expect(g[3][3]).toBeNull()
    expect(heatmap([habit([TODAY])], TODAY, 1)[0][2]?.level).toBe(4)
    expect(heatmap([], TODAY, 1)[0][0]?.level).toBe(0)
  })

  test('names_are_trimmed_and_limited', () => {
    expect(addHabit(EMPTY_HABITS, '   ', 1)).toBe(EMPTY_HABITS)
    let s = addHabit(EMPTY_HABITS, '  kitap   oku ', 1)
    expect(s.items[0].name).toBe('kitap oku')
    for (let i = 0; i < 20; i++) s = addHabit(s, `h${i}`, 1)
    expect(s.items).toHaveLength(MAX_HABITS)
    expect(new Set(s.items.map((h) => h.id)).size).toBe(MAX_HABITS)
  })

  test('broken_data_is_dropped', () => {
    expect(sanitizeHabits('x')).toEqual(EMPTY_HABITS)
    expect(
      sanitizeHabits({ items: [{ id: 'a', name: 'Su', color: 'neon', days: ['2026-12-16', '2026-12-15', '2026-12-16', '2026-02-31', 5] }, { id: 'a', name: 'yine' }, { id: 'b', name: ' ' }] }).items,
    ).toEqual([{ id: 'a', name: 'Su', color: 'accent', createdAt: 0, days: ['2026-12-15', '2026-12-16'] }])
  })
})
