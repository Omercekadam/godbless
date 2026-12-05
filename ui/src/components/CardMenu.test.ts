import { fireEvent, render } from '@testing-library/svelte'
import { afterEach, describe, expect, test, vi } from 'vitest'
import { fakeHost, flush } from '../test/fakeHost'
import { createPersist } from '../lib/settings/persist'
import { createAppState, type AppState } from '../lib/state/app.svelte'
import CardMenu from './CardMenu.svelte'

let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
  vi.restoreAllMocks()
})

async function setup() {
  const host = fakeHost()
  app = createAppState(host.bridge, createPersist(host.bridge, 0), () => Date.parse('2026-10-26T14:00:00Z'))
  await app.start()
  await flush()
  return { host, app }
}

describe('CardMenu', () => {
  test('menu opened near the bottom-right edge stays on screen (M7)', async () => {
    const { app } = await setup()
    vi.spyOn(HTMLElement.prototype, 'getBoundingClientRect').mockReturnValue({ width: 180, height: 300 } as DOMRect)
    const { getByRole } = render(CardMenu, {
      app,
      cardKey: 'k',
      x: window.innerWidth - 10,
      y: window.innerHeight - 10,
      onClose: () => {},
    })
    await flush()

    const menu = getByRole('menu')
    expect(menu.style.left).toBe(`${window.innerWidth - 184}px`)
    expect(menu.style.top).toBe(`${window.innerHeight - 304}px`)
  })

  test('pressing the custom time field asks for the keyboard', async () => {
    const { host, app } = await setup()
    const { getByText, getByLabelText } = render(CardMenu, { app, cardKey: 'k', x: 10, y: 10, onClose: () => {} })

    await fireEvent.click(getByText('Özel saat…'))
    await fireEvent.pointerDown(getByLabelText('Özel saat'))

    expect(host.sent('shell.keyboard').at(-1)?.data).toEqual({ want: true })
  })
})
