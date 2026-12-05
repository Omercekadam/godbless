import { describe, expect, test } from 'vitest'
import { check, format, IDLE_TIMER, nextPhase, pause, remaining, resume, sanitizeTimer, start, startPomodoro } from './timer'

const MIN = 60_000

describe('timer', () => {
  test('counts down, pauses and resumes from the remaining time', () => {
    let t = start(10 * MIN, 0)
    expect(remaining(t, 4 * MIN)).toBe(6 * MIN)
    t = pause(t, 4 * MIN)
    expect(remaining(t, 100 * MIN)).toBe(6 * MIN)
    t = resume(t, 100 * MIN)
    expect(remaining(t, 101 * MIN)).toBe(5 * MIN)
  })

  test('finishes at endsAt and keeps the same object before that', () => {
    const t = start(MIN, 0)
    expect(check(t, MIN - 1)).toBe(t)
    expect(check(t, MIN)).toMatchObject({ status: 'done', finishedAt: MIN })
  })

  test('pomodoro alternates work and break, round increases after break', () => {
    let t = startPomodoro(0)
    expect(t).toMatchObject({ durationMs: 25 * MIN, pomodoro: { phase: 'work', round: 1 } })
    t = nextPhase(check(t, 25 * MIN), 25 * MIN)
    expect(t).toMatchObject({ durationMs: 5 * MIN, pomodoro: { phase: 'break', round: 1 } })
    t = nextPhase(t, 30 * MIN)
    expect(t.pomodoro).toEqual({ phase: 'work', round: 2 })
  })

  test('formats mm:ss and h:mm:ss', () => {
    expect(format(65_000)).toBe('01:05')
    expect(format(3_600_000 + 1000)).toBe('1:00:01')
    expect(format(500)).toBe('00:01')
  })

  test('sanitize restores a running timer and rejects garbage', () => {
    const t = start(10 * MIN, 1000)
    expect(sanitizeTimer(JSON.parse(JSON.stringify(t)))).toEqual(t)
    expect(sanitizeTimer({ status: 'running', durationMs: 5, endsAt: 'x' })).toEqual(IDLE_TIMER)
    expect(sanitizeTimer({ status: 'running', durationMs: 48 * 3_600_000, endsAt: 1 })).toEqual(IDLE_TIMER)
    expect(sanitizeTimer(null)).toEqual(IDLE_TIMER)
  })
})
