import { describe, expect, test } from 'vitest'
import type { MediaState } from '../bridge/types'
import { lineAt, lyricsKey, pickSession, rememberLyrics, untilNext, windowAround, type LyricsData } from './lyrics'

const lines = [
  { t: 1000, text: 'a' },
  { t: 3000, text: 'b' },
  { t: 3000, text: 'b2' },
  { t: 7000, text: 'c' },
]

describe('lyrics', () => {
  test('lineAt finds last started line', () => {
    expect(lineAt(lines, 0)).toBe(-1)
    expect(lineAt(lines, 1000)).toBe(0)
    expect(lineAt(lines, 2999)).toBe(0)
    expect(lineAt(lines, 3000)).toBe(2)
    expect(lineAt(lines, 99_000)).toBe(3)
    expect(lineAt([], 5)).toBe(-1)
  })

  test('untilNext gives the wait to the next line or null at the end', () => {
    expect(untilNext(lines, 0)).toBe(1000)
    expect(untilNext(lines, 2500)).toBe(500)
    expect(untilNext(lines, 7000)).toBeNull()
  })

  test('windowAround centers and clamps', () => {
    expect(windowAround(3, 1, 7)).toEqual([0, 3])
    expect(windowAround(20, 10, 3)).toEqual([9, 12])
    expect(windowAround(20, -1, 3)).toEqual([0, 3])
    expect(windowAround(20, 19, 7)).toEqual([13, 20])
    expect(windowAround(20, 5, 1)).toEqual([5, 6])
  })

  test('pickSession prefers playing, then current', () => {
    const s = (id: string, status: MediaState['status'], isCurrent: boolean) =>
      ({ sessionId: id, app: id, title: id, artist: 'x', status, positionMs: 0, durationMs: 1, isCurrent }) as MediaState
    expect(pickSession([s('a', 'paused', true), s('b', 'playing', false)])?.sessionId).toBe('b')
    expect(pickSession([s('a', 'playing', false), s('b', 'playing', true)])?.sessionId).toBe('b')
    expect(pickSession([s('a', 'paused', false), s('b', 'paused', true)])?.sessionId).toBe('b')
    expect(pickSession([])).toBeUndefined()
  })

  test('rememberLyrics keeps the newest entries', () => {
    const d = (n: number): LyricsData => ({ title: `t${n}`, artist: 'a', status: 'none', lines: null, plain: null })
    let map: Record<string, LyricsData> = {}
    for (let i = 0; i < 12; i++) map = rememberLyrics(map, d(i))
    expect(Object.keys(map)).toHaveLength(10)
    expect(map[lyricsKey('t11', 'a')]).toBeTruthy()
    expect(map[lyricsKey('t1', 'a')]).toBeUndefined()
    map = rememberLyrics(map, { ...d(5), status: 'ok' })
    expect(Object.keys(map)).toHaveLength(10)
    expect(map[lyricsKey('t5', 'a')].status).toBe('ok')
  })
})
