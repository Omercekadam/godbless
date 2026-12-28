// Maddeli notlar: not duz metin kalir, isaretlenen satirlar "- [ ] Sticker" / "- [x] Kablo" bicimindedir.
// Panel, Claude ve telefon ayni bicimi okur.

export type Line = { kind: 'item'; text: string; done: boolean } | { kind: 'text'; text: string }

const ITEM = /^\s*- \[( |x|X)\] ?(.*)$/

export const parseLine = (raw: string): Line => {
  const m = ITEM.exec(raw)
  return m ? { kind: 'item', text: m[2], done: m[1] !== ' ' } : { kind: 'text', text: raw }
}

// Dizideki sira, metindeki satir numarasidir.
export const parseLines = (text: string): Line[] => text.split('\n').map(parseLine)

export const hasItems = (text: string) => text.split('\n').some((l) => ITEM.test(l))

export function progress(text: string): { done: number; total: number } | null {
  const items = parseLines(text).filter((l) => l.kind === 'item')
  return items.length === 0 ? null : { done: items.filter((l) => l.done).length, total: items.length }
}

export function toggleItem(text: string, index: number): string {
  const lines = text.split('\n')
  const line = lines[index] === undefined ? null : parseLine(lines[index])
  if (line?.kind !== 'item') return text
  lines[index] = lines[index].replace(/\[( |x|X)\]/, line.done ? '[ ]' : '[x]')
  return lines.join('\n')
}

// Yeni madde son maddenin altina gelir (madde yoksa sona).
export function appendItem(text: string, item: string): string {
  const t = item.replace(/\s+/g, ' ').trim()
  if (!t) return text
  if (!text.trim()) return `- [ ] ${t}`
  const lines = text.split('\n')
  const last = lines.findLastIndex((l) => ITEM.test(l))
  if (last < 0) return `${text.trimEnd()}\n- [ ] ${t}`
  lines.splice(last + 1, 0, `- [ ] ${t}`)
  return lines.join('\n')
}

// Secili satirlari maddeye cevirir; hepsi zaten maddeyse duz satira dondurur. Yeni secimi de verir.
export function toItems(text: string, from: number, to: number): { text: string; from: number; to: number } {
  const start = text.lastIndexOf('\n', from - 1) + 1
  const next = text.indexOf('\n', Math.max(from, to))
  const end = next < 0 ? text.length : next
  const lines = text.slice(start, end).split('\n')
  const filled = lines.filter((l) => l.trim())
  const back = filled.length > 0 && filled.every((l) => ITEM.test(l))
  const changed = lines
    .map((l) => {
      if (back) return parseLine(l).text
      if (ITEM.test(l) || (!l.trim() && lines.length > 1)) return l
      return `- [ ] ${l.replace(/^\s*[-*•]\s+/, '').trimStart()}`
    })
    .join('\n')
  return { text: text.slice(0, start) + changed + text.slice(end), from: start + changed.length, to: start + changed.length }
}

// Madde satirinda Enter: yeni bos madde acar; madde bossa listeden cikar. null: Enter normal calissin.
export function enterInItem(text: string, at: number): { text: string; at: number } | null {
  const start = text.lastIndexOf('\n', at - 1) + 1
  const next = text.indexOf('\n', at)
  const end = next < 0 ? text.length : next
  const line = parseLine(text.slice(start, end))
  if (line.kind !== 'item' || at < start + 6) return null
  if (!line.text.trim()) return { text: text.slice(0, start) + text.slice(end), at: start }
  return { text: `${text.slice(0, at)}\n- [ ] ${text.slice(at)}`, at: at + 7 }
}
