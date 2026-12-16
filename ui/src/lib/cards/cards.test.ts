import { describe, expect, test } from 'vitest'
import { EMPTY_CARDS, MAX_TEXT, addCard, addDated, archiveOld, deleteCard, moveCard, rollDue, sanitizeCards, setDue, updateCard, visible, type CardsState, type Column } from './cards'

const DAY = 86_400_000
const T0 = Date.parse('2026-12-06T10:00:00Z')

describe('cards', () => {
  test('adds notes and column cards, ignores empty text', () => {
    let s = addCard(EMPTY_CARDS, '  süt   al ', null, T0)
    s = addCard(s, 'rapor', 'today', T0)
    s = addCard(s, '   ', 'today', T0)
    expect(visible(s, null).map((c) => c.text)).toEqual(['süt al'])
    expect(visible(s, 'today').map((c) => c.text)).toEqual(['rapor'])
    expect(new Set(s.items.map((c) => c.id)).size).toBe(2)
  })

  test('clips long text', () => {
    const s = addCard(EMPTY_CARDS, 'x'.repeat(500), null, T0)
    expect(s.items[0].text).toHaveLength(MAX_TEXT)
  })

  test('moving to done stamps time, moving out clears it', () => {
    let s = addCard(EMPTY_CARDS, 'a', 'today', T0)
    const id = s.items[0].id
    s = moveCard(s, id, 'done', T0 + 1000)
    expect(s.items[0].doneAt).toBe(T0 + 1000)
    s = moveCard(s, id, 'next', T0 + 2000)
    expect(s.items[0].doneAt).toBeNull()
  })

  test('edit keeps old text when new is empty; delete removes', () => {
    let s = addCard(EMPTY_CARDS, 'a', 'today', T0)
    const id = s.items[0].id
    s = updateCard(s, id, { text: ' ', color: 'warn' })
    expect(s.items[0]).toMatchObject({ text: 'a', color: 'warn' })
    expect(deleteCard(s, id).items).toHaveLength(0)
  })

  test('done cards older than 7 days are archived, archive older than 90 days is deleted', () => {
    let s = addCard(EMPTY_CARDS, 'eski', 'done', T0)
    s = addCard(s, 'yeni', 'done', T0 + 6 * DAY)
    const later = archiveOld(s, T0 + 8 * DAY)
    expect(visible(later, 'done').map((c) => c.text)).toEqual(['yeni'])
    expect(later.items).toHaveLength(2)
    expect(archiveOld(later, T0 + 8 * DAY)).toBe(later)
    expect(archiveOld(later, T0 + 91 * DAY).items.map((c) => c.text)).toEqual(['yeni'])
  })

  test('sanitize drops broken items and unknown fields', () => {
    const s = sanitizeCards({
      items: [
        { id: 'a', text: 'ok', color: 'neon', column: 'today', createdAt: 1, extra: true },
        { id: 'a', text: 'dup' },
        { id: 'b', text: 5 },
        { id: 'c', text: 'x', column: 'done', doneAt: 'dun', archived: true },
      ],
    })
    expect(s.items).toEqual([
      { id: 'a', title: '', text: 'ok', color: 'plain', column: 'today', createdAt: 1, doneAt: null, archived: false },
      { id: 'c', title: '', text: 'x', color: 'plain', column: 'done', createdAt: 0, doneAt: null, archived: true },
    ])
    expect(sanitizeCards('bozuk')).toEqual(EMPTY_CARDS)
  })
})

describe('tarihli gorevler', () => {
  const TODAY = '2026-12-16'
  const one = (column: Column, due?: string): CardsState => ({
    version: 1,
    items: [{ id: 'a', title: '', text: 'x', color: 'plain', column, createdAt: 0, doneAt: null, archived: false, ...(due ? { due } : {}) }],
  })

  test('future_date_waits_in_next_and_moves_on_its_day', () => {
    const s = setDue(one('today'), 'a', '2026-12-18', TODAY)
    expect(s.items[0]).toMatchObject({ column: 'next', due: '2026-12-18' })
    expect(rollDue(s, TODAY)).toBe(s)
    expect(rollDue(s, '2026-12-18').items[0].column).toBe('today')
    expect(rollDue(s, '2026-12-25').items[0].column).toBe('today')
  })

  test('done_cards_keep_their_column', () => {
    expect(setDue(one('done'), 'a', '2026-12-18', TODAY).items[0].column).toBe('done')
    const s = one('done', '2026-12-01')
    expect(rollDue(s, TODAY)).toBe(s)
  })

  test('clearing_a_date_keeps_the_card_and_undated_next_never_moves', () => {
    const s = setDue(one('next', '2026-12-18'), 'a', null, TODAY)
    expect(s.items[0]).not.toHaveProperty('due')
    expect(s.items[0].column).toBe('next')
    expect(rollDue(s, '2030-01-01')).toBe(s)
  })

  test('adding_from_the_calendar_picks_the_column', () => {
    expect(addDated(EMPTY_CARDS, 'x', TODAY, TODAY, 1).items[0]).toMatchObject({ column: 'today', due: TODAY })
    expect(addDated(EMPTY_CARDS, 'x', '2026-12-20', TODAY, 1).items[0]).toMatchObject({ column: 'next', due: '2026-12-20' })
    expect(addDated(EMPTY_CARDS, ' ', TODAY, TODAY, 1)).toBe(EMPTY_CARDS)
  })

  test('only_valid_dates_survive_loading', () => {
    expect(sanitizeCards(one('next', '2026-12-18')).items[0].due).toBe('2026-12-18')
    expect(sanitizeCards(one('next', '2026-02-31')).items[0]).not.toHaveProperty('due')
  })
})
