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
  '--weight-num',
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
    '--weight-num': '400',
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
    '--weight-num': '400',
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
    '--weight-num': '400',
  },
  // CarPlay: opak siyah, cercevesiz kartlar, buyuk kalin rakamlar (Apple koyu mod sistem renkleri).
  carplay: {
    '--bg': '#000000',
    '--card': '#1C1C1E',
    '--text': '#FFFFFF',
    '--muted': '#8E8E93',
    '--important': '#FF453A',
    '--warn': '#FFD60A',
    '--ok': '#30D158',
    '--accent': '#0A84FF',
    '--font-text': INTER,
    '--font-num': INTER,
    '--font-clock': INTER,
    '--radius': '22px',
    '--border-width': '0px',
    '--clock-size': '52px',
    '--label-spacing': '0',
    '--weight-num': '700',
  },
  // Cam: kartlar arka planin bulanik kopyasi + %10 beyaz katman (Panel.svelte, data-skeleton="cam").
  cam: {
    '--bg': '#0B0D12',
    '--card': '#1A1D24', // menuler ve acilir pencereler icin opak; cam katmani Panel.svelte'de
    '--text': '#FFFFFF',
    '--muted': '#C7CBD1',
    '--important': '#FF453A',
    '--warn': '#FFD60A',
    '--ok': '#30D158',
    '--accent': '#64D2FF',
    '--font-text': INTER,
    '--font-num': INTER,
    '--font-clock': INTER,
    '--radius': '22px',
    '--border-width': '0px',
    '--clock-size': '52px',
    '--label-spacing': '0',
    '--weight-num': '700',
  },
}

export function applySkeleton(root: HTMLElement, id: SkeletonId): void {
  const values = SKELETONS[id] ?? SKELETONS.sakin
  for (const token of TOKENS) root.style.setProperty(token, values[token])
}
