import { describe, expect, test } from 'vitest'
import { DEFAULT_SETTINGS, withDefaults } from '../settings/settings'
import { colorsOf, contrastWarnings } from './custom'
import { SKELETONS, TOKENS } from './skeletons'
import { SKELETON_IDS } from './types'
import panelSource from '../../components/Panel.svelte?raw'
import shortcutsSource from '../../components/ShortcutsModule.svelte?raw'

describe('carplay ve cam iskeletleri', () => {
  test('new_skeletons_define_every_token', () => {
    for (const id of ['carplay', 'cam'] as const) for (const token of TOKENS) expect(SKELETONS[id][token], `${id} ${token}`).toBeTruthy()
    expect(SKELETON_IDS).toEqual(['sakin', 'kokpit', 'sicak', 'carplay', 'cam'])
  })

  test('carplay colors and shape match the design', () => {
    expect(SKELETONS.carplay).toMatchObject({
      '--bg': '#000000', '--card': '#1C1C1E', '--text': '#FFFFFF', '--muted': '#8E8E93',
      '--important': '#FF453A', '--warn': '#FFD60A', '--ok': '#30D158', '--accent': '#0A84FF',
      '--radius': '22px', '--border-width': '0px', '--clock-size': '52px', '--weight-num': '700',
    })
    expect(SKELETONS.cam).toMatchObject({ '--bg': '#0B0D12', '--card': '#1A1D24', '--muted': '#C7CBD1', '--accent': '#64D2FF', '--radius': '22px' })
    expect(SKELETONS.sakin['--weight-num']).toBe('400')
  })

  test('carplay_contrast_meets_minimums', () => {
    expect(contrastWarnings(colorsOf('carplay')).low).toEqual([])
    expect(contrastWarnings(colorsOf('cam')).low).toEqual([])
  })

  test('background_settings_are_clamped', () => {
    expect(withDefaults({ backgroundDim: 90 }).backgroundDim).toBe(70)
    expect(withDefaults({ backgroundDim: -5 }).backgroundDim).toBe(0)
    expect(withDefaults({ backgroundDim: 12.6 }).backgroundDim).toBe(13)
    expect(withDefaults({}).backgroundDim).toBe(35)
    expect(withDefaults({ backgroundOn: false }).backgroundOn).toBe(false)
    expect(DEFAULT_SETTINGS.backgroundOn).toBe(true)
    expect(withDefaults({ skeleton: 'cam' }).skeleton).toBe('cam')
    expect(withDefaults({ skeleton: 'yok' }).skeleton).toBe('sakin')
  })

  test('cam_cards_are_dimmed_with_the_background', () => {
    // Karartma kaydiricisi cam kartlara da ulasmali: parlak gorselde beyaz yazi okunur kalsin (son inceleme).
    const rule = panelSource.slice(panelSource.indexOf(":global([data-skeleton='cam']) .slot {"))
    expect(rule.slice(0, rule.indexOf('}'))).toContain('var(--bg-dim')
  })

  test('custom_icons_are_not_cropped_in_tiles', () => {
    expect(shortcutsSource).toMatch(/\.tile \.glyph img\.custom \{[^}]*object-fit: contain/)
  })
})
