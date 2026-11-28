import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest'
import { keyboardFocus } from './keyboard'

const destroyers: (() => void)[] = []

function field(calls: boolean[]) {
  const input = document.createElement('input')
  document.body.append(input)
  const action = keyboardFocus(input, (want) => calls.push(want))
  const destroy = () => action?.destroy?.()
  destroyers.push(destroy)
  return { input, destroy }
}

const press = (el: Element) => el.dispatchEvent(new Event('pointerdown', { bubbles: true }))

beforeEach(() => vi.useFakeTimers())

afterEach(() => {
  for (const d of destroyers.splice(0)) d()
  vi.restoreAllMocks()
  vi.useRealTimers()
  document.body.innerHTML = ''
})

describe('keyboardFocus', () => {
  test('pressing on the field requests keyboard even when no focus event arrives', () => {
    // Panel tiklamada etkinlesmedigi icin sayfanin odagi yok; Chromium bu durumda focus olayi gondermez.
    const calls: boolean[] = []
    const { input } = field(calls)

    press(input)

    expect(calls).toEqual([true])
  })

  test('leaving the field for another app releases the keyboard', () => {
    const calls: boolean[] = []
    const { input } = field(calls)
    press(input)
    input.focus()

    vi.spyOn(document, 'hasFocus').mockReturnValue(false) // pencere odagi baska uygulamaya gitti
    input.blur()
    vi.advanceTimersByTime(200)

    expect(calls).toEqual([true, false])
  })

  test('focus lost while the panel is being activated is given back to the field', () => {
    // SetForegroundWindow ile etkinlesme odagi bir anligina alandan ceker; pencere odakli kalir.
    const calls: boolean[] = []
    const { input } = field(calls)
    press(input)
    input.focus()
    vi.spyOn(document, 'hasFocus').mockReturnValue(true)

    input.blur()
    vi.advanceTimersByTime(200)

    expect(document.activeElement).toBe(input)
    expect(calls).toEqual([true])
  })

  test('focus moved to another element by activation (no press, no Tab) is given back', () => {
    // Olculen: etkinlesmede WebView2 odagi sayfanin ilk dugmesine tasiyor.
    const calls: boolean[] = []
    const { input } = field(calls)
    const button = document.createElement('button')
    document.body.append(button)
    press(input)
    input.focus()
    vi.spyOn(document, 'hasFocus').mockReturnValue(true)

    button.focus()
    vi.advanceTimersByTime(200)

    expect(document.activeElement).toBe(input)
    expect(calls).toEqual([true])
  })

  test('tabbing to another element releases the keyboard', () => {
    const calls: boolean[] = []
    const { input } = field(calls)
    const button = document.createElement('button')
    document.body.append(button)
    press(input)
    input.focus()
    vi.spyOn(document, 'hasFocus').mockReturnValue(true)

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab' }))
    button.focus()
    vi.advanceTimersByTime(200)

    expect(document.activeElement).toBe(button)
    expect(calls).toEqual([true, false])
  })

  test('pressing somewhere else in the panel releases the keyboard', () => {
    const calls: boolean[] = []
    const { input } = field(calls)
    const button = document.createElement('button')
    document.body.append(button)
    press(input)
    input.focus()
    vi.spyOn(document, 'hasFocus').mockReturnValue(true)

    press(button)
    input.blur()
    vi.advanceTimersByTime(200)

    expect(calls).toEqual([true, false])
  })

  test('moving to another text field keeps the keyboard', () => {
    const calls: boolean[] = []
    const a = field(calls)
    const b = field(calls)
    press(a.input)
    a.input.focus()

    press(b.input)
    b.input.focus()
    vi.advanceTimersByTime(200)

    expect(calls).toEqual([true])
    vi.spyOn(document, 'hasFocus').mockReturnValue(false)
    b.input.blur()
    vi.advanceTimersByTime(200)
    expect(calls).toEqual([true, false])
  })

  test('removing a field that holds the keyboard releases it', () => {
    const calls: boolean[] = []
    const { input, destroy } = field(calls)
    press(input)

    destroy()

    expect(calls).toEqual([true, false])
  })

  test('removing a field that never asked does not send anything', () => {
    const calls: boolean[] = []
    const { destroy } = field(calls)

    destroy()

    expect(calls).toEqual([])
  })
})
