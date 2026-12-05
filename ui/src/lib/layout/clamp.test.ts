import { describe, expect, test } from 'vitest'
import { clampToViewport } from './clamp'

describe('clampToViewport', () => {
  test('keeps a menu that fits where it was opened', () => {
    expect(clampToViewport(100, 100, 180, 300, 400, 1080)).toEqual({ left: 100, top: 100 })
  })

  test('shifts left and up when it would overflow the right or bottom edge', () => {
    expect(clampToViewport(350, 1000, 180, 300, 400, 1080)).toEqual({ left: 216, top: 776 })
  })

  test('never goes past the top-left edge, even when larger than the view', () => {
    expect(clampToViewport(10, 10, 500, 2000, 400, 1080)).toEqual({ left: 4, top: 4 })
  })
})
