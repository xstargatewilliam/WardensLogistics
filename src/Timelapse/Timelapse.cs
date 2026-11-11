using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BepInEx;
using SpaceCraft;
using UnityEngine;
using WardensLogistics.Core;
using Text = WardensLogistics.Core.Text;

namespace WardensLogistics.Timelapse
{
    /// <summary>
    /// Timelapse da terraformação. Ctrl+T grava o ponto de vista atual como uma câmera
    /// (até 4; Ctrl+Shift+T remove a última). A cada intervalo de jogo, e também a cada
    /// etapa de terraformação alcançada, uma câmera invisível fotografa cada ponto e salva
    /// um PNG em "Timelapse/&lt;save&gt;/&lt;planeta&gt;/" na pasta do jogo (câmera 1 na raiz,
    /// as outras em cam2, cam3...), numerado e com o índice de terraformação no nome.
    /// Juntando as fotos (qualquer editor de vídeo ou o ffmpeg), o planeta ganha vida em segundos.
    /// A foto não mostra a interface nem o jogador. Partes do mapa muito longe do jogador
    /// podem estar descarregadas pelo jogo, então escolha pontos perto da base.
    /// </summary>
    internal sealed class Timelapse : MonoBehaviour
    {
        private const int MaxCameras = 4;

        private sealed class Spot
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public float Fov;
            public string Folder;
            public int Index;
        }

        private static Timelapse _instance;
        private readonly List<Spot> _spots = new List<Spot>();
        private string _root;
        private string _loadedFor;
        private float _nextShot = float.PositiveInfinity;
        private float _nextMilestoneCheck;
        private int _stagesReached = -1;
        private Camera _camera;
        private RenderTexture _rt;

        public static void Create()
        {
            var go = new GameObject("WardensLogistics.Timelapse");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            _instance = go.AddComponent<Timelapse>();
        }

        public static int CameraCount => _instance != null ? _instance._spots.Count : 0;

        /// <summary>Ctrl+T: grava o ponto de vista atual como mais uma câmera e tira a primeira foto.</summary>
        public static void AddCameraHere()
        {
            if (_instance == null || !Plugin.TimelapseEnabled.Value) return;
            var cam = Draw.PlayerCamera();
            if (cam == null || !_instance.EnsureRoot()) return;
            if (_instance._spots.Count >= MaxCameras)
            {
                Game.Notify(Text.Get("tl.max", MaxCameras), null, 4f);
                return;
            }
            var spot = new Spot { Position = cam.transform.position, Rotation = cam.transform.rotation, Fov = cam.fieldOfView };
            if (!_instance.Attach(spot, _instance._spots.Count)) return;
            _instance._spots.Add(spot);
            _instance.SaveSpot(spot);
            try { _instance.Shoot(spot, ""); }
            catch (Exception e) { Plugin.Log.LogWarning("[Timelapse] " + e.Message); }
            Game.Notify(Text.Get("tl.added", _instance._spots.Count, Plugin.TimelapseMinutes.Value), null, 4f);
        }

        /// <summary>Ctrl+Shift+T: remove a última câmera (as fotos já tiradas ficam).</summary>
        public static void RemoveLastCamera()
        {
            if (_instance == null || _instance._spots.Count == 0) return;
            var spot = _instance._spots[_instance._spots.Count - 1];
            _instance._spots.RemoveAt(_instance._spots.Count - 1);
            try { File.Delete(Path.Combine(spot.Folder, "camera.txt")); }
            catch (Exception e) { Plugin.Log.LogWarning("[Timelapse] " + e.Message); }
            Game.Notify(Text.Get("tl.removed", _instance._spots.Count), null, 4f);
        }

