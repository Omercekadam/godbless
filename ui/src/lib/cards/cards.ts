// Kartlar (spec 7): yapiskan notlar + mini kanban. Model { id, text, color, column? }; sutunsuz kart nottur.
// "Bitti" sutunu 7 gunden eski kartlari arsivler (gorunmez olur); arsiv 90 gun sonra silinir.

export type Column = 'today' | 'next' | 'done'
export type CardColor = 'plain' | 'accent' | 'warn' | 'ok'

export type TaskCard = {
  id: string
  text: string
  color: CardColor
  column: Column | null
  createdAt: number
  doneAt: number | null
  archived: boolean
}

export type CardsState = { version: 1; items: TaskCard[] }

export const EMPTY_CARDS: CardsState = { version: 1, items: [] }
export const MAX_CARDS = 300
export const MAX_TEXT = 280
export const COLUMNS: Column[] = ['today', 'next', 'done']
export const COLORS: CardColor[] = ['plain', 'accent', 'warn', 'ok']
const DAY = 86_400_000

let counter = 0
export const newId = (now: number) => `k${now.toString(36)}${(counter++ % 1296).toString(36).padStart(2, '0')}`

const clip = (text: string) => text.replace(/\s+/g, ' ').trim().slice(0, MAX_TEXT)

export function addCard(s: CardsState, text: string, column: Column | null, now: number, color: CardColor = 'plain'): CardsState {
  const t = clip(text)
  if (!t || s.items.length >= MAX_CARDS) return s
  const card: TaskCard = { id: newId(now), text: t, color, column, createdAt: now, doneAt: column === 'done' ? now : null, archived: false }
  return { ...s, items: [...s.items, card] }
}

export function updateCard(s: CardsState, id: string, patch: Partial<Pick<TaskCard, 'text' | 'color'>>): CardsState {
  return {
    ...s,
    items: s.items.map((c) => {
      if (c.id !== id) return c
      const text = patch.text === undefined ? c.text : clip(patch.text)
      return { ...c, ...patch, text: text || c.text }
    }),
  }
}

export function moveCard(s: CardsState, id: string, column: Column | null, now: number): CardsState {
  return {
    ...s,
    items: s.items.map((c) =>
      c.id === id ? { ...c, column, doneAt: column === 'done' ? (c.column === 'done' ? c.doneAt : now) : null } : c,
    ),
  }
}

export function deleteCard(s: CardsState, id: string): CardsState {
  return { ...s, items: s.items.filter((c) => c.id !== id) }
}

// Bitti'de 7 gunu gecenler arsive, 90 gunu gecen arsiv silinir. Degisiklik yoksa ayni nesne doner.
export function archiveOld(s: CardsState, now: number): CardsState {
  let changed = false
  const items: TaskCard[] = []
  for (const c of s.items) {
    if (c.archived && c.doneAt !== null && now - c.doneAt > 90 * DAY) {
      changed = true
      continue
    }
    if (!c.archived && c.column === 'done' && c.doneAt !== null && now - c.doneAt > 7 * DAY) {
      changed = true
      items.push({ ...c, archived: true })
      continue
    }
    items.push(c)
  }
  return changed ? { ...s, items } : s
}

export const visible = (s: CardsState, column: Column | null) => s.items.filter((c) => !c.archived && c.column === column)

const isObject = (v: unknown): v is Record<string, unknown> => typeof v === 'object' && v !== null && !Array.isArray(v)
const num = (v: unknown) => (typeof v === 'number' && Number.isFinite(v) ? v : null)

export function sanitizeCards(value: unknown): CardsState {
  if (!isObject(value) || !Array.isArray(value.items)) return EMPTY_CARDS
  const seen = new Set<string>()
  const items: TaskCard[] = []
  for (const raw of value.items) {
    if (!isObject(raw) || typeof raw.id !== 'string' || !raw.id || seen.has(raw.id)) continue
    if (typeof raw.text !== 'string' || !clip(raw.text)) continue
    seen.add(raw.id)
    const column = COLUMNS.includes(raw.column as Column) ? (raw.column as Column) : null
    items.push({
      id: raw.id.slice(0, 32),
      text: clip(raw.text),
      color: COLORS.includes(raw.color as CardColor) ? (raw.color as CardColor) : 'plain',
      column,
      createdAt: num(raw.createdAt) ?? 0,
      doneAt: column === 'done' ? num(raw.doneAt) : null,
      archived: raw.archived === true && column === 'done',
    })
    if (items.length >= MAX_CARDS) break
  }
  return { version: 1, items }
}
