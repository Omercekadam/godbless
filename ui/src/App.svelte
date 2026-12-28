<script lang="ts">
  import { onMount } from 'svelte'
  import FirstRun from './components/FirstRun.svelte'
  import NewsView from './components/NewsView.svelte'
  import Panel from './components/Panel.svelte'
  import QuickNote from './components/QuickNote.svelte'
  import Settings from './components/Settings.svelte'
  import { bridge } from './lib/bridge'
  import { createPersist } from './lib/settings/persist'
  import { createAppState } from './lib/state/app.svelte'

  const app = createAppState(bridge, createPersist(bridge))

  onMount(() => {
    void app.start()
    return () => app.destroy()
  })
</script>

{#if app.state.ready && app.state.profiles}
  {#if app.state.view === 'settings'}
    <Settings {app} />
  {:else}
    <Panel {app} />
  {/if}
  {#if app.state.quickNote}
    <QuickNote {app} />
  {/if}
  <!-- Kendiliginden acilir; oyun modunda bekler. -->
  {#if app.state.news && app.state.perfMode === 'normal'}
    <NewsView {app} />
  {/if}
  {#if !app.state.settings.firstRunDone}
    <FirstRun {app} />
  {/if}
{/if}
