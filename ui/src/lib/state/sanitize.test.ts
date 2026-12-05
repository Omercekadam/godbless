import { describe, expect, test } from 'vitest'
import { DEFAULT_SETTINGS, withDefaults } from '../settings/settings'
import { sanitizeProfiles, sanitizeReminders } from './sanitize'

describe('withDefaults (deep)', () => {
  test('a partial thresholds object is completed field by field, wrong types fall back', () => {
    const s = withDefaults({
      thresholds: { warnMs: 600_000 },
      hotkeys: { hidden: 'Ctrl+Alt+J', nextProfile: 5 },
      keywords: ['Ömer', 3, ''],
      eveningHour: 30,
      skeleton: 'neon',
      autostart: 'evet',
    })

    expect(s.thresholds).toEqual({ ...DEFAULT_SETTINGS.thresholds, warnMs: 600_000 })
    expect(s.hotkeys).toEqual({ ...DEFAULT_SETTINGS.hotkeys, hidden: 'Ctrl+Alt+J' })
    expect(s.keywords).toEqual(['Ömer'])
    expect(s.eveningHour).toBe(19)
    expect(s.skeleton).toBe('sakin')
    expect(s.autostart).toBe(false)
  })
})

// Inceleme M3: diskten gelen kayitlar yuzeysel dogrulaniyordu.
const profile = (patch: Record<string, unknown> = {}) => ({
  id: 'calisma',
  name: 'Çalışma',
  perfMode: 'normal',
  layout: 'full',
  screenId: 'yan',
  edge: 'right',
  width: 400,
  modules: [{ id: 'notifications', size: 'l' }],
  ...patch,
})

describe('sanitizeReminders', () => {
  test('drops snoozes without a finite until (would re-arm the timer every 0 ms)', () => {
    const good = { key: 'k', app: 'WhatsApp', conversation: 'Ahmet', until: 1000 }
    const result = sanitizeReminders({ pending: [good, { ...good, until: 'yarin' }, { ...good, until: null }], due: [{ key: 1 }] })

    expect(result).toEqual({ pending: [good], due: [] })
  })

  test('returns null for something that is not a reminders document', () => {
    expect(sanitizeReminders(null)).toBeNull()
    expect(sanitizeReminders({ pending: 'x' })).toBeNull()
  })
})

describe('sanitizeProfiles', () => {
  test('clamps width and removes unknown or duplicate modules', () => {
    const result = sanitizeProfiles({
      activeId: 'calisma',
      gameProfileId: 'calisma',
      previousId: null,
      items: [profile({ width: 9000, modules: [{ id: 'notifications', size: 'l' }, { id: 'hava', size: 's' }, { id: 'notifications', size: 's' }, { id: 'clock', size: 'xl' }] })],
    })

    expect(result?.items[0].width).toBe(560)
    expect(result?.items[0].modules).toEqual([{ id: 'notifications', size: 'l' }])
  })

  test('drops broken profiles and repairs ids that point nowhere', () => {
    const result = sanitizeProfiles({
      activeId: 'yok',
      gameProfileId: 'yok',
      previousId: 'yok',
      items: [profile({ layout: 'yan' }), profile({ id: 'oyun', name: 'Oyun', layout: 'strip', width: 'genis' })],
    })

    expect(result?.items.map((p) => p.id)).toEqual(['oyun'])
    expect(result?.items[0].width).toBe(400)
    expect(result?.activeId).toBe('oyun')
    expect(result?.gameProfileId).toBe('oyun')
    expect(result?.previousId).toBeNull()
  })

  test('returns null when no usable profile is left', () => {
    expect(sanitizeProfiles({ activeId: 'a', items: [{ id: 3 }] })).toBeNull()
    expect(sanitizeProfiles('bozuk')).toBeNull()
  })
})
