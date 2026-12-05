import { waitLevel, type Card, type Thresholds } from './board'
import { stripBidi } from './parse'

// Oncelik kurallari, anahtar kelime ve siralama (spec 6.5).

export type Priority = 'important' | 'normal' | 'silent'

export type Rules = { byKey: Record<string, Priority>; keywords: string[] }

export const DEFAULT_RULES: Rules = { byKey: {}, keywords: [] }

export type BoardView = {
  important: Card[]
  normal: Card[]
  old: Card[]
  silent: { conversations: number; messages: number }
}

export function setPriority(rules: Rules, key: string, priority: Priority): Rules {
  const byKey = { ...rules.byKey }
  if (priority === 'normal') delete byKey[key]
  else byKey[key] = priority
  return { ...rules, byKey }
}

// Turkce kurallarla kucuk harfe cevirip (I→ı, İ→i) yon karakterlerini atarak alt dize eslesmesi.
const normalize = (value: string) => stripBidi(value).toLocaleLowerCase('tr-TR')

export function keywordMatcher(keywords: string[]): (text: string) => boolean {
  const needles = keywords.map((k) => normalize(k).trim()).filter(Boolean)
  return (text) => {
    if (needles.length === 0) return false
    const haystack = normalize(text)
    return needles.some((needle) => haystack.includes(needle))
  }
}

export function priorityOf(card: Card, rules: Rules): Priority {
  if (card.mentioned) return 'important'
  return rules.byKey[card.key] ?? 'normal'
}

const byRecency = (a: Card, b: Card) => b.lastAt - a.lastAt

export function buildView(cards: Card[], rules: Rules, now: number, t: Thresholds): BoardView {
  const view: BoardView = { important: [], normal: [], old: [], silent: { conversations: 0, messages: 0 } }
  for (const card of cards) {
    const priority = priorityOf(card, rules)
    if (priority === 'important') view.important.push(card)
    else if (priority === 'silent') {
      view.silent.conversations += 1
      view.silent.messages += card.count
    } else if (waitLevel(card, now, t) === 'old') view.old.push(card)
    else view.normal.push(card)
  }
  view.important.sort(byRecency)
  view.normal.sort(byRecency)
  view.old.sort(byRecency)
  return view
}
