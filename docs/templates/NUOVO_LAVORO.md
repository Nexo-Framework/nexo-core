# Template - nuovo lavoro RP

Un lavoro è **solo configurazione**: non si compila nulla e non si tocca `src/`. Si modifica `server-data/resources/[nexo]/ench_jobs/config/lavori.cfg`, poi `restart ench_jobs` in console. Il file spiega ogni voce; un lavoro scritto male viene saltato e la console dice quale riga correggere.

## 1. Copia una sezione

Scegli il tipo più vicino a ciò che vuoi:

| `tipo` | Come funziona | Voci tipiche |
|---|---|---|
| `consegne` | giro di tappe, poi si torna in sede | `tappe`, `durata`, `compito`, `gesto`, `paga_compito`, `paga_fine_giro`, `punti` |
| `corse` | carica un passeggero e lo porta a destinazione | `paga_compito`, `paga_km`, `punti` |
| `interventi` | una chiamata alla volta in giro per la città | `durata`, `compito`, `scena` (`auto` o `ferito`), `gesto`, `paga_compito`, `punti` |
| `libero` | solo turno, gradi e paga: i compiti li fanno i giocatori o un altro script | `poteri` (facoltativo), `armi_servizio`, `armatura_servizio` |

Le voci comuni (tutte facoltative tranne nome, tipo, sede e gradi):

- `nome`, `descrizione`, `icona` (sprite blip), `colore`
- `assunzione = libera` (chiunque al centro impiego) oppure `invito` (solo l'ultimo grado o un admin)
- `sede = x,y,z[,dir]` (dal gioco: `F8` → `pos`)
- `posto_auto = x,y,z,dir` e `auto = modello` (veicolo di servizio, se il lavoro ne usa uno)
- `punti = nome` che rimanda a una sezione `[punti: nome]` con righe `punto = x,y,z`, oppure righe `punto = x,y,z` nella sezione stessa

## 2. Regole e denaro

- `grado = Nome | paga ogni 10 minuti | aumento % sui compiti | compiti per arrivarci oppure nomina`. I gradi vanno dal primo all'ultimo; l'ultimo è il capo.
- `cassa = si|no` (default `si`): cassa del lavoro sul conto `society:<lavoro>`, gestita dall'app **Lavori** del telefono. `grado_cassa` (numero o nome del grado, default ultimo grado) decide chi vede saldo e movimenti, preleva ed emette fatture.
- `stipendio = si|no` (default `si`) e `stipendi_ogni` (60..3600 s; default da `[generale]`, 600): stipendio automatico a chi è in turno.
- `deposito = posti | kg | grado minimo` (default `50 | 200 | 0`): deposito comune dei colleghi, `stash:job:<lavoro>`.

## 3. Poteri speciali

- `poteri = polizia` abilita arresto, multa e scarcerazione anticipata (M4). Le regole stanno in `src/Logic/Justice.cs`, il flag viene pubblicato in `ench_jobroles` e vale per qualunque nome di lavoro, non solo `police`.
- `armi_servizio = WEAPON_PISTOL:48,WEAPON_NIGHTSTICK:1` e `armatura_servizio = 0..100`: date all'inizio del turno, tolte a fine turno.
- `rianima = si`: chi è in turno può rialzare a terra i giocatori feriti (usato dal lavoro `medico`).

## 4. Esempio minimo

```ini
[giardiniere]
nome = Giardiniere
descrizione = Taglia l'erba dei parchi della città.
tipo = consegne
assunzione = libera
cassa = si
grado_cassa = 1
sede = -265.0,-963.6,31.2
posto_auto = -270.0,-960.0,31.0,90
auto = mower
icona = 478
colore = 47
tappe = 4
durata = 4
compito = Taglio
gesto = WORLD_HUMAN_CLIPBOARD
paga_compito = 60
paga_fine_giro = 100
punti = negozi
grado = Apprendista | 80 | 0 | 0
grado = Giardiniere | 120 | 10 | 30
grado = Capo giardiniere | 180 | 25 | nomina
```

## 5. Prova

1. `restart ench_jobs` e guarda la console: deve comparire il nuovo lavoro in `[ench_jobs] lavori pronti: ...`, senza righe di errore.
2. In gioco entra in Full RP o Semi RP, vai al centro impiego (o fai `lavoro <id> <lavoro> [grado]` da admin) e prendi il turno.
3. Controlla blip, veicolo di servizio, tappe, paga, cassa e stipendio. Se cambi coordinate, usa `pos` in `F8`.

Non serve `build.ps1`. Se aggiungi un lavoro al file di casa, i test di logica controllano che `lavori.cfg` si legga senza errori: rilancia `test.ps1 -SkipSim -SkipLua` (vedi `docs/TESTING.md`).
