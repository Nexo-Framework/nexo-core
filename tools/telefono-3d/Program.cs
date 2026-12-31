// Genera i telefoni di Nexo: modello originale, costruito da zero con la matematica. Formato GTA V Legacy (ydr v165).
// Uso: dotnet run -- <cartella texture> <cartella di uscita>
using System.Globalization; using System.Text; using System.Xml; using CodeWalker.GameFiles;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
string tex = Path.GetFullPath(args[0]), dir = Path.GetFullPath(args[1]);

// Metri. Asse x = larghezza, z = altezza, lo schermo guarda verso -y.
const double W = 0.0716, H = 0.1446, T = 0.0079, R = 0.0108, E = 0.0017;
const double SW = 0.0668, SH = SW * 640 / 308 + 0.0, SR = 0.0084; // schermo: stesse proporzioni della pagina
Directory.CreateDirectory(dir);
Build("nexo_phone", "script_rt_nexophone", true);
Build("nexo_phone_altri", "nexo_phone_fisso", false);
var ytyp = new YtypFile(); ytyp.Load(XmlMeta.GetRSCData(Doc(Ytyp())));
File.WriteAllBytes(Path.Combine(dir, "nexo_telefono.ytyp"), XmlMeta.GetRSCData(Doc(Ytyp())));
Console.WriteLine("ytyp: " + string.Join(", ", ytyp.AllArchetypes.Select(a => $"{a.Name} {a.BBMin} {a.BBMax}")));

static XmlDocument Doc(string x) { var d = new XmlDocument(); d.LoadXml(x); return d; }

string Ytyp()
{
    var s = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?><CMapTypes><extensions/><archetypes>");
    foreach (var n in new[] { "nexo_phone", "nexo_phone_altri" })
        s.Append($"<Item type=\"CBaseArchetypeDef\"><lodDist value=\"60\"/><flags value=\"32\"/><specialAttribute value=\"0\"/><bbMin x=\"{-W / 2 - 0.0004}\" y=\"{-T / 2 - 0.0002}\" z=\"{-H / 2}\"/><bbMax x=\"{W / 2 + 0.0004}\" y=\"{T / 2 + 0.0016}\" z=\"{H / 2}\"/><bsCentre x=\"0\" y=\"0\" z=\"0\"/><bsRadius value=\"0.0812\"/><hdTextureDist value=\"5\"/><name>{n}</name><textureDictionary/><clipDictionary/><drawableDictionary/><physicsDictionary>{n}</physicsDictionary><assetType>ASSET_TYPE_DRAWABLE</assetType><assetName>{n}</assetName><extensions/></Item>");
    return s.Append("</archetypes><name>nexo_telefono</name><dependencies/><compositeEntityTypes/></CMapTypes>").ToString();
}

