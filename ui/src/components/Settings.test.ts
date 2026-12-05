import { fireEvent, render } from '@testing-library/svelte'
import { afterEach, describe, expect, test } from 'vitest'
import { fakeHost, flush } from '../test/fakeHost'
import { createPersist } from '../lib/settings/persist'
import { createAppState, type AppState } from '../lib/state/app.svelte'
import FirstRun from './FirstRun.svelte'
import Panel from './Panel.svelte'
import Settings from './Settings.svelte'

let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
})

async function setup(stored: Record<string, unknown> = {}) {
  const host = fakeHost(stored)
  app = createAppState(host.bridge, createPersist(host.bridge, 0))
  await app.start()
  await flush()
  return { host, app }
}

describe('settings', () => {
  test('invalid exception lines are not sent', async () => {
    const { host, app } = await setup()
    const { getByLabelText } = render(Settings, { app })
    const area = getByLabelText('Oyun sayılmayacak uygulamalar') as HTMLTextAreaElement

    await fireEvent.input(area, { target: { value: 'cs2\nC:\\x.exe' } })
    await fireEvent.change(area)

    expect(host.sent('game.setExceptions').at(-1)?.data).toEqual({ processes: ['cs2'] })
    expect(app.state.settings.gameExceptions).toEqual(['cs2'])
  })

  test('focusing a text field requests keyboard and blur releases it', async () => {
    const { host, app } = await setup()
    const { getByLabelText } = render(Settings, { app })
    const input = getByLabelText('Anahtar kelimeler')

    await fireEvent.focus(input)
    await fireEvent.blur(input)
    // Birakma, etkinlesme artigi blur'lari ayiklamak icin kisa bir sure sonra karar verir.
    await new Promise((resolve) => setTimeout(resolve, 200))

    expect(host.sent('shell.keyboard').map((m) => m.data.want)).toEqual([true, false])
  })

  test('profiles stop at 20 so the tray menu keeps updating (M16)', async () => {
    const { host, app } = await setup()
    for (let i = 0; i < 30; i++) app.addProfile()

    expect(app.state.profiles!.items).toHaveLength(20)
    expect(host.sent('tray.setProfiles').at(-1)?.data.items).toHaveLength(20)
    const { queryByText, container } = render(Settings, { app })
    expect(queryByText('Profil ekle')).toBeNull()
    expect(container.textContent).toContain('En fazla 20 profil')
  })

  test('last profile cannot be deleted', async () => {
    const { app } = await setup()
    app.deleteProfile('oyun')
    app.deleteProfile('calisma')

    expect(app.state.profiles!.items).toHaveLength(1)
  })

  test('fix button opens notification settings', async () => {
    const { host, app } = await setup()
    host.emit('notifications.access', { status: 'denied' })
    const { getByText } = render(Settings, { app })

    await fireEvent.click(getByText('Çöz'))

    expect(host.sent('system.openNotificationSettings')).toHaveLength(1)
  })

  test('invalid hotkey is not sent', async () => {
    const { host, app } = await setup()
    const before = host.sent('hotkeys.set').length
    const { getByLabelText, getByText } = render(Settings, { app })
    const input = getByLabelText('Gizli mod kısayolu') as HTMLInputElement

    await fireEvent.input(input, { target: { value: 'Shift+H' } })
    await fireEvent.change(input)

    expect(host.sent('hotkeys.set')).toHaveLength(before)
    expect(getByText('Geçersiz kısayol')).toBeTruthy()
  })
})

describe('first run', () => {
  test('first run asks keywords once', async () => {
    const { app } = await setup()
    const { getByLabelText, getByText } = render(FirstRun, { app })

    await fireEvent.input(getByLabelText('Anahtar kelimeler'), { target: { value: 'Ömer, @Ömer' } })
    await fireEvent.click(getByText('Bitir'))

    expect(app.state.settings.keywords).toEqual(['Ömer', '@Ömer'])
    expect(app.state.settings.firstRunDone).toBe(true)
  })

  test('autostart is written only after first run is finished', async () => {
    const { host, app } = await setup()
    const { getByText } = render(FirstRun, { app })

    expect(host.sent('autostart.set')).toHaveLength(0)
    await fireEvent.click(getByText('Bitir'))

    expect(host.sent('autostart.set').at(-1)?.data).toEqual({ enabled: true })
  })
})

describe('edit mode', () => {
  test('edit mode is unavailable in game mode', async () => {
    const { host, app } = await setup()
    const view = render(Panel, { app })
    expect(view.queryByLabelText('Düzenle')).toBeTruthy()

    host.emit('perf.mode', { mode: 'game' })
    await flush()

    expect(view.queryByLabelText('Düzenle')).toBeNull()
  })

  test('module size cycles s, m, l and is saved to the active profile', async () => {
    const { app } = await setup()
    app.cycleModuleSize('media')
    const active = () => app.state.profiles!.items.find((p) => p.id === app.state.profiles!.activeId)!

    expect(active().modules.find((m) => m.id === 'media')?.size).toBe('m')
    app.cycleModuleSize('media')
    app.cycleModuleSize('media')
    expect(active().modules.find((m) => m.id === 'media')?.size).toBe('s')
  })
})
