// Acilir menuyu ekranda tutar: sag/alt kenardan tasarsa sola/yukari kaydirir, sol/ust kenarin disina cikmaz (inceleme M7).
export const MENU_MARGIN = 4

export function clampToViewport(
  x: number,
  y: number,
  width: number,
  height: number,
  viewWidth: number,
  viewHeight: number,
  margin = MENU_MARGIN,
): { left: number; top: number } {
  const left = Math.max(margin, Math.min(x, viewWidth - width - margin))
  const top = Math.max(margin, Math.min(y, viewHeight - height - margin))
  return { left, top }
}
