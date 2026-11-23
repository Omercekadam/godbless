<script lang="ts">
  import { onMount } from 'svelte'
  import Panel from './components/Panel.svelte'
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
  <Panel {app} />
{/if}
