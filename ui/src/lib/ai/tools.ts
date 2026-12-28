import { isDayKey, type DayKey } from '../calendar/days'
import {
  addCard, addNote, COLORS, COLUMNS, isFull, MAX_NOTE, MAX_TEXT, MAX_TITLE, moveCard, notesInOrder, noteTitle, pinNote, setDue, setFlags,
  trashCard, updateCard, updateNote, visible, type CardColor, type CardsState, type Column, type TaskCard,
} from '../cards/cards'

// Claude'un panelde kullanabildigi alti arac (tarifleri: Godbless.Core/Notes/NoteTools.cs). Saf: kartlari alir, sonucu
// ve varsa yeni kartlari dondurur. Gizli not hicbir cevapta gecmez; reddedilen istek hicbir sey degistirmez.

export type AiPermissions = { read: boolean; write: boolean; remove: boolean }
export type AiContext = {
  cards: CardsState
  allow: AiPermissions
  today: DayKey
  now: number
  // Kullanici su an bu notu yaziyor.
  typing: (id: string) => boolean
}
// keep: eski hali saklanacak kart (degisiklikten onceki).
export type AiResult = { ok: boolean; text: string; cards?: CardsState; keep?: TaskCard }

const COLOR_WORDS: Record<CardColor, string> = { plain: 'plain', accent: 'blue', warn: 'yellow', ok: 'green' }
const fromWord = (w: unknown) => COLORS.find((c) => COLOR_WORDS[c] === w)

const no = (text: string): AiResult => ({ ok: false, text })
const yes = (value: unknown, cards?: CardsState, keep?: TaskCard): AiResult => ({ ok: true, text: JSON.stringify(value), ...(cards ? { cards } : {}), ...(keep ? { keep } : {}) })

const NOT_FOUND = no('Bulunamadı. Güncel kimlikler için listeyi yeniden al.')
const FULL = no('Pano dolu (en fazla 300 kart). Kullanıcıya söyle.')

// Icerik degisince degisen kisa isaret; renk ya da sabitleme cakisma sayilmaz.
export function versionOf(c: Pick<TaskCard, 'title' | 'text'>): string {
  let [a, b] = [0xdeadbeef, 0x41c6ce57]
  for (const ch of `${c.title}\n${c.text}`) {
    const n = ch.codePointAt(0)!
    a = Math.imul(a ^ n, 2654435761)
    b = Math.imul(b ^ n, 1597334677)
  }
  return ((a >>> 0) * 2 ** 21 + ((b >>> 0) & 0x1fffff)).toString(36)
}

const when = (c: TaskCard) => new Date(c.updatedAt ?? c.createdAt).toISOString()

function listNotes(x: AiContext): AiResult {
  return yes({
    notes: notesInOrder(x.cards)
      .filter((c) => !c.hiddenFromAi)
      .map((c) => ({
        id: c.id,
        title: noteTitle(c),
        preview: (c.title ? c.text : c.text.trim().split('\n').slice(1).join('\n')).trim().split('\n')[0]?.slice(0, 100) ?? '',
        color: COLOR_WORDS[c.color],
        pinned: !!c.pinnedAt,
        changed: when(c),
      })),
  })
}

const findNote = (x: AiContext, id: unknown) => notesInOrder(x.cards).find((c) => c.id === id && !c.hiddenFromAi)

const showNote = (c: TaskCard) => ({ id: c.id, version: versionOf(c), title: c.title, text: c.text, color: COLOR_WORDS[c.color], pinned: !!c.pinnedAt, changed: when(c) })

function readNote(x: AiContext, a: Record<string, unknown>): AiResult {
  const c = findNote(x, a.id)
  return c ? yes(showNote(c)) : NOT_FOUND
}

function writeNote(x: AiContext, a: Record<string, unknown>): AiResult {
  for (const [key, max] of [['title', MAX_TITLE], ['text', MAX_NOTE]] as const) {
    const v = a[key]
    if (v !== undefined && typeof v !== 'string') return no(`${key} yazı olmalı.`)
    if (typeof v === 'string' && v.length > max) return no(`${key} en fazla ${max} karakter olabilir (${v.length} geldi). Hiçbir şey değişmedi.`)
  }
  const color = a.color === undefined ? undefined : fromWord(a.color)
  if (a.color !== undefined && !color) return no('color: plain, blue, yellow ya da green olmalı.')
  if (a.pinned !== undefined && typeof a.pinned !== 'boolean') return no('pinned: true ya da false olmalı.')
  const [title, text] = [a.title as string | undefined, a.text as string | undefined]

  if (a.id === undefined) {
    if (!title?.trim() && !text?.trim()) return no('Yeni not için title ya da text gerekli.')
    if (isFull(x.cards)) return FULL
    let s = addNote(x.cards, title ?? '', text ?? '', x.now, color)
    const { id } = s.items.at(-1)!
    s = setFlags(s, id, { by: 'claude', aiAt: x.now })
    if (a.pinned) s = pinNote(s, id, x.now)
    return yes({ created: showNote(s.items.at(-1)!) }, s)
  }

  const c = findNote(x, a.id)
  if (!c) return NOT_FOUND
  const content = title !== undefined || text !== undefined
  if (content) {
    if (x.typing(c.id)) return no('Kullanıcı şu an bu notu yazıyor. Hiçbir şey değişmedi; biraz sonra yeniden oku ve dene.')
    if (a.version === undefined) return no('version gerekli: önce note_read ile notu oku, oradaki version değerini gönder.')
    if (a.version !== versionOf(c)) return no('Not sen okuduktan sonra değişmiş. Hiçbir şey yazılmadı; note_read ile yeniden oku, değişikliğini güncel metne uygula.')
    if (!(title ?? c.title).trim() && !(text ?? c.text).trim()) return no('Notu boşaltmak yerine note_delete kullan.')
  }
  let s = updateNote(x.cards, c.id, { title, text, color })
  if (a.pinned !== undefined && a.pinned !== !!c.pinnedAt) s = pinNote(s, c.id, a.pinned ? x.now : null)
  const changed = s.items.find((n) => n.id === c.id)!
  const edited = versionOf(changed) !== versionOf(c)
  if (edited) s = setFlags(s, c.id, { by: 'claude', aiAt: x.now })
  return yes({ updated: showNote(changed) }, s, edited ? c : undefined)
}

