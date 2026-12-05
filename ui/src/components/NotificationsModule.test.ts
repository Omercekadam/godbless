import { fireEvent, render } from '@testing-library/svelte'
import { afterEach, describe, expect, test } from 'vitest'
import { fakeHost, flush, notification } from '../test/fakeHost'
import { cardKey } from '../lib/notifications/board'
import { createPersist } from '../lib/settings/persist'
import { createAppState, type AppState } from '../lib/state/app.svelte'
import NotificationsModule from './NotificationsModule.svelte'

const T0 = Date.parse('2026-10-26T14:00:00Z')
let app: AppState | null = null

afterEach(() => {
  app?.destroy()
  app = null
})

async function setup(cards: { title: string; at: number; app?: string }[]) {
  const host = fakeHost()
  app = createAppState(host.bridge, createPersist(host.bridge, 0), () => T0 + 60_000)
  await app.start()
  await flush()
  host.emit('notifications.tick', {
    added: cards.map((c, i) => notification(i + 1, c.title, `mesaj ${i}`, c.at, c.app)),
    removed: [],
  })
  return { host, app }
}

describe('NotificationsModule', () => {
  test('click sends app.focus and dismisses the card', async () => {
    const { host, app } = await setup([{ title: 'Ahmet', at: T0 }])
    const { getByText, queryByText } = render(NotificationsModule, { app, size: 'l', layout: 'full' })

    await fireEvent.click(getByText('Ahmet'))

    expect(host.sent('app.focus').at(-1)?.data).toEqual({ aumid: '5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App' })
    expect(queryByText('Ahmet')).toBeNull()
  })

  test('strip view caps normal cards but never important ones', async () => {
    const titles = Array.from({ length: 13 }, (_, i) => `Kişi ${i}`)
    const { app } = await setup(titles.map((t, i) => ({ title: t, at: T0 + i * 1000 })))
    for (const t of titles.slice(0, 3)) app.setPriority(cardKey('WhatsApp', t), 'important')

    const { container } = render(NotificationsModule, { app, size: 's', layout: 'strip' })

    expect(container.querySelectorAll('[data-card]')).toHaveLength(5)
    expect(container.textContent).toContain('+8 daha')
  })

  test('silent summary line text', async () => {
    const { app } = await setup([
      { title: 'A', at: T0 },
      { title: 'B', at: T0 },
      { title: 'C', at: T0 },
    ])
    for (const t of ['A', 'B', 'C']) app.setPriority(cardKey('WhatsApp', t), 'silent')

    const { container } = render(NotificationsModule, { app, size: 'l', layout: 'full' })

    expect(container.textContent).toContain('Sessiz: 3 sohbet · 3 mesaj')
  })

  test('empty board shows a calm empty line', async () => {
    const { app } = await setup([])
    const { container } = render(NotificationsModule, { app, size: 'l', layout: 'full' })

    expect(container.textContent).toContain('Bekleyen bir şey yok')
  })

  test('close button removes the card without focusing the app', async () => {
    const { host, app } = await setup([{ title: 'Ahmet', at: T0 }])
    const { getByRole, queryByText } = render(NotificationsModule, { app, size: 'l', layout: 'full' })

    await fireEvent.click(getByRole('button', { name: 'Ahmet kartını kapat' }))

    expect(queryByText('Ahmet')).toBeNull()
    expect(host.sent('app.focus')).toHaveLength(0)
  })

  test.each([
    ['denied', 'Bildirim erişimi kapalı'],
    ['unspecified', 'Bildirim erişimi henüz verilmedi'],
  ] as const)('access %s shows a warning with a fix button instead of the empty line (M9)', async (status, text) => {
    const { host, app } = await setup([])
    host.emit('notifications.access', { status })
    const { container, getByText } = render(NotificationsModule, { app, size: 'l', layout: 'full' })

    expect(container.textContent).toContain(text)
    expect(container.textContent).not.toContain('Bekleyen bir şey yok')
    await fireEvent.click(getByText('Çöz'))
    expect(host.sent('system.openNotificationSettings')).toHaveLength(1)
  })

  test('no warning before the core reports access', async () => {
    const { container } = render(NotificationsModule, { app: (await setup([])).app, size: 'l', layout: 'full' })

    expect(container.textContent).not.toContain('erişimi')
    expect(container.textContent).toContain('Bekleyen bir şey yok')
  })
})