void Build(string name, string screenTex, bool live)
{
    var body = new Mesh(); var screen = new Mesh();
    const int C = 10; // punti per angolo
    // Fianco: dal bordo del vetro al retro, con gli spigoli arrotondati.
    var prof = new List<(double inset, double y, double nOut, double nY)>();
    for (int i = 0; i <= 5; i++) { double a = Math.PI / 2 * i / 5; prof.Add((E - E * Math.Sin(a), -T / 2 + E - E * Math.Cos(a), Math.Sin(a), -Math.Cos(a))); }
    for (int i = 0; i <= 5; i++) { double a = Math.PI / 2 * i / 5; prof.Add((E - E * Math.Cos(a), T / 2 - E + E * Math.Sin(a), Math.Cos(a), Math.Sin(a))); }
    var rings = prof.Select(p => body.Ring(Outline(W / 2 - p.inset, H / 2 - p.inset, R - p.inset, C), p.y, p.nOut, p.nY, Swatch(1))).ToList();
    for (int i = 0; i + 1 < rings.Count; i++) body.Band(rings[i], rings[i + 1]);
    // Vetro davanti: cornice nera attorno allo schermo, sullo stesso piano, senza sovrapposizioni.
    var outer = body.Ring(Outline(W / 2 - E, H / 2 - E, R - E, C), -T / 2, 0, -1, Swatch(0));
    var hole = body.Ring(Outline(SW / 2, SH / 2, SR, C), -T / 2, 0, -1, Swatch(0));
    body.Band(hole, outer);
    var s = screen.Ring(Outline(SW / 2, SH / 2, SR, C), -T / 2, 0, -1, (x, z) => (x / SW + 0.5, 0.5 - z / SH));
    screen.Fan(s, false);
    // Forellino della fotocamera davanti, un decimo di millimetro sopra lo schermo.
    Disc(body, 0, SH / 2 - 0.0042, 0.0015, -T / 2 - 0.0001, -1, Swatch(7), 16);
    // Retro, con la scritta della texture.
    var back = body.Ring(Outline(W / 2 - E, H / 2 - E, R - E, C), T / 2, 0, 1, (x, z) => ((0.5 - x / W) * 0.5, 0.5 - z / H));
    body.Fan(back, true);
    // Fotocamere: una barretta obliqua non serve, bastano una pillola orizzontale, due obiettivi e il flash.
    double cz = H / 2 - 0.0205, top = T / 2 + 0.0013;
    Pill(body, 0, cz, 0.0245, 0.0095, 0.0095, T / 2, top, Swatch(2), Swatch(6));
    foreach (var cx in new[] { -0.0135, 0.0045 })
    {
        Pill(body, cx, cz, 0.0072, 0.0072, 0.0072, top, top + 0.0003, Swatch(3), Swatch(1));
        Disc(body, cx, cz, 0.0040, top + 0.0004, 1, Swatch(4), 20);
        Disc(body, cx, cz, 0.0021, top + 0.0005, 1, Swatch(7), 16);
    }
    Disc(body, 0.0175, cz, 0.0023, top + 0.0001, 1, Swatch(5), 14);
    // Tasti sui fianchi.
    Box(body, W / 2 - 0.0002, W / 2 + 0.0004, 0.0012, 0.018, 0.0055, Swatch(6));
    Box(body, -W / 2 - 0.0004, -W / 2 + 0.0002, 0.0012, 0.030, 0.0050, Swatch(6));
    Box(body, -W / 2 - 0.0004, -W / 2 + 0.0002, 0.0012, 0.017, 0.0050, Swatch(6));

    var xml = Xml(name, screenTex, live, body, screen);
    var ydr = XmlYdr.GetYdr(Doc(xml), tex);
    byte[] data = ydr.Save();
    string path = Path.Combine(dir, name + ".ydr");
    File.WriteAllBytes(path, data);
    // Rilettura del file finito, come farebbe il gioco.
    var again = new YdrFile(); RpfFile.LoadResourceFile(again, File.ReadAllBytes(path), 165);
    File.WriteAllText(path + ".xml", YdrXml.GetXml(again, dir));
    var dr = again.Drawable;
    Console.WriteLine($"{name}: {data.Length} byte, versione {BitConverter.ToInt32(data, 4)}, triangoli {dr.DrawableModels.High.Sum(m => m.Geometries.Sum(g => (long)g.IndicesCount)) / 3}, limiti {dr.BoundingBoxMin} {dr.BoundingBoxMax}");
    foreach (var t in dr.ShaderGroup.TextureDictionary.Textures.data_items) Console.WriteLine($"  {t.Name} {t.Width}x{t.Height} {t.Format} livelli {t.Levels} uso {t.Usage} [{t.UsageFlags}] 0x{t.UsageData:X} dati {t.Data.FullData.Length}");
    foreach (var sh in dr.ShaderGroup.Shaders.data_items) Console.WriteLine($"  materiale {sh.FileName} gruppo {sh.RenderBucket} parametri {sh.ParameterCount}");
}

Func<double, double, (double, double)> Swatch(int i) => (_, _) => (0.75, (i * 128 + 64) / 1024.0);

// Contorno a rettangolo arrotondato, antiorario visto da davanti (da -y): punto e direzione verso l'esterno.
List<(double x, double z, double nx, double nz)> Outline(double hw, double hh, double r, int c)
{
    var o = new List<(double, double, double, double)>();
    (double x, double z, double a)[] k = { (hw - r, hh - r, 0), (-hw + r, hh - r, 90), (-hw + r, -hh + r, 180), (hw - r, -hh + r, 270) };
    foreach (var q in k) for (int i = 0; i <= c; i++) { double a = (q.a + 90.0 * i / c) * Math.PI / 180; o.Add((q.x + r * Math.Cos(a), q.z + r * Math.Sin(a), Math.Cos(a), Math.Sin(a))); }
    return o;
}
List<(double x, double z, double nx, double nz)> Move(List<(double x, double z, double nx, double nz)> o, double x, double z) => o.Select(p => (p.x + x, p.z + z, p.nx, p.nz)).ToList();
void Pill(Mesh m, double x, double z, double hw, double hh, double r, double y0, double y1, Func<double, double, (double, double)> cap, Func<double, double, (double, double)> side)
{
    var o = Move(Outline(hw, hh, r, 6), x, z);
    m.Band(m.Ring(o, y0, 1, 0, side), m.Ring(o, y1, 1, 0, side));
    m.Fan(m.Ring(o, y1, 0, 1, cap), true);
}
void Disc(Mesh m, double x, double z, double r, double y, int n, Func<double, double, (double, double)> uv, int c) => m.Fan(m.Ring(Move(Outline(r, r, r, c / 4), x, z), y, 0, n, uv), n > 0);
void Box(Mesh m, double x0, double x1, double hy, double z, double hz, Func<double, double, (double, double)> uv)
{
    double X = x1 > 0 ? x1 : x0, I = x1 > 0 ? x0 : x1, n = Math.Sign(X);
    void Quad((double x, double y, double z)[] p, (double, double, double) nn) { var a = p.Select(q => m.Add(q.x, q.y, q.z, nn.Item1, nn.Item2, nn.Item3, uv(0, 0))).ToArray(); m.Tri(a[0], a[1], a[2]); m.Tri(a[0], a[2], a[3]); }
    Quad(new[] { (X, -hy, z - hz), (X, hy, z - hz), (X, hy, z + hz), (X, -hy, z + hz) }, (n, 0, 0));
    Quad(new[] { (I, -hy, z + hz), (X, -hy, z + hz), (X, hy, z + hz), (I, hy, z + hz) }, (0, 0, 1));
    Quad(new[] { (I, -hy, z - hz), (X, -hy, z - hz), (X, hy, z - hz), (I, hy, z - hz) }, (0, 0, -1));
    Quad(new[] { (I, -hy, z - hz), (X, -hy, z - hz), (X, -hy, z + hz), (I, -hy, z + hz) }, (0, -1, 0));
    Quad(new[] { (I, hy, z - hz), (X, hy, z - hz), (X, hy, z + hz), (I, hy, z + hz) }, (0, 1, 0));
}

