import { describe, expect, test } from 'vitest'
import { isValidHotkey } from './hotkey'

// C# HotkeyParser ile ayni ornekler (src/Godbless.Tests/Hotkeys/HotkeyParserTests.cs).
describe('isValidHotkey', () => {
  test.each(['Ctrl+Alt+H', 'alt+ctrl+h', 'Ctrl+Shift+F5', 'Win+Alt+0'])('accepts %s', (text) => {
    expect(isValidHotkey(text)).toBe(true)
  })

  test.each(['H', 'Shift+H', 'Ctrl+Alt', 'Ctrl+Alt+Enter', 'Ctrl+Alt+F13', 'Ctrl+Ctrl+H', ''])('rejects "%s"', (text) => {
    expect(isValidHotkey(text)).toBe(false)
  })
})
