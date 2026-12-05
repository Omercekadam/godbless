import { describe, expect, test } from 'vitest'
import type { RawNotification } from '../bridge/types'
import fixtures from './fixtures/bildirimler.json'
import { appKind, parseNotification, stripBidi } from './parse'

const BIDI = /[‎‏‪-‮⁦-⁩]/

function raw(aumid: string, app: string, texts: string[]): RawNotification {
  return { id: 1, aumid, app, template: 'ToastGeneric', texts, createdAt: '2026-10-26T14:00:00+03:00' }
}

describe('parseNotification', () => {
  test.each(fixtures.ornekler)('$ad matches its beklenen', (ornek) => {
    const parsed = parseNotification(raw(ornek.aumid, ornek.uygulama, ornek.metinler))
    const b = ornek.beklenen as {
      sohbet: string
      gonderen: string
      metin: string
      grup: boolean
      yanit?: boolean
      etiket?: string
    }

    expect(parsed.conversation).toBe(b.sohbet)
    expect(parsed.sender).toBe(b.gonderen)
    expect(parsed.text).toBe(b.metin)
    expect(parsed.isGroup).toBe(b.grup)
    expect(parsed.isReply).toBe(b.yanit ?? false)
    if (b.etiket) expect(parsed.mentions).toContain(b.etiket)
  })

  test('outputs contain no bidi control characters', () => {
    for (const ornek of fixtures.ornekler) {
      const p = parseNotification(raw(ornek.aumid, ornek.uygulama, ornek.metinler))
      for (const value of [p.conversation, p.sender, p.text, ...p.mentions]) expect(value).not.toMatch(BIDI)
    }
  })

  test('english reply prefix is recognized', () => {
    const p = parseNotification(raw(fixtures.ornekler[0].aumid, 'WhatsApp', ['Group X', 'replied to you: Person B‎: hi']))

    expect(p).toMatchObject({ conversation: 'Group X', sender: 'Person B', text: 'hi', isGroup: true, isReply: true })
  })

  test('empty texts fall back to app name', () => {
    const p = parseNotification(raw('x.y!App', 'Uygulama', []))

    expect(p.conversation).toBe('Uygulama')
    expect(p.text).toBe('')
  })

  test('single text line is treated as message text, never as the conversation name (M12)', () => {
    // Tek satir mesajin kendisi olabilir; sohbet adi olursa kurallara/ertelemelere diske yazilir ve gizli modda gorunur.
    const p = parseNotification(raw('x.y!App', 'Uygulama', ['yarın 9da buluşalım']))

    expect(p.conversation).toBe('Uygulama')
    expect(p.sender).toBe('Uygulama')
    expect(p.text).toBe('yarın 9da buluşalım')
  })

  test('invisible-only line does not throw and falls back to app name', () => {
    const p = parseNotification(raw('x.y!App', 'Uygulama', ['⁨⁩', 'x']))

    expect(p.conversation).toBe('Uygulama')
    expect(p.text).toBe('x')
  })

  test('unknown app uses generic rule', () => {
    const p = parseNotification(raw('x.y', 'Bilinmeyen', ['Başlık', 'a', 'b']))

    expect(p).toMatchObject({ conversation: 'Başlık', text: 'a b', isGroup: false })
  })

  test('very long text is kept intact for display layer', () => {
    const long = 'a'.repeat(10_000)

    expect(parseNotification(raw('x.y', 'App', ['Başlık', long])).text).toHaveLength(10_000)
  })
})

describe('helpers', () => {
  test('appKind', () => {
    expect(appKind('5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App')).toBe('whatsapp')
    expect(appKind('com.squirrel.Discord.Discord')).toBe('discord')
    expect(appKind('SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify')).toBe('other')
  })

  test('stripBidi removes direction marks only', () => {
    expect(stripBidi('⁨Ömer⁩ ‎şu')).toBe('Ömer şu')
  })
})
