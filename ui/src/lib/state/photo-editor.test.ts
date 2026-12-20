import { fireEvent, render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, expect, test } from 'vitest'
import { fakeHost, flush } from '../../test/fakeHost'
import NotesModule from '../../components/NotesModule.svelte'
import PhotoModule from '../../components/PhotoModule.svelte'
import { notesInOrder, sanitizeCards } from '../cards/cards'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

const [A, B, C, D] = ['a', 'b', 'c', 'd'].map((c) => c.repeat(24))
let app: AppState | null = null
afterEach(() => {
  app?.destroy()
  app = null
})

async function opened(ids = [A, B, C], settings: object = {}) {
  const host = fakeHost({ settings: { firstRunDone: true, modulesVersion: 7, ...settings } })
  const a = (app = createAppState(host.bridge, createPersist(host.bridge, 0)))
  await a.start()
  await flush()
  const view = render(PhotoModule, { app: a, size: 'm', layout: 'full' })
  host.emit('photos.list', { ids })
  flushSync()
  await fireEvent.click(view.getByLabelText('Fotoğrafları düzenle'))
  return { host, app: a, view }
}
const order = (host: ReturnType<typeof fakeHost>) => host.sent('photos.thumb').map((m) => (m.data as { id: string }).id)

test('editor_shows_previews_count_and_forgets_previews_when_closed', async () => {
  const { host, app, view } = await opened()
  expect(view.getByText('3 / 100')).toBeTruthy()
  expect(order(host)).toEqual([A, B, C])
  host.emit('photos.thumb', { id: B, dataUrl: 'data:image/jpeg;base64,BB' })
  flushSync()
  expect(view.getByLabelText('2. fotoğrafı kartta göster').querySelector('img')?.getAttribute('src')).toContain('BB')
  await fireEvent.keyDown(window, { key: 'Escape' })
  expect(view.queryByRole('dialog')).toBeNull()
  expect(app.state.photoThumbs).toEqual({})
  // Kapandiktan sonra gelen onizleme bellekte birikmez.
  host.emit('photos.thumb', { id: C, dataUrl: 'data:image/jpeg;base64,CC' })
  expect(app.state.photoThumbs).toEqual({})
})

test('order_changes_by_button_and_drag_and_new_photos_go_last', async () => {
  const { host, app, view } = await opened()
  await fireEvent.click(view.getByLabelText('1. fotoğrafı arkaya al'))
  expect(app.state.settings.photoOrder).toEqual([B, A, C])
  // jsdom'da kutu 0 genislikte: clientX 1 sag yari (arkasina), -1 sol yari (onune).
  const tile = (n: number) => view.getByLabelText(`${n}. fotoğrafı kartta göster`).closest('li')!
  await fireEvent.dragStart(tile(3))
  await fireEvent(tile(1), new MouseEvent('dragover', { clientX: -1, bubbles: true, cancelable: true }))
  await fireEvent.drop(tile(1))
  expect(app.state.settings.photoOrder).toEqual([C, B, A])
  host.emit('photos.list', { ids: [A, B, C, D] })
  flushSync()
  expect(view.getByText('4 / 100')).toBeTruthy()
  await fireEvent.click(view.getByLabelText('4. fotoğrafı kartta göster'))
  expect(app.state.settings.photoId).toBe(D)
})

test('removing_asks_once_and_the_card_moves_to_the_next_photo', async () => {
  const { host, app, view } = await opened([A, B, C], { photoId: B, photoOrder: [C, B, A] })
  const button = view.getByLabelText('2. fotoğrafı kaldır')
  await fireEvent.click(button)
  expect(host.sent('photos.remove')).toHaveLength(0)
  await fireEvent.click(button)
  expect(host.sent('photos.remove').map((m) => m.data)).toEqual([{ id: B }])
  expect(app.state.settings.photoId).toBe(A)
  expect(app.state.settings.photoOrder).toEqual([C, A])
})

test('escape_closes_only_the_framing_window_first', async () => {
  const { host, app, view } = await opened()
  await fireEvent.click(view.getByLabelText('2. fotoğrafı konumla'))
  expect(app.state.photos.framing).toEqual([B])
  expect(app.state.settings.photoId).toBe(B)
  expect(host.sent('photos.get').at(-1)!.data).toEqual({ id: B })
  await fireEvent.keyDown(window, { key: 'Escape' })
  expect(view.getByLabelText('Fotoğrafları düzenle', { selector: '[role=dialog]' })).toBeTruthy()
})

test('pinned_note_stands_first_and_survives_a_restart', async () => {
  const host = fakeHost({ settings: { firstRunDone: true, modulesVersion: 7 } })
  const a = (app = createAppState(host.bridge, createPersist(host.bridge, 0)))
  await a.start()
  await flush()
  for (const t of ['bir', 'iki', 'üç']) a.notes.add(t, '')
  const view = render(NotesModule, { app: a, size: 'm', layout: 'full' })
  const titles = () => [...view.container.querySelectorAll('.title')].map((e) => e.textContent)
  expect(titles()).toEqual(['üç', 'iki', 'bir'])
  await fireEvent.click(view.getByLabelText('bir notunu sabitle'))
  expect(titles()).toEqual(['bir', 'üç', 'iki'])
  a.notes.add('dört', '')
  flushSync()
  expect(titles()).toEqual(['bir', 'dört', 'üç', 'iki'])
  expect(notesInOrder(sanitizeCards(JSON.parse(JSON.stringify(a.state.cards)))).map((n) => n.title)).toEqual(['bir', 'dört', 'üç', 'iki'])
  await fireEvent.click(view.getByLabelText('bir notunu sabitle'))
  expect(titles()).toEqual(['dört', 'üç', 'iki', 'bir'])
})