string Xml(string name, string screenTex, bool live, Mesh body, Mesh screen)
{
    string Tx(string n, string usage, string flags, string fmt, int w, int h, int mips) => $"<Item><Name>{n}</Name><Unk32 value=\"128\"/><Usage>{usage}</Usage><UsageFlags>{flags}</UsageFlags><ExtraFlags value=\"0\"/><Width value=\"{w}\"/><Height value=\"{h}\"/><MipLevels value=\"{mips}\"/><Format>{fmt}</Format><FileName>{n}.dds</FileName></Item>";
    string S(string n, string t) => $"<Item name=\"{n}\" type=\"Texture\"><Name>{t}</Name><Unk32 value=\"128\"/></Item>";
    string V(string n, double x, double y = 0, double z = 0, double w = 0) => $"<Item name=\"{n}\" type=\"Vector\" x=\"{x}\" y=\"{y}\" z=\"{z}\" w=\"{w}\"/>";
    string G(int shader, Mesh m, string colour) => $"<Item><ShaderIndex value=\"{shader}\"/><BoundingBoxMin {m.Lo} w=\"0\"/><BoundingBoxMax {m.Hi} w=\"0\"/><VertexBuffer><Flags value=\"0\"/><Layout type=\"GTAV1\"><Position/><Normal/><Colour0/><TexCoord0/></Layout><Data>\n{m.Vertices(colour)}</Data></VertexBuffer><IndexBuffer><Data>\n{m.Indices()}</Data></IndexBuffer></Item>";
    var bb = body;
    string box = $"<BoxMin x=\"{-W / 2}\" y=\"{-T / 2}\" z=\"{-H / 2}\"/><BoxMax x=\"{W / 2}\" y=\"{T / 2}\" z=\"{H / 2}\"/><BoxCenter x=\"0\" y=\"0\" z=\"0\"/><SphereCenter x=\"0\" y=\"0\" z=\"0\"/><SphereRadius value=\"0.0808\"/><Margin value=\"0.0039\"/><Volume value=\"{W * H * T}\"/><Inertia x=\"0.0018\" y=\"0.0023\" z=\"0.0004\"/><MaterialIndex value=\"0\"/><MaterialColourIndex value=\"0\"/><ProceduralID value=\"0\"/><RoomID value=\"0\"/><PedDensity value=\"0\"/><UnkFlags value=\"0\"/><PolyFlags value=\"0\"/><UnkType value=\"1\"/>";
    return $@"<?xml version=""1.0"" encoding=""UTF-8""?><Drawable><Name>{name}.#dr</Name>
<BoundingSphereCenter x=""0"" y=""0"" z=""0""/><BoundingSphereRadius value=""0.0812""/><BoundingBoxMin {bb.Lo}/><BoundingBoxMax {bb.Hi}/>
<LodDistHigh value=""9998""/><LodDistMed value=""9998""/><LodDistLow value=""9998""/><LodDistVlow value=""9998""/><FlagsHigh value=""0""/><FlagsMed value=""0""/><FlagsLow value=""0""/><FlagsVlow value=""0""/>
<ShaderGroup><TextureDictionary>{Tx("nexo_phone_body", "DIFFUSE", "UNK24", "D3DFMT_DXT1", 1024, 1024, 9)}{Tx("nexo_phone_spec", "SPECULAR", "UNK24", "D3DFMT_DXT1", 256, 256, 7)}{(live ? Tx(screenTex, "SCRIPT", "Y4, EMBEDDEDSCRIPTRT", "D3DFMT_A8R8G8B8", 1024, 2048, 1) : Tx(screenTex, "DIFFUSE", "UNK24", "D3DFMT_DXT1", 512, 1024, 8))}</TextureDictionary>
<Shaders><Item><Name>spec</Name><FileName>spec.sps</FileName><RenderBucket value=""0""/><Parameters>{S("DiffuseSampler", "nexo_phone_body")}{S("SpecSampler", "nexo_phone_spec")}{V("HardAlphaBlend", 1)}{V("useTessellation", 0)}{V("wetnessMultiplier", 1)}{V("specMapIntMask", 1)}{V("specularIntensityMult", 0.45)}{V("specularFalloffMult", 120)}{V("specularFresnel", 0.92)}{V("globalAnimUV1", 0, 1)}{V("globalAnimUV0", 1)}</Parameters></Item>
<Item><Name>emissive</Name><FileName>emissive.sps</FileName><RenderBucket value=""0""/><Parameters>{S("DiffuseSampler", screenTex)}{V("matMaterialColorScale", 1, 0, 0, 1)}{V("HardAlphaBlend", 1)}{V("useTessellation", 0)}{V("emissiveMultiplier", 1)}{V("globalAnimUV1", 0, 1)}{V("globalAnimUV0", 1)}</Parameters></Item></Shaders></ShaderGroup>
<DrawableModelsHigh><Item><RenderMask value=""255""/><Flags value=""0""/><HasSkin value=""0""/><BoneIndex value=""0""/><Unknown1 value=""0""/><Geometries>{G(0, body, "255 255 255 255")}{G(1, screen, "0 0 255 255")}</Geometries></Item></DrawableModelsHigh>
<Bounds type=""Composite"">{box}<Children><Item type=""Box"">{box}<CompositeTransform>1 0 0 0
0 1 0 0
0 0 1 0
0 0 0 1</CompositeTransform><CompositeFlags1>OBJECT, UNKNOWN</CompositeFlags1><CompositeFlags2>NONE</CompositeFlags2></Item></Children></Bounds></Drawable>";
}

