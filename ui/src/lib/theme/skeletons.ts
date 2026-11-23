import type { SkeletonId } from './types'

// Hazir tema iskeletleri (spec 8.3). Tema ~15 CSS degiskeni; degistirmek tek seferlik stil hesabi, bostayken maliyetsiz.
export const TOKENS = [
  '--bg',
  '--card',
  '--text',
  '--muted',
  '--important',
  '--warn',
  '--ok',
  '--accent',
  '--font-text',
  '--font-num',
  '--font-clock',
  '--radius',
  '--border-width',
  '--clock-size',
  '--label-spacing',
] as const

export type Token = (typeof TOKENS)[number]

const INTER = "'Inter', 'Segoe UI', sans-serif"
const MONO = "'JetBrains Mono', Consolas, monospace"
const GROTESK = "'Space Grotesk', 'Segoe UI', sans-serif"
const SERIF = "'Instrument Serif', Georgia, serif"

export const SKELETONS: Record<SkeletonId, Record<Token, string>> = {
  sakin: {
    '--bg': '#121417',
    '--card': '#1D2025',
    '--text': '#E9EBEE',
    '--muted': '#8F96A0',
    '--important': '#FF6B6B',
    '--warn': '#F0B44C',
    '--ok': '#5FD38D',
    '--accent': '#7AA2F7',
    '--font-text': INTER,
    '--font-num': INTER,
    '--font-clock': INTER,
    '--radius': '10px',
    '--border-width': '0px',
    '--clock-size': '34px',
    '--label-spacing': '0',
  },
  kokpit: {
    '--bg': '#07090A',
    '--card': '#07090A',
    '--text': '#E3EAEE',
    '--muted': '#6F7E86',
    '--important': '#FF4D4D',
    '--warn': '#FFB020',
    '--ok': '#3DDC97',
    '--accent': '#4FD1E8',
    '--font-text': GROTESK,
    '--font-num': MONO,
    '--font-clock': MONO,
    '--radius': '3px',
    '--border-width': '1px',
    '--clock-size': '30px',
    '--label-spacing': '0.08em',
  },
  sicak: {
    '--bg': '#1B1916',
    '--card': '#24211D',
    '--text': '#F1E9DC',
    '--muted': '#A3998A',
    '--important': '#E8705A',
    '--warn': '#E0A458',
    '--ok': '#9CC98A',
    '--accent': '#8FA9C9',
    '--font-text': INTER,
    '--font-num': INTER,
    '--font-clock': SERIF,
    '--radius': '16px',
    '--border-width': '0px',
    '--clock-size': '46px',
    '--label-spacing': '0',
  },
}

export function applySkeleton(root: HTMLElement, id: SkeletonId): void {
  const values = SKELETONS[id] ?? SKELETONS.sakin
  for (const token of TOKENS) root.style.setProperty(token, values[token])
}
