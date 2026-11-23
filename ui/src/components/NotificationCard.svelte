<script lang="ts">
  import type { Card, WaitLevel } from '../lib/notifications/board'
  import type { Priority } from '../lib/notifications/rules'
  import { formatWaiting } from '../lib/notifications/time'

  // Bekleyen kart (spec 6.3): sohbet, soluk uygulama isareti, sayac, onizleme, bekleme suresi.
  // Metin her zaman duz metin olarak basilir.
  let {
    card,
    now,
    level,
    priority,
    hidden,
    reminder = false,
    onOpen,
    onMenu,
  }: {
    card: Card
    now: number
    level: WaitLevel
    priority: Priority
    hidden: boolean
    reminder?: boolean
    onOpen: (key: string) => void
    onMenu: (event: MouseEvent, key: string) => void
  } = $props()

  const preview = $derived(
    hidden ? '•••' : card.isGroup && card.lastText ? `${card.lastSender}: ${card.lastText}` : card.lastText,
  )
</script>

<button
  type="button"
  class="card"
  class:important={priority === 'important'}
  class:old={level === 'old'}
  data-card
  onclick={() => onOpen(card.key)}
  oncontextmenu={(event) => {
    event.preventDefault()
    onMenu(event, card.key)
  }}
>
  <span class="row">
    <span class="app" aria-hidden="true">{card.app.slice(0, 1)}</span>
    <span class="name">{card.conversation}</span>
    {#if card.count > 1}<span class="count num">· {card.count}</span>{/if}
    <span class="wait num" class:warn={level === 'waiting'}>{formatWaiting(now - card.firstAt)}</span>
  </span>
  {#if reminder}<span class="tag">Hatırlatma</span>{/if}
  {#if preview}<span class="preview">{preview}</span>{/if}
</button>

<style>
  .card {
    display: flex;
    flex-direction: column;
    gap: 2px;
    width: 100%;
    padding: 8px 10px;
    border: 0;
    border-left: 3px solid transparent;
    border-radius: 0;
    background: transparent;
    color: var(--text);
    font: inherit;
    text-align: left;
    cursor: pointer;
  }
  .card:hover {
    background: color-mix(in srgb, var(--text) 5%, transparent);
  }
  .card.important {
    border-left-color: var(--important);
  }
  .card.old {
    opacity: 0.6;
  }
  .row {
    display: flex;
    align-items: baseline;
    gap: 6px;
    min-width: 0;
  }
  .app {
    flex: none;
    width: 16px;
    height: 16px;
    border-radius: 4px;
    background: color-mix(in srgb, var(--muted) 25%, transparent);
    color: var(--muted);
    font-size: 11px;
    line-height: 16px;
    text-align: center;
  }
  .name {
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
    font-size: 15px;
    font-weight: 600;
  }
  .count {
    flex: none;
    color: var(--muted);
  }
  .wait {
    flex: none;
    margin-left: auto;
    color: var(--muted);
  }
  .wait.warn {
    color: var(--warn);
  }
  .tag {
    align-self: flex-start;
    padding: 0 6px;
    border-radius: 4px;
    background: color-mix(in srgb, var(--accent) 20%, transparent);
    color: var(--accent);
    font-size: 11px;
    letter-spacing: var(--label-spacing);
  }
  .preview {
    display: -webkit-box;
    -webkit-line-clamp: 2;
    line-clamp: 2;
    -webkit-box-orient: vertical;
    overflow: hidden;
    color: var(--muted);
    overflow-wrap: anywhere;
  }
</style>
