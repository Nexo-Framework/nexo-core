import { mount } from 'svelte';
import { EN } from '../src/lib/en';
import { setLang } from '../src/lib/i18n';
import Screen from './Screen.svelte';

setLang(new URLSearchParams(location.search).get('lang'), EN); // la scrive nell'indirizzo ScreenClient.cs
mount(Screen, { target: document.body });