        private void Update()
        {
            if (!Plugin.TimelapseEnabled.Value) return;
            var loader = Managers.GetManager<PlanetLoader>();
            if (loader == null || !loader.GetIsLoaded()) { _loadedFor = null; return; }

            string key = SaveKey();
            if (key != _loadedFor)
            {
                _loadedFor = key;
                _spots.Clear();
                _root = null;
                _stagesReached = -1;
                if (EnsureRoot()) LoadSpots();
                _nextShot = Time.time + Interval;
            }
            if (_spots.Count == 0) return;

            string suffix = null;
            if (Time.time >= _nextShot) suffix = "";
            else if (Plugin.TimelapseMilestones.Value && Time.unscaledTime >= _nextMilestoneCheck)
            {
                _nextMilestoneCheck = Time.unscaledTime + 5f;
                int reached = StagesReached();
                if (_stagesReached >= 0 && reached > _stagesReached) suffix = "_marco";
                if (reached >= 0) _stagesReached = reached;
            }
            if (suffix == null) return;

            _nextShot = Time.time + Interval;
            foreach (var spot in _spots)
            {
                try { Shoot(spot, suffix); }
                catch (Exception e) { Plugin.Log.LogWarning("[Timelapse] " + e.Message); }
            }
        }

        private static float Interval => Mathf.Max(0.5f, Plugin.TimelapseMinutes.Value) * 60f;

        /// <summary>Quantas etapas de terraformação (de todas as medidas) o planeta já alcançou; -1 se ainda não dá para saber.</summary>
        private static int StagesReached()
        {
            var handler = Managers.GetManager<WorldUnitsHandler>();
            var planet = Managers.GetManager<PlanetLoader>()?.GetCurrentPlanetData();
            if (handler == null || planet == null || !handler.AreUnitsInited()) return -1;
            int reached = 0;
            foreach (var s in planet.GetPlanetTerraformationStages())
            {
                if (s == null) continue;
                var unit = handler.GetUnit(s.GetWorldUnitType());
                if (unit != null && unit.GetValue() >= s.GetStageStartValue()) reached++;
            }
            return reached;
        }

        private void Shoot(Spot spot, string suffix)
        {
            var source = Draw.PlayerCamera();
            if (source == null) return;
            int w = Mathf.Clamp(Plugin.TimelapseWidth.Value, 320, 7680);
            int h = Mathf.Clamp(Plugin.TimelapseHeight.Value, 180, 4320);

            if (_rt == null || _rt.width != w || _rt.height != h)
            {
                if (_rt != null) _rt.Release();
                _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            }
            if (_camera == null)
            {
                var go = new GameObject("WardensLogistics.TimelapseCamera");
                DontDestroyOnLoad(go);
                go.hideFlags = HideFlags.HideAndDontSave;
                _camera = go.AddComponent<Camera>();
            }
            _camera.CopyFrom(source);
            _camera.enabled = false;
            _camera.transform.SetPositionAndRotation(spot.Position, spot.Rotation);
            _camera.fieldOfView = spot.Fov;
            _camera.aspect = (float)w / h;
            int ui = LayerMask.NameToLayer("UI");
            if (ui >= 0) _camera.cullingMask &= ~(1 << ui);
            _camera.targetTexture = _rt;
            CopyPipelineSettings(source, _camera);

            // Esconde o jogador (mãos e ferramenta) só durante a foto.
            var hidden = new List<Renderer>();
            var player = Game.Player;
            if (player != null)
                foreach (var r in player.GetComponentsInChildren<Renderer>())
                    if (r.enabled) { r.enabled = false; hidden.Add(r); }
            try { _camera.Render(); }
            finally { foreach (var r in hidden) if (r != null) r.enabled = true; }

            var previous = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            _camera.targetTexture = null;

            byte[] png = tex.EncodeToPNG();
            Destroy(tex);
            spot.Index++;
            string file = Path.Combine(spot.Folder, $"{spot.Index:00000}_{TerraIndex()}{suffix}.png");
            File.WriteAllBytes(file, png);
            if (spot.Index == 1) Game.Notify(Text.Get("tl.first", spot.Folder));
            if (Plugin.DebugLog.Value) Plugin.Log.LogInfo("[Timelapse] " + file);
        }

        private static readonly string[] PipelineProperties =
        {
            "renderPostProcessing", "antialiasing", "antialiasingQuality", "volumeLayerMask",
            "renderShadows", "stopNaN", "dithering", "requiresColorOption", "requiresDepthOption",
        };

