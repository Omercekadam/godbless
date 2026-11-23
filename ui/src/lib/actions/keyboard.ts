import type { Action } from 'svelte/action'

// Metin alani odaklaninca panel gecici olarak klavye odagi ister; birakilinca eski haline doner (spec 5.2).
export const keyboardFocus: Action<HTMLElement, (want: boolean) => void> = (node, request) => {
  const onFocus = () => request(true)
  const onBlur = () => request(false)
  node.addEventListener('focus', onFocus)
  node.addEventListener('blur', onBlur)
  return {
    destroy() {
      node.removeEventListener('focus', onFocus)
      node.removeEventListener('blur', onBlur)
    },
  }
}
