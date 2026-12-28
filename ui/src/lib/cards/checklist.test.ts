import { describe, expect, test } from 'vitest'
import { appendItem, enterInItem, hasItems, parseLines, progress, toggleItem, toItems } from './checklist'

const LIST = 'Stand\n- [ ] Sticker\n- [x] Kablo\nson'

describe('checklist', () => {
  test('lines, progress and toggling keep the rest of the text', () => {
    expect(parseLines(LIST)).toEqual([
      { kind: 'text', text: 'Stand' },
      { kind: 'item', text: 'Sticker', done: false },
      { kind: 'item', text: 'Kablo', done: true },
      { kind: 'text', text: 'son' },
    ])
    expect(progress(LIST)).toEqual({ done: 1, total: 2 })
    expect(progress('düz yazı - [bilgi]')).toBeNull()
    expect(hasItems('- sıradan tire')).toBe(false)
    expect(toggleItem(LIST, 1)).toBe('Stand\n- [x] Sticker\n- [x] Kablo\nson')
    expect(toggleItem(toggleItem(LIST, 2), 2)).toBe(LIST)
    expect(toggleItem(LIST, 0)).toBe(LIST)
    expect(toggleItem(LIST, 99)).toBe(LIST)
  })
  test('new item goes below the last one', () => {
    expect(appendItem(LIST, '  Masa  örtüsü ')).toBe('Stand\n- [ ] Sticker\n- [x] Kablo\n- [ ] Masa örtüsü\nson')
    expect(appendItem('', 'ilk')).toBe('- [ ] ilk')
    expect(appendItem('yazı\n', 'ilk')).toBe('yazı\n- [ ] ilk')
    expect(appendItem(LIST, '  ')).toBe(LIST)
  })
  test('selected lines become items and back', () => {
    const made = toItems('a\nb\n\n* c\nd', 0, 6)
    expect(made.text).toBe('- [ ] a\n- [ ] b\n\n- [ ] c\nd')
    expect(toItems(made.text, 0, 20).text).toBe('a\nb\n\nc\nd')
    expect(toItems('', 0, 0)).toEqual({ text: '- [ ] ', from: 6, to: 6 })
  })
  test('enter continues the list and leaves it on an empty item', () => {
    expect(enterInItem('- [ ] süt', 9)).toEqual({ text: '- [ ] süt\n- [ ] ', at: 16 })
    expect(enterInItem('- [x] süt ekmek', 10)).toEqual({ text: '- [x] süt \n- [ ] ekmek', at: 17 })
    expect(enterInItem('- [ ] süt\n- [ ] ', 16)).toEqual({ text: '- [ ] süt\n', at: 10 })
    expect(enterInItem('düz', 3)).toBeNull()
  })
})
