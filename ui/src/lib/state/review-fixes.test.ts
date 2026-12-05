import { afterEach, describe, expect, test } from 'vitest'
import { fakeHost, flush, MAIN } from '../../test/fakeHost'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

// Final butun-dal incelemesi bulgulari (I1, I2, I4).
let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
  document.documentElement.className = ''
})

async function started(stored: Record<string, unknown> = {}) {
  const host = fakeHost(stored)
  app = createAppState(host.bridge, createPersist(host.bridge, 0))
  await app.start()
  await flush()
  return { host, app }
}

describe('auto-switch pause (I1)', () => {
  test('game.state does not switch profile while auto-switch is paused', async () => {
    const { host, app } = await started()
    host.emit('auto.paused', { paused: true })
    const perfBefore = host.sent('perf.setMode').length

    host.emit('game.state', { active: true, process: 'cs2' })
    await flush()

    expect(app.state.profiles!.activeId).toBe('calisma')
    expect(host.sent('perf.setMode')).toHaveLength(perfBefore)
  })

  test('pausing during an automatic game switch returns to the previous profile', async () => {
    const { host, app } = await started()
    host.emit('game.state', { active: true, process: 'cs2' })
    await flush()
    expect(app.state.profiles!.activeId).toBe('oyun')

    host.emit('auto.paused', { paused: true })
    await flush()

    expect(app.state.profiles!.activeId).toBe('calisma')
    expect(host.sent('perf.setMode').at(-1)?.data).toEqual({ mode: 'normal' })
  })

  test('resuming while the game still runs applies the game profile', async () => {
    const { host, app } = await started()
    host.emit('auto.paused', { paused: true })
    host.emit('game.state', { active: true, process: 'cs2' })
    await flush()

    host.emit('auto.paused', { paused: false })
    await flush()

    expect(app.state.profiles!.activeId).toBe('oyun')
  })
})

describe('screen-missing rescue (I2)', () => {
  test('tray settings while the panel is hidden for a missing screen opens it on the primary screen', async () => {
    const { host, app } = await started()
    host.emit('display.changed', { screens: [MAIN] })
    host.emit('shell.status', { visible: false, reason: 'screen-missing' })

    host.emit('tray.action', { action: 'settings', id: null })
    await flush()

    expect(app.state.view).toBe('settings')
    expect(host.sent('shell.apply').at(-1)?.data).toEqual({ screenId: 'ana', layout: 'full', edge: 'right', width: 400 })
    // Kurtarma kalici degildir: profil degismez.
    expect(app.state.profiles!.items.find((p) => p.id === 'calisma')?.screenId).toBe('yan')
  })

  test('closing settings after a rescue applies the profile again', async () => {
    const { host, app } = await started()
    host.emit('display.changed', { screens: [MAIN] })
    host.emit('shell.status', { visible: false, reason: 'screen-missing' })
    host.emit('tray.action', { action: 'settings', id: null })
    await flush()

    app.closeSettings()

    expect(app.state.view).toBe('panel')
    expect(host.sent('shell.apply').at(-1)?.data).toMatchObject({ screenId: 'yan' })
  })

  test('editing a profile during a rescue keeps the panel visible until a present screen is chosen', async () => {
    const { host, app } = await started()
    host.emit('display.changed', { screens: [MAIN] })
    host.emit('shell.status', { visible: false, reason: 'screen-missing' })
    host.emit('tray.action', { action: 'settings', id: null })
    await flush()

    app.updateProfile('calisma', { width: 420 })
    expect(host.sent('shell.apply').at(-1)?.data).toMatchObject({ screenId: 'ana', layout: 'full' })

    app.updateProfile('calisma', { screenId: 'ana' })
    expect(host.sent('shell.apply').at(-1)?.data).toEqual({ screenId: 'ana', layout: 'full', edge: 'right', width: 420 })
  })
})

describe('hidden mode across a UI reload (I4)', () => {
  test('hidden mode survives a reload within the same launch', async () => {
    const first = await started()
    first.app.toggleHidden()
    first.app.destroy()
    app = null

    const { host, app: reloaded } = await started()

    expect(reloaded.state.hidden).toBe(true)
    expect(host.sent('tray.setHidden').at(-1)?.data).toEqual({ on: true })
  })
})
