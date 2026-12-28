import { fireEvent, render } from '@testing-library/svelte'
import { flushSync, tick } from 'svelte'
import { afterEach, describe, expect, test, vi } from 'vitest'
import { fakeHost, flush } from '../../test/fakeHost'
import App from '../../App.svelte'
import CardsModule from '../../components/CardsModule.svelte'
import NewsView from '../../components/NewsView.svelte'
import NoteEditor from '../../components/NoteEditor.svelte'
import NotesModule from '../../components/NotesModule.svelte'
import Panel from '../../components/Panel.svelte'
import SettingsView from '../../components/Settings.svelte'
import UsageModule from '../../components/UsageModule.svelte'
import type { AntigravityUsage } from '../bridge/types'
import { NEWS } from '../news/news'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

const T0 = Date.parse('2026-12-28T10:00:00Z')
const MIN = 60_000
let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
})

async function started(settings: object = {}, stored: object = {}) {
  const clock = { now: T0 }
  const host = fakeHost({ settings: { firstRunDone: true, seenVersion: '1.5.0', ...settings }, ...stored })
  app = createAppState(host.bridge, createPersist(host.bridge, 0), () => clock.now)
  await app.start()
  await flush()
  let id = 0
  // Claude'un cagrisi: cekirdek ai.request gonderir, panel ai.reply ile cevaplar.
  const ask = (tool: string, args: object = {}) => {
    host.emit('ai.request', { id: ++id, tool, args: JSON.stringify(args) })
    const r = host.sent('ai.reply').at(-1)!.data as { id: number; ok: boolean; text: string }
    expect(r.id).toBe(id)
    return { ok: r.ok, text: r.text, json: r.ok ? JSON.parse(r.text) : null }
  }
  return { host, app, clock, ask }
}
const AI = { aiRead: true, aiWrite: true, aiDelete: true }

