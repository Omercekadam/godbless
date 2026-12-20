import { expect, test } from 'vitest'
import { dropIndex, moveId, orderIds, sanitizeOrder } from './order'

test('ordered_ones_come_first_new_ones_last_and_removed_ones_disappear', () => {
  expect(orderIds(['a', 'b', 'c', 'd'], ['c', 'x', 'a'])).toEqual(['c', 'a', 'b', 'd'])
})

test('move_keeps_every_photo_and_stays_inside', () => {
  expect(moveId(['a', 'b', 'c'], 'a', 1)).toEqual(['b', 'a', 'c'])
  expect(moveId(['a', 'b', 'c'], 'c', -5)).toEqual(['c', 'a', 'b'])
  expect(moveId(['a', 'b', 'c'], 'a', 9)).toEqual(['b', 'c', 'a'])
  expect(moveId(['a', 'b'], 'x', 0)).toEqual(['a', 'b'])
})

test('dropping_before_or_after_a_photo', () => {
  const ids = ['a', 'b', 'c', 'd']
  expect(moveId(ids, 'a', dropIndex(ids, 'a', 'c', false))).toEqual(['b', 'a', 'c', 'd'])
  expect(moveId(ids, 'a', dropIndex(ids, 'a', 'c', true))).toEqual(['b', 'c', 'a', 'd'])
  expect(moveId(ids, 'd', dropIndex(ids, 'd', 'a', false))).toEqual(['d', 'a', 'b', 'c'])
})

test('broken_order_is_cleaned', () => {
  const a = 'a'.repeat(24)
  expect(sanitizeOrder([a, a, 5, '../x'])).toEqual([a])
  expect(sanitizeOrder('x')).toEqual([])
})
