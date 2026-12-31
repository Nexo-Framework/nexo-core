#!/bin/bash
# Compila ogni metodo dei client C# con il motore Mono di FiveM e le sue restrizioni: trova le funzioni vietate prima di entrare in gioco.
# Uso, da nexo-legacy: bash test/mono/prova.sh      Innocui: Nexo.L.get_Culture, Stash.Shape e PrintMembers (nel client non si usano).
# NuiClient e ZombieClient risultano "non compila" perche' il loro avvio chiede funzioni del gioco: li' vale il log di FiveM.
F="$(cygpath -m "$LOCALAPPDATA")/FiveM/FiveM.app"; export W="$(cygpath -m "$TEMP")/nexo-mono"; export D="$HOME/.dotnet/dotnet.exe"; H="$(cygpath -m "$PWD")"
mkdir -p "$W/rt/lib/mono/chk" "$W/w"; cp "$F/bin/mono-2.0-sgen.dll" "$W/rt/"; cp -r "$F/citizen/clr2/lib/mono/4.5" "$W/rt/lib/mono/"
for p in host controllo; do rm -rf "$W/$p"; cp -r test/mono/$p "$W/$p"; (cd "$W/$p"; "$D" build -c Release -v q --nologo -o out </dev/null | grep -E "error" | sort -u); done
cp "$W/controllo/out/chk.exe" "$W/rt/lib/mono/chk/"; export MONO_PATH="$(cygpath -w "$W/rt/lib/mono/4.5")"
one() { n=$(basename "$1" .Client.net.dll); mkdir -p "$W/w/$n"; cd "$W/w/$n"; echo "$1" > list.txt
  timeout 45 "$D" "$W/host/out/host.dll" "$W/rt" "$W/rt/lib/mono/chk/chk.exe" 1 > log 2>&1 </dev/null; echo "$n: $(grep -a '^metodi' log)"; grep -a -B1 "^KO" log | grep -av "PrintMembers\|get_Culture\|Stash.Shape\|GetCultureInfo\|signature\|^--"  | cut -c1-260 | head -6; }
export -f one; ls "$H"/server-data/resources/*/*/dist/*.Client.net.dll | xargs -d '\n' -P 6 -I{} bash -c 'one "$1"' _ {}
