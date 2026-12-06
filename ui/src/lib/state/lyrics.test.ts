import { render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, describe, expect, test, vi } from 'vitest'
import LyricsModule from '../../components/LyricsModule.svelte'
import { fakeHost, flush } from '../../test/fakeHost'
import { activeProfile, addLyricsModule, defaultProfiles, type ProfilesState } from '../profiles/profiles'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
  vi.useRealTimers()
})

async function started() {
  const host = fakeHost()
  app = createAppState(host.bridge, createPersist(host.bridge, 0), () => Date.now())
  await app.start()
  await flush()
  return { host, app }
}

const song = { sessionId: 'Spotify.exe', app: 'Spotify', title: 'Parça', artist: 'Biri', durationMs: 200_000, isCurrent: true }
const lines = [
  { t: 1000, text: 'birinci satır' },
  { t: 3000, text: '' },
  { t: 4000, text: 'üçüncü satır' },
]

describe('lyrics module', () => {
  test('default profiles subscribe; lines follow the playback position', async () => {
    const { host, app } = await started()
    expect(host.sent('lyrics.subscribe').at(-1)!.data).toEqual({ on: true })

    vi.useFakeTimers({ now: Date.parse('2026-12-06T20:00:00Z') })
    host.emit('media.state', { ...song, status: 'playing', positionMs: 0 })
    host.emit('media.lyrics', { title: 'Parça', artist: 'Biri', status: 'ok', lines, plain: null })
    const view = render(LyricsModule, { app, size: 's', layout: 'strip' })
    flushSync()
    expect(view.container.textContent).toContain('♪')

    vi.advanceTimersByTime(1100)
    flushSync()
    expect(view.getByText('birinci satır')).toBeTruthy()
    vi.advanceTimersByTime(2000)
    flushSync()
    expect(view.container.querySelector('.one:last-child')!.textContent!.trim()).toBe('♪') // bos satir ara
    vi.advanceTimersByTime(1000)
    flushSync()
    expect(view.getByText('üçüncü satır')).toBeTruthy()
  })

  test('paused playback does not advance; full layout highlights the current line', async () => {
    const { host, app } = await started()
    vi.useFakeTimers({ now: Date.parse('2026-12-06T20:00:00Z') })
    host.emit('media.state', { ...song, status: 'paused', positionMs: 1500 })
    host.emit('media.lyrics', { title: 'Parça', artist: 'Biri', status: 'ok', lines, plain: null })
    const view = render(LyricsModule, { app, size: 's', layout: 'full' })
    flushSync()
    vi.advanceTimersByTime(10_000)
    flushSync()
    expect(view.container.querySelector('li.now')!.textContent!.trim()).toBe('birinci satır')
    expect(view.container.querySelectorAll('li.past')).toHaveLength(0)
    expect(view.container.textContent).not.toContain('LRCLIB')
  })

  test('status messages and other songs', async () => {
    const { host, app } = await started()
    const view = render(LyricsModule, { app, size: 'm', layout: 'strip' })
    flushSync()
    expect(view.getByText('Çalan bir şey yok')).toBeTruthy()

    host.emit('media.state', { ...song, status: 'playing', positionMs: 0 })
    flushSync()
    expect(view.getByText('Sözler aranıyor…')).toBeTruthy()

    // Baska parcanin sozu gosterilmez.
    host.emit('media.lyrics', { title: 'Başka', artist: 'Biri', status: 'ok', lines, plain: null })
    flushSync()
    expect(view.getByText('Sözler aranıyor…')).toBeTruthy()

    host.emit('media.lyrics', { title: 'Parça', artist: 'Biri', status: 'none', lines: null, plain: null })
    flushSync()
    expect(view.getByText('Bu şarkının senkron sözü bulunamadı')).toBeTruthy()

    host.emit('media.lyrics', { title: 'Parça', artist: 'Biri', status: 'plain', lines: null, plain: '<b>düz</b>' })
    flushSync()
    expect(view.getByText('Bu şarkıda yalnızca senkronsuz söz var')).toBeTruthy()
    expect(view.container.querySelector('b')).toBeNull()
  })

  test('removing the module unsubscribes', async () => {
    const { host, app } = await started()
    expect(activeProfile(app.state.profiles!).modules.some((m) => m.id === 'lyrics')).toBe(true)
    app.toggleModule('lyrics')
    await flush()
    expect(host.sent('lyrics.subscribe').at(-1)!.data).toEqual({ on: false })
  })
})

describe('lyrics migration', () => {
  test('inserted right after media once, sized by layout, keeping the column', () => {
    const base = defaultProfiles([])
    const stripped: ProfilesState = {
      ...base,
      items: base.items.map((p) => ({
        ...p,
        modules: p.modules.filter((m) => m.id !== 'lyrics').map((m) => (m.id === 'media' ? { ...m, col: 1 } : m)),
      })),
    }
    const once = addLyricsModule(stripped)
    for (const p of once.items) {
      const at = p.modules.findIndex((m) => m.id === 'media')
      expect(p.modules[at + 1]).toEqual({ id: 'lyrics', size: p.layout === 'full' ? 'm' : 's', col: 1 })
    }
    expect(addLyricsModule(once)).toEqual(once)

    const noMedia: ProfilesState = { ...stripped, items: stripped.items.map((p) => ({ ...p, modules: p.modules.filter((m) => m.id !== 'media') })) }
    expect(addLyricsModule(noMedia)).toEqual(noMedia)
  })
})
