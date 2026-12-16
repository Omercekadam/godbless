import { fireEvent, render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, describe, expect, test, vi } from 'vitest'
import { fakeHost, flush } from '../../test/fakeHost'
import BackgroundEditor from '../../components/BackgroundEditor.svelte'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

// jsdom'da canvas yok: bulanik kopya uretimi taklit edilir.
const render_ = vi.hoisted(() => ({ calls: [] as { clarity: number; done: (url: string | null) => void }[] }))
vi.mock('../theme/glass', async (original) => ({
  ...(await original<typeof import('../theme/glass')>()),
  renderGlass: (_image: string, clarity: number) => new Promise((done) => render_.calls.push({ clarity, done })),
}))

let app: AppState | null = null
const root = document.documentElement

afterEach(() => {
  app?.destroy()
  app = null
  root.removeAttribute('style')
  root.removeAttribute('data-skeleton')
  render_.calls = []
})

async function started() {
  const host = fakeHost({})
  app = createAppState(host.bridge, createPersist(host.bridge, 0))
  await app.start()
  await flush()
  return { host, app }
}

const BG = { image: 'data:image/jpeg;base64,AAAA', blurred: 'data:image/jpeg;base64,BBBB', luminance: 0.4 }

describe('ozel arka plan ve cam tema', () => {
  test('background_event_sets_css_variables', async () => {
    const { host } = await started()
    host.emit('theme.background', BG)
    flushSync()
    expect(root.style.getPropertyValue('--bg-image')).toContain('AAAA')
    expect(root.style.getPropertyValue('--bg-blur')).toContain('BBBB')
    expect(root.style.getPropertyValue('--bg-dim')).toBe('0.35')
    // body kendi zeminiyle arka plani ortmesin
    expect(root.classList.contains('has-bg')).toBe(true)
  })

  test('hiding_background_removes_variables', async () => {
    const { host, app } = await started()
    host.emit('theme.background', BG)
    app.setBackground({ backgroundOn: false })
    flushSync()
    expect(root.style.getPropertyValue('--bg-image')).toBe('')
    expect(root.classList.contains('has-bg')).toBe(false)
    app.setBackground({ backgroundOn: true, backgroundDim: 50 })
    flushSync()
    expect(root.style.getPropertyValue('--bg-dim')).toBe('0.5')
  })

  test('cam_cards_fall_back_without_background', async () => {
    const { host, app } = await started()
    app.setSkeleton('cam')
    host.emit('theme.background', BG)
    host.emit('theme.background', { image: null, blurred: null, luminance: 0 })
    flushSync()
    expect(root.dataset.skeleton).toBe('cam')
    expect(root.style.getPropertyValue('--bg-blur')).toBe('')
    expect(root.style.getPropertyValue('--bg-image')).toBe('')
  })

  const wait = () => new Promise((r) => setTimeout(r, 170))

  test('last_clarity_wins_over_slow_older_render', async () => {
    const { host, app } = await started()
    app.setSkeleton('cam')
    host.emit('theme.background', BG)
    app.setBackground({ glassClarity: 40 })
    app.setBackground({ glassClarity: 50 })
    await wait()
    expect(render_.calls.map((c) => c.clarity)).toEqual([50])
    app.setBackground({ glassClarity: 80 })
    await wait()
    render_.calls[1].done('data:image/jpeg;base64,YENI')
    render_.calls[0].done('data:image/jpeg;base64,ESKI')
    await flush()
    expect(root.style.getPropertyValue('--bg-blur')).toContain('YENI')
    expect(app.state.settings.glassClarity).toBe(80)
  })

  test('failed_render_keeps_core_copy_and_removal_clears', async () => {
    const { host, app } = await started()
    app.setSkeleton('cam')
    app.setBackground({ glassClarity: 60 })
    host.emit('theme.background', BG)
    await wait()
    render_.calls[0].done(null)
    await flush()
    expect(root.style.getPropertyValue('--bg-blur')).toContain('BBBB')
    host.emit('theme.background', { image: null, blurred: null, luminance: 0 })
    await wait()
    for (const v of ['--bg-blur', '--glass-film', '--glass-shadow']) expect(root.style.getPropertyValue(v)).toBe('')
  })

  test('full_clarity_uses_the_image_and_other_themes_ignore_it', async () => {
    const { host, app } = await started()
    app.setSkeleton('cam')
    app.setBackground({ glassClarity: 100 })
    host.emit('theme.background', BG)
    await wait()
    expect(root.style.getPropertyValue('--bg-blur')).toContain('AAAA')
    app.setSkeleton('carplay')
    expect(root.style.getPropertyValue('--bg-blur')).toContain('BBBB')
    expect(root.style.getPropertyValue('--glass-film')).toBe('')
    expect(render_.calls).toHaveLength(0)
  })

  test('clarity_slider_only_for_cam_with_background', async () => {
    const { host, app } = await started()
    const view = render(BackgroundEditor, { app })
    host.emit('theme.background', BG)
    flushSync()
    expect(view.queryByLabelText('Cam saydamlığı')).toBeNull()
    app.setSkeleton('cam')
    flushSync()
    await fireEvent.input(view.getByLabelText('Cam saydamlığı'), { target: { value: '70' } })
    expect(app.state.settings.glassClarity).toBe(70)
  })

  test('pick_button_sends_argumentless_command', async () => {
    const { host, app } = await started()
    const view = render(BackgroundEditor, { app })
    await fireEvent.click(view.getByText('Arka plan görseli seç…'))
    expect(host.sent('theme.pickBackground').at(-1)?.data).toEqual({})
    expect(view.queryByText('Kaldır')).toBeNull()
    host.emit('theme.background', BG)
    flushSync()
    await fireEvent.click(view.getByText('Kaldır'))
    expect(host.sent('theme.clearBackground')).toHaveLength(1)
  })
})
