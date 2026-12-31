import { create } from 'zustand';
import { tr } from '../../lib/i18n';
import { onNuiMessage, toMod } from '../../lib/nui';
import { RadioEngine } from './engine';
import type { DeckState, GameMessage, Mix, Prefs, Station } from './types';

const NOTICE_MS = 3200, SEEK_MS = 420, SAVE_MS = 250;

interface RadioState {
  stations: Station[]; prefs: Prefs; tuner: boolean;
  /** stazione sotto l'ago o scelta nel pannello, '' = spenta */
  selected: string;
  /** stazione appena accesa da mostrare per poco, null = niente */
  notice: string | null;
  decks: Record<string, DeckState>; mix: Mix;
}

export const useRadio = create<RadioState>(() => ({
  stations: [], prefs: { volume: 55, resume: true, outside: true, duck: true, hiss: true, last: '' }, tuner: false, selected: '', notice: null, decks: {}, mix: { own: '', duck: 1, sources: [] },
}));

export const engine = new RadioEngine((id, state) => useRadio.setState((s) => {
  const decks = { ...s.decks };
  if (state) decks[id] = state; else delete decks[id];
  return { decks };
}));

export const statusOf = (s: RadioState): { text: string; live: boolean } => {
  if (!s.selected) return { text: tr('Radio spenta'), live: false };
  const deck = s.decks[s.selected];
  if (deck === 'error') return { text: tr('Non raggiungibile, riprovo'), live: false };
  return deck === 'playing' && s.mix.own === s.selected ? { text: tr('In onda'), live: true } : { text: tr('Sintonizzo'), live: false };
};

let noticeTimer: ReturnType<typeof setTimeout> | undefined, seekTimer: ReturnType<typeof setTimeout> | undefined, saveTimer: ReturnType<typeof setTimeout> | undefined;

function applyPrefs(prefs: Prefs): void {
  useRadio.setState({ prefs });
  engine.setPrefs(prefs.volume, prefs.hiss);
}

function receive(m: GameMessage): void {
  const s = useRadio.getState();
  switch (m.action) {
    case 'init':
      engine.setStations(m.stations);
      useRadio.setState({ stations: m.stations });
      applyPrefs(m.prefs);
      break;
    case 'mix': {
      const mix = { own: m.own, duck: m.duck, sources: m.sources };
      useRadio.setState({ mix });
      engine.setMix(mix);
      break;
    }
    case 'tuner':
      if (m.open && s.tuner && m.id !== s.selected) {
        engine.setSeeking(true);
        clearTimeout(seekTimer);
        seekTimer = setTimeout(() => engine.setSeeking(false), SEEK_MS);
      }
      useRadio.setState({ tuner: m.open, selected: m.id, notice: null });
      if (s.prefs.volume !== m.volume) applyPrefs({ ...s.prefs, volume: m.volume });
      break;
    case 'tuned':
      useRadio.setState({ selected: m.id, notice: m.id });
      clearTimeout(noticeTimer);
      noticeTimer = setTimeout(() => useRadio.setState({ notice: null }), NOTICE_MS);
      break;
    case 'prefs':
      if (!m.open) break;
      useRadio.setState({ selected: m.id, notice: null });
      applyPrefs(m.prefs);
      break;
  }
}
onNuiMessage<{ msg: GameMessage }>('radio', (m) => receive(m.msg));

export function change(patch: Partial<Prefs>): void {
  applyPrefs({ ...useRadio.getState().prefs, ...patch });
  clearTimeout(saveTimer);
  saveTimer = setTimeout(() => void toMod('radio', 'prefs', JSON.stringify(useRadio.getState().prefs)), SAVE_MS);
}

export function tune(id: string): void {
  useRadio.setState({ selected: id });
  void toMod('radio', 'tune', id);
}
