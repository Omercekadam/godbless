import { describe, expect, test } from 'vitest'
import {
  acknowledge,
  addSnooze,
  cancel,
  EMPTY_REMINDERS,
  isSnoozed,
  nextAt,
  snoozeFor,
  snoozeUntil,
  tick,
} from './reminders'

const at = (h: number, m: number, day = 26) => new Date(2026, 9, day, h, m, 0, 0)
const MIN = 60_000

const ahmet = { key: 'WhatsApp\u0000Ahmet', app: 'WhatsApp', conversation: 'Ahmet', lastText: 'gizli mesaj', count: 3 }
const ayse = { key: 'WhatsApp\u0000Ayşe', app: 'WhatsApp', conversation: 'Ayşe' }

describe('snoozeUntil', () => {
  test('15m and 1h durations', () => {
    expect(snoozeUntil('15m', at(14, 0))).toBe(at(14, 15).getTime())
    expect(snoozeUntil('1h', at(14, 0))).toBe(at(15, 0).getTime())
  })

  test('evening is today 19:00 before seven', () => {
    expect(snoozeUntil('evening', at(14, 0))).toBe(at(19, 0).getTime())
  })

  test('evening rolls to tomorrow after seven', () => {
    expect(snoozeUntil('evening', at(19, 30))).toBe(at(19, 0, 27).getTime())
  })

  test('evening hour is configurable', () => {
    expect(snoozeUntil('evening', at(14, 0), 21)).toBe(at(21, 0).getTime())
  })

  test('custom time earlier than now rolls to tomorrow', () => {
    expect(snoozeUntil({ at: '08:30' }, at(22, 0))).toBe(at(8, 30, 27).getTime())
    expect(snoozeUntil({ at: '23:15' }, at(22, 0))).toBe(at(23, 15).getTime())
  })
})

describe('reminders', () => {
  const now = at(14, 0).getTime()

  test('tick moves overdue snoozes to due', () => {
    const r = addSnooze(EMPTY_REMINDERS, snoozeFor(ahmet, now + 15 * MIN))

    expect(tick(r, now + 14 * MIN).due).toHaveLength(0)
    const later = tick(r, now + 15 * MIN)
    expect(later.due.map((s) => s.key)).toEqual([ahmet.key])
    expect(later.pending).toHaveLength(0)
  })

  test('overdue after sleep are all due at once', () => {
    let r = addSnooze(EMPTY_REMINDERS, snoozeFor(ahmet, now + 15 * MIN))
    r = addSnooze(r, snoozeFor(ayse, now + 60 * MIN))
    r = addSnooze(r, snoozeFor({ key: 'x', app: 'Discord', conversation: 'x' }, now + 5 * 60 * MIN))

    expect(tick(r, now + 10 * 60 * MIN).due).toHaveLength(3)
  })

  test('re-snoozing same key replaces it', () => {
    let r = addSnooze(EMPTY_REMINDERS, snoozeFor(ahmet, now + 15 * MIN))
    r = addSnooze(r, snoozeFor(ahmet, now + 60 * MIN))

    expect(r.pending).toHaveLength(1)
    expect(r.pending[0].until).toBe(now + 60 * MIN)
  })

  test('cancel removes pending snooze', () => {
    const r = cancel(addSnooze(EMPTY_REMINDERS, snoozeFor(ahmet, now + 15 * MIN)), ahmet.key)

    expect(isSnoozed(r, ahmet.key)).toBe(false)
    expect(tick(r, now + 60 * MIN).due).toHaveLength(0)
  })

  test('acknowledge removes due reminder', () => {
    const r = tick(addSnooze(EMPTY_REMINDERS, snoozeFor(ahmet, now)), now)

    expect(acknowledge(r, ahmet.key).due).toHaveLength(0)
  })

  test('nextAt returns the earliest pending', () => {
    let r = addSnooze(EMPTY_REMINDERS, snoozeFor(ahmet, now + 60 * MIN))
    r = addSnooze(r, snoozeFor(ayse, now + 15 * MIN))

    expect(nextAt(r)).toBe(now + 15 * MIN)
    expect(nextAt(EMPTY_REMINDERS)).toBeNull()
  })

  test('snooze objects carry no message text', () => {
    const s = snoozeFor(ahmet, now)

    expect(Object.keys(s).sort()).toEqual(['app', 'conversation', 'key', 'until'])
  })
})
