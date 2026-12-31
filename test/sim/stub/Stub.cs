// Finto CitizenFX.Core per provare la logica del server senza FiveM (tempo simulato).
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Runtime.CompilerServices; using System.Threading.Tasks;
namespace CitizenFX.Core
{
    [AttributeUsage(AttributeTargets.Parameter)] public sealed class FromSourceAttribute : Attribute { }
    public struct Vector3 { public float X, Y, Z; public Vector3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static float Distance(Vector3 a, Vector3 b) => (float)Math.Sqrt((a.X-b.X)*(a.X-b.X)+(a.Y-b.Y)*(a.Y-b.Y)+(a.Z-b.Z)*(a.Z-b.Z)); }
    public static class Debug { public static void WriteLine(string s) { World.Logs.Add(s); if (World.Echo) Console.WriteLine("   " + s); } }
    public class StateBag { public string Name { get; set; } public void Set(string k, object v, bool r) => World.Bags[Name + "/" + k] = v; public dynamic Get(string k) => World.Bag(Name, k); }
    public class Player { public string Handle { get; set; } public string Name => World.P(Handle)?.Name; public StateBag State => new StateBag { Name = "player:" + Handle };
        public void Drop(string why) => World.Drop(int.Parse(Handle), why);
        public void TriggerEvent(string e, params object[] a) { var p = World.P(Handle); if (p != null) p.Inbox(e, a); }
        public static bool operator ==(Player a, Player b) => a?.Handle == b?.Handle; public static bool operator !=(Player a, Player b) => !(a == b);
        public override bool Equals(object o) => o is Player p && p == this; public override int GetHashCode() => Handle.GetHashCode(); }
    /// <summary>Auto e zombie creati dal server.</summary>
    public class Entity { public int Handle; public static Entity FromHandle(int h) => World.Vehicles.ContainsKey(h) ? new Entity { Handle = h } : null; public StateBag State => new StateBag { Name = "entity:" + Handle }; }
    public class PlayerList : IEnumerable<Player> { public Player this[int id] => new Player { Handle = id.ToString() };
        public IEnumerator<Player> GetEnumerator() => World.Clients.Keys.Select(k => this[k]).ToList().GetEnumerator(); IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }
    public class EventHandlerEntry { public List<Delegate> L = new List<Delegate>(); public static EventHandlerEntry operator +(EventHandlerEntry e, Delegate d) { e.L.Add(d); return e; } }
    public class EventHandlerDictionary : Dictionary<string, EventHandlerEntry> { public new EventHandlerEntry this[string k] { get { if (!TryGetValue(k, out var e)) base[k] = e = new EventHandlerEntry(); return e; } set { base[k] = value; } } }
    public delegate object CallbackDelegate(params object[] args);
    public abstract class BaseScript
    {
        protected internal EventHandlerDictionary EventHandlers { get; } = new EventHandlerDictionary();
        protected PlayerList Players { get; } = new PlayerList();
        protected StateBag GlobalState { get; } = new StateBag { Name = "global" };
        public List<Func<Task>> Ticks = new List<Func<Task>>();
        protected event Func<Task> Tick { add { Ticks.Add(value); World.Loop(this, value); } remove { Ticks.Remove(value); } }
        protected BaseScript() { World.Scripts.Add(this); }
        public static Task Delay(int ms) => World.Delay(ms);
        public static void TriggerEvent(string e, params object[] a) => World.Fire(e, null, a);
    }
}
public class Client
{
    public int Id; public string Name, License; public List<string> Ids = new List<string>(); public int Bucket; public CitizenFX.Core.Vector3 Pos; public int Health = 200, Vehicle; public bool Dead = true; public bool AutoSpawn = true, AutoChar = true, Studio, StudioEdit, StudioSkin, Noclip; public string Look = "", Weather, Clock = ""; int _rq = 100000;
    public string Rpc(string name, string s = "", long n = 0) { World.Net(this, "ench_nui:server:rpc", ++_rq, name, s, n.ToString()); return Ui.LastOrDefault(u => u.StartsWith("RPC")); }
    // Come la NUI: se c'e' un personaggio lo usa, altrimenti lo crea.
    void Pick() { if (!World.Clients.ContainsKey(Id) || !Studio) return; string l = Rpc("char:list"); if (l.Contains("\"slot\":0")) Rpc("char:play"); else Rpc("char:create", "Prova|" + Name + "|" + l.Split(new[] { "\"maleLook\":\"" }, StringSplitOptions.None)[1].Split('"')[0]); }
    public string Menu; public bool Lid, Jailed; public string Mode = "?", Arms = ""; public List<string> Ui = new List<string>(), Numbers = new List<string>(); public int Spawns, StepId, Freezes; public string StudioLook = ""; public CitizenFX.Core.Vector3 Step;
    public void Inbox(string e, object[] a)
    {
        if (e == "ench_core:client:freeze") Freezes++;
        else if (e == "ench_core:client:studio") { StudioLook = a.Length > 4 ? a[4] as string : ""; Studio = true; Dead = true; StudioEdit = a.Length > 5 && (bool)a[5]; StudioSkin = a.Length > 6 && (bool)a[6]; if (AutoChar && !StudioSkin) World.After(300, Pick); }
        else if (e == "ench_core:client:look") Look = (string)a[0];
        else if (e == "ench_danno:client:number") Numbers.Add(string.Join(",", a));
        else if (e == "ench_core:client:weather") Weather = (string)a[0];
        else if (e == "ench_core:client:clock") Clock = a[0] + " " + a[1];
        else if (e == "ench_core:client:heal") Health = a.Length == 0 || (int)a[0] <= 0 ? 200 : Math.Min(200, Health + (int)a[0]);
        else if (e == "ench_core:client:spawn") { Studio = false; Pos = new CitizenFX.Core.Vector3((float)a[0], (float)a[1], (float)a[2]); if (AutoSpawn) World.After(600, () => { if (!World.Clients.ContainsKey(Id)) return; Dead = false; Health = 200; Arms = ""; Spawns++; World.Net(this, "ench_core:server:spawned"); }); }
        else if (e == "ench_core:client:loadout") Arms = (string)a[0];
        else if (e == "ench_core:client:hurt") Health = (int)a[1] > 0 ? Math.Max(100 + (int)a[1], Health - (int)a[0]) : Health - (int)a[0];
        else if (e == "ench_core:client:weapon") Arms = a[0] + ":" + a[1];
        else if (e == "ench_jobs:client:step") { StepId = (int)a[0]; if (StepId != 0) Step = new CitizenFX.Core.Vector3((float)a[2], (float)a[3], (float)a[4]); }
        else if (e == "ench_core:client:mode") Mode = (string)a[0];
        else if (e == "ench_core:client:teleport") Pos = new CitizenFX.Core.Vector3((float)a[0], (float)a[1], (float)a[2]);
        else if (e == "ench_core:client:noclip") Noclip = (bool)a[0];
        else if (e == "ench_core:client:jail") { Jailed = (bool)a[0]; if (a.Length > 4) Pos = new CitizenFX.Core.Vector3((float)a[1], (float)a[2], (float)a[3]); }
        else if (e == "ench_nui:client:open") Menu = (string)a[0]; else if (e == "ench_nui:client:closeMenu") { if (Menu == (string)a[0]) Menu = null; } else if (e == "ench_core:client:trunk") Lid = (bool)a[1];
        else if (e == "ench_nui:client:push") Ui.Add((string)a[0]);
        else if (e == "ench_nui:client:rpc") Ui.Add("RPC " + a[1] + " " + a[2]);
    }
    public void Die(Client by, string weapon) { Dead = true; Health = 0; World.Net(this, "ench_core:server:died", by == null ? 0 : by.Id, CitizenFX.Core.Native.API.GetHashKey(weapon)); }
    public string Last(string action) => Ui.LastOrDefault(u => u.Contains("\"action\":\"" + action + "\""));
}
public static class World
{
    public static bool Echo; public static long Now = 1000; public static List<string> Logs = new List<string>();
    public static List<CitizenFX.Core.BaseScript> Scripts = new List<CitizenFX.Core.BaseScript>(); public static Dictionary<string, object> Bags = new Dictionary<string, object>();
    public static SortedDictionary<int, Client> Clients = new SortedDictionary<int, Client>(); public static Dictionary<string, string> Kvp = new Dictionary<string, string>(), Convars = new Dictionary<string, string>();
    public class Car { public CitizenFX.Core.Vector3 Pos; public string Plate = "", Type = "automobile"; public int Health = 200, Killer; public int Model, Owner, Pop = 7, Lock, Bucket, Color1, Color2; }
    public static Dictionary<int, Car> Cars = new Dictionary<int, Car>(); public static Car CarOf(int e) => Cars.TryGetValue(e, out var c) ? c : new Car();
    public static int AddCar(int id, string plate, string model, float x, float y, int bucket = 0, int pop = 7) { Vehicles[id] = "v"; Cars[id] = new Car { Pos = new CitizenFX.Core.Vector3(x, y, 30), Plate = plate, Model = CitizenFX.Core.Native.API.GetHashKey(model), Bucket = bucket, Pop = pop }; return id; }
    public static Dictionary<int, string> Vehicles = new Dictionary<int, string>();
    public static HashSet<string> Stopped = new HashSet<string>(), Admins = new HashSet<string>();
    public static Dictionary<string, string> ResourceStates = new Dictionary<string, string>(), SavedFiles = new Dictionary<string, string>();
    public static List<string> ResourceList = new List<string>(), CommandsRun = new List<string>(), CommandsDenied = new List<string>();
    /// <summary>Righe "add_ace resource.nome command.x allow" del server.cfg vero: senza, ExecuteCommand viene rifiutato come in FiveM.</summary>
    public static HashSet<string> Aces = new HashSet<string>();
    public static Dictionary<string, Delegate> Commands = new Dictionary<string, Delegate>(); public static string ResRoot;
    static readonly List<KeyValuePair<long, Action>> Timers = new List<KeyValuePair<long, Action>>();
    public static Client P(string h) => int.TryParse(h, out int i) && Clients.TryGetValue(i, out var c) ? c : null;
    public static object Bag(string n, string k) => Bags.TryGetValue(n + "/" + k, out var v) ? v : null;
    public static void After(int ms, Action a) => Timers.Add(new KeyValuePair<long, Action>(Now + ms, a));
    public static Task Delay(int ms) { var t = new TaskCompletionSource<int>(); After(ms, () => t.SetResult(0)); return t.Task; }
    public static async void Loop(CitizenFX.Core.BaseScript s, Func<Task> f) { await Delay(0); while (s.Ticks.Contains(f) && !Stopped.Contains(Res(s.GetType().Assembly))) { try { await f(); } catch (Exception e) { Fail(e); } } }
    public static void Run(int ms) { long end = Now + ms; while (true) { var due = Timers.Where(t => t.Key <= end).OrderBy(t => t.Key).ToList(); if (due.Count == 0) break; var x = due[0]; Timers.Remove(x); Now = Math.Max(Now, x.Key); x.Value(); } Now = end; }
    public static string Res(Assembly a) => a.GetName().Name.Split('.')[0];
    public static void Net(Client c, string e, params object[] a) => Fire(e, new CitizenFX.Core.Player { Handle = c.Id.ToString() }, a);
    /// <summary>Eventi nexo:* (li ascolterebbe ench_bridge) e chiamate alle sue funzioni.</summary>
    public static List<string> Heard = new List<string>();
    public static void Fire(string e, CitizenFX.Core.Player src, object[] a)
    {
        if (e.StartsWith("nexo:")) Heard.Add(e + " " + string.Join(" ", a));
        if (e.StartsWith("__cfx_export_ench_bridge_") && a[0] is Action<CitizenFX.Core.CallbackDelegate> give) { string fn = e.Substring(25); give(x => { Heard.Add("bridge " + fn + " " + string.Join(" ", x)); return x.Length > 1 && x[1] as string == "nonesiste" ? (object)false : true; }); return; }
        foreach (var s in Scripts.ToArray()) if (!Stopped.Contains(Res(s.GetType().Assembly)) && s.GetType().GetProperty("EventHandlers", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(s) is CitizenFX.Core.EventHandlerDictionary d && d.ContainsKey(e))
            foreach (var h in d[e].L.ToArray()) { try { h.DynamicInvoke(Pass(h.Method, src, a)); } catch (Exception x) { Fail(x); d[e].L.Remove(h); } }
    }
    // Come CallUtilities.GetPassArguments del server 38435, compresa la cancellazione del gestore che lancia.
    public static object[] Pass(MethodInfo m, CitizenFX.Core.Player src, object[] a) { var l = new List<object>(); int n = 0; foreach (var p in m.GetParameters()) { if (p.GetCustomAttribute<CitizenFX.Core.FromSourceAttribute>() != null) { l.Add(src); continue; } if (p.GetCustomAttribute<ParamArrayAttribute>() != null) { l.Add(a.Skip(n).ToArray()); break; } l.Add(n < a.Length ? Conv(a[n], p.ParameterType) : null); n++; } return l.ToArray(); }
    static object Conv(object v, Type t) => v == null || t.IsInstanceOfType(v) ? v : Convert.ChangeType(v, t);
    // Porta del server: chi si collega ha un numero provvisorio e non e' ancora in gioco.
    public static string Endpoint = "127.0.0.1"; public static List<Client> Doors = new List<Client>(); public static List<string> Requests = new List<string>(); public static bool Canceled;
    public static Func<string, Tuple<int, string>> Web = r => Tuple.Create(0, "");
    /// <summary>"OK" = entrato, altrimenti il motivo del rifiuto.</summary>
    public static string Knock(string name, params string[] ids)
    {
        var c = new Client { Id = 65600 + Doors.Count, Name = name, License = ids.FirstOrDefault(i => i.StartsWith("license:")), Ids = ids.ToList() }; Doors.Add(c);
        string answer = null; bool deferred = false;
        IDictionary<string, object> d = new System.Dynamic.ExpandoObject();
        d["defer"] = new CitizenFX.Core.CallbackDelegate(x => { deferred = true; return null; }); d["update"] = new CitizenFX.Core.CallbackDelegate(x => null);
        d["done"] = new CitizenFX.Core.CallbackDelegate(x => { answer = !deferred ? "SENZA DEFER" : x.Length == 0 ? "OK" : (string)x[0]; return null; });
        Fire("playerConnecting", new CitizenFX.Core.Player { Handle = c.Id.ToString() }, new object[] { name, null, d });
        for (int i = 0; i < 400 && answer == null; i++) Run(100); return answer;
    }
    public static bool Spawn(int owner, string model, int pop = 7) { int e = 900000 + Cars.Count; AddCar(e, "", model, 0, 0, 0, pop); Cars[e].Owner = owner; Canceled = false; Fire("entityCreating", null, new object[] { e }); return !Canceled; }
    public static int Failures; public static void Fail(Exception e) { Failures++; Console.WriteLine("ECCEZIONE " + (e.InnerException ?? e)); }
    public static Client Join(int id, string name) { var c = new Client { Id = id, Name = name, License = "license:" + name }; Clients[id] = c; Net(c, "ench_core:server:ready"); return c; }
    public static void Drop(int id, string why) { if (!Clients.TryGetValue(id, out var c)) return; Fire("playerDropped", new CitizenFX.Core.Player { Handle = id.ToString() }, new object[] { why }); Clients.Remove(id); foreach (var k in Bags.Keys.Where(k => k.StartsWith("player:" + id + "/")).ToList()) Bags.Remove(k); }
}
namespace CitizenFX.Core.Native
{
    public class InputArgument { public object V; public static implicit operator InputArgument(Delegate d) => new InputArgument { V = d }; }
    public static class API
    {
        static List<string> _find; static int _i, _veh = 1000;
        public static long GetGameTimer() => World.Now;
        public static int GetHashKey(string s) { uint h = 0; foreach (char c in s.ToLowerInvariant()) { h += c; h += h << 10; h ^= h >> 6; } h += h << 3; h ^= h >> 11; h += h << 15; return (int)h; }
        public static string GetConvar(string k, string d) => World.Convars.TryGetValue(k, out var v) ? v : d; public static int GetConvarInt(string k, int d) => World.Convars.TryGetValue(k, out var v) ? int.Parse(v) : d; public static void SetConvar(string k, string v) => World.Convars[k] = v;
        public static string GetPlayerEndpoint(string h) => World.Endpoint; public static string GetPlayerName(string h) => World.P(h)?.Name; public static string GetPlayerIdentifierByType(string h, string t) { var c = World.P(h) ?? World.Doors.FirstOrDefault(d => d.Id.ToString() == h); return c == null ? null : new[] { c.License }.Concat(c.Ids).FirstOrDefault(x => x != null && x.StartsWith(t + ":")); }
        public static int PerformHttpRequestInternal(string r, int n) { World.Requests.Add(r); int id = World.Requests.Count; World.After(50, () => { var a = World.Web(r); if (a != null) World.Fire("__cfx_internal:httpResponse", null, new object[] { id, a.Item1, a.Item1 == 200 ? a.Item2 : null, null, a.Item1 == 200 ? null : "HTTP " + a.Item1 + ": " + a.Item2 }); }); return id; }
        public static void CancelEvent() => World.Canceled = true; public static int NetworkGetEntityOwner(int e) => World.CarOf(e).Owner; public static int GetPlayerPing(string h) => 20;
        public static int GetPlayerPed(string h) => World.P(h) == null ? 0 : int.Parse(h); public static Vector3 GetEntityCoords(int e) => World.Clients.TryGetValue(e, out var c) ? c.Pos : World.CarOf(e).Pos; public static int GetEntityHealth(int e) => World.Clients.TryGetValue(e, out var c) ? c.Health : World.Cars.TryGetValue(e, out var car) ? car.Health : 0;
        public static float GetEntityHeading(int e) => 90f; public static int GetVehiclePedIsIn(int p, bool l) => World.Clients.TryGetValue(p, out var c) ? c.Vehicle : 0;
        public static void SetPlayerRoutingBucket(string h, int b) { var c = World.P(h); if (c != null) c.Bucket = b; } public static int GetPlayerRoutingBucket(string h) => World.P(h)?.Bucket ?? 0; public static void SetEntityRoutingBucket(int e, int b) => World.CarOf(e).Bucket = b; public static int GetEntityRoutingBucket(int e) => World.CarOf(e).Bucket; public static int NetworkGetEntityFromNetworkId(int n) => n; public static int GetEntityType(int e) => World.Vehicles.ContainsKey(e) ? 2 : 1; public static int GetEntityPopulationType(int e) => World.CarOf(e).Pop;
        public static int GetVehicleDoorLockStatus(int e) => World.CarOf(e).Lock; public static int GetEntityModel(int e) => World.CarOf(e).Model; public static string GetVehicleType(int e) => World.CarOf(e).Type; public static string GetVehicleNumberPlateText(int e) => World.CarOf(e).Plate; public static void SetVehicleNumberPlateText(int e, string p) => World.CarOf(e).Plate = p; public static void SetVehicleColours(int e, int a, int b) { World.CarOf(e).Color1 = a; World.CarOf(e).Color2 = b; } public static void SetVehicleDoorsLocked(int e, int l) => World.CarOf(e).Lock = l; public static void SetRoutingBucketPopulationEnabled(int b, bool m) { } public static void SetRoutingBucketEntityLockdownMode(int b, string m) { }
        public static string GetResourceState(string r) => World.Stopped.Contains(r) ? "stopped" : (World.ResourceStates.TryGetValue(r, out var st) ? st : "started"); [MethodImpl(MethodImplOptions.NoInlining)] public static string GetCurrentResourceName() => World.Res(Assembly.GetCallingAssembly());
        public static int GetNumResources() => World.ResourceList.Count; public static string GetResourceByFindIndex(int i) => i >= 0 && i < World.ResourceList.Count ? World.ResourceList[i] : null;
        public static bool IsPrincipalAceAllowed(string principal, string ace) => World.Aces.Contains(principal + " " + ace);
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ExecuteCommand(string line)
        {
            var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return;
            if (!IsPrincipalAceAllowed("resource." + World.Res(Assembly.GetCallingAssembly()), "command." + parts[0])) { World.CommandsDenied.Add(line); return; }
            World.CommandsRun.Add(line);
            string verb = parts[0].ToLowerInvariant();
            if ((verb == "start" || verb == "stop" || verb == "restart" || verb == "ensure") && parts.Length >= 2)
            {
                World.ResourceStates[parts[1]] = verb == "stop" ? "stopped" : "started";
                World.Stopped.Remove(parts[1]);
                return;
            }
            if (World.Commands.TryGetValue(parts[0], out var del))
            {
                var args = new List<object>();
                for (int i = 1; i < parts.Length; i++) args.Add(parts[i]);
                string raw = line.Length > parts[0].Length ? line.Substring(parts[0].Length).TrimStart() : "";
                del.DynamicInvoke(0, args, raw);
            }
        }
        public static string LoadResourceFile(string r, string f) { string k = r + "/" + f; if (World.SavedFiles.TryGetValue(k, out var saved)) return saved; var p = System.IO.Path.Combine(World.ResRoot, r, f); var fisso = System.IO.Path.Combine(World.ResRoot, "../../../test/sim/dati", r, f); if (System.IO.File.Exists(fisso)) p = fisso; return System.IO.File.Exists(p) ? System.IO.File.ReadAllText(p) : null; } public static string Saved; public static bool SaveResourceFile(string r, string f, string d, int n) { World.SavedFiles[r + "/" + f] = d; Saved = f + "\n" + d; return true; }
        public static void SetResourceKvp(string k, string v) => World.Kvp[k] = v; public static void SetResourceKvpNoSync(string k, string v) => World.Kvp[k] = v; public static string GetResourceKvpString(string k) => World.Kvp.TryGetValue(k, out var v) ? v : null; public static void DeleteResourceKvp(string k) => World.Kvp.Remove(k); public static void FlushResourceKvp() { }
        public static int StartFindKvp(string p) { _find = World.Kvp.Keys.Where(k => k.StartsWith(p)).ToList(); _i = 0; return 1; } public static string FindKvp(int h) => _i < _find.Count ? _find[_i++] : null; public static void EndFindKvp(int h) { }
        public static dynamic GetStateBagValue(string b, string k) => World.Bag(b, k); public static void RegisterCommand(string n, InputArgument d, bool r) => World.Commands[n] = (Delegate)d.V; public static bool IsPlayerAceAllowed(string h, string a) => World.Admins.Contains(h);
        public static int CreateObjectNoOffset(uint m, float x, float y, float z, bool net, bool mission, bool door) { int e = CreateVehicleServerSetter(m, "object", x, y, z, 0f); World.Cars[e].Pos = new Vector3(x, y, z); return e; }
        public static void FreezeEntityPosition(int e, bool on) { } public static void SetEntityVelocity(int e, float x, float y, float z) { }
        public static void SetEntityCoords(int e, float x, float y, float z, bool a, bool b, bool c, bool d) => World.CarOf(e).Pos = new Vector3(x, y, z);
        public static int CreatePed(int type, uint m, float x, float y, float z, float h, bool net, bool mission) { int e = CreateVehicleServerSetter(m, "ped", x, y, z, h); World.Cars[e].Pos = new Vector3(x, y, z); return e; }
        public static float GetVehicleEngineHealth(int e) => World.CarOf(e).Health > 0 ? 1000f : -4000f; public static int GetPedSourceOfDeath(int e) => World.CarOf(e).Killer; public static Vector3 GetEntityVelocity(int e) => new Vector3(); public static void SetPedIntoVehicle(int ped, int v, int seat) { if (World.Clients.TryGetValue(ped, out var c)) c.Vehicle = v; }
        public static int GetPedInVehicleSeat(int v, int seat) => seat != -1 ? 0 : World.Clients.Values.FirstOrDefault(c => c.Vehicle == v)?.Id ?? 0;
        public static int CreateVehicleServerSetter(uint m, string t, float x, float y, float z, float h) { World.AddCar(++_veh, "RENT" + _veh, "x", x, y); World.Cars[_veh].Model = (int)m; World.Cars[_veh].Type = t; return _veh; } public static bool DoesEntityExist(int e) => World.Vehicles.ContainsKey(e); public static void DeleteEntity(int e) => World.Vehicles.Remove(e); public static int NetworkGetNetworkIdFromEntity(int e) => e;
    }
}
