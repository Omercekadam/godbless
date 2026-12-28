import { beforeEach } from 'vitest'

// Testler arasi sizinti olmasin: gizli mod sessionStorage'da tutuluyor.
beforeEach(() => sessionStorage.clear())

// jsdom'da ResizeObserver yok; bind:clientWidth (Panel sutunlari) icin bos taklit.
if (typeof globalThis.ResizeObserver === 'undefined') {
  globalThis.ResizeObserver = class {
    observe() {}
    unobserve() {}
    disconnect() {}
  } as unknown as typeof ResizeObserver
}

// jsdom'da Web Animations yok; Svelte gecisleri (sarki sozleri) icin aninda biten sahte animasyon.
if (typeof Element !== 'undefined' && !Element.prototype.animate) {
  Element.prototype.animate = function () {
    const animation = {
      onfinish: null as null | (() => void),
      currentTime: 0,
      cancel() {},
      finish() {},
      play() {},
      pause() {},
      reverse() {},
      effect: null,
    }
    queueMicrotask(() => animation.onfinish?.())
    return animation as unknown as Animation
  }
}

// jsdom'da animasyon yok; not duvarinin yer degistirme animasyonu (animate:flip) bunu cagirir.
Element.prototype.getAnimations ??= () => []