        /// <summary>
        /// Copia da câmera do jogador as opções do pipeline gráfico (pós-processamento,
        /// antisserrilhado, sombras), que ficam num componente à parte. Sem isso a foto sai
        /// sem a correção de cor do jogo. Por reflexão, para não depender da DLL do pipeline.
        /// </summary>
        private static void CopyPipelineSettings(Camera from, Camera to)
        {
            Component src = null;
            foreach (var c in from.GetComponents<Component>())
                if (c != null && c.GetType().Name == "UniversalAdditionalCameraData") { src = c; break; }
            if (src == null) return;
            var type = src.GetType();
            var dst = to.GetComponent(type) ?? to.gameObject.AddComponent(type);
            foreach (var name in PipelineProperties)
            {
                var prop = type.GetProperty(name);
                if (prop == null || !prop.CanRead || !prop.CanWrite) continue;
                try { prop.SetValue(dst, prop.GetValue(src)); } catch { }
            }
        }

        private static string TerraIndex()
        {
            var unit = Managers.GetManager<WorldUnitsHandler>()?.GetUnit(DataConfig.WorldUnitType.Terraformation);
            if (unit == null) return "Ti";
            return Safe(unit.GetValueString()).Replace(' ', '_');
        }

        private static string SaveKey()
        {
            string save = Managers.GetManager<SavedDataHandler>()?.GetCurrentSaveFileName() ?? "save";
            string planet = Managers.GetManager<PlanetLoader>()?.GetCurrentPlanetData()?.id ?? "planet";
            return Safe(save) + "|" + Safe(planet);
        }

        private static string Safe(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s;
        }

        private bool EnsureRoot()
        {
            if (_root != null) return true;
            try
            {
                var parts = SaveKey().Split('|');
                _root = Path.Combine(Paths.GameRootPath, "Timelapse", parts[0], parts[1]);
                Directory.CreateDirectory(_root);
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Timelapse] " + e.Message);
                _root = null;
                return false;
            }
        }

        /// <summary>Pasta da câmera: a primeira na raiz (como nas versões anteriores), as outras em cam2, cam3...</summary>
        private string FolderOf(int index) => index == 0 ? _root : Path.Combine(_root, "cam" + (index + 1));

        private bool Attach(Spot spot, int index)
        {
            try
            {
                spot.Folder = FolderOf(index);
                Directory.CreateDirectory(spot.Folder);
                spot.Index = Directory.GetFiles(spot.Folder, "*.png").Length;
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Timelapse] " + e.Message);
                return false;
            }
        }

        private void SaveSpot(Spot s)
        {
            var ci = CultureInfo.InvariantCulture;
            File.WriteAllText(Path.Combine(s.Folder, "camera.txt"), string.Join(";",
                s.Position.x.ToString(ci), s.Position.y.ToString(ci), s.Position.z.ToString(ci),
                s.Rotation.x.ToString(ci), s.Rotation.y.ToString(ci), s.Rotation.z.ToString(ci), s.Rotation.w.ToString(ci),
                s.Fov.ToString(ci)));
        }

        private void LoadSpots()
        {
            for (int i = 0; i < MaxCameras; i++)
            {
                try
                {
                    string file = Path.Combine(FolderOf(i), "camera.txt");
                    if (!File.Exists(file)) break; // câmeras são contíguas: 1, 2, 3...
                    var p = File.ReadAllText(file).Trim().Split(';');
                    if (p.Length < 8) break;
                    var ci = CultureInfo.InvariantCulture;
                    float F(int k) => float.Parse(p[k], ci);
                    var spot = new Spot
                    {
                        Position = new Vector3(F(0), F(1), F(2)),
                        Rotation = new Quaternion(F(3), F(4), F(5), F(6)),
                        Fov = F(7),
                    };
                    if (!Attach(spot, i)) break;
                    _spots.Add(spot);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("[Timelapse] camera.txt: " + e.Message);
                    break;
                }
            }
        }
    }
}
