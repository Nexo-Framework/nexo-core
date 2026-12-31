# Livree Nexo 6

1. `estrai.cs.txt` (CodeWalker.Core, progetto in `progetto.csproj.txt`): `estrai tex bati2,sanchez,massacro2,jester2,dominator2,gauntlet2,buffalo3 <cartella di GTA V>` legge dalla tua copia di GTA la forma dei mezzi (`tex/*.tri`). Quei file sono di Rockstar: non vanno pubblicati.
2. `disegna.py` (Pillow, numpy e `nexo6.png`, che sta in `nexo_rbring/ui`) disegna `png/<mezzo>.png`. Posto e grandezza delle scritte in `mezzi.json`, in metri.
3. `vedi.py` (Blender) e `unisci.py` fanno le anteprime; `dds.py` e `ytd.cs.txt` scrivono `nexo_livree/stream/nexo_livree.ytd`.

EN: the liveries are painted from the 3D position of each texel, read from your own copy of GTA V. Never publish the extracted `tex` folder.
