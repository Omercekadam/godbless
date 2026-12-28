import type { CardsState, TaskCard } from './cards'

// Notlarin ve gorevlerin eski halleri. Kullanicinin pes pese yazmasi tek hal sayilir (oturum: app.svelte.ts);
// Claude'un her degisikliginden onceki hal saklanir.

// at: bu halin yazildigi an, until: yerine yenisinin geldigi an; by yoksa kullanici yazdi.
export type Version = { at: number; until: number; by?: 'claude'; title: string; text: string }
export type HistoryState = { version: 1; cards: Record<string, Version[]> }

export const EMPTY_HISTORY: HistoryState = { version: 1, cards: {} }
export const MAX_VERSIONS = 10
export const KEEP_MS = 30 * 86_400_000
// Depo dosyasi sinirli: toplam yazi bunu asarsa en eski haller duser.
export const MAX_CHARS = 300_000

export const versionsOf = (h: HistoryState, id: string): Version[] => h.cards[id] ?? []

// Degisiklikten once cagrilir. Bos hal ve bir oncekiyle ayni hal saklanmaz.
export function remember(h: HistoryState, card: TaskCard, now: number): HistoryState {
  const list = versionsOf(h, card.id)
  if (!card.title && !card.text.trim()) return h
  if (list[0]?.title === card.title && list[0].text === card.text) return h
  const v: Version = { at: card.updatedAt ?? card.createdAt, until: now, ...(card.by ? { by: card.by } : {}), title: card.title, text: card.text }
  return { ...h, cards: { ...h.cards, [card.id]: [v, ...list].slice(0, MAX_VERSIONS) } }
}

// Claude'un degisikligini geri alirken donulecek hal: kullanicinin son yazdigi.
export const lastOwn = (h: HistoryState, id: string): Version | null => versionsOf(h, id).find((v) => v.by === undefined) ?? null

// 30 gunu gecenler, karti kalmayanlar ve sinirdan tasan en eskiler duser. Degisiklik yoksa ayni nesne doner.
export function pruneHistory(h: HistoryState, cards: CardsState, now: number): HistoryState {
  const ids = new Set(cards.items.map((c) => c.id))
  const all = Object.entries(h.cards).flatMap(([id, list]) => list.map((v) => ({ id, v })))
  let size = 0
  const kept = new Set(
    all
      .filter(({ id, v }) => ids.has(id) && now - v.until <= KEEP_MS)
      .sort((a, b) => b.v.until - a.v.until)
      .filter(({ v }) => (size += v.title.length + v.text.length) <= MAX_CHARS)
      .map(({ v }) => v),
  )
  if (kept.size === all.length) return h
  return {
    ...h,
    cards: Object.fromEntries(Object.entries(h.cards).map(([id, list]) => [id, list.filter((v) => kept.has(v))] as const).filter(([, list]) => list.length > 0)),
  }
}

const isObject = (v: unknown): v is Record<string, unknown> => typeof v === 'object' && v !== null && !Array.isArray(v)
const time = (v: unknown): v is number => typeof v === 'number' && Number.isFinite(v)

export function sanitizeHistory(value: unknown): HistoryState {
  if (!isObject(value) || !isObject(value.cards)) return EMPTY_HISTORY
  const entries = Object.entries(value.cards).flatMap(([id, list]) => {
    if (!Array.isArray(list)) return []
    const clean = list
      .filter((v) => isObject(v) && time(v.at) && time(v.until) && typeof v.title === 'string' && typeof v.text === 'string')
      .slice(0, MAX_VERSIONS)
      .map((v): Version => ({ at: v.at, until: v.until, ...(v.by === 'claude' ? { by: 'claude' as const } : {}), title: v.title, text: v.text }))
    return clean.length > 0 ? [[id, clean] as const] : []
  })
  return { version: 1, cards: Object.fromEntries(entries) }
}
