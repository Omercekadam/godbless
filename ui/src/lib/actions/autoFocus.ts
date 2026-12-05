import type { Action } from 'svelte/action'

// Sonradan eklenen alani odaklar. HTML autofocus tiklamayla acilan alanda tutmuyor (odak tiklanan dugmede kaliyor);
// bir sonraki karede odaklamak bunu asar. Odak olayi keyboardFocus'u da tetikler (panel klavye ister).
export const autoFocus: Action<HTMLElement> = (node) => {
  const frame = requestAnimationFrame(() => node.focus())
  return { destroy: () => cancelAnimationFrame(frame) }
}
