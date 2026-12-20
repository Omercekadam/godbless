// Fotograflarin karttaki sirasi. Cekirdek eklenme sirasini bilir; elle verilen sira ayarlarda durur.

export const MAX_PHOTOS = 100 // cekirdekte PhotoStore.Max

// Once elle siralananlar, sonra sirasi verilmemisler (yeni eklenenler) geldikleri sirayla.
export function orderIds(ids: string[], order: string[]): string[] {
  const known = order.filter((id) => ids.includes(id))
  return [...known, ...ids.filter((id) => !known.includes(id))]
}

export function moveId(ids: string[], id: string, to: number): string[] {
  if (!ids.includes(id)) return ids
  const rest = ids.filter((x) => x !== id)
  const at = Math.min(rest.length, Math.max(0, to))
  return [...rest.slice(0, at), id, ...rest.slice(at)]
}

// Surukleneni hedefin onune ya da arkasina birakinca alacagi yer (moveId icin).
export function dropIndex(ids: string[], id: string, target: string, after: boolean): number {
  return ids.filter((x) => x !== id).indexOf(target) + (after ? 1 : 0)
}

export function sanitizeOrder(value: unknown): string[] {
  if (!Array.isArray(value)) return []
  return [...new Set(value.filter((x): x is string => typeof x === 'string' && /^[0-9a-f]{24}$/.test(x)))].slice(0, 200)
}
