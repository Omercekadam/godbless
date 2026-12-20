import { fireEvent, render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, describe, expect, test, vi } from 'vitest'
import { fakeHost, flush } from '../../test/fakeHost'
import PhotoModule from '../../components/PhotoModule.svelte'
import { activeProfile } from '../profiles/profiles'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

let app: AppState | null = null
afterEach(() => {
  vi.useRealTimers()
  app?.destroy()
  app = null
})

const A = 'a'.repeat(24)
const B = 'b'.repeat(24)

const profiles = (modules: string[]) => {
  const base = { layout: 'full', screenId: 'yan', edge: 'right', width: 400, modules: modules.map((id) => ({ id, size: 'm' })) }
  return {
    activeId: 'a',
    gameProfileId: 'b',
    previousId: null,
    items: [
      { ...base, id: 'a', name: 'A', perfMode: 'normal' },
      { ...base, id: 'b', name: 'B', perfMode: 'game' },
    ],
  }
}

async function started(stored: object = {}) {
  const host = fakeHost({ settings: { firstRunDone: true, modulesVersion: 7 }, ...stored })
  app = createAppState(host.bridge, createPersist(host.bridge, 0))
  await app.start()
  await flush()
  return { host, app }
}
const sent = (host: ReturnType<typeof fakeHost>) => host.sent('spectrum.subscribe').map((m) => m.data.on)

describe('ses spektrumu', () => {
  test('audio_is_requested_only_while_visible_and_not_in_game_mode', async () => {
    const { host, app } = await started({ profiles: profiles(['spectrum', 'clock']) })
    expect(sent(host)).toEqual([true])
    app.toggleGameMode()
    expect(sent(host)).toEqual([true, false])
    app.toggleGameMode()
    app.toggleModule('spectrum')
    expect(sent(host)).toEqual([true, false, true, false])
  })

  // Arayuz mod degisiminde yeniden kurulur; cekirdek onceki arayuzun istegini hatirliyor olabilir.
  test('starting_without_it_tells_the_core_to_stop', async () => {
    const { host } = await started({ profiles: profiles(['clock']) })
    expect(sent(host)).toEqual([false])
  })

  test('upgraded_profiles_get_it_next_to_the_board_once', async () => {
    const old = await started({ settings: { firstRunDone: true, modulesVersion: 5 }, profiles: profiles(['cards', 'shortcuts']) })
    const ids = activeProfile(old.app.state.profiles!).modules.map((m) => m.id)
    expect(ids).toEqual(['cards', 'spectrum', 'shortcuts', 'habits', 'calendar'])
  })
})

describe('fotograf', () => {
  test('only_the_shown_photo_is_loaded_and_next_asks_for_the_other', async () => {
    const { host, app } = await started()
    const view = render(PhotoModule, { app, size: 'm', layout: 'full' })
    expect(view.getByText('Fotoğraf ekle…')).toBeTruthy()
    host.emit('photos.list', { ids: [A, B] })
    flushSync()
    expect(host.sent('photos.get').map((m) => m.data.id)).toEqual([A])
    host.emit('photos.data', { id: A, dataUrl: 'data:image/jpeg;base64,AA' })
    flushSync()
    expect(view.container.querySelector('img')?.getAttribute('src')).toContain('AA')
    await fireEvent.click(view.getByLabelText('Sonraki fotoğraf'))
    expect(host.sent('photos.get').map((m) => m.data.id)).toEqual([A, B])
    // Gec gelen eski gorsel yenisinin yerine gecmez.
    host.emit('photos.data', { id: B, dataUrl: 'data:image/jpeg;base64,BB' })
    host.emit('photos.data', { id: A, dataUrl: 'data:image/jpeg;base64,AA' })
    flushSync()
    expect([...view.container.querySelectorAll('img')].map((i) => i.getAttribute('src')!.slice(-2))).toEqual(['AA', 'BB']) // eskisi gecis bitene kadar altta
    await fireEvent.animationEnd(view.container.querySelectorAll('.layer')[1])
    expect(view.container.querySelectorAll('img')).toHaveLength(1)
  })

  test('photos_change_by_themselves_and_stay_when_fixed', async () => {
    const { host, app } = await started({ settings: { firstRunDone: true, modulesVersion: 7, photoMinutes: 1 } })
    vi.useFakeTimers()
    render(PhotoModule, { app, size: 'm', layout: 'full' })
    host.emit('photos.list', { ids: [A, B] })
    flushSync()
    vi.advanceTimersByTime(60_000)
    flushSync()
    expect(app.state.settings.photoId).toBe(B)
    app.updateSettings({ photoMinutes: 0 })
    flushSync()
    vi.advanceTimersByTime(600_000)
    expect(app.state.settings.photoId).toBe(B)
  })

  test('removing_the_last_photo_shows_the_add_button', async () => {
    const { host, app } = await started()
    const view = render(PhotoModule, { app, size: 'm', layout: 'full' })
    host.emit('photos.list', { ids: [A] })
    flushSync()
    app.photos.remove(A)
    expect(host.sent('photos.remove').map((m) => m.data.id)).toEqual([A])
    host.emit('photos.list', { ids: [] })
    flushSync()
    expect(view.getByText('Fotoğraf ekle…')).toBeTruthy()
    expect(app.state.photos.shown).toBeNull()
  })
})
