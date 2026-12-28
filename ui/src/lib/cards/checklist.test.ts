import { describe, expect, test } from 'vitest'
import { noteTitle } from './cards'
import { addItem, blockAt, dropEmptyItems, enterInItem, eraseBack, hasItems, parseLines, progress, toBlocks, toggleItem, toItems, writeBlock } from './checklist'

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
    const added = addItem(LIST)
    expect(added.text).toBe('Stand\n- [ ] Sticker\n- [x] Kablo\n- [ ] \nson')
    expect(added.text.slice(added.at)).toBe('\nson')
    expect(addItem(addItem(LIST).text)).toEqual(addItem(LIST))
    expect(addItem(' ')).toEqual({ text: '- [ ] ', at: 6 })
    expect(addItem('yazı\n\n')).toEqual({ text: 'yazı\n- [ ] ', at: 11 })
    expect(dropEmptyItems('a\n- [ ] \n\n- [x] b\n- [x]  ')).toBe('a\n\n- [x] b')
  })
  test('an untitled list is named by its first item, without the mark', () => {
    expect(noteTitle({ title: '', text: '- [x] Örnek. Uzun\n- [ ] b' })).toBe('Örnek.')
    expect(noteTitle({ title: '', text: '- [ ] ' })).toBe('Başlıksız not')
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
  test('blocks know their place in the text', () => {
    const text = 'a\nb\n- [ ] süt\n- [x] \n\nson'
    const blocks = toBlocks(text)
    expect(blocks.map((b) => [b.kind, b.text, b.line])).toEqual([
      ['text', 'a\nb', 0],
      ['item', 'süt', 2],
      ['item', '', 3],
      ['text', '\nson', 4],
    ])
    for (const b of blocks) expect(text.slice(b.start, b.start + b.text.length)).toBe(b.text)
    expect([0, 3, 4, 10, 13, 20, 21, 99].map((at) => blockAt(blocks, at))).toEqual([0, 0, 1, 1, 1, 2, 3, 3])
    expect(toBlocks('')).toEqual([{ kind: 'text', text: '', done: false, line: 0, start: 0 }])
  })
  test('typing, pasting and erasing in a block', () => {
    const text = 'a\n- [x] süt\nson'
    const [first, item, last] = toBlocks(text)
    expect(writeBlock(text, first, 'ab', 2)).toEqual({ text: 'ab\n- [x] süt\nson', at: 2 })
    const pasted = writeBlock(text, item, 'süt\n- ekmek\n- [x] un!', 21)
    expect(pasted.text).toBe('a\n- [x] süt\n- [ ] ekmek\n- [ ] un!\nson')
    expect(pasted.text.slice(pasted.at)).toBe('\nson')
    expect(eraseBack(text, item)).toEqual({ text: 'a\nsüt\nson', at: 2 })
    expect(eraseBack(text, last)).toEqual({ text: 'a\n- [x] sütson', at: 11 })
    expect(eraseBack(text, first)).toBeNull()
  })
})
