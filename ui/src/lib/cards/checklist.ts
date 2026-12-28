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

// Son maddenin altina (madde yoksa sona) bos madde acar; orada zaten bos madde varsa onu kullanir. at: imlecin yeri.
export function addItem(text: string): { text: string; at: number } {
  if (!text.trim()) return { text: '- [ ] ', at: 6 }
  const lines = text.split('\n')
  let last = lines.findLastIndex((l) => ITEM.test(l))
  if (last < 0) {
    while (!lines[lines.length - 1].trim()) lines.pop()
    last = lines.length - 1
  }
  if (!ITEM.test(lines[last]) || parseLine(lines[last]).text.trim()) lines.splice(++last, 0, '- [ ] ')
  return { text: lines.join('\n'), at: lines.slice(0, last + 1).join('\n').length }
}

// Not kapanirken yazilmamis maddeler iz birakmaz.
export const dropEmptyItems = (text: string) =>
  text
    .split('\n')
    .filter((l) => !ITEM.test(l) || parseLine(l).text.trim())
    .join('\n')

// Not duzenleyicisi: her madde kendi satiri, aradaki duz satirlar tek yazi alani. start: alanin metindeki yeri.
export type Block = { kind: 'item' | 'text'; text: string; done: boolean; line: number; start: number }

export function toBlocks(text: string): Block[] {
  const out: Block[] = []
  let at = 0
  text.split('\n').forEach((raw, line) => {
    const l = parseLine(raw)
    const last = out.at(-1)
    if (l.kind === 'item') out.push({ kind: 'item', text: l.text, done: l.done, line, start: at + raw.length - l.text.length })
    else if (last?.kind === 'text') last.text += `\n${raw}`
    else out.push({ kind: 'text', text: raw, done: false, line, start: at })
    at += raw.length + 1
  })
  return out
}

// Metindeki yerin dustugu alan.
export const blockAt = (blocks: readonly Block[], at: number) => {
  const i = blocks.findIndex((b) => at <= b.start + b.text.length)
  return i < 0 ? blocks.length - 1 : i
}

// Alana yazilan yeni deger. Maddeye yapistirilan cok satirli yazinin her satiri ayri madde olur.
export function writeBlock(text: string, b: Block, value: string, caret: number): { text: string; at: number } {
  const lines = (v: string) =>
    b.kind === 'text'
      ? v
      : v
          .split('\n')
          .map((l, i) => (i === 0 ? l : `- [ ] ${parseLine(l).text.replace(/^\s*[-*•]\s+/, '').trimStart()}`))
          .join('\n')
  return { text: text.slice(0, b.start) + lines(value) + text.slice(b.start + b.text.length), at: b.start + lines(value.slice(0, caret)).length }
}

// Alanin basinda geri silme: madde duz yaziya doner; duz yazi ustundeki maddeye eklenir. null: yapacak bir sey yok.
export function eraseBack(text: string, b: Block): { text: string; at: number } | null {
  const line = text.lastIndexOf('\n', b.start - 1) + 1
  if (b.kind === 'item') return { text: text.slice(0, line) + text.slice(b.start), at: line }
  return b.start === 0 ? null : { text: text.slice(0, b.start - 1) + text.slice(b.start), at: b.start - 1 }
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
