using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Staff e permessi (F10 > Permessi): il proprietario (ACE ench.admin in secrets.cfg) ha sempre tutto; gli altri
    /// ricevono i permessi scelti qui, salvati per licenza in KVP staff:&lt;licenza&gt; e pubblicati nella State Bag
    /// adminperms del giocatore. Le altre risorse li leggono con Perms.Has / Perms.HasAny (Shared/Server/Perms.cs).
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string StaffPrefix = "staff:";
        private const int StaffCap = 200;
        private readonly Dictionary<string, StaffEntry> _staff = new Dictionary<string, StaffEntry>(StringComparer.Ordinal);

        private void AddStaff()
        {
            _rpc["admin:staff"] = (s, text, n) => { NeedPerm(s, AdminPerms.Permissions); return StaffJson(); };
            _rpc["admin:staffSet"] = (s, text, n) => StaffSet(s, text ?? "");
            _rpc["admin:staffRemove"] = (s, text, n) => StaffRemove(s, text ?? "");
        }

        private void LoadStaff()
        {
            _staff.Clear();
            int h = StartFindKvp(StaffPrefix);
            if (h == -1) return;
            string k;
            while (!string.IsNullOrEmpty(k = FindKvp(h)))
            {
                var e = StaffEntry.Parse(GetResourceKvpString(k));
                if (e != null && StaffPrefix + e.License == k) _staff[e.License] = e;
                else Log(L.T("permesso staff non valido in {0}, ignorato", k));
            }
            EndFindKvp(h);
        }

        private static void NeedPerm(Session s, string perm)
        {
            if (!Perms.Has(s.Id, perm)) throw new UserError(L.T("Non hai i permessi"));
        }

        /// <summary>Scrive i permessi nella State Bag di chi è online con quella licenza (vuoto = nessun permesso).</summary>
        private void PublishPerms(string license, string packed)
        {
            foreach (var player in Players)
                if (GetPlayerIdentifierByType(player.Handle, "license") == license) player.State.Set(Ev.BagPerms, packed ?? "", true);
        }

        private string StaffSet(Session admin, string text)
        {
            NeedPerm(admin, AdminPerms.Permissions);
            var p = text.Split('|');
            if (p.Length != 2) throw new UserError(L.T("Richiesta non valida"));
            string license = p[0].Trim();
            if (!StaffEntry.ValidLicense(license)) throw new UserError(L.T("Licenza non valida"));
            string packed = AdminPerms.Normalize(p[1]);
            if (packed.Length == 0) throw new UserError(L.T("Scegli almeno un permesso"));
            _staff.TryGetValue(license, out var existing);
            if (existing == null && _staff.Count >= StaffCap) throw new UserError(L.T("Troppi membri dello staff"));

            string name = existing?.Name ?? "";
            foreach (var player in Players)
            {
                if (GetPlayerIdentifierByType(player.Handle, "license") != license) continue;
                string live = _sessions.TryGetValue(int.Parse(player.Handle), out var s) && !string.IsNullOrEmpty(s.CharName) ? s.CharName : player.Name ?? "";
                if (live.Length > 0) name = live;
                break;
            }
            ModerationRules.CleanText(name, 40, out string clean);
            long since = existing != null ? existing.Since : LedgerBook.UnixNow();
            var entry = new StaffEntry { License = license, Name = clean ?? "", Packed = packed, By = admin.Cid, Since = since };
            _staff[license] = entry;
            SetResourceKvp(StaffPrefix + license, entry.Pack());
            PublishPerms(license, packed);
            AddAction(admin.Cid, "staff:permessi", license + " " + packed);
            Log(L.T("permessi staff: {0} -> {1}", license, packed));
            return StaffJson();
        }

        private string StaffRemove(Session admin, string text)
        {
            NeedPerm(admin, AdminPerms.Permissions);
            string license = (text ?? "").Trim();
            if (!_staff.Remove(license)) throw new UserError(L.T("Membro dello staff non trovato"));
            DeleteResourceKvp(StaffPrefix + license);
            PublishPerms(license, "");
            AddAction(admin.Cid, "staff:togli", license);
            Log(L.T("permessi staff tolti: {0}", license));
            return StaffJson();
        }

        private string StaffJson()
        {
            var staffRows = new List<string>();
            foreach (var e in _staff.Values.OrderBy(x => x.Name ?? "", StringComparer.OrdinalIgnoreCase).ThenBy(x => x.License, StringComparer.Ordinal))
            {
                int onlineId = 0;
                foreach (var s in _sessions.Values) if (s.Key == e.License) { onlineId = s.Id; break; }
                staffRows.Add(Json.Obj("license", e.License, "name", e.Name ?? "", "perms", Quoted(AdminPerms.Expand(e.Packed)),
                    "all", AdminPerms.IsAll(e.Packed), "by", e.By ?? "", "since", e.Since, "when", LedgerBook.FormatTime(e.Since),
                    "online", onlineId > 0, "id", onlineId));
            }
            var onlineRows = new List<string>();
            foreach (var player in Players)
            {
                if (!int.TryParse(player.Handle, out int id)) continue;
                string license = GetPlayerIdentifierByType(player.Handle, "license") ?? "";
                bool owner = Perms.IsOwner(id);
                _staff.TryGetValue(license, out var entry);
                string name = _sessions.TryGetValue(id, out var s) && !string.IsNullOrEmpty(s.CharName) ? s.CharName : player.Name ?? "";
                onlineRows.Add(Json.Obj("id", id, "name", name, "license", license, "role", owner ? "owner" : entry != null ? "staff" : "",
                    "perms", entry != null ? Quoted(AdminPerms.Expand(entry.Packed)) : Quoted(new string[0]), "all", entry != null && AdminPerms.IsAll(entry.Packed)));
            }
            return Json.Obj("staff", Json.Arr(staffRows), "online", Json.Arr(onlineRows));
        }
    }
}
