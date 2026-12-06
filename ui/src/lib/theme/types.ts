// Hazir tema iskeletleri (spec 8.3). Degerler skeletons.ts'de.
export type SkeletonId = 'sakin' | 'kokpit' | 'sicak' | 'carplay' | 'cam'

// carplay ve cam: CarPlay/Cam temalari plani (2026-12-06); mevcut uc iskelet degismedi.
export const SKELETON_IDS: readonly SkeletonId[] = ['sakin', 'kokpit', 'sicak', 'carplay', 'cam']
