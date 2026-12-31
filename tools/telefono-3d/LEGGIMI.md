# Telefono di NEXO: sorgenti del modello

Modello originale, costruito da zero: `texture.py` disegna le texture, `Program.cs` genera `nexo_phone.ydr`, `nexo_phone_altri.ydr` e `nexo_telefono.ytyp` per `nexo_telefono/stream/`.

Servono Python con Pillow e numpy, il font Inter (percorso in cima a `texture.py`) e .NET 8 o più nuovo. CodeWalker.Core si scarica da solo da NuGet.

```
mkdir texture uscita
python texture.py texture
dotnet run --project telefono-3d.csproj -- texture uscita
```

EN: source of the original phone model. `texture.py` draws the textures, `Program.cs` builds the GTA V Legacy files.
