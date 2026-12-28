import { describe, expect, test } from 'vitest'
import { rollRepeats, type RepeatsState } from '../calendar/repeats'
import {
  addCard, addDated, addNote, archiveOld, dueOn, EMPTY_CARDS, isFull, MAX_CARDS, MAX_TRASH, notesInOrder, restoreCard, rollDue, sanitizeCards,
  setFlags, stampChanged, trashCard, trashed, upcoming, updateNote, visible,
} from './cards'
import { EMPTY_HISTORY, KEEP_MS, lastOwn, MAX_CHARS, MAX_VERSIONS, pruneHistory, remember, sanitizeHistory, versionsOf } from './history'

const T0 = Date.parse('2026-12-28T10:00:00Z')
const DAY = 86_400_000

describe('trash', () => {
  test('deleted cards leave every list and come back whole', () => {
    let s = addNote(EMPTY_CARDS, 'Film ödevi', 'metin', T0)
    s = addDated(s, 'Fatura', '2026-12-28', '2026-12-28', T0 + 1)
    const [note, task] = s.items.map((c) => c.id)
    const gone = trashCard(trashCard(s, note, T0 + 5), task, T0 + 9, 'claude')
    expect(notesInOrder(gone)).toEqual([])
    expect(visible(gone, 'today')).toEqual([])
    expect(dueOn(gone, '2026-12-28')).toEqual([])
    expect(upcoming(gone, '2026-12-28')).toEqual([])
    expect(trashed(gone).map((c) => [c.id, c.deletedBy])).toEqual([[task, 'claude'], [note, undefined]])
    expect(restoreCard(restoreCard(gone, note), task)).toEqual(s)
  })
  test('trash empties after 30 days and does not use up the board', () => {
    let s = addNote(EMPTY_CARDS, 'a', '', T0)
    s = trashCard(s, s.items[0].id, T0)
    expect(archiveOld(s, T0 + 30 * DAY)).toBe(s)
    expect(archiveOld(s, T0 + 31 * DAY).items).toEqual([])
    const many = { ...s, items: Array.from({ length: MAX_TRASH + 3 }, (_, i) => ({ ...s.items[0], id: `c${i}`, deletedAt: T0 + i })) }
    expect(archiveOld(many, T0 + DAY).items.map((c) => c.id)).toEqual(many.items.slice(3).map((c) => c.id))
    const full = { ...s, items: [...s.items, ...Array.from({ length: MAX_CARDS }, (_, i) => ({ ...s.items[0], id: `x${i}`, deletedAt: undefined }))] }
    expect(isFull(full)).toBe(true)
    expect(restoreCard(full, s.items[0].id)).toBe(full)
    expect(sanitizeCards(JSON.parse(JSON.stringify(full))).items).toHaveLength(MAX_CARDS + 1)
  })
  test('a deleted task neither rolls nor blocks its repeat', () => {
    let s = addDated(EMPTY_CARDS, 'Kira', '2026-12-28', '2026-12-20', T0, 'r1')
    s = trashCard(s, s.items[0].id, T0)
    expect(rollDue(s, '2026-12-28')).toBe(s)
    const repeats: RepeatsState = { version: 1, items: [{ id: 'r1', text: 'Kira', every: 'week', start: '2026-12-28', last: '2026-12-27' }] }
    expect(visible(rollRepeats(repeats, s, '2026-12-28', T0).cards, 'today')).toHaveLength(1)
  })
})

describe('change marks', () => {
  test('only touched cards get a new time', () => {
    const s = addCard(addNote(EMPTY_CARDS, 'a', '', T0), 'b', 'today', T0 + 1)
    const next = stampChanged(s, updateNote(s, s.items[0].id, { text: 'yeni' }), T0 + 50)
    expect(next.items.map((c) => c.updatedAt)).toEqual([T0 + 50, undefined])
    expect(next.items[1]).toBe(s.items[1])
  })
  test('flags survive the disk; wrong ones do not', () => {
    let s = addCard(addNote(EMPTY_CARDS, 'a', '', T0), 'b', 'today', T0 + 1)
    const [note, task] = s.items.map((c) => c.id)
    s = setFlags(setFlags(s, note, { hiddenFromAi: true, by: 'claude', aiAt: T0 }), task, { owner: 'claude' })
    expect(sanitizeCards(JSON.parse(JSON.stringify(s)))).toEqual(s)
    expect(setFlags(s, task, { owner: undefined }).items[1]).not.toHaveProperty('owner')
    expect(sanitizeCards({ items: [{ id: 'x', text: 'a', column: null, owner: 'claude', hiddenFromAi: 'evet', updatedAt: 'dün' }] }).items[0]).toEqual({
      id: 'x', title: '', text: 'a', color: 'plain', column: null, createdAt: 0, doneAt: null, archived: false,
    })
  })
})

describe('history', () => {
  const card = (text: string, by?: 'claude') => ({ ...addNote(EMPTY_CARDS, 'n', text, T0).items[0], id: 'n1', ...(by ? { by } : {}) })
  test('keeps ten states, newest first, without repeats', () => {
    let h = EMPTY_HISTORY
    for (let i = 0; i < 14; i++) h = remember(h, card(`hal ${i}`), T0 + i)
    expect(versionsOf(h, 'n1')).toHaveLength(MAX_VERSIONS)
    expect(versionsOf(h, 'n1')[0]).toEqual({ at: T0, until: T0 + 13, title: 'n', text: 'hal 13' })
    expect(remember(h, card('hal 13'), T0 + 99)).toBe(h)
    expect(remember(EMPTY_HISTORY, { ...card(''), title: '' }, T0)).toBe(EMPTY_HISTORY)
  })
  test('undo target is the last text the user wrote', () => {
    let h = remember(EMPTY_HISTORY, card('benim'), T0)
    h = remember(h, card('claude 1', 'claude'), T0 + 1)
    expect(lastOwn(h, 'n1')?.text).toBe('benim')
    expect(lastOwn(EMPTY_HISTORY, 'n1')).toBeNull()
  })
  test('old, orphaned and overflowing states are dropped', () => {
    const cards = { ...EMPTY_CARDS, items: [card('x')] }
    const h = remember(remember(EMPTY_HISTORY, card('eski'), T0), card('yeni'), T0 + 10 * DAY)
    expect(pruneHistory(h, cards, T0 + 11 * DAY)).toBe(h)
    expect(versionsOf(pruneHistory(h, cards, T0 + KEEP_MS + 1), 'n1').map((v) => v.text)).toEqual(['yeni'])
    expect(pruneHistory(h, EMPTY_CARDS, T0).cards).toEqual({})
    const big = remember(remember(EMPTY_HISTORY, { ...card('a'), text: 'a'.repeat(MAX_CHARS - 10) }, T0), card('b'.repeat(20)), T0 + 1)
    expect(versionsOf(pruneHistory(big, cards, T0 + 2), 'n1').map((v) => v.text[0])).toEqual(['b'])
  })
  test('broken files load as empty', () => {
    const h = remember(EMPTY_HISTORY, card('a', 'claude'), T0)
    expect(sanitizeHistory(JSON.parse(JSON.stringify(h)))).toEqual(h)
    expect(sanitizeHistory({ cards: { a: 'x', b: [{ at: 1 }] } })).toEqual(EMPTY_HISTORY)
    expect(sanitizeHistory(null)).toBe(EMPTY_HISTORY)
  })
})
