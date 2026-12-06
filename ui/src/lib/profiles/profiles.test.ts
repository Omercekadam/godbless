import { describe, expect, test } from 'vitest'
import type { Screen } from '../bridge/types'
import { activeProfile, defaultProfiles, nextProfile, onGameState, selectProfile, setGameMode, toShellApply } from './profiles'

const side: Screen = {
  id: 'yan',
  index: 1,
  name: 'DISPLAY2',
  bounds: { x: -1920, y: 357, width: 1920, height: 1080 },
  workArea: { x: -1920, y: 357, width: 1920, height: 1032 },
  primary: false,
  scale: 1,
}
const main: Screen = {
  id: 'ana',
  index: 2,
  name: 'DISPLAY1',
  bounds: { x: 0, y: 0, width: 2560, height: 1440 },
  workArea: { x: 0, y: 0, width: 2560, height: 1392 },
  primary: true,
  scale: 1,
}

describe('profiles', () => {
  test('default profiles target the first non-primary screen', () => {
    const s = defaultProfiles([main, side])
    const oyun = s.items.find((p) => p.id === 'oyun')!

    expect(oyun).toMatchObject({ screenId: 'yan', layout: 'strip', perfMode: 'game', edge: 'right', width: 400 })
    expect(oyun.modules).toEqual([
      { id: 'clock', size: 's' },
      { id: 'notifications', size: 'l' },
      { id: 'media', size: 's' },
      { id: 'lyrics', size: 's' },
      { id: 'system', size: 's' },
      { id: 'claude', size: 's' },
    ])
    expect(s.items.find((p) => p.id === 'calisma')).toMatchObject({ screenId: 'yan', layout: 'full', perfMode: 'normal' })
    expect(s.activeId).toBe('calisma')
    expect(s.gameProfileId).toBe('oyun')
  })

  test('default profiles fall back to primary when single screen', () => {
    expect(defaultProfiles([main]).items.every((p) => p.screenId === 'ana')).toBe(true)
  })

  test('nextProfile cycles in order', () => {
    const s = defaultProfiles([main, side])

    expect(nextProfile(s).activeId).toBe('oyun')
    expect(nextProfile(nextProfile(s)).activeId).toBe('calisma')
  })

  test('game start switches to game profile and remembers previous', () => {
    const s = onGameState(defaultProfiles([main, side]), true)

    expect(s.activeId).toBe('oyun')
    expect(s.previousId).toBe('calisma')
  })

  test('game end restores previous profile', () => {
    const s = onGameState(onGameState(defaultProfiles([main, side]), true), false)

    expect(s.activeId).toBe('calisma')
    expect(s.previousId).toBeNull()
  })

  test('game end does not override a manual switch made during the game', () => {
    let s = onGameState(defaultProfiles([main, side]), true)
    s = selectProfile(s, 'calisma')
    s = selectProfile(s, 'oyun')
    s = onGameState(s, false)

    expect(s.activeId).toBe('oyun')
  })

  test('toShellApply is null without screen', () => {
    const s = defaultProfiles([main, side])
    const p = { ...activeProfile(s), screenId: null }

    expect(toShellApply(p)).toBeNull()
    expect(toShellApply(activeProfile(s))).toEqual({ screenId: 'yan', layout: 'full', edge: 'right', width: 400 })
  })

  test('setGameMode returns to the previous profile, or the first other one', () => {
    const base = defaultProfiles([main, side])
    const on = setGameMode(base, true)
    expect(on.activeId).toBe('oyun')
    expect(setGameMode(on, false).activeId).toBe('calisma')
    // Oyun profili elle secildiyse (onceki yok) oyun disindaki ilk profile doner.
    const picked = selectProfile(base, 'oyun')
    expect(setGameMode(picked, false).activeId).toBe('calisma')
    expect(setGameMode(base, false)).toBe(base)
  })
})
