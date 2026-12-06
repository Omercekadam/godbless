import { fireEvent, render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, describe, expect, test } from 'vitest'
import { fakeHost, flush } from '../test/fakeHost'
import { createPersist } from '../lib/settings/persist'
import { createAppState, type AppState } from '../lib/state/app.svelte'
import CardsModule from './CardsModule.svelte'
import NotificationsModule from './NotificationsModule.svelte'
import Panel from './Panel.svelte'
import SystemModule from './SystemModule.svelte'
import TimerModule from './TimerModule.svelte'

const T0 = Date.parse('2026-12-06T10:00:00Z')
let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
})

async function setup() {
  const host = fakeHost()
  app = createAppState(host.bridge, createPersist(host.bridge, 0), () => T0)
  await app.start()
  await flush()
  return { host, app }
}

describe('faz 2 components', () => {
  test('panel shows who uses the microphone', async () => {
    const { host, app } = await setup()
    const { getByText } = render(Panel, { app })

    host.emit('privacy.inUse', { microphone: ['Discord'], webcam: [] })
    flushSync()

    expect(getByText('Mikrofon · Discord')).toBeTruthy()
  })

  test('cards are not shown in the strip layout', async () => {
    const { app } = await setup()
    app.state.cards = { version: 1, items: [{ id: 'a', title: '', text: 'not', color: 'plain', column: 'today', createdAt: 0, doneAt: null, archived: false }] }

    const strip = render(CardsModule, { app, size: 'l', layout: 'strip' })
    expect(strip.queryByText('not')).toBeNull()
    strip.unmount()

    const full = render(CardsModule, { app, size: 'l', layout: 'full' })
    expect(full.getByText('not')).toBeTruthy()
    await fireEvent.click(full.getByLabelText('Bitti olarak işaretle'))
    expect(app.state.cards.items[0].column).toBe('done')
  })

  test('claude row hides the project name in hidden mode', async () => {
    const { host, app } = await setup()
    host.emit('claude.sessions', { items: [{ id: 'x', project: 'gizli-proje', status: 'waiting', since: T0 - 5 * 60_000 }] })

    const view = render(NotificationsModule, { app, size: 'l', layout: 'full' })
    const row = () => view.container.querySelector('.claude-text')?.textContent?.replace(/\s+/g, ' ').trim()
    expect(row()).toBe('gizli-proje · izin bekliyor · 5 dk')

    app.toggleHidden()
    flushSync()
    expect(row()).toBe('izin bekliyor · 5 dk')
  })

  test('system module marks threshold breaches with text, not only color', async () => {
    const { host, app } = await setup()
    const view = render(SystemModule, { app, size: 'm', layout: 'full' })

    host.emit('system.stats', { cpu: 20, ramUsedMb: 30_000, ramTotalMb: 32_000, gpu: { load: 50, tempC: 85, vramUsedMb: 1024, vramTotalMb: 12_288 }, uptimeSec: 3600, top: [{ name: 'cs2', cpu: 40 }] })
    flushSync()

    expect(view.getByText(/94%/).textContent).toContain('▲')
    expect(view.getByText('cs2')).toBeTruthy()
  })

  test('timer starts from a preset', async () => {
    const { app } = await setup()
    const view = render(TimerModule, { app, size: 'm', layout: 'full' })

    await fireEvent.click(view.getByText('10 dk'))

    expect(app.state.timer.status).toBe('running')
    expect(view.getByText('10:00')).toBeTruthy()
  })
})
