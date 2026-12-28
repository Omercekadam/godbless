// Kartlar (spec 7): yapiskan notlar + mini kanban. Model { id, text, color, column? }; sutunsuz kart nottur.
// "Bitti" sutunu 7 gunden eski kartlari arsivler (gorunmez olur); arsiv 90 gun sonra silinir.

import { isDayKey, type DayKey } from '../calendar/days'
import { parseLine } from './checklist'

export type Column = 'today' | 'next' | 'done'
export type CardColor = 'plain' | 'accent' | 'warn' | 'ok'

export type TaskCard = {
  id: string
  // Yalnizca notlarda (sutunsuz kart); bossa metnin ilk cumlesi baslik olarak gorunur (noteTitle).
  title: string
  text: string
  color: CardColor
  column: Column | null
  createdAt: number
  doneAt: number | null
  archived: boolean
  // Yalnizca gorevlerde. Gelecek tarihli gorev Sirada bekler, gunu gelince Bugun'e gecer (rollDue).
  due?: DayKey
  // Tekrarlanan bir gorevden olustuysa onun kimligi (lib/calendar/repeats).
  repeatId?: string
  // Yalnizca notlarda: sabitlendigi an; sabit notlar duvarda en basta durur.
  pinnedAt?: number
  // Son degisiklik; setCards damgalar (stampChanged). Eski kayitlarda yoktur.
  updatedAt?: number
  // Cop kutusunda: atildigi an ve atan.
  deletedAt?: number
  deletedBy?: 'claude'
  // Metni son yazan; yoksa kullanici.
  by?: 'claude'
  // Claude'un degistirdigi an: "Claude düzenledi" etiketi (acilinca ya da 24 saat sonra kalkar).
  aiAt?: number
  // Yalnizca gorevlerde: Claude'a verildi.
  owner?: 'claude'
  // Yalnizca notlarda: Claude hicbir aracta goremez.
  hiddenFromAi?: true
}

export type CardsState = { version: 1; items: TaskCard[] }

export const EMPTY_CARDS: CardsState = { version: 1, items: [] }
// Cop kutusundakiler ayri sayilir.
export const MAX_CARDS = 300
export const MAX_TRASH = 200
export const TRASH_DAYS = 30
export const MAX_TEXT = 280
export const MAX_NOTE = 20_000
export const MAX_TITLE = 80
export const COLUMNS: Column[] = ['today', 'next', 'done']
export const COLORS: CardColor[] = ['plain', 'accent', 'warn', 'ok']
// Panodan takvime surukleme: dataTransfer turu (modul surukleme 'text/plain' kullanir, karismaz).
export const CARD_DRAG = 'application/x-godbless-card'
const DAY = 86_400_000

const live = (c: TaskCard) => c.deletedAt === undefined
export const isFull = (s: CardsState) => s.items.filter(live).length >= MAX_CARDS

let counter = 0
export const newId = (now: number) => `k${now.toString(36)}${(counter++ % 1296).toString(36).padStart(2, '0')}`

const clip = (text: string) => text.replace(/\s+/g, ' ').trim().slice(0, MAX_TEXT)

export function addCard(s: CardsState, text: string, column: Column | null, now: number, color: CardColor = 'plain'): CardsState {
  const t = clip(text)
  if (!t || isFull(s)) return s
  const card: TaskCard = { id: newId(now), title: '', text: t, color, column, createdAt: now, doneAt: column === 'done' ? now : null, archived: false }
  return { ...s, items: [...s.items, card] }
}

// --- notlar: satir sonlari korunur, metin uzun olabilir ---
const clipNote = (text: string) => text.replace(/\r\n?/g, '\n').slice(0, MAX_NOTE)
const clipTitle = (title: string) => title.replace(/\s+/g, ' ').trim().slice(0, MAX_TITLE)

// allowEmpty: not defterinde yeni acilan bos not (kapatilinca bossa silinir: dropEmptyNote).
export function addNote(s: CardsState, title: string, body: string, now: number, color: CardColor = 'plain', allowEmpty = false): CardsState {
  const t = clipTitle(title)
  const b = clipNote(body)
  if ((!allowEmpty && !t && !b.trim()) || isFull(s)) return s
  const note: TaskCard = { id: newId(now), title: t, text: b, color, column: null, createdAt: now, doneAt: null, archived: false }
  return { ...s, items: [...s.items, note] }
}

