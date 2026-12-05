import { describe, expect, test } from 'vitest'
import { formatBps, formatUptime, netState, pushHistory, sparkPath, sustained } from './system'

describe('system', () => {
  test('cpu threshold must hold for the configured time', () => {
    const high = sustained(90, 10_000)
    expect(high(95, 0)).toBe(false)
    expect(high(95, 9_000)).toBe(false)
    expect(high(95, 10_000)).toBe(true)
    expect(high(50, 11_000)).toBe(false)
    expect(high(95, 12_000)).toBe(false)
  })

  test('formats rates as bits per second', () => {
    expect(formatBps(null)).toBe('–')
    expect(formatBps(125_000)).toBe('1.0 Mb/sn')
    expect(formatBps(500)).toBe('4 kb/sn')
  })

  test('formats uptime', () => {
    expect(formatUptime(59)).toBe('0 dk')
    expect(formatUptime(3 * 3600 + 5 * 60)).toBe('3 sa 5 dk')
    expect(formatUptime(2 * 86_400 + 3600)).toBe('2 g 1 sa')
  })

  test('tells whether the problem is the modem or outside', () => {
    expect(netState(null, null, false)).toBe('unknown')
    expect(netState(2, 20, true)).toBe('ok')
    expect(netState(2, null, true)).toBe('no-internet')
    expect(netState(null, null, true)).toBe('no-gateway')
  })

  test('history is capped and sparkline is drawn', () => {
    let h: number[] = []
    for (let i = 0; i < 5; i++) h = pushHistory(h, i, 3)
    expect(h).toEqual([2, 3, 4])
    expect(sparkPath([0, 100], 100, 10)).toBe('M0.0,10.0 L100.0,0.0')
    expect(sparkPath([1], 100, 10)).toBe('')
  })
})
