<script lang="ts">
  // Pagina "In arrivo" del menu F5, scritta in Svelte per confrontarla con quella in React (Modes.tsx).
  // Quando una modalità è pronta: toglierla da qui e accendere la sua risorsa, che compare da sola nella prima pagina.
  import { fly } from 'svelte/transition';
  import { Crown, Skull, Target, Trophy, Zap } from '@lucide/svelte';
  import { tr } from '../../lib/i18n';

  const modes = [
    { label: tr('Calcio'), desc: tr('Partite a squadre con palla, porte e punteggio.'), icon: Trophy },
    { label: 'iPower', desc: tr('Duelli in auto: energia, overcharge ed EMP.'), icon: Zap },
    { label: tr('Supereroi'), desc: tr('Superpoteri liberi, da Legion Square.'), icon: Crown },
    { label: 'Zombie', desc: tr('Sopravvivi alle ondate insieme agli altri.'), icon: Skull },
    { label: 'Battle Royale', desc: tr("La zona si stringe. Vince l'ultimo in piedi."), icon: Target },
  ];
</script>

<div class="grid grid-cols-3 gap-3">
  {#each modes as mode, i (mode.label)}
    <div
      in:fly|global={{ y: 14, duration: 220, delay: i * 45 }}
      class="relative flex h-44 flex-col rounded-xl border border-amber-300/25 bg-white/5 p-4 text-left transition-colors hover:border-amber-300/60 hover:bg-white/10"
    >
      <span class="absolute right-3 top-3 flex items-center gap-1 rounded-full bg-amber-400 px-2 py-0.5 text-[10px] font-bold uppercase tracking-wide text-slate-950">
        <Crown size={11} strokeWidth={2.5} /> {tr('In arrivo')}
      </span>
      <mode.icon size={26} class="text-amber-300" />
      <span class="mt-3 text-base font-semibold">{mode.label}<span class="text-amber-300">*</span></span>
      <span class="mt-1 text-xs leading-relaxed text-slate-400">{mode.desc}</span>
    </div>
  {/each}
</div>
<p class="mt-4 text-xs text-slate-400"><span class="text-amber-300">*</span> {tr('In arrivo: non si può ancora giocare.')}</p>
