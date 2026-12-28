// Telefon esitlemesine hazirlik: gunluk takip ve tekrarlarda degisen kayda zaman, silinene iz birakir.

type Marked = { id: string; updatedAt?: number }
export type Deleted = Record<string, number>
const MAX_DELETED = 200

export function mark<S extends { items: Marked[]; deleted?: Deleted }>(before: S, after: S, now: number): S {
  const old = new Map(before.items.map((x) => [x.id, x]))
  const items = after.items.map((x) => (old.get(x.id) === x ? x : { ...x, updatedAt: now }))
  const ids = new Set(items.map((x) => x.id))
  const gone = before.items.filter((x) => !ids.has(x.id)).map((x) => [x.id, now] as const)
  const deleted = [...gone, ...Object.entries(before.deleted ?? {})].slice(0, MAX_DELETED)
  return { ...after, items, ...(deleted.length > 0 ? { deleted: Object.fromEntries(deleted) } : {}) }
}

const time = (v: unknown): v is number => typeof v === 'number' && Number.isFinite(v)

export const cleanTime = (v: unknown): { updatedAt?: number } => (time(v) ? { updatedAt: v } : {})

export function cleanDeleted(value: unknown): { deleted?: Deleted } {
  if (typeof value !== 'object' || value === null || Array.isArray(value)) return {}
  const list = Object.entries(value).filter((e): e is [string, number] => time(e[1])).slice(0, MAX_DELETED)
  return list.length > 0 ? { deleted: Object.fromEntries(list) } : {}
}
