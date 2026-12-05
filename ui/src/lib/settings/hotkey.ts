// C# HotkeyParser ile ayni kural (src/Godbless.Core/Hotkeys/HotkeyParser.cs):
// en az bir Ctrl/Alt/Win, tek tus (A–Z, 0–9, F1–F12), buyuk/kucuk harf ve sira serbest, tekrar eden degistirici yok.
const MODIFIERS: Record<string, string> = { CTRL: 'ctrl', CONTROL: 'ctrl', ALT: 'alt', SHIFT: 'shift', WIN: 'win' }

export function isValidHotkey(text: string): boolean {
  const seen = new Set<string>()
  let key: string | null = null
  for (const raw of text.split('+')) {
    const part = raw.trim().toUpperCase()
    const modifier = MODIFIERS[part]
    if (modifier) {
      if (seen.has(modifier)) return false
      seen.add(modifier)
      continue
    }
    if (key !== null) return false
    if (!/^[A-Z0-9]$/.test(part) && !/^F([1-9]|1[0-2])$/.test(part)) return false
    key = part
  }
  return key !== null && (seen.has('ctrl') || seen.has('alt') || seen.has('win'))
}

export const PROCESS_NAME = /^[A-Za-z0-9._-]{1,64}$/