describe('Claude baglantisi', () => {
  test('is off until the user turns it on; turning it off clears the rest', async () => {
    const { host, app, ask } = await started()
    app.notes.add('Not', 'metin')
    expect(host.sent('ai.listen')).toHaveLength(0)
    expect(ask('notes_list')).toMatchObject({ ok: false })
    app.setAi({ aiRead: true })
    expect([host.sent('ai.listen').at(-1)?.data, host.sent('ai.register').at(-1)?.data]).toEqual([{ on: true }, { on: true }])
    expect(ask('notes_list').json.notes).toHaveLength(1)
    expect(ask('note_write', { text: 'a' }).ok).toBe(false)
    app.setAi({ aiWrite: true })
    expect(ask('note_write', { text: 'a' }).ok).toBe(true)
    expect(host.sent('ai.register')).toHaveLength(1)
    app.setAi({ aiRead: false })
    expect(app.state.settings).toMatchObject({ aiRead: false, aiWrite: false, aiDelete: false })
    expect(host.sent('ai.register').at(-1)?.data).toEqual({ on: false })
  })

  test('after a restart it listens again without registering again', async () => {
    const { host } = await started(AI)
    expect(host.sent('ai.listen').map((c) => c.data)).toEqual([{ on: true }])
    expect(host.sent('ai.register')).toHaveLength(0)
  })

  test('undo brings back exactly what the user wrote, even after several Claude edits', async () => {
    const { app, ask, clock } = await started(AI)
    app.notes.add('Film', 'benim\n- [ ] metnim')
    const id = app.state.cards.items[0].id
    const view = render(NotesModule, { app, size: 'm', layout: 'full' })
    for (const text of ['claude 1', 'claude 2']) {
      clock.now += MIN
      expect(ask('note_write', { id, version: ask('note_read', { id }).json.version, text }).ok).toBe(true)
    }
    flushSync()
    expect(view.getByText('Claude düzenledi')).toBeTruthy()
    await fireEvent.click(view.getByText('Geri al'))
    expect(app.state.cards.items[0]).toMatchObject({ title: 'Film', text: 'benim\n- [ ] metnim' })
    expect(view.queryByText('Claude düzenledi')).toBeNull()
    expect(app.history.of(id).map((v) => v.text)).toEqual(['claude 2', 'claude 1', 'benim\n- [ ] metnim'])
  })

  test('a note being typed is refused, then accepted once the user stops', async () => {
    const { app, ask, clock } = await started(AI)
    app.notes.add('Film', 'metin')
    const id = app.state.cards.items[0].id
    app.notes.open(id)
    app.notes.update(id, { text: 'metin yaz' })
    const { version } = ask('note_read', { id }).json
    expect(ask('note_write', { id, version, text: 'claude' })).toMatchObject({ ok: false, text: expect.stringContaining('yazıyor') })
    expect(ask('note_delete', { id }).ok).toBe(false)
    expect(app.state.cards.items[0].text).toBe('metin yaz')
    clock.now += 2 * MIN
    expect(ask('note_write', { id, version, text: 'claude' }).ok).toBe(true)
  })

  test('at most 60 changes a minute; reading is free', async () => {
    const { app, ask, clock } = await started(AI)
    for (let i = 0; i < 60; i++) expect(ask('task_write', { text: `iş ${i}` }).ok).toBe(true)
    expect(ask('task_write', { text: 'fazla' })).toMatchObject({ ok: false, text: expect.stringContaining('60') })
    expect(app.state.cards.items).toHaveLength(60)
    expect(ask('tasks_list').ok).toBe(true)
    clock.now += MIN
    expect(ask('task_write', { text: 'sonra' }).ok).toBe(true)
  })

  test('deleting an open note closes it and lands in the trash', async () => {
    const { app, ask } = await started(AI)
    app.notes.add('Film', 'metin')
    const id = app.state.cards.items[0].id
    app.notes.open(id)
    const view = render(NoteEditor, { app })
    expect(ask('note_delete', { id }).ok).toBe(true)
    flushSync()
    expect(view.queryByRole('dialog')).toBeNull()
    app.notes.close()
    expect(app.trash.items().map((c) => c.id)).toEqual([id])
  })

  test('tasks are handed to Claude on the board and marked when done', async () => {
    const { app, ask } = await started(AI)
    app.cards.add('Slaytı kısalt', 'today')
    const view = render(CardsModule, { app, size: 'm', layout: 'full' })
    await fireEvent.click(view.getByLabelText("Claude'a ver"))
    expect(view.getByText("Claude'da")).toBeTruthy()
    const [task] = ask('tasks_list', { only_mine: true }).json.tasks
    ask('task_write', { id: task.id, column: 'done' })
    flushSync()
    expect(view.getByText('Claude yaptı')).toBeTruthy()
  })

  test('the give button is hidden while Claude is off', async () => {
    const { app } = await started()
    app.cards.add('İş', 'today')
    expect(render(CardsModule, { app, size: 'm', layout: 'full' }).queryByLabelText("Claude'a ver")).toBeNull()
  })
})

