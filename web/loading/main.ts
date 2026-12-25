import { mount } from 'svelte';
import { EN } from '../src/lib/en';
import { setLang } from '../src/lib/i18n';
import Loading from './Loading.svelte';

const w = window as { nuiHandoverData?: { lang?: string }; NEXO?: { lang?: string } };
const demo = !('invokeNative' in window);

// Qui gli script di gioco non girano ancora: la lingua arriva dall'ingresso (deferrals.handover in ServerMain.Access.cs).
// config.js può imporla a mano; nel browser vale ?lang=en.
setLang(w.NEXO?.lang || w.nuiHandoverData?.lang || (demo ? new URLSearchParams(location.search).get('lang') : ''), EN);
mount(Loading, { target: document.body, props: { demo } });
