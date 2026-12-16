import { fireEvent, render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import type { Component } from 'svelte'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { fakeHost, flush } from '../../test/fakeHost'
import AudioModule from '../../components/AudioModule.svelte'
import CalendarModule from '../../components/CalendarModule.svelte'
import ClaudeUsageModule from '../../components/ClaudeUsageModule.svelte'
import HabitsModule from '../../components/HabitsModule.svelte'
import MediaModule from '../../components/MediaModule.svelte'
import NetworkModule from '../../components/NetworkModule.svelte'
import SystemModule from '../../components/SystemModule.svelte'
import { activeProfile, type ModuleSize } from '../profiles/profiles'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

// Boyut kurali: S ozet, M olagan, L ayrintili; seritte S ve M ozet, L tam gorunum.
let app: AppState | null = null
beforeEach(() => vi.useFakeTimers({ now: new Date('2026-12-16T12:00:00'), toFake: ['Date'] }))
afterEach(() => {
  vi.useRealTimers()
  app?.destroy()
  app = null
})

type Props = { app: AppState; size: ModuleSize; layout: 'strip' | 'full' }

async function started(stored: object = {}) {
  const host = fakeHost({ settings: { firstRunDone: true, modulesVersion: 7 }, ...stored })
  app = createAppState(host.bridge, createPersist(host.bridge, 0))
  await app.start()
  await flush()
  return { host, app }
}
function html(Module: Component<Props>, size: ModuleSize, layout: 'strip' | 'full' = 'full') {
  const view = render(Module, { app: app!, size, layout })
  flushSync()
  const el = view.container.cloneNode(true) as HTMLElement
  view.unmount()
  return el
}

test('system_network_claude_media_and_audio_are_one_line_when_small', async () => {
  const { host } = await started()
  host.emit('system.stats', { cpu: 10, ramUsedMb: 1024, ramTotalMb: 4096, gpu: { load: 5, tempC: 50, vramUsedMb: 1024, vramTotalMb: 4096 }, uptimeSec: 60, top: [] } as never)
  host.emit('network.stats', { gatewayMs: 1, internetMs: 2, internetAvgMs: 2, internetLoss: 0, downBps: 1, upBps: 1 } as never)
  host.emit('claude.usage', { fiveHour: { usedPercentage: 20, resetsAt: null }, sevenDay: null, receivedAt: Date.now(), error: null } as never)
  host.emit('media.state', { sessionId: 's', app: 'Spotify', title: 'a', artist: 'b', status: 'paused', positionMs: 0, durationMs: 9, isCurrent: true })
  flushSync()
  const details: [Component<Props>, string][] = [
    [SystemModule, '.spark'],
    [NetworkModule, 'dl'],
    [ClaudeUsageModule, '[role=meter]'],
    [MediaModule, '.bar'],
  ]
  for (const [Module, detail] of details) {
    expect(html(Module, 's').querySelector(detail)).toBeNull()
    expect(html(Module, 'm').querySelector(detail)).not.toBeNull()
    expect(html(Module, 'l').querySelector('.large')).not.toBeNull()
    expect(html(Module, 'm', 'strip').querySelector(detail)).toBeNull()
    expect(html(Module, 'l', 'strip').querySelector(detail)).not.toBeNull()
  }
})

test('small_audio_has_only_output_and_microphone', async () => {
  const { host } = await started()
  const end = { id: 'o', name: 'Kulaklık', volume: 0.4, muted: false }
  host.emit('audio.state', { output: end, input: { ...end, id: 'i' }, outputs: [{ id: 'o', name: 'Kulaklık', isDefault: true }], apps: [{ id: '1', name: 'Discord', volume: 1, muted: false }] } as never)
  flushSync()
  expect(html(AudioModule, 's').querySelectorAll('input[type=range]')).toHaveLength(2)
  expect(html(AudioModule, 'm').querySelectorAll('input[type=range]')).toHaveLength(3)
  expect(html(AudioModule, 'm').querySelector('select')).not.toBeNull()
})

test('calendar_is_a_week_a_month_or_a_month_with_upcoming_tasks', async () => {
  const { app } = await started()
  app.cards.addDated('Fatura', '2026-12-19')
  app.cards.addDated('Sunum', '2026-12-17')
  expect(html(CalendarModule, 's').querySelectorAll('.day')).toHaveLength(7)
  expect(html(CalendarModule, 'm').querySelectorAll('.day')).toHaveLength(42)
  // M yalnizca yarini yazar.
  expect([...html(CalendarModule, 'm').querySelectorAll('.soon .text')].map((e) => e.textContent)).toEqual(['Sunum'])
  expect([...html(CalendarModule, 'l').querySelectorAll('.soon .text')].map((e) => e.textContent)).toEqual(['Sunum', 'Fatura'])
  const view = render(CalendarModule, { app, size: 's', layout: 'full' })
  await fireEvent.click(view.getByLabelText('Sonraki hafta'))
  expect([...view.container.querySelectorAll('.day')].map((d) => d.textContent?.trim())).toEqual(['21', '22', '23', '24', '25', '26', '27'])
})

test('large_habits_show_the_graph_without_a_click', async () => {
  const { app } = await started()
  app.habits.add('Spor')
  expect(html(HabitsModule, 's').querySelectorAll('.day')).toHaveLength(1)
  expect(html(HabitsModule, 'm').querySelectorAll('.day')).toHaveLength(7)
  expect(html(HabitsModule, 'm').querySelector('.map')).toBeNull()
  expect(html(HabitsModule, 'l').querySelector('.map')).not.toBeNull()
})

// v1.2'den gelen: S ile M ayni gorunuyordu, duzen degismemeli; spektrum yine de bir kez eklenir.
test('upgrade_from_1_2_keeps_the_look_and_adds_only_the_spectrum', async () => {
  const modules = [{ id: 'system', size: 's' }, { id: 'notes', size: 's' }, { id: 'cards', size: 'l' }]
  const items = [{ id: 'a', name: 'A', perfMode: 'normal', layout: 'full', screenId: 'yan', edge: 'right', width: 400, modules }]
  const { app } = await started({ settings: { firstRunDone: true, modulesVersion: 6 }, profiles: { activeId: 'a', gameProfileId: 'a', previousId: null, items } })
  expect(activeProfile(app.state.profiles!).modules).toEqual([
    { id: 'system', size: 'm' }, { id: 'notes', size: 's' }, { id: 'cards', size: 'l' }, { id: 'spectrum', size: 'm' },
  ])
})