describe('eski haller ve cop kutusu', () => {
  test('typing in one go is one old state', async () => {
    const { app, clock } = await started()
    app.notes.add('Not', 'ilk')
    const id = app.state.cards.items[0].id
    clock.now += 60 * MIN
    for (const text of ['ilk a', 'ilk ab', 'ilk abc']) {
      clock.now += 1000
      app.notes.update(id, { text })
    }
    app.notes.update(id, { color: 'ok' })
    expect(app.history.of(id).map((v) => v.text)).toEqual(['ilk'])
    clock.now += 6 * MIN
    app.notes.update(id, { text: 'yeni oturum' })
    expect(app.history.of(id).map((v) => v.text)).toEqual(['ilk abc', 'ilk'])
    app.history.restore(id, app.history.of(id)[1])
    expect(app.state.cards.items[0].text).toBe('ilk')
    expect(app.history.of(id)[0].text).toBe('yeni oturum')
  })

  test('delete offers undo; an emptied note keeps its last text in the trash', async () => {
    const { app, clock } = await started()
    app.notes.add('Not', 'değerli metin')
    const id = app.state.cards.items[0].id
    const view = render(Panel, { app })
    app.cards.remove(id)
    flushSync()
    await fireEvent.click(view.getByText('Geri al'))
    expect(app.trash.items()).toHaveLength(0)
    expect(app.state.cards.items[0].text).toBe('değerli metin')
    clock.now += 10 * MIN
    app.notes.open(id)
    app.notes.update(id, { title: '' })
    app.notes.update(id, { text: '' })
    app.notes.close()
    expect(app.trash.items()[0]).toMatchObject({ title: 'Not', text: 'değerli metin' })
    app.notes.create()
    app.notes.close()
    expect(app.state.cards.items).toHaveLength(1)
  })

  test('trash is managed in settings and saved', async () => {
    const { host, app } = await started()
    app.notes.add('Bir', '')
    app.cards.add('İki', 'today')
    for (const c of [...app.state.cards.items]) app.cards.remove(c.id)
    const view = render(SettingsView, { app })
    await fireEvent.click(view.getByText('Göster (2)'))
    await fireEvent.click(view.getAllByText('Geri al')[0])
    expect(app.trash.items()).toHaveLength(1)
    await fireEvent.click(view.getByText('Çöpü boşalt'))
    expect(app.trash.items()).toHaveLength(1)
    await fireEvent.click(view.getByText('Evet, sil'))
    expect(app.state.cards.items).toHaveLength(1)
    await flush()
    const saved = JSON.parse((host.sent('store.save').findLast((c) => c.data.key === 'cards')!.data as { json: string }).json)
    expect(saved.items).toHaveLength(1)
    expect(saved.items[0].updatedAt).toBe(T0)
  })

  test('data from 1.4.7 opens unchanged', async () => {
    const items = [
      { id: 'n', title: 'Not', text: 'metin\niki', color: 'warn', column: null, createdAt: 5, doneAt: null, archived: false, pinnedAt: 9 },
      { id: 't', title: '', text: 'iş', color: 'ok', column: 'next', createdAt: 6, doneAt: null, archived: false, due: '2026-12-31', repeatId: 'r' },
    ]
    const { app } = await started({}, { cards: { version: 1, items } })
    expect(JSON.parse(JSON.stringify(app.state.cards.items))).toEqual(items)
  })
})

