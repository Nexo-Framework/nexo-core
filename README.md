<p align="center"><img src="listing/icona.png" width="128" alt="NEXO"></p>

# NEXO Core

Framework gratuito e aperto per server **FiveM Legacy**, scritto da zero in C#. *English below.*

**Versione 0.1.0-beta.1: è una beta.** Le prove automatiche passano, ma molte funzioni sono ancora da provare in gioco con più persone. Prima di usarla per un server vero, provala sul tuo computer.

- Full RP e Semi RP: lavori, economia, veicoli, case, telefono, polizia, medici, negozi
- Arena, Gungame, Duello, Drift e Gang War
- Pannello admin in gioco (F10) con permessi per lo staff
- Italiano e inglese, con una sola impostazione
- Nessun database da installare
- Ponti per script ESX, QBCore e Qbox: leggi prima [COMPATIBILITA.md](COMPATIBILITA.md), che dice cosa è stato provato e cosa no

[Sito e documentazione](https://claude.ai/artifact/DP4vMh4qFUEAmKZc4PFfEk) · [Discord](https://discord.gg/s47Ghp29hf) · [YouTube](https://www.youtube.com/@nexoframework)

## Installazione con txAdmin (consigliata)

Servono un PC Windows, GTA V Legacy, [FiveM](https://fivem.net) e una chiave gratuita, che si crea su [portal.cfx.re](https://portal.cfx.re).

1. Scarica il server FiveM da [questa pagina](https://docs.fivem.net/docs/server-download/): **FiveM/RedM**, **Windows**, **Recommended**. Scompattalo in una cartella nuova, per esempio `C:\nexo\server`.
2. Doppio clic su `FXServer.exe`: si apre txAdmin nel browser. Collega il tuo account Cfx.re.
3. Quando chiede il tipo di installazione scegli **Remote URL Template** e incolla:

   ```text
   https://raw.githubusercontent.com/Nexo-Framework/nexo-core/main/txadmin/recipe.yaml
   ```

4. Incolla la tua chiave quando la chiede e avvia la ricetta.
5. Apri FiveM, premi F8 e scrivi `connect 127.0.0.1`.

## Installazione a mano

1. Su questa pagina premi **Code > Download ZIP** e scompatta, per esempio in `C:\nexo`.
2. Scarica il server FiveM come al punto 1 qui sopra e scompattalo dentro la cartella `server`: deve esistere `server\FXServer.exe`.
3. Doppio clic su `avvia_server.bat`. La prima volta apre un file: metti la tua chiave tra le virgolette, salva, chiudi e rilancia.
4. Apri FiveM, premi F8 e scrivi `connect 127.0.0.1`.

## Con un agente IA

Dai al tuo agente la cartella del progetto e scrivi: «Leggi AGENTS.md e aiutami ad avviare il mio server». La chiave mettila tu nel file: non incollarla in chat.

## Chi può entrare

Di fabbrica **solo il computer che ospita il server**, così provi senza aprire niente a internet. Discord, Steam e anti-cheat sono spenti e non servono. Per far entrare gli altri segui [AGENTS.md](AGENTS.md#aprire-il-server-agli-altri).

## Licenza

[GPL-3.0](LICENSE): puoi usarlo, modificarlo e ridistribuirlo gratis. Se distribuisci una versione modificata devi condividerne il codice con la stessa licenza. Componenti di terzi: [LICENZE_TERZI.md](LICENZE_TERZI.md).

NEXO non è affiliato a Rockstar Games, Take-Two o Cfx.re.

---

# English

Free and open framework for **FiveM Legacy** servers, written from scratch in C#.

**Version 0.1.0-beta.1 is a beta.** Automated tests pass, but many features still need in-game testing with several players. Try it on your own computer before running a real server.

- Full RP and Semi RP: jobs, economy, vehicles, houses, phone, police, medics, shops
- Arena, Gungame, Duel, Drift and Gang War
- In-game admin panel (F10) with staff permissions
- Italian and English, with a single setting
- No database to install
- Bridges for ESX, QBCore and Qbox scripts: read [COMPATIBILITA.md](COMPATIBILITA.md) first (in Italian), it lists what has been tested

## Install with txAdmin (recommended)

You need a Windows PC, GTA V Legacy, [FiveM](https://fivem.net) and a free key from [portal.cfx.re](https://portal.cfx.re).

1. Download the FiveM server from [this page](https://docs.fivem.net/docs/server-download/): **FiveM/RedM**, **Windows**, **Recommended**. Extract it to a new folder, such as `C:\nexo\server`.
2. Double-click `FXServer.exe`: txAdmin opens in your browser. Link your Cfx.re account.
3. When asked for the deployment type choose **Remote URL Template** and paste:

   ```text
   https://raw.githubusercontent.com/Nexo-Framework/nexo-core/main/txadmin/recipe.yaml
   ```

4. Paste your key when asked and run the recipe.
5. For English, set `setr ench_lang "en"` in `server.cfg` and restart.
6. Open FiveM, press F8 and type `connect 127.0.0.1`.

## Manual install

1. On this page press **Code > Download ZIP** and extract it, for example to `C:\nexo`.
2. Download the FiveM server as above and extract it into the `server` folder: `server\FXServer.exe` must exist.
3. Double-click `avvia_server.bat`. The first time it opens a file: put your key between the quotes, save, close and run it again.
4. Open FiveM, press F8 and type `connect 127.0.0.1`.

## With an AI agent

Give your agent the project folder and write: "Read AGENTS.md and help me start my server". Put the key in the file yourself: do not paste it in the chat.

## Who can join

By default **only the computer that hosts the server**, so you can test without opening anything to the internet. Discord, Steam and anti-cheat are off and not needed. To let others in, see [AGENTS.md](AGENTS.md#aprire-il-server-agli-altri).

## License

[GPL-3.0](LICENSE): use, change and share it for free. If you distribute a modified version you must share its code under the same license. Third-party components: [LICENZE_TERZI.md](LICENZE_TERZI.md).

NEXO is not affiliated with Rockstar Games, Take-Two or Cfx.re.
