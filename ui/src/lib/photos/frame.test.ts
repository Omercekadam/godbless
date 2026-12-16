import { expect, test } from 'vitest'
import { CENTER, moveBy, sanitizeFrames, visibleRect, zoomTo } from './frame'

test('a wide card shows a horizontal slice of the photo', () => {
  expect(visibleRect(1.5, 3, CENTER)).toEqual({ left: 0, top: 0.25, width: 1, height: 0.5 })
  expect(visibleRect(2, 1, { ...CENTER, x: 1 })).toEqual({ left: 0.5, top: 0, width: 0.5, height: 1 })
  expect(visibleRect(1.5, 3, { x: 0, y: 1, zoom: 2 })).toEqual({ left: 0, top: 0.75, width: 0.5, height: 0.25 })
})

test('moving follows the pointer and stops at the edges', () => {
  const f = moveBy(1.5, 3, CENTER, 0.3, 0.1)
  expect(visibleRect(1.5, 3, f).top).toBeCloseTo(0.35)
  expect(f.x).toBe(0.5) // tam genislik gorunuyor: yatay kaymaz
  expect(moveBy(1.5, 3, CENTER, 0, 5).y).toBe(1)
})

test('zoom is limited and broken data dropped', () => {
  expect(zoomTo(CENTER, 9).zoom).toBe(3)
  const id = 'a'.repeat(24)
  expect(sanitizeFrames({ [id]: { x: 2, y: 0.5, zoom: 1 }, '../x': CENTER, ['b'.repeat(24)]: { x: 'a' } })).toEqual({ [id]: { x: 1, y: 0.5, zoom: 1 } })
})
