import { describe, expect, test } from 'vitest'
import { cardKey, DEFAULT_THRESHOLDS, type Card } from './board'
import { buildView, DEFAULT_RULES, keywordMatcher, priorityOf, setPriority } from './rules'

const T0 = Date.parse('2026-10-26T14:00:00Z')
const MIN = 60_000

function card(conversation: string, opts: Partial<Card> = {}): Card {
  const key = cardKey('WhatsApp', conversation)
  return {
    key,
    app: 'WhatsApp',
    aumid: 'wa!App',
    conversation,
    lastSender: conversation,
    lastText: 'mesaj',
    isGroup: false,
    count: 1,
    firstAt: T0,
    lastAt: T0,
    ids: [1],
    mentioned: false,
    ...opts,
  }
}

describe('keywordMatcher', () => {
  test('turkish case-insensitive keyword match', () => {
    const match = keywordMatcher(['ömer', 'ılık', 'iyi'])

    expect(match('Selam ÖMER')).toBe(true)
    expect(match("Ömer'e sor")).toBe(true)
    expect(match('@Ömer bak')).toBe(true)
    expect(match('su ILIK')).toBe(true)
    expect(match('çok İYİ')).toBe(true)
    expect(match('alakasız')).toBe(false)
  })

  test('keyword match ignores bidi marks', () => {
    expect(keywordMatcher(['@Ömer'])('⁨@Ömer⁩ selam')).toBe(true)
  })

  test('empty keywords never match', () => {
    const match = keywordMatcher(['', '   '])

    expect(match('herhangi bir metin')).toBe(false)
    expect(match('')).toBe(false)
  })
})

describe('priority and view', () => {
  test('mentioned card is important regardless of rule', () => {
    const c = card('grup', { mentioned: true })
    const rules = setPriority(DEFAULT_RULES, c.key, 'silent')

    expect(priorityOf(c, rules)).toBe('important')
  })

  test('silent cards are summarized not listed', () => {
    const cards = [card('a', { count: 10 }), card('b', { count: 9 }), card('c', { count: 8 })]
    const rules = cards.reduce((r, c) => setPriority(r, c.key, 'silent'), DEFAULT_RULES)

    const view = buildView(cards, rules, T0, DEFAULT_THRESHOLDS)

    expect(view.silent).toEqual({ conversations: 3, messages: 27 })
    expect(view.normal).toHaveLength(0)
  })

  test('important first then recency', () => {
    const old = card('eski', { lastAt: T0 })
    const recent = card('yeni', { lastAt: T0 + 5 * MIN })
    const vip = card('annem', { lastAt: T0 - MIN })
    const rules = setPriority(DEFAULT_RULES, vip.key, 'important')

    const view = buildView([old, recent, vip], rules, T0 + 6 * MIN, DEFAULT_THRESHOLDS)

    expect(view.important.map((c) => c.conversation)).toEqual(['annem'])
    expect(view.normal.map((c) => c.conversation)).toEqual(['yeni', 'eski'])
  })

  test('old section holds only normal cards older than 3h', () => {
    const oldNormal = card('eski', { firstAt: T0 - 4 * 60 * MIN })
    const oldImportant = card('annem', { firstAt: T0 - 4 * 60 * MIN })
    const rules = setPriority(DEFAULT_RULES, oldImportant.key, 'important')

    const view = buildView([oldNormal, oldImportant], rules, T0, DEFAULT_THRESHOLDS)

    expect(view.old.map((c) => c.conversation)).toEqual(['eski'])
    expect(view.important.map((c) => c.conversation)).toEqual(['annem'])
  })

  test('setPriority normal removes rule', () => {
    const key = cardKey('WhatsApp', 'a')
    const rules = setPriority(setPriority(DEFAULT_RULES, key, 'important'), key, 'normal')

    expect(rules.byKey).toEqual({})
  })
})
