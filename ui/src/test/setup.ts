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
