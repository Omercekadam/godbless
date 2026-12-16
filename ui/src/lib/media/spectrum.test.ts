import { expect, test } from 'vitest'
import { ease, smooth } from './spectrum'

test('a spike becomes a mound and a flat line stays flat', () => {
  const s = smooth([0, 0, 0, 0, 90, 0, 0, 0, 0])
  expect(s).toEqual([0, 0, 10, 20, 30, 20, 10, 0, 0])
  expect(smooth([50, 50, 50, 50])).toEqual([50, 50, 50, 50])
})

test('easing rises faster than it falls and settles', () => {
  const up = [0]
  const down = [100]
  ease(up, [100], 16)
  ease(down, [0], 16)
  expect(up[0]).toBeGreaterThan(100 - down[0])
  let steps = 0
  while (ease(down, [0], 16) && steps < 500) steps++
  expect(down[0]).toBe(0)
  expect(steps).toBeLessThan(100)
  const twice = [0]
  ease(twice, [100], 8)
  ease(twice, [100], 8)
  expect(twice[0]).toBeCloseTo(up[0], 5)
})