describe('maddeli notlar', () => {
  test('items are ticked on the wall and in the open note', async () => {
    const { app } = await started()
    app.notes.add('Stand', '- [ ] Sticker\n- [x] Kablo')
    const id = app.state.cards.items[0].id
    const wall = render(NotesModule, { app, size: 'm', layout: 'full' })
    expect(wall.getByText('1/2')).toBeTruthy()
    await fireEvent.click(wall.getByRole('checkbox', { name: 'Sticker' }))
    expect(app.state.cards.items[0].text).toBe('- [x] Sticker\n- [x] Kablo')
    expect(app.state.openNote).toBeNull()
    wall.unmount()

    app.notes.open(id)
    const open = render(NoteEditor, { app })
    const items = () => open.getAllByLabelText('Madde yazısı') as HTMLTextAreaElement[]
    expect(items().map((t) => t.value)).toEqual(['Sticker', 'Kablo'])
    await fireEvent.click(open.getByRole('checkbox', { name: 'Kablo' }))
    await fireEvent.click(open.getByText('+ Madde ekle'))
    await tick()
    expect(document.activeElement).toBe(items()[2])
    await fireEvent.input(items()[2], { target: { value: 'Masa örtüsü' } })
    expect(app.state.cards.items[0].text).toBe('- [x] Sticker\n- [ ] Kablo\n- [ ] Masa örtüsü')
    // Kapaninca yazilmamis madde kalmaz.
    await fireEvent.click(open.getByText('+ Madde ekle'))
    app.notes.close()
    expect(app.state.cards.items[0].text).toBe('- [x] Sticker\n- [ ] Kablo\n- [ ] Masa örtüsü')
  })

  test('a plain note becomes items, line by line, and never shows the raw marks', async () => {
    const { app } = await started()
    app.notes.add('Alışveriş', 'liste\nsüt')
    app.notes.open(app.state.cards.items[0].id)
    const text = () => app.state.cards.items[0].text
    const view = render(NoteEditor, { app })
    const fields = () => [...view.container.querySelectorAll('textarea')]
    const key = async (key: string, at?: number) => {
      const el = document.activeElement as HTMLTextAreaElement
      if (at !== undefined) el.setSelectionRange(at, at)
      await fireEvent.keyDown(el, { key })
      await tick()
    }
    fields()[0].focus()
    fields()[0].setSelectionRange(9, 9)
    await fireEvent.click(view.getByText('Madde yap'))
    await tick()
    expect(fields().map((f) => f.value)).toEqual(['liste', 'süt'])
    expect(text()).toBe('liste\n- [ ] süt')

    await key('Enter')
    expect(document.activeElement).toBe(fields()[2])
    await fireEvent.input(fields()[2], { target: { value: 'ekmek' } })
    await key('Enter', 5)
    await key('Enter')
    expect(text()).toBe('liste\n- [ ] süt\n- [ ] ekmek\n')
    expect(fields().map((f) => f.value)).toEqual(['liste', 'süt', 'ekmek', ''])

    await key('Backspace', 0)
    expect(document.activeElement).toBe(fields()[2])
    await key('ArrowUp')
    expect(document.activeElement).toBe(fields()[1])
    await fireEvent.click(view.getByText('Düz yazı yap'))
    await tick()
    expect(text()).toBe('liste\nsüt\n- [ ] ekmek')
    expect(fields().some((f) => f.value.includes('- ['))).toBe(false)
  })
})

describe('kullanim karti', () => {
  const w = (usedPercentage: number) => ({ usedPercentage, resetsAt: T0 / 1000 + 3600 })
  const anti: AntigravityUsage = {
    installed: true,
    groups: [
      { name: 'Gemini', fiveHour: w(0), sevenDay: w(14) },
      { name: 'Claude ve GPT', fiveHour: w(3), sevenDay: w(41) },
    ],
    receivedAt: T0,
    error: null,
  }
  const wants = (host: Awaited<ReturnType<typeof started>>['host']) => {
    const d = host.sent('monitor.set').at(-1)!.data
    return [d.claudeUsage, d.antigravity]
  }

  test('without Antigravity it stays the Claude card', async () => {
    const { host, app } = await started()
    host.emit('claude.usage', { fiveHour: w(34), sevenDay: w(52), receivedAt: T0 })
    host.emit('antigravity.usage', { installed: false, groups: [], receivedAt: 0, error: null })
    const view = render(UsageModule, { app, size: 'l', layout: 'full' })
    expect(view.getByText('Claude kullanımı')).toBeTruthy()
    expect(view.queryByRole('group')).toBeNull()
    expect(wants(host)).toEqual([true, false])
  })

  test('L shows both, M the chosen one, and only what is shown is polled', async () => {
    const { host, app } = await started()
    host.emit('claude.usage', { fiveHour: w(34), sevenDay: w(52), receivedAt: T0 })
    host.emit('antigravity.usage', anti)
    expect(wants(host)).toEqual([true, false])
    const profile = app.state.profiles!.items.find((p) => p.id === app.state.profiles!.activeId)!
    app.updateProfile(profile.id, { layout: 'full', modules: profile.modules.map((m) => (m.id === 'claude' ? { ...m, size: 'l' as const } : m)) })
    expect(wants(host)).toEqual([true, true])
    const large = render(UsageModule, { app, size: 'l', layout: 'full' })
    for (const t of ['%34', '%52', '%14', '%41', 'Gemini', 'Claude ve GPT']) expect(large.getByText(t)).toBeTruthy()
    expect(large.getByText('İkisi').getAttribute('aria-pressed')).toBe('true')
    await fireEvent.click(large.getByRole('button', { name: 'Antigravity' }))
    expect(large.queryByText('%34')).toBeNull()
    expect(large.getByText(/, %86 kaldı$/)).toBeTruthy()
    expect(wants(host)).toEqual([false, true])
    large.unmount()
    const medium = render(UsageModule, { app, size: 'm', layout: 'full' })
    expect(medium.queryByText('İkisi')).toBeNull()
    await fireEvent.click(medium.getByRole('button', { name: 'Claude' }))
    expect(medium.getByText('%34')).toBeTruthy()
  })

  test('S shows the fullest group and switches on tap; closed Antigravity keeps the last value', async () => {
    const { host, app } = await started({ usageSource: 'antigravity' })
    host.emit('claude.usage', { fiveHour: w(34), sevenDay: w(52), receivedAt: T0 })
    host.emit('antigravity.usage', { ...anti, error: 'closed', receivedAt: T0 - 45 * MIN })
    const small = render(UsageModule, { app, size: 's', layout: 'full' })
    expect(small.getByText('Claude ve GPT')).toBeTruthy()
    await fireEvent.click(small.getByRole('button'))
    expect(small.getByText('hafta %52')).toBeTruthy()
    app.updateSettings({ usageSource: 'antigravity' })
    small.unmount()
    expect(render(UsageModule, { app, size: 'm', layout: 'full' }).getByText('Antigravity kapalı. Son güncelleme 45 dk önce')).toBeTruthy()
  })
})

