using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Stanza dei personaggi: scelta, creazione e modifica dell'aspetto.
    /// La telecamera sta ferma e cambia solo lo zoom, così non finisce mai dentro un muro.
    /// </summary>
    public sealed partial class ClientMain
    {
        private const float CameraDistance = 2.6f;

        private int[] _look = Look.Parse(Look.DefaultMale); // aspetto da mostrare
        private bool _lookChanged, _lookSwap; // _lookSwap = un altro personaggio: il cambio non si deve vedere
        private bool _studio, _studioReady, _studioEdit, _studioSkin, _clothPreview;
        private float _studioX, _studioY, _studioZ, _studioH;
        private int _cam;
        private string _part = "body";
        private float _fov = 48f, _zoom = 1f;
        private static int _inkPed;       // personaggio a cui sono gia' stati messi i tatuaggi...
        private static string _ink = "";  // ...e quali: rimetterli a ogni tocco di cursore farebbe lampeggiare la pelle

        private void AddStudio()
        {
            On.Event(EventHandlers, Ev.CLook, a => SetLook(a.Str(0)));
            On.Event(EventHandlers, Ev.CStudio, a => OpenStudio(a.Float(0), a.Float(1), a.Float(2), a.Float(3), a.Str(4), a.Bool(5), a.Bool(6)));
            // Dalla nostra interfaccia (ench_nui), eventi locali.
            On.Event(EventHandlers, "ench_core:client:previewLook", a => PreviewLook(a.Str(0), a.Bool(1)));
            On.Event(EventHandlers, "ench_core:client:camera", a => { if (_studio || _clothPreview) Aim(a.Str(0)); });
            On.Event(EventHandlers, "ench_core:client:zoom", a => { if (_studio || _clothPreview) Zoom(a.Float(0)); });
            On.Event(EventHandlers, "ench_core:client:turn", a => { if (_studio) SetEntityHeading(PlayerPedId(), GetEntityHeading(PlayerPedId()) + a.Float(0)); });
            // Negozio di abbigliamento (M5): anteprima dal vivo sul personaggio, senza toccare quello che indossa.
            On.Event(EventHandlers, "ench_core:client:clothPreview", a => StartClothPreview());
            On.Event(EventHandlers, "ench_core:client:clothEnd", a => EndClothPreview());
            // ench_nui e' appena partito (o ripartito): gli si ridice dove siamo.
            On.Event(EventHandlers, "ench_nui:client:hello", a => TellNui());
        }

        private void TellNui()
        {
            if (_studioReady) TriggerEvent("ench_core:client:studioReady", _studioEdit, _studioSkin);
            else if (_playing) TriggerEvent("ench_core:client:spawned");
        }

        private void SetLook(string csv)
        {
            var v = Look.Parse(csv);
            if (v == null) return;
            _look = v;
            _lookChanged = true;
            // Fuori dalla stanza e dall'anteprima (es. capo comprato) si vede subito; alla prossima comparsa ApplyLook lo rimette comunque.
            if (!_studio && !_clothPreview && _playing) Dress(PlayerPedId(), v);
        }

        /// <summary>Anteprima dell'aspetto: nella stanza dei personaggi salva il look scelto, nel negozio di abbigliamento lo mostra e basta.</summary>
        /// <param name="swap">true = si e' scelto un altro personaggio, false = ritocco nel creatore</param>
        private void PreviewLook(string csv, bool swap = false)
        {
            if (_studio)
            {
                if (swap)
                {
                    var next = Look.Parse(csv);
                    if (next == null || next.SequenceEqual(_look)) return; // e' gia' quello mostrato
                    _lookSwap = true;
                }
                SetLook(csv);
                return;
            }
            if (!_clothPreview) return;
            var v = Look.Parse(csv);
            if (v != null) Dress(PlayerPedId(), v);
        }

        /// <summary>Negozio di abbigliamento: telecamera davanti al personaggio e limiti dei cursori (modelli e varianti).</summary>
        private void StartClothPreview()
        {
            if (_studio || _clothPreview) return;
            int ped = PlayerPedId();
            Vector3 p = GetEntityCoords(ped, true);
            _clothPreview = true;
            _studioX = p.X; _studioY = p.Y; _studioZ = p.Z;
            _studioH = GetEntityHeading(ped);
            SetFocusPosAndVel(p.X, p.Y, p.Z, 0f, 0f, 0f);
            Aim("body");
            PushLimits(ped, _look);
        }

        /// <summary>Chiude l'anteprima: toglie la telecamera e rimette il look vero del personaggio.</summary>
        private void EndClothPreview()
        {
            if (!_clothPreview) return;
            _clothPreview = false;
            if (_cam != 0) { CamEnd.Stop(_cam, 0); _cam = 0; }
            else RenderScriptCams(false, false, 0, true, false);
            ClearFocus();
            Dress(PlayerPedId(), _look);
        }

        private async void OpenStudio(float x, float y, float z, float heading, string look, bool edit, bool skin = false)
        {
            int id = ++_spawnId; // annulla una comparsa in corso
            _playing = false;
            _studioReady = _lookSwap = false;
            _studio = true;
            _studioEdit = edit;
            _studioSkin = edit && skin;
            _studioX = x; _studioY = y; _studioZ = z; _studioH = heading;
            try
            {
                if (!IsScreenFadedOut()) { DoScreenFadeOut(200); await Delay(220); }
                if (id != _spawnId) return;
                SetLook(string.IsNullOrEmpty(look) ? Look.DefaultMale : look);
                SetFocusPosAndVel(x, y, z, 0f, 0f, 0f);
                NetworkResurrectLocalPlayer(x, y, z, heading, true, false);
                Place();
                await ApplyLook();
                CleanSkin(PlayerPedId());
                Place();

                int interior = GetInteriorAtCoords(x, y, z);
                if (interior != 0) PinInteriorInMemory(interior);
                int limit = GetGameTimer() + 8000;
                while (GetGameTimer() < limit && ((interior != 0 && !IsInteriorReady(interior)) || !HasCollisionLoadedAroundEntity(PlayerPedId())))
                {
                    RequestCollisionAtCoord(x, y, z);
                    await Delay(50);
                }
                await MapLoad.Dressed(() => id == _spawnId);
                if (id != _spawnId) return;

                Aim("body");
                _studioReady = true;
                ShutdownLoadingScreen();
                ShutdownLoadingScreenNui();
                DoScreenFadeIn(300);
                TellNui();
                FacePoints(id);
                while (_studio && id == _spawnId)
                {
                    if (_lookChanged) await ChangeLook(id);
                    await Delay(50);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(L.T("[ench_core] stanza dei personaggi: {0}", ex));
                // Meglio una scena imperfetta che uno schermo nero.
                _studioReady = true;
                ShutdownLoadingScreen();
                ShutdownLoadingScreenNui();
                DoScreenFadeIn(0);
                TellNui();
            }
        }

        /// <summary>Altro personaggio o altro sesso: si cambia a schermo nero, cosi' non si vede mai quello di base senza vestiti.</summary>
        private async Task ChangeLook(int id)
        {
            bool hide = _lookSwap || (uint)GetEntityModel(PlayerPedId()) != ModelOf(_look);
            _lookSwap = false;
            if (!hide) { await ApplyLook(); return; }
            DoScreenFadeOut(120);
            await Delay(130);
            if (id != _spawnId) return; // la comparsa riaccende lo schermo da sola
            try
            {
                await ApplyLook();
                await MapLoad.Dressed(() => id == _spawnId && !_lookChanged);
            }
            finally { if (id == _spawnId && !_lookSwap) DoScreenFadeIn(200); }
        }

        private static uint ModelOf(int[] look) => (uint)GetHashKey(look[Look.Sex] == 0 ? "mp_m_freemode_01" : "mp_f_freemode_01");

        private void CloseStudio()
        {
            if (!_studio) return;
            _studio = _studioReady = false;
            _studioSkin = false;
            if (_cam != 0) { CamEnd.Stop(_cam, 0); _cam = 0; }
            else RenderScriptCams(false, false, 0, true, false);
            ClearFocus();
        }

        private void Place()
        {
            int ped = PlayerPedId();
            FreezeEntityPosition(ped, true);
            SetEntityCoordsNoOffset(ped, _studioX, _studioY, _studioZ, false, false, false);
            SetEntityHeading(ped, _studioH);
            ClearPedTasksImmediately(ped);
            RemoveAllPedWeapons(ped, true);
            SetPlayerInvincible(PlayerId(), true);
        }

        /// <param name="part">body | face | chest | legs</param>
        private void Aim(string part)
        {
            float up = part == "face" ? 0.68f : part == "chest" ? 0.3f : part == "legs" ? -0.6f : 0f;
            float fov = part == "face" ? 14f : part == "chest" ? 28f : part == "legs" ? 26f : 48f;
            double rad = _studioH * Math.PI / 180.0;
            float fx = (float)-Math.Sin(rad), fy = (float)Math.Cos(rad);
            if (_cam == 0) _cam = CreateCam("DEFAULT_SCRIPTED_CAMERA", true);
            SetCamCoord(_cam, _studioX + fx * CameraDistance, _studioY + fy * CameraDistance, _studioZ + 0.35f);
            PointCamAtCoord(_cam, _studioX, _studioY, _studioZ + up);
            _part = part;
            _fov = fov;
            _zoom = 1f;
            SetCamFov(_cam, fov);
            SetCamActive(_cam, true);
            CamEnd.Show(_cam, 0);
        }

        /// <summary>Rotellina: stringe o allarga l'inquadratura scelta. La telecamera resta ferma.</summary>
        private void Zoom(float step)
        {
            if (_cam == 0 || float.IsNaN(step)) return;
            _zoom = Math.Max(0.5f, Math.Min(1.5f, _zoom * (1f + Math.Max(-0.5f, Math.Min(0.5f, step)))));
            SetCamFov(_cam, _fov * _zoom);
        }

        private const int BoneHead = 31086, BoneNeck = 39317, BoneBrow = 37193, BoneEye = 27474, BoneCheekL = 21550, BoneCheekR = 19336,
            BoneUpperLip = 20178, BoneLowerLip = 20623, BoneLipCornerL = 29868, BoneLipCornerR = 11174;

        /// <summary>
        /// Mentre si guarda il viso manda alla pagina dove stanno i suoi punti sullo schermo: ci mette sopra i pallini da trascinare.
        /// Stesso ordine di HANDLES in web/src/lib/look.ts.
        /// </summary>
        private async void FacePoints(int id)
        {
            bool sent = false;
            while (_studio && id == _spawnId)
            {
                await Delay(33);
                if (!_studio || id != _spawnId) return;
                int ped = PlayerPedId();
                bool face = _part == "face" && GetPedBoneIndex(ped, BoneBrow) != -1;
                if (!face)
                {
                    if (sent) { sent = false; TriggerEvent(Ev.CPush, Json.Obj("action", "facePoints", "p", new Json.Raw("[]"))); }
                    continue;
                }
                sent = true;
                Vector3 brow = Bone(ped, BoneBrow), lip = Bone(ped, BoneUpperLip), low = Bone(ped, BoneLowerLip), cheekL = Bone(ped, BoneCheekL);
                TriggerEvent(Ev.CPush, Json.Obj("action", "facePoints", "p", Json.Arr(new[]
                {
                    OnScreen(Along(brow, lip, -0.1f)),
                    OnScreen(Bone(ped, BoneEye)),
                    OnScreen(Along(brow, lip, 0.35f)),
                    OnScreen(Along(brow, lip, 0.72f)),
                    OnScreen(cheekL),
                    OnScreen(Along(Bone(ped, BoneCheekR), Bone(ped, BoneLipCornerR), 0.6f)),
                    OnScreen(Along(lip, low, 0.8f)),
                    OnScreen(Along(cheekL, Bone(ped, BoneLipCornerL), 1.25f)),
                    OnScreen(Along(lip, low, 2.6f)),
                    OnScreen(Bone(ped, BoneNeck)),
                })));
            }
        }

        private static Vector3 Bone(int ped, int bone) => GetPedBoneCoords(ped, bone, 0f, 0f, 0f);
        private static Vector3 Along(Vector3 a, Vector3 b, float t) => a + (b - a) * t;

        /// <summary>"[x,y]" da 0 a 1, "null" se il punto e' fuori dallo schermo.</summary>
        private static string OnScreen(Vector3 p)
        {
            float x = 0f, y = 0f;
            if (!GetScreenCoordFromWorldCoord(p.X, p.Y, p.Z, ref x, ref y)) return "null";
            return "[" + x.ToString("0.####", CultureInfo.InvariantCulture) + "," + y.ToString("0.####", CultureInfo.InvariantCulture) + "]";
        }

        // ================================================================== aspetto
        /// <summary>Mette modello, viso, capelli e vestiti. Ripete se nel frattempo sono cambiati.</summary>
        private async Task ApplyLook()
        {
            if (!_studio) _inkPed = 0; // a ogni comparsa si rimettono anche i tatuaggi
            do
            {
                _lookChanged = false;
                int[] v = _look;
                uint model = ModelOf(v);
                if ((uint)GetEntityModel(PlayerPedId()) != model)
                {
                    RequestModel(model);
                    for (int i = 0; i < 200 && !HasModelLoaded(model); i++) await Delay(50);
                    if (!HasModelLoaded(model)) { Debug.WriteLine(L.T("[ench_core] modello giocatore non caricato")); return; }
                    SetPlayerModel(PlayerId(), model);
                    SetModelAsNoLongerNeeded(model);
                    _inkPed = 0;
                    SetPedDefaultComponentVariation(PlayerPedId());
                    if (_studio) Place();
                }
                Dress(PlayerPedId(), v);
            }
            while (_lookChanged);
            if (_studio) PushLimits(PlayerPedId(), _look);
        }

        private static void Dress(int ped, int[] v)
        {
            SetPedHeadBlendData(ped, v[Look.ParentA], v[Look.ParentB], 0, v[Look.ParentA], v[Look.ParentB], 0, v[Look.ShapeMix] / 100f, v[Look.SkinMix] / 100f, 0f, false);
            for (int i = 0; i < Look.FaceCount; i++) SetPedFaceFeature(ped, i, v[Look.Face + i] / 100f);
            SetPedComponentVariation(ped, 2, v[Look.Hair], 0, 0);
            SetPedHairColor(ped, v[Look.HairColor], v[Look.HairLight]);
            SetPedEyeColor(ped, v[Look.Eyes]);
            for (int i = 0; i < Look.OverlayIds.Length; i++)
            {
                int o = Look.OverlayAt(i), id = Look.OverlayIds[i];
                SetPedHeadOverlay(ped, id, v[o] < 0 ? 255 : v[o], v[o + 1] / 100f);
                if (Look.OverlayColorType[i] != 0) SetPedHeadOverlayColor(ped, id, Look.OverlayColorType[i], v[o + 2], v[o + 2]);
            }
            for (int i = 0; i < Look.ClothIds.Length; i++) SetPedComponentVariation(ped, Look.ClothIds[i], v[Look.Cloth + i * 2], v[Look.Cloth + i * 2 + 1], 0);
            for (int i = 0; i < Look.PropIds.Length; i++)
            {
                int p = Look.PropAt(i);
                if (v[p] < 0) ClearPedProp(ped, Look.PropIds[i]);
                else SetPedPropIndex(ped, Look.PropIds[i], v[p], v[p + 1], true);
            }
            string ink = v[Look.Sex] + ":" + string.Join(",", v.Skip(Look.Length));
            if (_inkPed == ped && _ink == ink) return;
            _inkPed = ped;
            _ink = ink;
            ClearPedDecorations(ped);
            for (int i = Look.Length; i < v.Length; i++)
                if (Tattoos.Get(v[i], v[Look.Sex] == 1, out string set, out string overlay)) AddPedDecorationFromHashes(ped, (uint)GetHashKey(set), (uint)GetHashKey(overlay));
        }

        /// <summary>
        /// Fisici del creatore: raccolta e numero del busto intero (cartelle [premium]). Uomo e donna.
        /// Stesso ordine dei nomi in BODIES di web/src/lib/look.ts. Il numero vero dipende dai vestiti caricati, quindi si chiede al gioco.
        /// </summary>
        private static readonly string[][] BodySets =
        {
            new[] { "mp25_muscularbody:1", "mp25_muscularbody:7", "mp_m_uppr:0", "mp_m_uppr:4", "mp_m_uppr:2" },
            new[] { "nexo_jinx:0", "mp_f_uppr:0", "mp_f_uppr:3" },
        };

        /// <summary>Numeri dei fisici per questo personaggio; -1 = cartella spenta o mancante.</summary>
        private static string Bodies(int ped, int sex)
        {
            return string.Join(",", BodySets[sex == 1 ? 1 : 0].Select(b =>
            {
                var p = b.Split(':');
                return GetPedDrawableGlobalIndexFromCollection(ped, 3, p[0], int.Parse(p[1]));
            }));
        }

        /// <summary>Quanti modelli e varianti esistono davvero, vestiti aggiunti compresi: li usano i cursori.</summary>
        private static void PushLimits(int ped, int[] v)
        {
            var max = new int[Look.Length];
            max[Look.Hair] = GetNumberOfPedDrawableVariations(ped, 2) - 1;
            for (int i = 0; i < Look.OverlayIds.Length; i++) max[Look.OverlayAt(i)] = GetPedHeadOverlayNum(Look.OverlayIds[i]) - 1;
            for (int i = 0; i < Look.ClothIds.Length; i++)
            {
                int c = Look.Cloth + i * 2;
                max[c] = GetNumberOfPedDrawableVariations(ped, Look.ClothIds[i]) - 1;
                max[c + 1] = GetNumberOfPedTextureVariations(ped, Look.ClothIds[i], v[c]) - 1;
            }
            for (int i = 0; i < Look.PropIds.Length; i++)
            {
                int c = Look.PropAt(i);
                max[c] = GetNumberOfPedPropDrawableVariations(ped, Look.PropIds[i]) - 1;
                max[c + 1] = v[c] < 0 ? 0 : GetNumberOfPedPropTextureVariations(ped, Look.PropIds[i], v[c]) - 1;
            }
            TriggerEvent(Ev.CPush, Json.Obj("action", "lookLimits", "sex", v[Look.Sex], "look", Look.Pack(v), "max", new Json.Raw("[" + Look.Pack(max) + "]"), "bodies", new Json.Raw("[" + Bodies(ped, v[Look.Sex]) + "]")));
        }
    }
}
