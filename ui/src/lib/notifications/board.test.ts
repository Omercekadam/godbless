import { describe, expect, test } from 'vitest'
import type { RawNotification } from '../bridge/types'
import {
  applySnapshot,
  applyTick,
  cardKey,
  createBoard,
  DEFAULT_THRESHOLDS,
  dismiss,
  sweep,
  waitLevel,
  type Board,
} from './board'
import fixtures from './fixtures/bildirimler.json'
import { formatWaiting } from './time'

const T0 = Date.parse('2026-10-26T14:00:00Z')
const never = () => false
const MIN = 60_000
const HOUR = 60 * MIN

type Ornek = (typeof fixtures.ornekler)[number]
const ornekler = new Map<string, Ornek>(fixtures.ornekler.map((o) => [o.ad, o]))

function fromOrnek(id: number, ad: string, atMs: number): RawNotification {
  const o = ornekler.get(ad)!
  return { id, aumid: o.aumid, app: o.uygulama, template: o.sablon, texts: o.metinler, createdAt: new Date(atMs).toISOString() }
}

function n(id: number, app: string, title: string, text: string, atMs = T0): RawNotification {
  return { id, aumid: `${app}!App`, app, template: 'ToastGeneric', texts: [title, text], createdAt: new Date(atMs).toISOString() }
}

function runSequence(name: string, upTo: number): Board {
  const seq = fixtures.olay_dizileri.find((d) => d.ad === name)!
  let board = createBoard()
  for (const tur of seq.turlar.filter((t) => t.t <= upTo)) {
    const now = T0 + tur.t * 1000
    const added = tur.eklendi.map((e) => fromOrnek(e.id, e.ornek, now))
    board = applyTick(board, { added, removed: tur.silindi }, now, never)
  }
  return board
}

describe('board', () => {
  test('whatsapp replacement keeps card and increments count', () => {
    expect([...runSequence('whatsapp-ayni-sohbet-yer-degistirme', 6).cards.values()].map((c) => c.count)).toEqual([2])
    expect(runSequence('whatsapp-ayni-sohbet-yer-degistirme', 20).cards.size).toBe(0)
  })

  test('discord accumulation and read drops only that card', () => {
    const at20 = runSequence('discord-birikme-ve-okuma', 20)
    expect(at20.cards.get(cardKey('Discord', 'kullanici1'))?.count).toBe(2)

    const at30 = runSequence('discord-birikme-ve-okuma', 30)
    expect(at30.cards.has(cardKey('Discord', 'kullanici1'))).toBe(false)
    expect(at30.cards.has(cardKey('Discord', 'Sunucu Adı #kanal-adi'))).toBe(true)

    expect(runSequence('discord-birikme-ve-okuma', 39).cards.size).toBe(0)
  })

  test('snapshot builds cards with counts per conversation', () => {
    const board = applySnapshot(createBoard(), [n(1, 'WhatsApp', 'Ahmet', 'a'), n(2, 'WhatsApp', 'Ahmet', 'b'), n(3, 'WhatsApp', 'Ayşe', 'c')], never)

    expect(board.cards.get(cardKey('WhatsApp', 'Ahmet'))?.count).toBe(2)
    expect(board.cards.get(cardKey('WhatsApp', 'Ayşe'))?.count).toBe(1)
  })

  test('dismiss removes card and snapshot does not resurrect it', () => {
    const items = [n(1, 'WhatsApp', 'Ahmet', 'a')]
    let board = applySnapshot(createBoard(), items, never)
    board = dismiss(board, cardKey('WhatsApp', 'Ahmet'))

    expect(board.cards.size).toBe(0)
    expect(applySnapshot(board, items, never).cards.size).toBe(0)
  })

  test('new message after dismiss creates a fresh card', () => {
    let board = applySnapshot(createBoard(), [n(1, 'WhatsApp', 'Ahmet', 'a')], never)
    board = dismiss(board, cardKey('WhatsApp', 'Ahmet'))
    board = applyTick(board, { added: [n(2, 'WhatsApp', 'Ahmet', 'yeni', T0 + MIN)], removed: [1] }, T0 + MIN, never)

    const card = board.cards.get(cardKey('WhatsApp', 'Ahmet'))
    expect(card?.count).toBe(1)
    expect(card?.lastText).toBe('yeni')
  })

  test('card keeps first time, last sender and last text', () => {
    let board = applyTick(createBoard(), { added: [n(1, 'WhatsApp', 'Ahmet', 'ilk', T0)], removed: [] }, T0, never)
    board = applyTick(board, { added: [n(2, 'WhatsApp', 'Ahmet', 'son', T0 + 5 * MIN)], removed: [1] }, T0 + 5 * MIN, never)

    const card = board.cards.get(cardKey('WhatsApp', 'Ahmet'))!
    expect(card.firstAt).toBe(T0)
    expect(card.lastAt).toBe(T0 + 5 * MIN)
    expect(card.lastText).toBe('son')
  })

  test('wait levels follow thresholds', () => {
    const board = applySnapshot(createBoard(), [n(1, 'WhatsApp', 'Ahmet', 'a', T0)], never)
    const card = board.cards.get(cardKey('WhatsApp', 'Ahmet'))!

    expect(waitLevel(card, T0 + 29 * MIN, DEFAULT_THRESHOLDS)).toBe('fresh')
    expect(waitLevel(card, T0 + 30 * MIN, DEFAULT_THRESHOLDS)).toBe('waiting')
    expect(waitLevel(card, T0 + 3 * HOUR, DEFAULT_THRESHOLDS)).toBe('old')
  })

  test('sweep drops cards older than ttl', () => {
    const board = applySnapshot(createBoard(), [n(1, 'WhatsApp', 'Ahmet', 'a', T0)], never)

    expect(sweep(board, T0 + 24 * HOUR, DEFAULT_THRESHOLDS).cards.size).toBe(1)
    expect(sweep(board, T0 + 24 * HOUR + 1, DEFAULT_THRESHOLDS).cards.size).toBe(0)
  })

  test('sweep after a big clock jump uses the new now', () => {
    const board = applySnapshot(createBoard(), [n(1, 'WhatsApp', 'Ahmet', 'a', T0), n(2, 'Discord', 'kisi', 'b', T0 + HOUR)], never)

    expect(sweep(board, T0 + 48 * HOUR, DEFAULT_THRESHOLDS).cards.size).toBe(0)
  })

  test('keyword match marks card as mentioned', () => {
    const match = (text: string) => text.includes('Ömer')
    const board = applyTick(createBoard(), { added: [n(1, 'Discord', 'grup', 'selam Ömer')], removed: [] }, T0, match)

    expect(board.cards.get(cardKey('Discord', 'grup'))?.mentioned).toBe(true)
  })

  test('board is not mutated', () => {
    const before = createBoard()
    applyTick(before, { added: [n(1, 'WhatsApp', 'Ahmet', 'a')], removed: [] }, T0, never)

    expect(before.cards.size).toBe(0)
  })
})

describe('formatWaiting', () => {
  test('formats', () => {
    expect(formatWaiting(30_000)).toBe('şimdi')
    expect(formatWaiting(12 * MIN)).toBe('12 dk')
    expect(formatWaiting(2 * HOUR)).toBe('2 sa')
  })
})