export function updateNote(s: CardsState, id: string, patch: { title?: string; text?: string; color?: CardColor }): CardsState {
  return {
    ...s,
    items: s.items.map((c) =>
      c.id !== id || c.column !== null
        ? c
        : {
            ...c,
            title: patch.title === undefined ? c.title : clipTitle(patch.title),
            text: patch.text === undefined ? c.text : clipNote(patch.text),
            color: patch.color ?? c.color,
          },
    ),
  }
}

// Secenekli alanlari yazar; undefined alani siler.
export function setFlags(s: CardsState, id: string, patch: Partial<Pick<TaskCard, 'by' | 'aiAt' | 'owner' | 'hiddenFromAi' | 'deletedAt' | 'deletedBy'>>): CardsState {
  return {
    ...s,
    items: s.items.map((c) => (c.id !== id ? c : (Object.fromEntries(Object.entries({ ...c, ...patch }).filter(([, v]) => v !== undefined)) as TaskCard))),
  }
}

// Degisen kartlara zaman basar (telefon esitlemesi ve "son degisiklik"). Ayni kalan kartin nesnesi de aynidir.
export function stampChanged(before: CardsState, after: CardsState, now: number): CardsState {
  const old = new Map(before.items.map((c) => [c.id, c]))
  return { ...after, items: after.items.map((c) => (old.get(c.id) === c ? c : { ...c, updatedAt: now })) }
}

// --- cop kutusu ---
export const trashCard = (s: CardsState, id: string, now: number, by?: 'claude') => setFlags(s, id, { deletedAt: now, deletedBy: by, aiAt: undefined })
export const restoreCard = (s: CardsState, id: string) => (isFull(s) ? s : setFlags(s, id, { deletedAt: undefined, deletedBy: undefined }))
export const trashed = (s: CardsState) => s.items.filter((c) => !live(c)).sort((a, b) => b.deletedAt! - a.deletedAt!)

// at: sabitlenme ani; null sabitlemeyi kaldirir.
export function pinNote(s: CardsState, id: string, at: number | null): CardsState {
  return {
    ...s,
    items: s.items.map((c) => {
      if (c.id !== id || c.column !== null) return c
      const rest = { ...c }
      delete rest.pinnedAt
      return at === null ? rest : { ...rest, pinnedAt: at }
    }),
  }
}

// Not duvarinin sirasi: once sabitler (son sabitlenen basta), sonra yeniden eskiye.
export const notesInOrder = (s: CardsState) =>
  visible(s, null)
    .toReversed()
    .sort((a, b) => (b.pinnedAt ?? 0) - (a.pinnedAt ?? 0))

// Baslik yoksa metnin ilk cumlesi (en fazla 60 karakter).
export function noteTitle(c: Pick<TaskCard, 'title' | 'text'>): string {
  if (c.title) return c.title
  const first = parseLine(c.text.trim().split('\n')[0]).text.split(/(?<=[.!?])\s/)[0].trim()
  return first.length > 60 ? `${first.slice(0, 59)}…` : first || 'Başlıksız not'
}

export const isBlank = (c: TaskCard) => c.column === null && !c.title && !c.text.trim()

