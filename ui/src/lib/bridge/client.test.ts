import { describe, expect, test, vi } from 'vitest'
import { createBridge, type Transport } from './client'

function fakeTransport() {
  let listener: ((json: string) => void) | null = null
  const posted: string[] = []
  const transport: Transport = {
    post: (json) => posted.push(json),
    subscribe: (cb) => {
      listener = cb
      return () => {
        listener = null
      }
    },
  }
  return { transport, posted, emit: (json: string) => listener?.(json) }
}

describe('bridge client', () => {
  test('dispatches events to handlers by type', () => {
    const t = fakeTransport()
    const bridge = createBridge(t.transport)
    const game = vi.fn()
    const perf = vi.fn()
    bridge.on('game.state', game)
    bridge.on('perf.mode', perf)

    t.emit('{"type":"game.state","data":{"active":true,"process":"cs2"}}')

    expect(game).toHaveBeenCalledWith({ active: true, process: 'cs2' })
    expect(perf).not.toHaveBeenCalled()
  })

  test('unsubscribe stops delivery', () => {
    const t = fakeTransport()
    const bridge = createBridge(t.transport)
    const game = vi.fn()
    const off = bridge.on('game.state', game)

    off()
    t.emit('{"type":"game.state","data":{"active":true,"process":"cs2"}}')

    expect(game).not.toHaveBeenCalled()
  })

  test('send serializes type and data', () => {
    const t = fakeTransport()
    const bridge = createBridge(t.transport)

    bridge.send('app.focus', { aumid: 'x' })

    expect(t.posted).toEqual(['{"type":"app.focus","data":{"aumid":"x"}}'])
  })

  test('ignores malformed and unknown messages', () => {
    const t = fakeTransport()
    const bridge = createBridge(t.transport)
    const game = vi.fn()
    bridge.on('game.state', game)

    expect(() => {
      t.emit('{')
      t.emit('[]')
      t.emit('{"type":"bilinmeyen","data":{}}')
      t.emit('{"data":{}}')
    }).not.toThrow()
    expect(game).not.toHaveBeenCalled()
  })
})
