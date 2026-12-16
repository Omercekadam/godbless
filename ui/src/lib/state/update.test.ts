import { fireEvent, render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, describe, expect, test } from 'vitest'
import { fakeHost, flush } from '../../test/fakeHost'
import Panel from '../../components/Panel.svelte'
import SettingsView from '../../components/Settings.svelte'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
})

async function started(settings: object = {}) {
  const host = fakeHost({ settings: { firstRunDone: true, ...settings } })
  app = createAppState(host.bridge, createPersist(host.bridge, 0))
  await app.start()
  await flush()
  return { host, app }
}

const READY = { status: 'ready' as const, current: '1.1.0', next: '1.2.0' }

describe('guncelleme', () => {
  test('start_tells_core_whether_to_update_automatically', async () => {
    expect((await started()).host.sent('update.setAuto').map((c) => c.data)).toEqual([{ on: true }])
    app?.destroy()
    expect((await started({ autoUpdate: false })).host.sent('update.setAuto').map((c) => c.data)).toEqual([{ on: false }])
  })

  test('button_shows_only_when_ready_and_applies_on_click', async () => {
    const { host, app } = await started()
    const view = render(Panel, { app })
    host.emit('update.state', { status: 'downloading', current: '1.1.0', next: null })
    flushSync()
    expect(view.queryByText('Güncelleme hazır')).toBeNull()
    host.emit('update.state', READY)
    flushSync()
    const button = view.getByText('Güncelleme hazır')
    expect(button.getAttribute('title')).toBe('1.2.0 kurulacak, panel birkaç saniye kapanır')
    expect(host.sent('update.apply')).toHaveLength(0)
    await fireEvent.click(button)
    expect(host.sent('update.apply').map((c) => c.data)).toEqual([{}])
  })

  test('button_is_hidden_in_game_mode', async () => {
    const { host, app } = await started()
    const view = render(Panel, { app })
    host.emit('update.state', READY)
    host.emit('perf.mode', { mode: 'game' })
    flushSync()
    expect(view.queryByText('Güncelleme hazır')).toBeNull()
  })

  test('settings_show_version_and_toggle_auto', async () => {
    const { host, app } = await started()
    const view = render(SettingsView, { app })
    host.emit('update.state', { status: 'idle', current: '1.1.0', next: null })
    flushSync()
    expect(view.getByText('godbless 1.1.0')).toBeTruthy()
    expect(view.queryByText('Güncel')).toBeNull()
    host.emit('update.state', { status: 'current', current: '1.1.0', next: null })
    flushSync()
    expect(view.getByText('Güncel')).toBeTruthy()
    await fireEvent.click(view.getByText('Şimdi denetle'))
    expect(host.sent('update.check').map((c) => c.data)).toEqual([{}])
    await fireEvent.click(view.getByLabelText('Otomatik güncelle'))
    expect(host.sent('update.setAuto').at(-1)?.data).toEqual({ on: false })
    expect(app.state.settings.autoUpdate).toBe(false)
    host.emit('update.state', { status: 'failed', current: '1.1.0', next: null })
    flushSync()
    expect(view.getByText('Denetlenemedi')).toBeTruthy()
  })

  test('copy_without_installer_explains_itself', async () => {
    const { host, app } = await started()
    const view = render(SettingsView, { app })
    host.emit('update.state', { status: 'unsupported', current: '1.1.0', next: null })
    flushSync()
    expect(view.getByText('Bu kopya kurulumla yüklenmemiş, kendiliğinden güncellenmez.')).toBeTruthy()
    expect(view.queryByText('Şimdi denetle')).toBeNull()
  })
})