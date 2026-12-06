import { render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, describe, expect, test, vi } from 'vitest'
import LyricsHalo from '../../components/LyricsHalo.svelte'
import { fakeHost, flush } from '../../test/fakeHost'
import { withDefaults } from '../settings/settings'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
  vi.restoreAllMocks()
})

async function started() {
  const host = fakeHost()
  app = createAppState(host.bridge, createPersist(host.bridge, 0), () => Date.now())
  await app.start()
  await flush()
  return { host, app }
}

const song = { sessionId: 'Spotify.exe', app: 'Spotify', title: 'Parça', artist: 'Biri', durationMs: 200_000, positionMs: 0, isCurrent: true }

describe('lyrics halo', () => {
  test('subscribes while the lyrics module is shown and the setting is on', async () => {
    const { host, app } = await started()
    expect(host.sent('beat.subscribe').at(-1)!.data).toEqual({ on: true })
    app.updateSettings({ lyricsGlow: false })
    await flush()
    expect(host.sent('beat.subscribe').at(-1)!.data).toEqual({ on: false })
    app.updateSettings({ lyricsGlow: true })
    await flush()
    expect(host.sent('beat.subscribe').at(-1)!.data).toEqual({ on: true })
    app.toggleModule('lyrics')
    await flush()
    expect(host.sent('beat.subscribe').at(-1)!.data).toEqual({ on: false })
  })

  test('each beat fires exactly one pulse on the glow layer', async () => {
    const { host, app } = await started()
    host.emit('media.state', { ...song, status: 'playing' })
    const view = render(LyricsHalo, { app, compact: false })
    flushSync()
    const glow = view.container.querySelector('.glow') as HTMLElement
    const spy = vi.spyOn(glow, 'animate')
    host.emit('media.beat', { strength: 0.8 })
    flushSync()
    expect(spy).toHaveBeenCalledTimes(1)
    host.emit('media.level', { level: 0.5 })
    flushSync()
    expect(spy).toHaveBeenCalledTimes(1)
    // Gercek vuruslar en az 250 ms arayla gelir (dedektorun bekleme suresi): her biri ayri cizimde.
    host.emit('media.beat', { strength: 0.2 })
    flushSync()
    host.emit('media.beat', { strength: 1 })
    flushSync()
    expect(spy).toHaveBeenCalledTimes(3)
  })

  test('louder level raises the base opacity', async () => {
    const { host, app } = await started()
    host.emit('media.state', { ...song, status: 'playing' })
    const view = render(LyricsHalo, { app, compact: false })
    const glow = () => Number((view.container.querySelector('.glow') as HTMLElement).style.opacity)
    host.emit('media.level', { level: 0.1 })
    flushSync()
    const quiet = glow()
    host.emit('media.level', { level: 0.9 })
    flushSync()
    expect(glow()).toBeGreaterThan(quiet)
  })

  test('unavailable source breathes only while playing', async () => {
    const { host, app } = await started()
    host.emit('media.state', { ...song, status: 'playing' })
    const view = render(LyricsHalo, { app, compact: true })
    const glow = () => view.container.querySelector('.glow')!
    host.emit('media.beatSource', { status: 'unavailable' })
    flushSync()
    expect(glow().classList.contains('breathe')).toBe(true)
    host.emit('media.beatSource', { status: 'listening' })
    flushSync()
    expect(glow().classList.contains('breathe')).toBe(false)
    host.emit('media.beatSource', { status: 'unavailable' })
    host.emit('media.state', { ...song, status: 'paused' })
    flushSync()
    expect(glow().classList.contains('breathe')).toBe(false)
  })

  test('setting off renders nothing', async () => {
    const { app } = await started()
    app.updateSettings({ lyricsGlow: false })
    const view = render(LyricsHalo, { app, compact: false })
    flushSync()
    expect(view.container.querySelector('.halo')).toBeNull()
  })

  test('missing lyricsGlow in saved settings defaults to on', () => {
    expect(withDefaults({}).lyricsGlow).toBe(true)
    expect(withDefaults({ lyricsGlow: false }).lyricsGlow).toBe(false)
  })
})
