import { fireEvent, render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, describe, expect, test } from 'vitest'
import { fakeHost, flush } from '../../test/fakeHost'
import AudioModule from '../../components/AudioModule.svelte'
import ShortcutsEditor from '../../components/ShortcutsEditor.svelte'
import ShortcutsModule from '../../components/ShortcutsModule.svelte'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
})

async function started(stored: Parameters<typeof fakeHost>[0] = {}) {
  const host = fakeHost(stored)
  app = createAppState(host.bridge, createPersist(host.bridge, 0))
  await app.start()
  await flush()
  return { host, app }
}

const audio = {
  outputs: [
    { id: 'h', name: 'Kulaklık', isDefault: true },
    { id: 'm', name: 'Monitör', isDefault: false },
  ],
  output: { id: 'h', name: 'Kulaklık', volume: 0.5, muted: false },
  input: { id: 'mic', name: 'Mikrofon', volume: 0.8, muted: true },
  apps: [{ id: '42', name: 'Discord', volume: 1, muted: false }],
}

describe('faz 3', () => {
  test('audio is subscribed only while the module is visible', async () => {
    const { host, app } = await started()
    expect(host.sent('audio.subscribe').at(-1)?.data).toEqual({ on: true })

    app.toggleModule('audio')
    expect(host.sent('audio.subscribe').at(-1)?.data).toEqual({ on: false })
  })

  test('audio module switches device, mutes and sets app volume', async () => {
    const { host, app } = await started()
    host.emit('audio.state', audio)
    const view = render(AudioModule, { app, size: 'm', layout: 'full' })

    await fireEvent.change(view.getByLabelText('Çıkış cihazı'), { target: { value: 'm' } })
    expect(host.sent('audio.setDefault').at(-1)?.data).toEqual({ deviceId: 'm' })

    await fireEvent.click(view.getByLabelText('Mikrofon aç'))
    expect(host.sent('audio.setMute').at(-1)?.data).toEqual({ target: 'input', appId: null, muted: false })

    await fireEvent.change(view.getByLabelText('Discord sesi'), { target: { value: '30' } })
    expect(host.sent('audio.setVolume').at(-1)?.data).toEqual({ target: 'app', appId: '42', volume: 0.3 })
  })

  test('strip shows microphone state as text', async () => {
    const { host, app } = await started()
    host.emit('audio.state', audio)
    const view = render(AudioModule, { app, size: 's', layout: 'strip' })
    flushSync()
    expect(view.getByText('Mikrofon kapalı')).toBeTruthy()
    // Seritte de kaydiricilar var.
    await fireEvent.change(view.getByLabelText('Çıkış sesi'), { target: { value: '55' } })
    expect(host.sent('audio.setVolume').at(-1)?.data).toEqual({ target: 'output', appId: null, volume: 0.55 })
    await fireEvent.change(view.getByLabelText('Discord sesi'), { target: { value: '20' } })
    expect(host.sent('audio.setVolume').at(-1)?.data).toEqual({ target: 'app', appId: '42', volume: 0.2 })
    expect(view.getByLabelText('Mikrofon sesi')).toBeTruthy()
  })

  test('shortcut buttons run by id only', async () => {
    const { host, app } = await started()
    host.emit('shortcuts.list', { items: [{ id: 'k1', name: 'Spotify', kind: 'app', detail: 'Spotify.exe' }] })
    const view = render(ShortcutsModule, { app, size: 'm', layout: 'full' })
    flushSync()

    await fireEvent.click(view.getByText('Spotify'))
    expect(host.sent('shortcuts.run').at(-1)?.data).toEqual({ id: 'k1' })
  })

  test('site form adds https and rejects other schemes', async () => {
    const { host, app } = await started()
    const view = render(ShortcutsEditor, { app })

    await fireEvent.input(view.getByLabelText('Site adresi'), { target: { value: 'github.com' } })
    await fireEvent.submit(view.getByLabelText('Site adresi').closest('form')!)
    expect(host.sent('shortcuts.addSite').at(-1)?.data).toEqual({ name: '', url: 'https://github.com' })

    await fireEvent.input(view.getByLabelText('Site adresi'), { target: { value: 'file:///C:/x' } })
    await fireEvent.submit(view.getByLabelText('Site adresi').closest('form')!)
    expect(host.sent('shortcuts.addSite')).toHaveLength(1)
    expect(view.getByText(/Geçerli bir web adresi/)).toBeTruthy()
  })

  test('picker buttons ask the core to open the Windows dialog', async () => {
    const { host, app } = await started()
    const view = render(ShortcutsEditor, { app })

    await fireEvent.click(view.getByText('Klasör ekle…'))
    expect(host.sent('shortcuts.pick').at(-1)?.data).toEqual({ kind: 'folder' })
  })
  test('start menu picker sends only the token of the chosen app', async () => {
    const { host, app } = await started()
    const view = render(ShortcutsEditor, { app })

    await fireEvent.click(view.getByText('Başlat menüsünden ekle…'))
    expect(host.sent('shortcuts.startApps')).toHaveLength(1)
    host.emit('shortcuts.startApps', { items: [{ token: 's0', name: 'Claude' }, { token: 's1', name: 'Unity Hub' }] })
    flushSync()
    await fireEvent.input(view.getByLabelText('Uygulama ara'), { target: { value: 'unity' } })
    expect(view.queryByText('Claude')).toBeNull()
    await fireEvent.click(view.getByText('Unity Hub'))
    expect(host.sent('shortcuts.addStartApp').at(-1)?.data).toEqual({ token: 's1' })
  })

  test('group builder sends name and member ids', async () => {
    const { host, app } = await started()
    host.emit('shortcuts.list', {
      items: [
        { id: 'k1', name: 'Unity Hub', kind: 'startApp', detail: '' },
        { id: 'k2', name: 'GitHub', kind: 'site', detail: 'github.com' },
        { id: 'k3', name: 'Eski grup', kind: 'group', detail: 'a + b' },
      ],
    })
    const view = render(ShortcutsEditor, { app })
    flushSync()

    await fireEvent.click(view.getByText('Grup oluştur…'))
    expect(view.getAllByRole('checkbox')).toHaveLength(2)
    await fireEvent.input(view.getByLabelText('Grup adı'), { target: { value: 'Beach Game' } })
    await fireEvent.click(view.getAllByRole('checkbox')[1])
    await fireEvent.click(view.getAllByRole('checkbox')[0])
    await fireEvent.click(view.getByText('Grubu kaydet'))
    expect(host.sent('shortcuts.addGroup').at(-1)?.data).toEqual({ name: 'Beach Game', ids: ['k2', 'k1'] })
  })
  test('custom_icon_wins_over_app_logo', async () => {
    const { host, app } = await started()
    app.setSkeleton('carplay')
    host.emit('shortcuts.list', {
      items: [
        { id: 'k1', name: 'Claude', kind: 'startApp', detail: '', icon: 'data:image/png;base64,OZEL' },
        { id: 'k2', name: 'Spotify', kind: 'startApp', detail: '', icon: null },
        { id: 'k3', name: 'YouTube', kind: 'site', detail: 'youtube.com', icon: null },
      ],
    })
    host.emit('app.icon', { aumid: 'shortcut:k1', dataUrl: 'data:image/png;base64,LOGO1' })
    host.emit('app.icon', { aumid: 'shortcut:k2', dataUrl: 'data:image/png;base64,LOGO2' })
    const view = render(ShortcutsModule, { app, size: 'm', layout: 'full' })
    flushSync()

    const imgs = view.container.querySelectorAll('img')
    expect(Array.from(imgs).map((i) => i.getAttribute('src'))).toEqual(['data:image/png;base64,OZEL', 'data:image/png;base64,LOGO2'])
    expect(view.container.querySelectorAll('.key.tile')).toHaveLength(3)
  })

  test('icon_buttons_send_id_only', async () => {
    const { host, app } = await started()
    host.emit('shortcuts.list', {
      items: [
        { id: 'k1', name: 'YouTube', kind: 'site', detail: 'youtube.com', icon: 'data:image/png;base64,X' },
        { id: 'k2', name: 'GitHub', kind: 'site', detail: 'github.com', icon: null },
      ],
    })
    const view = render(ShortcutsEditor, { app })
    flushSync()

    await fireEvent.click(view.getAllByText('Simge…')[1])
    expect(host.sent('shortcuts.pickIcon').at(-1)?.data).toEqual({ id: 'k2' })
    expect(view.getAllByText('Simgeyi kaldır')).toHaveLength(1)
    await fireEvent.click(view.getByText('Simgeyi kaldır'))
    expect(host.sent('shortcuts.clearIcon').at(-1)?.data).toEqual({ id: 'k1' })
  })
})
