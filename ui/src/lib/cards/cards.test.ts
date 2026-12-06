import { describe, expect, test } from 'vitest'
import { addCard, archiveOld, deleteCard, EMPTY_CARDS, MAX_TEXT, moveCard, sanitizeCards, updateCard, visible } from './cards'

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
