import { describe, expect, test } from 'vitest'
import { colorsOf, contrastWarnings, exportTheme, importTheme, sanitizeThemes, type CustomTheme } from './custom'

const theme = (over: Partial<CustomTheme['colors']> = {}): CustomTheme => ({
  id: 'tema-1',
  name: 'Benim',
  skeleton: 'sakin',
  colors: { ...colorsOf('sakin'), ...over },
})

describe('custom themes', () => {
  test('built-in sakin colors pass contrast', () => {
    expect(contrastWarnings(colorsOf('sakin'))).toEqual({ low: [], similar: false })
  })

  test('warns (does not block) on low contrast and similar important/warn', () => {
    const w = contrastWarnings(theme({ text: '#30343A', important: '#F0B44D' }).colors)
    expect(w.low.map((x) => x.role)).toEqual(['text'])
    expect(w.similar).toBe(true)
  })

  test('export → import round trip gets a new id', () => {
    const t = theme({ accent: '#123456' })
    const imported = importTheme(exportTheme(t), [t])
    expect(imported).toEqual({ ...t, id: 'tema-2' })
  })

  test('import rejects non-theme files', () => {
    expect(importTheme('{"colors":{"bg":"red"}}', [])).toBeNull()
    expect(importTheme('bozuk', [])).toBeNull()
  })

  test('sanitize keeps valid unique themes only', () => {
    const t = theme()
    expect(sanitizeThemes({ items: [t, t, { id: 'x', colors: {} }] }).items).toEqual([{ ...t, colors: t.colors }])
  })
})
