import { MAX_PROFILES, MODULE_IDS, type ModuleId, type ModuleSize, type Profile, type ProfilesState } from '../profiles/profiles'
import type { Reminders, Snooze } from '../reminders/reminders'

// Diskten gelen kayitlari eleman eleman temizler (inceleme M3): bozuk bir eleman tum belgeyi dusurmez,
// ama sayisal olmayan bir erteleme zamani ya da gecersiz bir profil de panele ulasmaz.

const isObject = (v: unknown): v is Record<string, unknown> => typeof v === 'object' && v !== null && !Array.isArray(v)
const isText = (v: unknown): v is string => typeof v === 'string'

function snooze(v: unknown): Snooze | null {
  if (!isObject(v)) return null
  const { key, app, conversation, until } = v
  if (!isText(key) || !isText(app) || !isText(conversation)) return null
  if (typeof until !== 'number' || !Number.isFinite(until)) return null
  return { key, app, conversation, until }
}

export function sanitizeReminders(value: unknown): Reminders | null {
  if (!isObject(value) || !Array.isArray(value.pending) || !Array.isArray(value.due)) return null
  const clean = (list: unknown[]) => list.map(snooze).filter((s): s is Snooze => s !== null)
  return { pending: clean(value.pending), due: clean(value.due) }
}

const MODULES = MODULE_IDS
const SIZES: readonly ModuleSize[] = ['s', 'm', 'l']
const MIN_WIDTH = 320
const MAX_WIDTH = 560
const DEFAULT_WIDTH = 400

function profile(v: unknown): Profile | null {
  if (!isObject(v)) return null
  const { id, name, perfMode, layout, screenId, edge, width, modules, themeId } = v
  if (!isText(id) || !id || !isText(name)) return null
  if (perfMode !== 'normal' && perfMode !== 'game') return null
  if (layout !== 'strip' && layout !== 'full') return null
  if (edge !== 'left' && edge !== 'right') return null
  if (screenId !== null && !isText(screenId)) return null

  const seen = new Set<ModuleId>()
  const cleanModules: Profile['modules'] = []
  for (const m of Array.isArray(modules) ? modules : []) {
    if (!isObject(m) || !MODULES.includes(m.id as ModuleId) || !SIZES.includes(m.size as ModuleSize)) continue
    if (seen.has(m.id as ModuleId)) continue
    seen.add(m.id as ModuleId)
    const col = typeof m.col === 'number' && Number.isInteger(m.col) && m.col >= 0 && m.col < 6 ? m.col : undefined
    cleanModules.push(col === undefined ? { id: m.id as ModuleId, size: m.size as ModuleSize } : { id: m.id as ModuleId, size: m.size as ModuleSize, col })
  }

  const w = typeof width === 'number' && Number.isFinite(width) ? Math.min(MAX_WIDTH, Math.max(MIN_WIDTH, Math.round(width))) : DEFAULT_WIDTH
  const theme = isText(themeId) && themeId ? themeId : null
  return { id, name: name.slice(0, 40), perfMode, layout, screenId, edge, width: w, modules: cleanModules, themeId: theme }
}

export function sanitizeProfiles(value: unknown): ProfilesState | null {
  if (!isObject(value) || !Array.isArray(value.items)) return null
  const items: Profile[] = []
  for (const raw of value.items) {
    const p = profile(raw)
    if (p && !items.some((q) => q.id === p.id)) items.push(p)
  }
  if (items.length === 0) return null
  items.splice(MAX_PROFILES)
  const known = (id: unknown): id is string => isText(id) && items.some((p) => p.id === id)
  return {
    activeId: known(value.activeId) ? value.activeId : items[0].id,
    gameProfileId: known(value.gameProfileId) ? value.gameProfileId : items[0].id,
    previousId: known(value.previousId) ? value.previousId : null,
    items,
  }
}