// Bos not (baslik ve metin bos) kapatilinca silinir.
export function dropEmptyNote(s: CardsState, id: string): CardsState {
  const c = s.items.find((x) => x.id === id)
  return c && isBlank(c) ? deleteCard(s, id) : s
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

// Tarih sutunu da belirler: gelecek gun Sirada, bugun ve gecmis Bugun. Biten kart yerinde kalir. null: tarihi kaldirir.
export function setDue(s: CardsState, id: string, due: DayKey | null, today: DayKey): CardsState {
  return {
    ...s,
    items: s.items.map((c) => {
      if (c.id !== id || c.column === null) return c
      const rest = { ...c }
      delete rest.due
      if (due === null) return rest
      return { ...rest, due, column: c.column === 'done' ? 'done' : due > today ? 'next' : 'today' }
    }),
  }
}

export function addDated(s: CardsState, text: string, due: DayKey, today: DayKey, now: number, repeatId?: string): CardsState {
  const next = addCard(s, text, 'today', now)
  if (next === s) return s
  const { id } = next.items[next.items.length - 1]
  const dated = setDue(next, id, due, today)
  return repeatId ? { ...dated, items: dated.items.map((c) => (c.id === id ? { ...c, repeatId } : c)) } : dated
}

// Gunu gelen gorevler Sirada'dan Bugun'e gecer. Degisiklik yoksa ayni nesne doner.
export function rollDue(s: CardsState, today: DayKey): CardsState {
  const ripe = (c: TaskCard) => live(c) && c.column === 'next' && c.due !== undefined && c.due <= today
  return s.items.some(ripe) ? { ...s, items: s.items.map((c) => (ripe(c) ? { ...c, column: 'today' as const } : c)) } : s
}

export const dueOn = (s: CardsState, day: DayKey) => s.items.filter((c) => live(c) && c.due === day && !c.archived && c.column !== null)

// Bugunden itibaren tarihi olan, bitmemis gorevler; yakindan uzaga.
export const upcoming = (s: CardsState, today: DayKey) =>
  s.items.filter((c) => live(c) && c.due !== undefined && c.due >= today && !c.archived && c.column !== null && c.column !== 'done').sort((a, b) => (a.due! < b.due! ? -1 : a.due! > b.due! ? 1 : 0))

export function deleteCard(s: CardsState, id: string): CardsState {
  return { ...s, items: s.items.filter((c) => c.id !== id) }
}

// Bitti'de 7 gunu gecenler arsive, 90 gunu gecen arsiv ve 30 gunu gecen cop silinir. Degisiklik yoksa ayni nesne doner.
export function archiveOld(s: CardsState, now: number): CardsState {
  let changed = false
  const items: TaskCard[] = []
  const extra = trashed(s).slice(MAX_TRASH)
  for (const c of s.items) {
    if (c.deletedAt !== undefined) {
      if (now - c.deletedAt > TRASH_DAYS * DAY || extra.includes(c)) changed = true
      else items.push(c)
      continue
    }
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

export const visible = (s: CardsState, column: Column | null) => s.items.filter((c) => live(c) && !c.archived && c.column === column)

const isObject = (v: unknown): v is Record<string, unknown> => typeof v === 'object' && v !== null && !Array.isArray(v)
const num = (v: unknown) => (typeof v === 'number' && Number.isFinite(v) ? v : null)

export function sanitizeCards(value: unknown): CardsState {
  if (!isObject(value) || !Array.isArray(value.items)) return EMPTY_CARDS
  const seen = new Set<string>()
  const items: TaskCard[] = []
  let trash = 0
  for (const raw of value.items) {
    if (!isObject(raw) || typeof raw.id !== 'string' || !raw.id || seen.has(raw.id)) continue
    if (typeof raw.text !== 'string') continue
    const column = COLUMNS.includes(raw.column as Column) ? (raw.column as Column) : null
    const title = column === null && typeof raw.title === 'string' ? clipTitle(raw.title) : ''
    const text = column === null ? clipNote(raw.text) : clip(raw.text)
    if (!text.trim() && !title) continue
    const deletedAt = num(raw.deletedAt)
    if (deletedAt === null ? items.length - trash >= MAX_CARDS : trash >= MAX_TRASH) continue
    if (deletedAt !== null) trash++
    const [updatedAt, aiAt] = [num(raw.updatedAt), num(raw.aiAt)]
    seen.add(raw.id)
    items.push({
      id: raw.id.slice(0, 32),
      title,
      text,
      color: COLORS.includes(raw.color as CardColor) ? (raw.color as CardColor) : 'plain',
      column,
      createdAt: num(raw.createdAt) ?? 0,
      doneAt: column === 'done' ? num(raw.doneAt) : null,
      archived: raw.archived === true && column === 'done',
      ...(column === null && num(raw.pinnedAt) ? { pinnedAt: num(raw.pinnedAt)! } : {}),
      ...(column !== null && isDayKey(raw.due) ? { due: raw.due } : {}),
      ...(column !== null && typeof raw.repeatId === 'string' ? { repeatId: raw.repeatId.slice(0, 32) } : {}),
      ...(updatedAt !== null ? { updatedAt } : {}),
      ...(deletedAt !== null ? { deletedAt, ...(raw.deletedBy === 'claude' ? { deletedBy: 'claude' as const } : {}) } : {}),
      ...(raw.by === 'claude' ? { by: 'claude' as const } : {}),
      ...(aiAt !== null ? { aiAt } : {}),
      ...(column !== null && raw.owner === 'claude' ? { owner: 'claude' as const } : {}),
      ...(column === null && raw.hiddenFromAi === true ? { hiddenFromAi: true as const } : {}),
    })
  }
  return { version: 1, items }
}
