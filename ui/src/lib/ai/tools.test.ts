import { describe, expect, test } from 'vitest'
import { addCard, addNote, EMPTY_CARDS, MAX_CARDS, MAX_NOTE, setFlags, trashCard, trashed, type CardsState } from '../cards/cards'
import { runTool, versionOf, type AiContext } from './tools'

const T0 = Date.parse('2026-12-28T10:00:00Z')
const ALL = { read: true, write: true, remove: true }

function board(): CardsState {
  let s = addNote(EMPTY_CARDS, 'Film ödevi', '- [ ] Kurgu\n- [x] Çekim', T0)
  s = addNote(s, 'Gizli günlük', 'kimse görmesin', T0 + 1)
  s = addCard(s, 'Fatura öde', 'today', T0 + 2)
  return setFlags(s, s.items[1].id, { hiddenFromAi: true })
}
const ctx = (over: Partial<AiContext> = {}): AiContext => ({ cards: board(), allow: ALL, today: '2026-12-28', now: T0 + 1000, typing: () => false, ...over })
const json = (r: { text: string }) => JSON.parse(r.text)

describe('ai tools', () => {
  test('a hidden note shows up in no tool', () => {
    const x = ctx()
    const id = x.cards.items[1].id
    const version = versionOf(x.cards.items[1])
    const calls: [string, object][] = [
      ['notes_list', {}], ['tasks_list', {}], ['note_read', { id }], ['note_write', { id, version, text: 'x' }], ['note_delete', { id }], ['task_write', { id, text: 'x' }],
    ]
    const missing = runTool(x, 'note_read', { id: 'yok' }).text
    for (const [tool, args] of calls) {
      const r = runTool(x, tool, args)
      expect(r.text).not.toMatch(/Gizli|kimse|görmesin/)
      if ('id' in args) expect([r.ok, r.text, r.cards]).toEqual([false, missing, undefined])
    }
    expect(json(runTool(x, 'notes_list', {})).notes).toHaveLength(1)
  })

  test('permissions are separate and nothing works without reading', () => {
    const x = ctx({ allow: { read: true, write: false, remove: false } })
    const id = x.cards.items[0].id
    expect(runTool(x, 'note_read', { id }).ok).toBe(true)
    expect(runTool(x, 'note_write', { text: 'a' })).toMatchObject({ ok: false, text: expect.stringContaining('Değiştirme izni kapalı') })
    expect(runTool(x, 'note_delete', { id })).toMatchObject({ ok: false, text: expect.stringContaining('Silme izni kapalı') })
    const off = ctx({ allow: { read: false, write: true, remove: true } })
    for (const tool of ['notes_list', 'note_write', 'note_delete', 'tasks_list', 'task_write']) expect(runTool(off, tool, { text: 'a', id }).ok).toBe(false)
  })

  test('editing needs the version that was read and keeps the old text', () => {
    const x = ctx()
    const c = x.cards.items[0]
    const { version } = json(runTool(x, 'note_read', { id: c.id }))
    expect(runTool(x, 'note_write', { id: c.id, text: 'yeni' })).toMatchObject({ ok: false })
    expect(runTool(x, 'note_write', { id: c.id, version: 'eski', text: 'yeni' }).cards).toBeUndefined()
    const r = runTool(x, 'note_write', { id: c.id, version, text: 'yeni', color: 'yellow', pinned: true })
    expect(r.keep).toBe(c)
    expect(r.cards!.items[0]).toMatchObject({ text: 'yeni', title: 'Film ödevi', color: 'warn', by: 'claude', aiAt: x.now, pinnedAt: x.now })
    expect(json(r).updated.version).toBe(versionOf(r.cards!.items[0]))
  })

  test('colour and pin alone need no version and are not an edit', () => {
    const x = ctx()
    const r = runTool(x, 'note_write', { id: x.cards.items[0].id, color: 'green' })
    expect(r.ok).toBe(true)
    expect(r.keep).toBeUndefined()
    expect(r.cards!.items[0].aiAt).toBeUndefined()
  })

  test('a note the user is typing in is left alone', () => {
    const x = ctx({ typing: () => true })
    const c = x.cards.items[0]
    expect(runTool(x, 'note_write', { id: c.id, version: versionOf(c), text: 'yeni' })).toMatchObject({ ok: false, text: expect.stringContaining('yazıyor') })
    expect(runTool(x, 'note_delete', { id: c.id }).cards).toBeUndefined()
  })

  test('new notes, deleting to trash and limits', () => {
    const x = ctx()
    const made = runTool(x, 'note_write', { title: 'Alışveriş', text: '- [ ] Süt' })
    expect(made.cards!.items.at(-1)).toMatchObject({ title: 'Alışveriş', by: 'claude', column: null })
    expect(runTool(x, 'note_write', { text: '  ' }).ok).toBe(false)
    expect(runTool(x, 'note_write', { text: 'a'.repeat(MAX_NOTE + 1) }).ok).toBe(false)
    expect(runTool(x, 'note_write', { title: 'a', color: 'mor' }).ok).toBe(false)
    const gone = runTool(x, 'note_delete', { id: x.cards.items[0].id })
    expect(trashed(gone.cards!)[0]).toMatchObject({ title: 'Film ödevi', deletedBy: 'claude' })
    expect(runTool({ ...x, cards: gone.cards! }, 'note_read', { id: x.cards.items[0].id }).ok).toBe(false)
    const full = { ...x.cards, items: Array.from({ length: MAX_CARDS }, (_, i) => ({ ...x.cards.items[0], id: `n${i}` })) }
    expect(runTool(ctx({ cards: full }), 'note_write', { text: 'a' })).toMatchObject({ ok: false, text: expect.stringContaining('Pano dolu') })
    expect(runTool(ctx({ cards: full }), 'task_write', { text: 'a' }).ok).toBe(false)
  })

  test('tasks: add with a date, take over, finish', () => {
    const x = ctx()
    const made = runTool(x, 'task_write', { text: 'Kurguyu bitir', due: '2026-12-30', owner: 'claude' })
    const t = made.cards!.items.at(-1)!
    expect(t).toMatchObject({ column: 'next', due: '2026-12-30', owner: 'claude', by: 'claude' })
    const y = { ...x, cards: made.cards! }
    expect(json(runTool(y, 'tasks_list', { only_mine: true })).tasks).toEqual([{ id: t.id, text: 'Kurguyu bitir', column: 'next', due: '2026-12-30', owner: 'claude', color: 'plain' }])
    const done = runTool(y, 'task_write', { id: t.id, column: 'done' })
    expect(done.cards!.items.at(-1)).toMatchObject({ column: 'done', doneAt: x.now, owner: 'claude' })
    expect(done.keep).toBeUndefined()
    const fatura = x.cards.items[2]
    const edit = runTool(x, 'task_write', { id: fatura.id, text: 'Faturayı öde', due: null, owner: 'user' })
    expect(edit.keep).toBe(fatura)
    for (const bad of [{ text: '' }, { text: 'a', column: 'bitti' }, { text: 'a', due: '2026-02-30' }, { text: 'a', owner: 'ben' }, { id: 'yok', text: 'a' }, { column: 'today' }])
      expect(runTool(x, 'task_write', bad), JSON.stringify(bad)).toMatchObject({ ok: false })
  })

  test('trashed and archived cards are not found; junk calls are refused', () => {
    const x = ctx()
    const [note, , task] = x.cards.items
    const y = { ...x, cards: trashCard(trashCard(x.cards, note.id, T0), task.id, T0) }
    expect(json(runTool(y, 'notes_list', {})).notes).toEqual([])
    expect(json(runTool(y, 'tasks_list', {})).tasks).toEqual([])
    expect(runTool(y, 'task_write', { id: task.id, text: 'a' }).ok).toBe(false)
    for (const [tool, args] of [['constructor', {}], ['sil', {}], ['notes_list', null], ['notes_list', []]] as const) expect(runTool(x, tool, args).ok).toBe(false)
  })
})
