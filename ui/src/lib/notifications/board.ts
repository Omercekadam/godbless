import type { RawNotification } from '../bridge/types'
import { parseNotification } from './parse'

// "Bekleyenler" panosu (spec 6.3–6.6). Saf fonksiyonlar: pano degistirilmez, yenisi doner.
// Sayac "eklendi" olaylarindan sayilir (WhatsApp merkezde sohbet basina tek bildirim tutar; olculdu).
// Ayni turda ekleme + silme = yer degistirme (kart kalir); eklemesiz tum id'leri silinen kart = okundu (duser).

export type Thresholds = { warnMs: number; oldMs: number; ttlMs: number }

export const DEFAULT_THRESHOLDS: Thresholds = { warnMs: 30 * 60_000, oldMs: 3 * 3_600_000, ttlMs: 24 * 3_600_000 }

export type Card = {
  key: string
  app: string
  aumid: string
  conversation: string
  lastSender: string
  lastText: string
  isGroup: boolean
  count: number
  firstAt: number
  lastAt: number
  ids: number[]
  mentioned: boolean
}

export type Board = {
  cards: Map<string, Card>
  idToKey: Map<number, string>
  dismissedIds: Set<number>
}

export type WaitLevel = 'fresh' | 'waiting' | 'old'

export type Tick = { added: RawNotification[]; removed: number[] }

export const cardKey = (app: string, conversation: string) => `${app}\u0000${conversation}`

export function createBoard(): Board {
  return { cards: new Map(), idToKey: new Map(), dismissedIds: new Set() }
}

function clone(b: Board): Board {
  return { cards: new Map(b.cards), idToKey: new Map(b.idToKey), dismissedIds: new Set(b.dismissedIds) }
}

function timeOf(n: RawNotification, fallback: number): number {
  const t = Date.parse(n.createdAt)
  return Number.isNaN(t) ? fallback : t
}

function add(b: Board, n: RawNotification, fallbackNow: number, match: (text: string) => boolean) {
  if (b.dismissedIds.has(n.id) || b.idToKey.has(n.id)) return
  const p = parseNotification(n)
  const key = cardKey(n.app, p.conversation)
  const at = timeOf(n, fallbackNow)
  const previous = b.cards.get(key)
  const mentioned = match(p.text)
  b.cards.set(
    key,
    previous
      ? {
          ...previous,
          lastSender: p.sender,
          lastText: p.text,
          count: previous.count + 1,
          lastAt: Math.max(previous.lastAt, at),
          ids: [...previous.ids, n.id],
          mentioned: previous.mentioned || mentioned,
        }
      : {
          key,
          app: n.app,
          aumid: n.aumid,
          conversation: p.conversation,
          lastSender: p.sender,
          lastText: p.text,
          isGroup: p.isGroup,
          count: 1,
          firstAt: at,
          lastAt: at,
          ids: [n.id],
          mentioned,
        },
  )
  b.idToKey.set(n.id, key)
}

export function applySnapshot(board: Board, items: RawNotification[], match: (text: string) => boolean): Board {
  const b: Board = { cards: new Map(), idToKey: new Map(), dismissedIds: new Set(board.dismissedIds) }
  const ordered = [...items].sort((x, y) => Date.parse(x.createdAt) - Date.parse(y.createdAt))
  for (const n of ordered) add(b, n, Date.now(), match)
  return b
}

export function applyTick(board: Board, tick: Tick, now: number, match: (text: string) => boolean): Board {
  const b = clone(board)
  // Once eklemeler: ayni turdaki yer degistirmede kart yeni id'yle ayakta kalir.
  for (const n of tick.added) add(b, n, now, match)

  for (const id of tick.removed) {
    const key = b.idToKey.get(id)
    b.idToKey.delete(id)
    b.dismissedIds.delete(id)
    if (key === undefined) continue
    const card = b.cards.get(key)
    if (!card) continue
    const ids = card.ids.filter((x) => x !== id)
    if (ids.length === 0) b.cards.delete(key)
    else b.cards.set(key, { ...card, ids })
  }
  return b
}

export function dismiss(board: Board, key: string): Board {
  const card = board.cards.get(key)
  if (!card) return board
  const b = clone(board)
  b.cards.delete(key)
  for (const id of card.ids) {
    b.idToKey.delete(id)
    b.dismissedIds.add(id)
  }
  return b
}

export function sweep(board: Board, now: number, t: Thresholds): Board {
  const expired = [...board.cards.values()].filter((c) => now - c.firstAt > t.ttlMs)
  return expired.reduce((b, c) => dismiss(b, c.key), board)
}

export function waitLevel(card: Card, now: number, t: Thresholds): WaitLevel {
  const age = now - card.firstAt
  if (age < t.warnMs) return 'fresh'
  if (age < t.oldMs) return 'waiting'
  return 'old'
}
