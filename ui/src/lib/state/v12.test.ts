import { fireEvent, render } from '@testing-library/svelte'
import { flushSync } from 'svelte'
import { afterEach, describe, expect, test } from 'vitest'
import { fakeHost, flush } from '../../test/fakeHost'
import CalendarModule from '../../components/CalendarModule.svelte'
import CardsModule from '../../components/CardsModule.svelte'
import HabitsModule from '../../components/HabitsModule.svelte'
import { CARD_DRAG } from '../cards/cards'
import { activeProfile } from '../profiles/profiles'
import { createPersist } from '../settings/persist'
import { createAppState, type AppState } from './app.svelte'

let app: AppState | null = null
afterEach(() => {
  app?.destroy()
  app = null
})

const NOW = new Date(2026, 11, 16, 20, 0).getTime()
async function started(stored: object = {}) {
  const host = fakeHost({ settings: { firstRunDone: true, modulesVersion: 7 }, ...stored })
  app = createAppState(host.bridge, createPersist(host.bridge, 0), () => NOW)
  await app.start()
  await flush()
  return { host, app }
}
const props = (a: AppState) => ({ app: a, size: 'm' as const, layout: 'full' as const })
const habit = (days: string[]) => ({ habits: { items: [{ id: 'a', name: 'Su iç', color: 'ok', createdAt: 0, days }] } })

describe('gunluk takip karti', () => {
  test('marking_today_is_saved_and_grows_the_streak', async () => {
    const { host, app } = await started(habit(['2026-12-14', '2026-12-15']))
    const view = render(HabitsModule, props(app))
    expect(view.getByText('🔥 2')).toBeTruthy()
    expect(view.getByText('Bugün 0/1')).toBeTruthy()
    await fireEvent.click(view.getByRole('button', { name: /^Su iç, 16 Aralık/ }))
    expect(view.getByText('🔥 3')).toBeTruthy()
    await flush()
    const saved = host.sent('store.save').filter((m) => m.data.key === 'habits').at(-1)
    expect(JSON.parse(saved!.data.json as string).items[0].days).toEqual(['2026-12-14', '2026-12-15', '2026-12-16'])
  })

  test('name_opens_the_graph_and_delete_asks_first', async () => {
    const { app } = await started(habit(['2026-12-15']))
    const view = render(HabitsModule, props(app))
    expect(view.queryByRole('img')).toBeNull()
    await fireEvent.click(view.getByText('Su iç'))
    expect(view.getByRole('img', { name: 'Su iç: son 26 hafta' })).toBeTruthy()
    await fireEvent.click(view.getByText('Sil'))
    expect(app.state.habits.items).toHaveLength(1)
    await fireEvent.click(view.getByText('Geçmişiyle silinsin mi?'))
    expect(app.state.habits.items).toHaveLength(0)
  })

  test('strip_offers_only_today', async () => {
    const { app } = await started(habit([]))
    const view = render(HabitsModule, { ...props(app), layout: 'strip' })
    expect(view.getAllByRole('button', { name: /^Su iç, / })).toHaveLength(1)
  })
})

describe('takvim', () => {
  test('task_added_on_a_day_appears_on_the_board', async () => {
    const { app } = await started()
    const view = render(CalendarModule, props(app))
    expect(view.getByText('Aralık 2026')).toBeTruthy()
    await fireEvent.click(view.getByRole('button', { name: /^20 Aralık/ }))
    await fireEvent.click(view.getByRole('button', { name: 'Bu güne görev ekle' }))
    const input = view.getByLabelText('Yeni tarihli görev')
    await fireEvent.input(input, { target: { value: 'fatura öde' } })
    await fireEvent.keyDown(input, { key: 'Enter' })
    expect(app.state.cards.items).toHaveLength(1)
    expect(app.state.cards.items[0]).toMatchObject({ text: 'fatura öde', column: 'next', due: '2026-12-20' })
    expect(view.getByRole('button', { name: /^20 Aralık.*, 1 görev/ })).toBeTruthy()
  })

  test('dropping_a_card_on_a_day_dates_it', async () => {
    const { app } = await started({ cards: { items: [{ id: 'k', text: 'sunum', column: 'today' }] } })
    const board = render(CardsModule, props(app))
    const view = render(CalendarModule, props(app))
    const data = { types: [CARD_DRAG], getData: (t: string) => (t === CARD_DRAG ? 'k' : '') }
    await fireEvent.drop(view.getByRole('button', { name: /^18 Aralık/ }), { dataTransfer: data })
    flushSync()
    expect(app.state.cards.items[0]).toMatchObject({ column: 'next', due: '2026-12-18' })
    expect(board.getByText('18 Ara')).toBeTruthy()
  })

  test('tasks_whose_day_came_while_closed_are_moved_at_start', async () => {
    const { app } = await started({ cards: { items: [{ id: 'k', text: 'sunum', column: 'next', due: '2026-12-15' }] } })
    expect(app.state.cards.items[0].column).toBe('today')
  })
})

test('old_profiles_get_the_new_modules_once', async () => {
  const modules = [
    { id: 'clock', size: 's' },
    { id: 'notifications', size: 'l', col: 1 },
  ]
  const items = [{ id: 'a', name: 'A', perfMode: 'normal', layout: 'full', screenId: 'yan', edge: 'right', width: 400, modules }]
  const profiles = { activeId: 'a', gameProfileId: 'a', previousId: null, items }
  const old = await started({ settings: { firstRunDone: true, modulesVersion: 5 }, profiles })
  const got = activeProfile(old.app.state.profiles!).modules
  expect(got.map((m) => m.id)).toEqual(['clock', 'notifications', 'habits', 'calendar', 'spectrum'])
  expect(got[2].col).toBe(1)
  old.app.destroy()
  expect(activeProfile((await started({ profiles })).app.state.profiles!).modules).toHaveLength(2)
})
