import { describe, expect, test } from 'vitest'
import { contrastRatio } from './contrast'
import { applySkeleton, SKELETONS, TOKENS } from './skeletons'
import type { SkeletonId } from './types'

const ids: SkeletonId[] = ['sakin', 'kokpit', 'sicak']

describe('skeletons', () => {
  test('every skeleton defines every token', () => {
    for (const id of ids) for (const token of TOKENS) expect(SKELETONS[id][token], `${id} ${token}`).toBeTruthy()
  })

  test('skeleton colors match spec 8.3', () => {
    expect(SKELETONS.sakin).toMatchObject({
      '--bg': '#121417', '--card': '#1D2025', '--text': '#E9EBEE', '--muted': '#8F96A0',
      '--important': '#FF6B6B', '--warn': '#F0B44C', '--ok': '#5FD38D', '--accent': '#7AA2F7',
      '--radius': '10px', '--border-width': '0px',
    })
    expect(SKELETONS.kokpit).toMatchObject({
      '--bg': '#07090A', '--card': '#07090A', '--text': '#E3EAEE', '--muted': '#6F7E86',
      '--important': '#FF4D4D', '--warn': '#FFB020', '--ok': '#3DDC97', '--accent': '#4FD1E8',
      '--radius': '3px', '--border-width': '1px',
    })
    expect(SKELETONS.sicak).toMatchObject({
      '--bg': '#1B1916', '--card': '#24211D', '--text': '#F1E9DC', '--muted': '#A3998A',
      '--important': '#E8705A', '--warn': '#E0A458', '--ok': '#9CC98A', '--accent': '#8FA9C9',
      '--radius': '16px', '--border-width': '0px',
    })
    expect(SKELETONS.kokpit['--font-num']).toContain('JetBrains Mono')
    expect(SKELETONS.sicak['--font-clock']).toContain('Instrument Serif')
  })

  test.each(ids)('%s meets contrast floors on card', (id) => {
    const s = SKELETONS[id]
    expect(contrastRatio(s['--text'], s['--card'])).toBeGreaterThanOrEqual(4.5)
    for (const token of ['--muted', '--important', '--warn'] as const)
      expect(contrastRatio(s[token], s['--card']), token).toBeGreaterThanOrEqual(3)
  })

  test('applySkeleton writes every token to the element', () => {
    const el = document.createElement('div')
    applySkeleton(el, 'kokpit')

    expect(el.style.getPropertyValue('--bg')).toBe('#07090A')
    expect(el.style.getPropertyValue('--border-width')).toBe('1px')
  })
})

describe('contrastRatio', () => {
  test('black on white is 21', () => {
    expect(contrastRatio('#000000', '#FFFFFF')).toBeCloseTo(21, 5)
  })

  test('same color is 1', () => {
    expect(contrastRatio('#7AA2F7', '#7AA2F7')).toBeCloseTo(1, 5)
  })
})
