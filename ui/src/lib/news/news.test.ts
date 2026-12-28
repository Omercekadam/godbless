import { expect, test } from 'vitest'
import { compareVersions, NEWS, newsBetween, parseNews } from './news'

test('versions and items are read from the markdown', () => {
  const news = parseNews('# Yenilikler\r\n\r\ngiriş\r\n- sahipsiz\r\n## 1.5.0 (29 Aralık 2026)\r\n\r\n- **Çöp kutusu:** 30 gün durur.\r\n- başlıksız\r\n## 1.4.9\r\n## v1.4.7\r\n- **Hız**: daha az')
  expect(news).toEqual([
    { version: '1.5.0', date: '29 Aralık 2026', items: [{ title: 'Çöp kutusu', text: '30 gün durur.' }, { title: '', text: 'başlıksız' }] },
    { version: '1.4.7', date: '', items: [{ title: 'Hız', text: 'daha az' }] },
  ])
})
test('skipped versions are all shown', () => {
  expect(compareVersions('1.10.0', '1.9.9')).toBeGreaterThan(0)
  const all = ['1.6.0', '1.5.1', '1.5.0', '1.4.7'].map((version) => ({ version, date: '', items: [] }))
  expect(newsBetween('1.4.7', '1.5.1', all).map((n) => n.version)).toEqual(['1.5.1', '1.5.0'])
  expect(newsBetween('1.5.1', '1.5.0', all)).toEqual([])
})
test('the shipped file is readable and newest first', () => {
  expect(NEWS.length).toBeGreaterThan(0)
  const versions = NEWS.map((n) => n.version)
  expect(versions.toSorted((a, b) => compareVersions(b, a))).toEqual(versions)
  expect(NEWS.every((n) => n.items.every((i) => i.title && i.text))).toBe(true)
})
