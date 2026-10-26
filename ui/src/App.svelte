<script lang="ts">
  import { onMount } from 'svelte'
  import { bridge, type EventType } from './lib/bridge'

  // Gecici sayfa (Gorev 16'da panelle degisir): kopru durumunu gosterir, gelistirmede olaylari konsola yazar.
  let received = $state(0)

  const events: EventType[] = [
    'notifications.access', 'notifications.snapshot', 'notifications.tick', 'media.state', 'media.removed', 'media.art',
    'game.state', 'perf.mode', 'auto.paused', 'display.changed', 'shell.status', 'shell.dropped', 'hotkey.pressed',
    'hotkeys.status', 'tray.action', 'store.data', 'power.resumed',
  ]

  onMount(() => {
    const offs = events.map((type) =>
      bridge.on(type, (data) => {
        received += 1
        if (import.meta.env.DEV) console.debug('[kopru] olay', type, data)
      }),
    )
    bridge.send('ui.ready', {})
    return () => offs.forEach((off) => off())
  })
</script>

<main class="p-4">
  <h1 class="text-2xl font-semibold">godbless</h1>
  <p class="text-sm opacity-70">Köprüden gelen olay: {received}</p>
</main>
