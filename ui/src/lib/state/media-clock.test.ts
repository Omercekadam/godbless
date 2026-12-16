import { render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, expect, test, vi } from 'vitest'
import { fakeHost, flush } from '../../test/fakeHost'
import LyricsModule from '../../components/LyricsModule.svelte'
import MediaModule from '../../components/MediaModule.svelte'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

let app: AppState | null = null
afterEach(() => {
  vi.restoreAllMocks()
  app?.destroy()
  app = null
})

// Yavas bilgisayarda saat her okumada ilerler: efekt kendi yazdigini geri okursa sonsuz donguye girerdi.
test.each([MediaModule, LyricsModule])('local_clock_does_not_retrigger_itself', async (Module) => {
  const host = fakeHost({ settings: { firstRunDone: true, modulesVersion: 6 } })
  app = createAppState(host.bridge, createPersist(host.bridge, 0))
  await app.start()
  await flush()
  let now = 1_800_000_000_000
  vi.spyOn(Date, 'now').mockImplementation(() => now++)
  render(Module, { app, size: 'm', layout: 'full' })
  host.emit('media.state', { sessionId: 's', app: 'Spotify', title: 'a', artist: 'b', status: 'playing', positionMs: 1000, durationMs: 9000, isCurrent: true })
  expect(() => flushSync()).not.toThrow()
})