function deleteNote(x: AiContext, a: Record<string, unknown>): AiResult {
  const c = findNote(x, a.id)
  if (!c) return NOT_FOUND
  if (x.typing(c.id)) return no('Kullanıcı şu an bu notu yazıyor. Silinmedi.')
  return yes({ deleted: c.id, note: 'Çöp kutusuna gitti; kullanıcı 30 gün içinde Ayarlar > Notlar bölümünden geri alabilir.' }, trashCard(x.cards, c.id, x.now, 'claude'))
}

const showTask = (c: TaskCard) => ({ id: c.id, text: c.text, column: c.column, due: c.due ?? null, owner: c.owner ?? 'user', color: COLOR_WORDS[c.color] })

function listTasks(x: AiContext, a: Record<string, unknown>): AiResult {
  const tasks = COLUMNS.flatMap((col) => visible(x.cards, col)).filter((c) => a.only_mine !== true || c.owner === 'claude')
  return yes({ today: x.today, tasks: tasks.map(showTask) })
}

function writeTask(x: AiContext, a: Record<string, unknown>): AiResult {
  if (a.text !== undefined && (typeof a.text !== 'string' || !a.text.trim())) return no('text boş olamaz.')
  if (typeof a.text === 'string' && a.text.length > MAX_TEXT) return no(`text en fazla ${MAX_TEXT} karakter olabilir (${a.text.length} geldi).`)
  if (a.column !== undefined && !COLUMNS.includes(a.column as Column)) return no('column: today, next ya da done olmalı.')
  if (a.due !== undefined && a.due !== null && !isDayKey(a.due)) return no('due: YYYY-MM-DD biçiminde gerçek bir gün ya da null olmalı.')
  if (a.owner !== undefined && a.owner !== 'claude' && a.owner !== 'user') return no('owner: claude ya da user olmalı.')
  const text = a.text as string | undefined
  const column = a.column as Column | undefined

  let s = x.cards
  let id = a.id as string
  let before: TaskCard | undefined
  if (a.id === undefined) {
    if (!text) return no('Yeni görev için text gerekli.')
    if (isFull(s)) return FULL
    s = addCard(s, text, column ?? 'today', x.now)
    id = s.items.at(-1)!.id
  } else {
    before = COLUMNS.flatMap((col) => visible(s, col)).find((c) => c.id === a.id)
    if (!before) return NOT_FOUND
    if (text !== undefined) s = updateCard(s, id, { text })
    if (column !== undefined && column !== before.column) s = moveCard(s, id, column, x.now)
  }
  // Tarih sutunu da belirler (gelecek gun Sirada, bugun ve gecmis Bugun).
  if (a.due !== undefined) s = setDue(s, id, a.due as DayKey | null, x.today)
  if (a.owner !== undefined) s = setFlags(s, id, { owner: a.owner === 'claude' ? 'claude' : undefined })
  const after = s.items.find((c) => c.id === id)!
  const edited = !!before && before.text !== after.text
  if (!before || edited) s = setFlags(s, id, { by: 'claude', aiAt: x.now })
  return yes({ [before ? 'updated' : 'created']: showTask(after) }, s, edited ? before : undefined)
}

type Tool = { needs: keyof AiPermissions; run: (x: AiContext, a: Record<string, unknown>) => AiResult }
const TOOLS: Record<string, Tool> = {
  notes_list: { needs: 'read', run: listNotes },
  note_read: { needs: 'read', run: readNote },
  note_write: { needs: 'write', run: writeNote },
  note_delete: { needs: 'remove', run: deleteNote },
  tasks_list: { needs: 'read', run: listTasks },
  task_write: { needs: 'write', run: writeTask },
}
const DENIED: Record<keyof AiPermissions, string> = {
  read: 'Notları görme izni kapalı. Kullanıcı Ayarlar > Claude bölümünden açabilir.',
  write: 'Değiştirme izni kapalı. Kullanıcı Ayarlar > Claude bölümünden açabilir.',
  remove: 'Silme izni kapalı. Kullanıcı Ayarlar > Claude bölümünden açabilir.',
}

export function runTool(x: AiContext, tool: string, args: unknown): AiResult {
  const t = Object.hasOwn(TOOLS, tool) ? TOOLS[tool] : undefined
  if (!t) return no(`Bilinmeyen araç: ${tool.slice(0, 40)}`)
  if (!x.allow.read) return no(DENIED.read)
  if (!x.allow[t.needs]) return no(DENIED[t.needs])
  if (typeof args !== 'object' || args === null || Array.isArray(args)) return no('Araç bilgileri okunamadı.')
  return t.run(x, args as Record<string, unknown>)
}