class Mesh
{
    readonly List<double[]> v = new(); readonly List<int> i = new();
    public int Add(double x, double y, double z, double nx, double ny, double nz, (double u, double v) t) { v.Add(new[] { x, y, z, nx, ny, nz, t.u, t.v }); return v.Count - 1; }
    /// Triangolo girato in modo che la sua faccia guardi come le normali dei vertici.
    public void Tri(int a, int b, int c)
    {
        double[] p = v[a], q = v[b], r = v[c];
        double ux = q[0] - p[0], uy = q[1] - p[1], uz = q[2] - p[2], wx = r[0] - p[0], wy = r[1] - p[1], wz = r[2] - p[2];
        double nx = uy * wz - uz * wy, ny = uz * wx - ux * wz, nz = ux * wy - uy * wx;
        if (nx * nx + ny * ny + nz * nz < 1e-22) return;
        if (nx * (p[3] + q[3] + r[3]) + ny * (p[4] + q[4] + r[4]) + nz * (p[5] + q[5] + r[5]) < 0) (b, c) = (c, b);
        i.Add(a); i.Add(b); i.Add(c);
    }
    public int[] Ring(List<(double x, double z, double nx, double nz)> o, double y, double nOut, double nY, Func<double, double, (double, double)> uv) => o.Select(p => Add(p.x, y, p.z, p.nx * nOut, nY, p.nz * nOut, uv(p.x, p.z))).ToArray();
    public void Band(int[] a, int[] b) { for (int k = 0; k < a.Length; k++) { int n = (k + 1) % a.Length; Tri(a[k], a[n], b[n]); Tri(a[k], b[n], b[k]); } }
    public void Fan(int[] a, bool back) { for (int k = 1; k + 1 < a.Length; k++) Tri(a[0], a[k], a[k + 1]); }
    string Edge(Func<IEnumerable<double>, double> f) => $"x=\"{f(v.Select(p => p[0]))}\" y=\"{f(v.Select(p => p[1]))}\" z=\"{f(v.Select(p => p[2]))}\"";
    public string Lo => Edge(e => e.Min()); public string Hi => Edge(e => e.Max());
    public string Vertices(string colour) => string.Concat(v.Select(p => $"{p[0]:F7} {p[1]:F7} {p[2]:F7}   {p[3]:F6} {p[4]:F6} {p[5]:F6}   {colour}   {p[6]:F6} {p[7]:F6}\n"));
    public string Indices() => string.Join(" ", i);
}
