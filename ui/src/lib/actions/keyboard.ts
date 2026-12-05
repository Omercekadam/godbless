import type { Action } from 'svelte/action'

// Metin alanina basilinca panel gecici olarak klavye odagi ister; alandan cikilinca eski haline doner (spec 5.2).
//
// Gercek tiklamayla olculen iki tuzak (2026-11-25):
// - Panel tiklamada etkinlesmez (NOACTIVATE); sayfanin Windows odagi olmadigi icin Chromium focus olayini hic
//   gondermez. Bu yuzden istek pointerdown'da gider (focus da dinlenir: klavyeyle gelinirse).
// - Cekirdek paneli one aldiginda (SetForegroundWindow) WebView2 odagi alandan alip sayfanin ilk ogesine
//   ("Kapat" dugmesi) tasiyor ve blur geliyor. Bu yuzden blur'da hemen birakilmaz; kisa sure sonra karar verilir:
//   kullanici baska yere bastiysa, Tab'la ilerlediyse ya da baska uygulamaya gectiyse birakilir; degilse odaktaki
//   kayma etkinlesme artigidir ve alan geri odaklanir.
//
// Klavyenin sahibi tum alanlar icin ortaktir: bir alandan digerine gecerken klavye birakilmaz.
const SETTLE_MS = 80
let owner: HTMLElement | null = null

export const keyboardFocus: Action<HTMLElement, (want: boolean) => void> = (node, request) => {
  let timer: ReturnType<typeof setTimeout> | undefined
  let pressedElsewhere = false
  let tabbed = false

  const take = () => {
    pressedElsewhere = false
    tabbed = false
    clearTimeout(timer)
    if (owner === node) return
    const had = owner !== null
    owner = node
    if (!had) request(true)
  }

  const release = () => {
    clearTimeout(timer)
    if (owner !== node) return
    owner = null
    request(false)
  }

  const settle = () => {
    clearTimeout(timer)
    timer = setTimeout(() => {
      if (owner !== node) return
      if (pressedElsewhere || tabbed || !document.hasFocus()) return release()
      if (document.activeElement !== node) node.focus() // etkinlesme artigi
    }, SETTLE_MS)
  }

  const onDocumentPress = (event: Event) => {
    if (owner === node && !node.contains(event.target as Node)) pressedElsewhere = true
  }
  const onDocumentKey = (event: KeyboardEvent) => {
    if (owner === node && event.key === 'Tab') tabbed = true
  }

  node.addEventListener('pointerdown', take)
  node.addEventListener('focus', take)
  node.addEventListener('blur', settle)
  document.addEventListener('pointerdown', onDocumentPress, true)
  document.addEventListener('keydown', onDocumentKey, true)
  return {
    destroy() {
      node.removeEventListener('pointerdown', take)
      node.removeEventListener('focus', take)
      node.removeEventListener('blur', settle)
      document.removeEventListener('pointerdown', onDocumentPress, true)
      document.removeEventListener('keydown', onDocumentKey, true)
      // Odaktaki alan blur olmadan kaldirilirsa (ornegin ilk acilista "Bitir") klavye birakilir.
      release()
    },
  }
}
