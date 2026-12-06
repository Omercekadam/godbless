import { fireEvent, render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, describe, expect, test } from 'vitest'
import { fakeHost, flush } from '../../test/fakeHost'
import BackgroundEditor from '../../components/BackgroundEditor.svelte'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

let app: AppState | null = null
const root = document.documentElement

afterEach(() => {
  app?.destroy()
  app = null
  root.removeAttribute('style')
  root.removeAttribute('data-skeleton')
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
