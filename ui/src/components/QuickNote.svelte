<script lang="ts">
  import { autoFocus } from '../lib/actions/autoFocus'
  import { keyboardFocus } from '../lib/actions/keyboard'
  import type { Column } from '../lib/cards/cards'
  import type { AppState } from '../lib/state/app.svelte'

  // Hizli not (spec 7): kisayolla acilir, panelin ekraninda klavye odagi alir. Enter kaydeder, Esc kapatir.
  let { app }: { app: AppState } = $props()

  let text = $state('')
  let target = $state<'note' | Column>('note')

  function close() {
    app.state.quickNote = false
  }

  function save() {
    if (text.trim()) {
      if (target === 'note') app.notes.add('', text)
      else app.cards.add(text, target)
    }
    close()
  }
</script>

<div class="backdrop" role="presentation" onclick={close}></div>
<div class="box" role="dialog" aria-label="Hızlı not">
  <input
    use:autoFocus
    bind:value={text}
    type="text"
    maxlength="280"
    placeholder="Hızlı not…"
    aria-label="Hızlı not"
    use:keyboardFocus={app.keyboard}
    onkeydown={(e) => {
      if (e.key === 'Enter') save()
      else if (e.key === 'Escape') close()
    }}
  />
  <div class="row">
    <select bind:value={target} aria-label="Nereye">
      <option value="note">Not</option>
      <option value="today">Bugün</option>
      <option value="next">Sırada</option>
    </select>
    <span class="hint">Enter kaydet · Esc kapat</span>
  </div>
</div>

<style>
  .backdrop {
    position: fixed;
    inset: 0;
    background: color-mix(in srgb, var(--bg) 60%, transparent);
  }
  .box {
    position: fixed;
    top: 20%;
    left: 50%;
    transform: translateX(-50%);
    width: min(420px, calc(100% - 24px));
    display: flex;
    flex-direction: column;
    gap: 8px;
    padding: 12px;
    border: 1px solid var(--accent);
    border-radius: var(--radius);
    background: var(--card);
  }
  input {
    padding: 8px 10px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 6px;
    background: var(--bg);
    color: var(--text);
    font: inherit;
    font-size: 15px;
  }
  .row {
    display: flex;
    align-items: center;
    gap: 8px;
  }
  select {
    background: var(--bg);
    color: var(--text);
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 4px;
    font: inherit;
  }
  .hint {
    color: var(--muted);
    font-size: 12px;
  }
</style>
