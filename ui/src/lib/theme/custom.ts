import { contrastRatio } from './contrast'
import { SKELETONS } from './skeletons'
import type { SkeletonId } from './types'

// Tema editoru (spec 8.4): 8 renk rolu, canli kontrast kontrolu (uyarir, engellemez), kayitli temalar,
// dosyayla disa/ice aktarma, profil basina tema. Ara tonlar CSS'te color-mix ile bu rollerden turetilir.

export const ROLES = ['bg', 'card', 'text', 'muted', 'important', 'warn', 'ok', 'accent'] as const
export type Role = (typeof ROLES)[number]
export type Colors = Record<Role, string>

export const ROLE_NAMES: Record<Role, string> = {
  bg: 'Zemin',
  card: 'Kart',
  text: 'Metin',
  muted: 'Soluk metin',
  important: 'Önemli',
  warn: 'Uyarı',
  ok: 'İyi',
  accent: 'Vurgu',
}

export type CustomTheme = { id: string; name: string; skeleton: SkeletonId; colors: Colors }
export type ThemesState = { version: 1; items: CustomTheme[] }

export const EMPTY_THEMES: ThemesState = { version: 1, items: [] }
export const MAX_THEMES = 50
const HEX = /^#[0-9a-fA-F]{6}$/
const SKELETON_IDS: SkeletonId[] = ['sakin', 'kokpit', 'sicak']

export function colorsOf(skeleton: SkeletonId): Colors {
  const s = SKELETONS[skeleton]
  return Object.fromEntries(ROLES.map((r) => [r, s[`--${r}`]])) as Colors
}

export type ContrastWarning = { role: Role; ratio: number; min: number }

// Karta gore: metin >= 4.5, soluk/onemli/uyari >= 3. Onemli ile uyari birbirine cok yakinsa ayrica uyarilir.
export function contrastWarnings(c: Colors): { low: ContrastWarning[]; similar: boolean } {
  const checks: [Role, number][] = [
    ['text', 4.5],
    ['muted', 3],
    ['important', 3],
    ['warn', 3],
  ]
  const low = checks
    .map(([role, min]) => ({ role, min, ratio: Math.round(contrastRatio(c[role], c.card) * 10) / 10 }))
    .filter((w) => w.ratio < w.min)
  return { low, similar: colorDistance(c.important, c.warn) < 60 }
}

function colorDistance(a: string, b: string): number {
  const ch = (h: string) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16))
  const [x, y] = [ch(a), ch(b)]
  return Math.sqrt(x.reduce((sum, v, i) => sum + (v - y[i]) ** 2, 0))
}

export function applyColors(root: HTMLElement, c: Colors): void {
  for (const r of ROLES) root.style.setProperty(`--${r}`, c[r])
}

const isObject = (v: unknown): v is Record<string, unknown> => typeof v === 'object' && v !== null && !Array.isArray(v)

export function parseTheme(value: unknown): CustomTheme | null {
  if (!isObject(value) || !isObject(value.colors)) return null
  const colors = value.colors
  if (!ROLES.every((r) => typeof colors[r] === 'string' && HEX.test(colors[r] as string))) return null
  const name = typeof value.name === 'string' ? value.name.trim().slice(0, 40) : ''
  const id = typeof value.id === 'string' && /^[a-z0-9-]{1,32}$/.test(value.id) ? value.id : ''
  const skeleton = SKELETON_IDS.includes(value.skeleton as SkeletonId) ? (value.skeleton as SkeletonId) : 'sakin'
  return {
    id,
    name: name || 'Tema',
    skeleton,
    colors: Object.fromEntries(ROLES.map((r) => [r, (colors[r] as string).toUpperCase()])) as Colors,
  }
}

export function sanitizeThemes(value: unknown): ThemesState {
  if (!isObject(value) || !Array.isArray(value.items)) return EMPTY_THEMES
  const items: CustomTheme[] = []
  for (const raw of value.items) {
    const t = parseTheme(raw)
    if (t && t.id && !items.some((x) => x.id === t.id)) items.push(t)
    if (items.length >= MAX_THEMES) break
  }
  return { version: 1, items }
}

export function uniqueId(items: CustomTheme[]): string {
  let n = items.length + 1
  while (items.some((t) => t.id === `tema-${n}`)) n++
  return `tema-${n}`
}

// Disa aktarilan dosya: tek tema, kimliksiz (ice alinirken yeni kimlik verilir).
export const exportTheme = (t: CustomTheme) =>
  JSON.stringify({ godblessTheme: 1, name: t.name, skeleton: t.skeleton, colors: t.colors }, null, 2)

export function importTheme(text: string, items: CustomTheme[]): CustomTheme | null {
  if (text.length > 10_000) return null
  try {
    const t = parseTheme(JSON.parse(text))
    return t ? { ...t, id: uniqueId(items) } : null
  } catch {
    return null
  }
}
