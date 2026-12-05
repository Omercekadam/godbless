import type { RawNotification } from '../bridge/types'

// Bildirim cozumleyicileri (spec 6.2). Bicimler olcum denemesinde gercek WhatsApp/Discord bildirimlerinden cikarildi:
// WhatsApp grup mesajinda gonderenden sonra U+200E, Discord sunucu mesajinda parcalar U+2068/U+2069 ile sarili.
// Gorunmez yon karakterleri once isaret olarak kullanilir, sonra ciktidan atilir.

export type AppKind = 'whatsapp' | 'discord' | 'other'

export type Parsed = {
  conversation: string
  sender: string
  text: string
  isGroup: boolean
  isReply: boolean
  mentions: string[]
}

const BIDI = /[‎‏‪-‮⁦-⁩]/g
const REPLY_PREFIX = /^(?:Size yanıt verdi|replied to you): /
const WHATSAPP_GROUP_LINE = /^(.+?)‎: ?([\s\S]*)$/
const DISCORD_SERVER_TITLE = /^⁨(.+?)⁩ \(⁨(#.+?)⁩, ⁨(.+?)⁩\)$/
const DISCORD_MENTION = /⁨(@[^⁩]+)⁩/g

export function stripBidi(value: string): string {
  return value.replace(BIDI, '')
}

export function appKind(aumid: string): AppKind {
  if (aumid.startsWith('5319275A.WhatsAppDesktop')) return 'whatsapp'
  if (aumid === 'com.squirrel.Discord.Discord') return 'discord'
  return 'other'
}

const clean = (value: string) => stripBidi(value).trim()

export function parseNotification(n: RawNotification): Parsed {
  // Tek satirli bildirimde satir mesajin kendisi olabilir: sohbet adi uygulama adi olur, satir metindir.
  // Sohbet adi kurallara ve ertelemelere diske yazildigi ve gizli modda gorundugu icin (inceleme M12).
  if (n.texts.length < 2) {
    const text = clean(n.texts[0] ?? '')
    return { conversation: n.app, sender: n.app, text, isGroup: false, isReply: false, mentions: [] }
  }
  const [first = '', ...rest] = n.texts
  const title = clean(first)
  // Basligi bos (ya da yalnizca gorunmez karakter) olan bildirimde sohbet adi uygulama adidir.
  const conversation = title || n.app
  const base: Parsed = {
    conversation,
    sender: conversation,
    text: rest.map(clean).filter(Boolean).join(' '),
    isGroup: false,
    isReply: false,
    mentions: [],
  }

  const kind = appKind(n.aumid)
  if (kind === 'whatsapp') return parseWhatsApp(base, rest.join(' '))
  if (kind === 'discord') return parseDiscord(base, first, rest.join(' '))
  return base
}

function parseWhatsApp(base: Parsed, line: string): Parsed {
  let body = line
  let isReply = false
  if (REPLY_PREFIX.test(body)) {
    isReply = true
    body = body.replace(REPLY_PREFIX, '')
  }
  const group = WHATSAPP_GROUP_LINE.exec(body)
  if (!group) return { ...base, text: clean(body), isReply }
  return { ...base, sender: clean(group[1]), text: clean(group[2]), isGroup: true, isReply }
}

function parseDiscord(base: Parsed, title: string, line: string): Parsed {
  const mentions = [...line.matchAll(DISCORD_MENTION)].map((m) => clean(m[1]))
  const server = DISCORD_SERVER_TITLE.exec(title)
  if (!server) return { ...base, text: clean(line), mentions }
  const [, sender, channel, guild] = server
  return {
    ...base,
    conversation: `${clean(guild)} ${clean(channel)}`,
    sender: clean(sender),
    text: clean(line),
    isGroup: true,
    mentions,
  }
}
