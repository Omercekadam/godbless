import source from '../../../../YENILIKLER.md?raw'

// Yenilikler (depo kokundeki YENILIKLER.md): "## surum (tarih)" basliklari, altinda "- **Baslik:** aciklama" maddeleri.
// Kurulmayi bekleyen surumun metni guncelleme paketinden ayni bicimde gelir.

export type NewsItem = { title: string; text: string }
export type News = { version: string; date: string; items: NewsItem[] }

// 1.5'ten once gorulen surum tutulmuyordu.
export const BEFORE_NEWS = '1.4.7'

const parts = (v: string) => v.split('.').map(Number)
export function compareVersions(a: string, b: string): number {
  const [x, y] = [parts(a), parts(b)]
  for (let i = 0; i < 3; i++) if ((x[i] ?? 0) !== (y[i] ?? 0)) return (x[i] ?? 0) - (y[i] ?? 0)
  return 0
}

export function parseNews(markdown: string): News[] {
  const out: News[] = []
  for (const line of markdown.split(/\r?\n/)) {
    const head = /^## v?(\d+\.\d+\.\d+)(?:\s*\((.+)\))?\s*$/.exec(line)
    if (head) {
      out.push({ version: head[1], date: head[2] ?? '', items: [] })
      continue
    }
    const item = /^- (?:\*\*(.+?):?\*\*:?\s*)?(.*)$/.exec(line)
    if (item && out.length > 0 && (item[1] || item[2])) out[out.length - 1].items.push({ title: item[1] ?? '', text: item[2].trim() })
  }
  return out.filter((n) => n.items.length > 0)
}

export const NEWS = parseNews(source)

// Gelecek surumun altina panelin bildigi eski surumler.
export const withOlder = (coming: News[], all: readonly News[] = NEWS) =>
  coming.length === 0 ? [] : [...coming, ...all.filter((n) => compareVersions(n.version, coming[coming.length - 1].version) < 0)]

// from surumunden sonra, to surumune kadar (dahil) olanlar; yeniden eskiye.
export const newsBetween = (from: string, to: string, all: readonly News[] = NEWS) =>
  all.filter((n) => compareVersions(n.version, from) > 0 && compareVersions(n.version, to) <= 0)
