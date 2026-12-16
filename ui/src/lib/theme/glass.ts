// Cam saydamligi (0-100): kart kendi arkasina denk gelen gorsel parcasini cizer; saydamlik, o kopyanin
// bulanikligini azaltir. Kopya yalnizca ayar ya da gorsel degisince bir kez uretilir (backdrop-filter yok:
// ekran karti kapaliyken her cizimde islemcide yeniden hesaplanirdi).

// Cekirdegin kopyasi: 1/8 boyut, iki kez 6 px kutu bulaniklik; uzun kenarin ~%1,66'si.
const CORE_SIGMA = 0.0166
const PIXEL_SIGMA = 5.3

export function glassLook(clarity: number, bright = false): { film: number; shade: number; shadow: string } {
  const c = clarity / 100
  const film = Math.round((0.1 - 0.06 * c) * 1000) / 1000
  // Bulaniklik kalkinca acik renkli desen yaziyi yutar: kart, saydamlastikca hafifce koyulur.
  const shade = Math.round((bright ? 0.35 : 0.12) * c * 100) / 100
  const alpha = Math.round(((bright ? 0.65 : 0.4) + (bright ? 0.3 : 0.5) * c) * 100) / 100
  const near = `0 1px ${bright || c > 0 ? 3 : 2}px rgb(0 0 0 / ${alpha})`
  // Saydam camda yazi arkadaki desenin ustune duser: ikinci, genis golge harflerin cevresini karartir.
  return { film, shade, shadow: c > 0 ? `${near}, 0 0 ${Math.round(10 * c)}px rgb(0 0 0 / ${Math.round(55 * c) / 100})` : near }
}

// 'core': cekirdegin kopyasi yeter; 'sharp': gorselin kendisi. Arada: az bulanik kopya daha buyuk uretilir,
// bulaniklik piksel olarak ayni kalir (kucuk kopya + buyutme, buyuk bulanikliktan ucuz).
export function glassPlan(clarity: number, w: number, h: number): { w: number; h: number; sigma: number } | 'core' | 'sharp' {
  if (clarity <= 0) return 'core'
  if (clarity >= 100) return 'sharp'
  const long = Math.max(w, h)
  const fraction = CORE_SIGMA * (1 - clarity / 100) ** 1.5
  const scale = Math.min(1, PIXEL_SIGMA / fraction / long)
  return { w: Math.max(1, Math.round(w * scale)), h: Math.max(1, Math.round(h * scale)), sigma: fraction * long * scale }
}

// Uretilemezse null: cagiran cekirdegin kopyasinda kalir.
export async function renderGlass(image: string, clarity: number): Promise<string | null> {
  try {
    const img = new Image()
    img.src = image
    await img.decode()
    const plan = glassPlan(clarity, img.naturalWidth, img.naturalHeight)
    if (typeof plan === 'string') return plan === 'sharp' ? image : null
    const canvas = document.createElement('canvas')
    canvas.width = plan.w
    canvas.height = plan.h
    const ctx = canvas.getContext('2d')
    if (!ctx) return null
    // Altta net kopya: bulaniklik kenarda saydama karisir, orada koyu cizgi kalmasin.
    ctx.drawImage(img, 0, 0, plan.w, plan.h)
    ctx.filter = `blur(${plan.sigma}px)`
    ctx.drawImage(img, 0, 0, plan.w, plan.h)
    return canvas.toDataURL('image/jpeg', 0.88)
  } catch {
    return null
  }
}