<script lang="ts">
  import { parseLines } from '../lib/cards/checklist'

  // Notun satirlari: maddeler tiklanan kutuyla, digerleri yaziyla. skipFirst: ilk satir baslik olarak gorunuyor.
  let { text, ontoggle, max = Infinity, skipFirst = false }: { text: string; ontoggle: (line: number) => void; max?: number; skipFirst?: boolean } = $props()

  const lines = $derived(
    parseLines(text)
      .map((l, i) => ({ ...l, i }))
      .slice(skipFirst ? 1 : 0)
      .slice(0, max),
  )
</script>

{#each lines as l (l.i)}
  {#if l.kind === 'item'}
    <span class="item" class:done={l.done}>
      <button type="button" class="check" role="checkbox" aria-checked={l.done} aria-label={l.text || 'Boş madde'} onclick={(e) => (e.stopPropagation(), ontoggle(l.i))}>
        {#if l.done}<svg viewBox="0 0 16 16" aria-hidden="true"><path d="m4 8.4 2.6 2.6L12 5.4" /></svg>{/if}
      </button>
      <span class="what">{l.text}</span>
    </span>
  {:else}
    <span class="line">{l.text || ' '}</span>
  {/if}
{/each}

<style>
  .item {
    display: flex;
    align-items: baseline;
    gap: 0.5em;
    min-width: 0;
  }
  .item .check {
    transform: translateY(0.18em);
  }
  .what,
  .line {
    min-width: 0;
    overflow-wrap: anywhere;
  }
  .line {
    display: block;
    white-space: pre-wrap;
  }
  .done .what {
    opacity: 0.62;
    text-decoration: line-through;
  }
</style>