describe('yenilikler', () => {
  const state = (current: string, next: string | null = null, notes: string | null = null) => ({ status: next ? ('ready' as const) : ('idle' as const), current, next, notes })

  // Numara YENILIKLER.md'den: deneme kurulumlari en yeni bolumu baska numarayla derler.
  const latest = NEWS[0].version

  test('shows once after an update and remembers it', async () => {
    const { host, app } = await started({ seenVersion: '' })
    host.emit('update.state', state(latest))
    expect(app.state.news?.items).toEqual(NEWS)
    expect(app.state.news?.items[0].version).toBe(latest)
    const view = render(NewsView, { app })
    expect(view.getByText(NEWS[0].items[0].title)).toBeTruthy()
    const shown = view.getAllByRole('heading', { level: 3 }).map((h) => /\d+\.\d+\.\d+/.exec(h.textContent)?.[0])
    expect(shown).toEqual(NEWS.map((n) => n.version))
    expect(shown.at(-1)).toBe('1.0.0')
    await fireEvent.click(view.getByText('Tamam'))
    expect(app.state.settings.seenVersion).toBe(latest)
    host.emit('update.state', state(latest))
    expect(app.state.news).toBeNull()
  })

  test('a fresh install sees nothing', async () => {
    const { host, app } = await started({ seenVersion: '', firstRunDone: false })
    host.emit('update.state', state(latest))
    expect(app.state.news).toBeNull()
    expect(app.state.settings.seenVersion).toBe(latest)
  })

  test('the coming version is read from the package before installing', async () => {
    const { host, app } = await started()
    const view = render(Panel, { app })
    host.emit('update.state', state('1.5.0', '1.6.0', '## 1.6.0 (1 Şubat 2027)\n- **Telefon:** geldi'))
    flushSync()
    await fireEvent.click(view.getByText('Neler geliyor?'))
    expect(app.state.news).toEqual({ title: 'Neler geliyor?', items: [{ version: '1.6.0', date: '1 Şubat 2027', items: [{ title: 'Telefon', text: 'geldi' }] }, ...NEWS] })
  })
})

test('uygulama 1.5 bilesenleriyle acilir', async () => {
  vi.spyOn(console, 'debug').mockImplementation(() => {})
  expect(render(App).container).toBeTruthy()
})
