import { describe, expect, test } from 'vitest'
import { glassLook, glassPlan } from './glass'

describe('cam saydamligi', () => {
  test('zero_is_todays_look', () => {
    expect(glassPlan(0, 2560, 1440)).toBe('core')
    expect(glassLook(0)).toEqual({ film: 0.1, shade: 0, shadow: '0 1px 2px rgb(0 0 0 / 0.4)' })
  })

  test('hundred_shows_the_image_itself', () => {
    expect(glassPlan(100, 2560, 1440)).toBe('sharp')
    expect(glassLook(100).film).toBe(0.04)
    expect(glassLook(100).shade).toBeLessThan(glassLook(100, true).shade)
  })

  test('clearer_glass_means_larger_copy_with_same_pixel_blur', () => {
    const plans = [5, 30, 60, 90].map((c) => glassPlan(c, 2560, 1440))
    let last = 0
    for (const p of plans) {
      if (typeof p === 'string') throw new Error(p)
      expect(p.w).toBeGreaterThan(last)
      expect(p.w).toBeLessThanOrEqual(2560)
      expect(p.sigma).toBeGreaterThan(0)
      expect(p.sigma).toBeLessThanOrEqual(5.5)
      expect(Math.abs(p.w / p.h - 2560 / 1440)).toBeLessThan(0.02)
      last = p.w
    }
  })
})