import { fireEvent, render } from '@testing-library/svelte'
import { describe, expect, test, vi } from 'vitest'
import { cardKey, type Card } from '../lib/notifications/board'
import NotificationCard from './NotificationCard.svelte'

const T0 = Date.parse('2026-10-26T14:00:00Z')

function card(opts: Partial<Card> = {}): Card {
  return {
    key: cardKey('WhatsApp', 'Ali'),
    app: 'WhatsApp',
    aumid: 'wa!App',
    conversation: 'Ali',
    lastSender: 'Ali',
    lastText: 'merhaba',
    isGroup: false,
    count: 4,
    firstAt: T0,
    lastAt: T0,
    ids: [1, 2, 3, 4],
    mentioned: false,
    ...opts,
  }
}

const base = { now: T0 + 12 * 60_000, level: 'fresh' as const, priority: 'normal' as const, hidden: false, onOpen: () => {}, onMenu: () => {}, onDismiss: () => {} }

describe('NotificationCard', () => {
  test('message text is rendered as plain text', () => {
    const { container, getByText } = render(NotificationCard, { ...base, card: card({ lastText: '<img src=x onerror=alert(1)>' }) })

    expect(getByText('<img src=x onerror=alert(1)>')).toBeTruthy()
    expect(container.querySelector('img')).toBeNull()
  })

  test('hidden mode masks previews but keeps names and counts', () => {
    const { container } = render(NotificationCard, { ...base, hidden: true, card: card({ lastText: 'gizli içerik' }) })

    expect(container.textContent).toContain('Ali')
    expect(container.textContent).toContain('· 4')
    expect(container.textContent).toContain('•••')
    expect(container.textContent).not.toContain('gizli içerik')
  })

  test('group preview shows sender and waiting time', () => {
    const { container } = render(NotificationCard, {
      ...base,
      level: 'waiting',
      card: card({ conversation: 'Grup X', isGroup: true, lastSender: 'Ayşe', lastText: 'selam' }),
    })

    expect(container.textContent).toContain('Ayşe: selam')
    expect(container.textContent).toContain('12 dk')
  })

  test('click and context menu call handlers with the card key', async () => {
    const onOpen = vi.fn()
    const onMenu = vi.fn()
    const { container } = render(NotificationCard, { ...base, card: card(), onOpen, onMenu })
    const open = container.querySelector('button.open')!

    await fireEvent.click(open)
    await fireEvent.contextMenu(open)

    expect(onOpen).toHaveBeenCalledWith(cardKey('WhatsApp', 'Ali'))
    expect(onMenu).toHaveBeenCalled()
  })

  test('close button dismisses without opening the app (spec 6.6, inceleme M13)', async () => {
    const onOpen = vi.fn()
    const onDismiss = vi.fn()
    const { getByRole } = render(NotificationCard, { ...base, card: card(), onOpen, onDismiss })

    await fireEvent.click(getByRole('button', { name: 'Ali kartını kapat' }))

    expect(onDismiss).toHaveBeenCalledWith(cardKey('WhatsApp', 'Ali'))
    expect(onOpen).not.toHaveBeenCalled()
  })
})
