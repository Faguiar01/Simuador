using System;
using System.Collections.Generic;
using System.IO;
using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Minimapa 2D em tempo real da Planta 68×44 m + Exportador oficial de PNGs para o AVA:
    /// - Planta_2D_Limpa.png (Encontro 01 — Mapa de Riscos T01)
    /// - Espaguete_Antes/Depois.png (Encontros 03 e 04 — Diagrama Espaguete + distância real em metros)
    /// Custo de GPU quase zero (sem segunda câmera de cena — mantém ≥ 60 FPS em Intel UHD!).
    /// </summary>
    public sealed class PraxisMinimapAndExporter : MonoBehaviour
    {
        public SimulationRunner runner;
        public MvpPlayerController player;

        public const int TexW = 540;
        public const int TexH = 196;
        private const float WorldMinX = -39.0f;
        private const float WorldMaxX = 108.0f;
        private const float WorldMinZ = -21.7f;
        private const float WorldMaxZ = 22.7f;

        public Texture2D LiveTexture { get; private set; }

        private Color32[] _cleanFloorPixels;
        private Color32[] _workPixels;
        private readonly List<Vector2> _spaghettiWorldPts = new List<Vector2>(512);
        private Vector2 _lastRecordedPos;
        private float _refreshTimer;
        private Transform _agvTransform;
        private Transform _forkliftTransform;

        private void Awake()
        {
            LiveTexture = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _cleanFloorPixels = new Color32[TexW * TexH];
            _workPixels = new Color32[TexW * TexH];
            BakeCleanFloorPlan();
            LiveTexture.SetPixels32(_cleanFloorPixels);
            LiveTexture.Apply(false);
        }

        private void Start()
        {
            var agv = FindFirstObjectByType<AgvMilkRunPatrol>();
            if (agv != null) _agvTransform = agv.transform;
            var fl = FindFirstObjectByType<ForkliftDrivable>();
            if (fl != null) _forkliftTransform = fl.transform;

            if (player != null)
            {
                _lastRecordedPos = new Vector2(player.transform.position.x, player.transform.position.z);
                _spaghettiWorldPts.Add(_lastRecordedPos);
            }
        }

        private void OnDestroy()
        {
            if (LiveTexture != null)
            {
                Destroy(LiveTexture);
                LiveTexture = null;
            }
        }

        public void ResetSpaghetti()
        {
            _spaghettiWorldPts.Clear();
            if (player != null)
            {
                _lastRecordedPos = new Vector2(player.transform.position.x, player.transform.position.z);
                _spaghettiWorldPts.Add(_lastRecordedPos);
            }
        }

        private void Update()
        {
            if (player != null)
            {
                Vector2 cur = new Vector2(player.transform.position.x, player.transform.position.z);
                if (Vector2.SqrMagnitude(cur - _lastRecordedPos) >= 0.45f * 0.45f)
                {
                    _lastRecordedPos = cur;
                    _spaghettiWorldPts.Add(cur);
                    if (_spaghettiWorldPts.Count > 2400) _spaghettiWorldPts.RemoveAt(0);
                }
            }

            _refreshTimer += Time.unscaledDeltaTime;
            if (_refreshTimer < 0.12f) return;
            _refreshTimer = 0f;
            RedrawLiveMap(includeLiveActors: true);
        }

        private void BakeCleanFloorPlan()
        {
            // Fundo concreto industrial escuro legível
            Color32 bg = new Color32(28, 36, 48, 255);
            for (int i = 0; i < _cleanFloorPixels.Length; i++) _cleanFloorPixels[i] = bg;

            // Borda do Complexo Industrial (Galpão 1 Produção + Galpão 2 Logística = 146×44m)
            DrawRectOutline(_cleanFloorPixels, 2, 2, TexW - 4, TexH - 4, new Color32(100, 116, 139, 255), 2);

            // Parede divisória Galpão 1 | Galpão 2 em X = 39 com passagem central aberta Z ∈ [-4.8 .. +13.2]
            Color32 wallCol = new Color32(148, 163, 184, 255);
            DrawWorldLine(_cleanFloorPixels, new Vector2(39.0f, -21.5f), new Vector2(39.0f, -4.8f), wallCol, 1);
            DrawWorldLine(_cleanFloorPixels, new Vector2(39.0f,  13.2f), new Vector2(39.0f, 22.5f), wallCol, 1);

            // --- GALPÃO 1: PRODUÇÃO, QUALIDADE, MANUTENÇÃO & PCP ---
            FillWorldRect(_cleanFloorPixels, -38.2f, -19.4f, -30.6f, -4.2f, new Color32(82, 46, 108, 255));    // Mezanino PCP (2º) & Manutenção (térreo)
            FillWorldRect(_cleanFloorPixels, -38.4f,   0.8f, -32.2f, 13.0f, new Color32(120, 34, 38, 255));    // Subestação 380V (LOTO) & Compressores NR-13 (Unificada Oeste)
            FillWorldRect(_cleanFloorPixels, -27.2f, -19.4f, -13.5f, -14.2f, new Color32(28, 66, 86, 255));    // S1B Banheiros & Chuveiros Fechados
            FillWorldRect(_cleanFloorPixels, -27.2f, -14.2f, -18.0f,  -9.4f, new Color32(20, 78, 96, 255));    // S1B Vestiário Fechado (Uniforme)
            FillWorldRect(_cleanFloorPixels, -27.2f,  -9.4f, -18.0f,  -5.5f, new Color32(16, 98, 84, 255));    // S1C Estação Moderna EPI NR-06
            FillWorldRect(_cleanFloorPixels, -18.0f, -14.2f, -13.5f,  -5.5f, new Color32(34, 62, 102, 255));   // S1A Recepção & Integração SST
            FillWorldRect(_cleanFloorPixels, -13.5f, -11.4f, -11.2f,  -8.6f, new Color32(20, 108, 152, 255));   // Túnel Coberto SENAI <-> SST
            FillWorldRect(_cleanFloorPixels, -11.2f, -19.1f,   1.6f,  -5.6f, new Color32(14, 72, 142, 255));    // Centro de Treinamento SENAI (Sala 4.0)
            FillWorldRect(_cleanFloorPixels,   2.0f, -19.1f,  11.6f,  -5.1f, new Color32(94, 62, 18, 255));     // S2 Qualidade / Metrologia & Quarentena
            FillWorldRect(_cleanFloorPixels,  12.0f, -19.1f,  23.0f,  -6.2f, new Color32(25, 58, 108, 255));    // CCO 4.0 (SCADA)
            FillWorldRect(_cleanFloorPixels,  23.4f, -19.1f,  36.4f,  -6.2f, new Color32(18, 86, 118, 255));    // Lab. Smart 4.0 & Automação (NE)

            // Fluxo Produtivo Sequencial PV-400 no Galpão 1 (Fase 1 Linha A -> Fase 2 Linha B -> Fase 3 Linha C)
            FillWorldRect(_cleanFloorPixels, -23.0f,  1.2f,  -9.5f,  6.4f, new Color32(51, 65, 85, 255));       // Fase 1: Linha A (Injeção/SMED)
            FillWorldRect(_cleanFloorPixels,  -4.8f,  1.2f,   5.8f,  6.4f, new Color32(51, 65, 85, 255));       // Fase 2: Linha B (Submontagem/Poka-Yoke)
            FillWorldRect(_cleanFloorPixels,  10.2f,  1.2f,  25.5f,  6.4f, new Color32(51, 65, 85, 255));       // Fase 3: Linha C (Teste 4.0/2 Robôs NR-12)
            // Faixa Sul: Almoxarifado MRO & Operação
            FillWorldRect(_cleanFloorPixels, -36.8f, 14.2f, -25.2f, 20.8f, new Color32(28, 72, 118, 255));      // Almoxarifado MRO (Consumíveis & Peças)
            FillWorldRect(_cleanFloorPixels, -24.2f, 14.2f, -11.0f, 20.6f, new Color32(18, 92, 118, 255));       // Sala Instrumentação Industrial & Controle de Processos
            FillWorldRect(_cleanFloorPixels, -10.2f, 14.2f,   2.2f, 20.6f, new Color32(24, 78, 102, 255));      // Área DDS / Kaizen
            FillWorldRect(_cleanFloorPixels,   3.2f, 14.2f,  35.0f, 20.6f, new Color32(92, 68, 22, 255));       // Retrabalho & Embalagem Final (Saída G2)

            // --- GALPÃO 2: CENTRO LOGÍSTICO INTEGRADO (X: +39 .. +107) ---
            FillWorldRect(_cleanFloorPixels, 42.0f, -17.5f, 56.0f,  -6.5f, new Color32(22, 86, 62, 255));      // Picking & Supermercado Kanban
            FillWorldRect(_cleanFloorPixels, 40.5f,   3.0f, 47.8f,   7.4f, new Color32(34, 72, 118, 255));     // Posto de Controle WMS
            FillWorldRect(_cleanFloorPixels, 40.0f,  15.0f, 45.2f,  20.4f, new Color32(124, 88, 18, 255));     // Recarga de Baterias NR-11
            FillWorldRect(_cleanFloorPixels, 45.5f,  14.2f, 54.5f,  19.8f, new Color32(18, 102, 58, 255));     // Central Ambiental CONAMA 275 + Lava-Olhos
            FillWorldRect(_cleanFloorPixels, 57.5f,  15.4f, 63.8f,  20.2f, new Color32(84, 66, 42, 255));      // Paletes Vazios & Logística Reversa
            FillWorldRect(_cleanFloorPixels, 66.4f,  15.0f, 77.8f,  20.2f, new Color32(28, 76, 120, 255));     // Conferência, Triagem & Stretch
            FillWorldRect(_cleanFloorPixels, 80.5f,  15.0f, 91.5f,  20.2f, new Color32(118, 76, 22, 255));     // Área de Staging (Rotas A-D)
            FillWorldRect(_cleanFloorPixels, 84.5f, -20.4f, 93.0f, -15.4f, new Color32(24, 78, 102, 255));     // Área DDS & Kaizen Logística
            // 4 Ruas de Porta-Paletes 9-vãos (24,3 m) lotadas em 4 níveis (RUA A, B, C, D)
            FillWorldRect(_cleanFloorPixels, 57.5f, -17.6f, 82.0f, -15.4f, new Color32(78, 56, 36, 255));      // RUA A
            FillWorldRect(_cleanFloorPixels, 57.5f, -11.6f, 82.0f,  -9.4f, new Color32(78, 56, 36, 255));      // RUA B
            FillWorldRect(_cleanFloorPixels, 57.5f,   1.6f, 82.0f,   3.8f, new Color32(78, 56, 36, 255));      // RUA C
            FillWorldRect(_cleanFloorPixels, 57.5f,   6.8f, 82.0f,   9.0f, new Color32(78, 56, 36, 255));      // RUA D
            // Docas de Recebimento (NE) & Expedição (SE)
            FillWorldRect(_cleanFloorPixels, 94.0f, -16.5f, 106.5f, -3.0f, new Color32(24, 62, 114, 255));     // Docas 01-02 Recebimento
            FillWorldRect(_cleanFloorPixels, 94.0f,   1.0f, 106.5f, 17.5f, new Color32(118, 62, 18, 255));     // Docas 03-05 Expedição & Empilhadeira

            // Corredores amarelos contínuos ligando Galpão 1 <-> Passagem <-> Galpão 2!
            Color32 yellowAisle = new Color32(217, 175, 36, 255);
            DrawWorldLine(_cleanFloorPixels, new Vector2(-24f, -3.25f), new Vector2(92f, -3.25f), yellowAisle, 1);
            DrawWorldLine(_cleanFloorPixels, new Vector2(-24f, 11.75f), new Vector2(92f, 11.75f), yellowAisle, 1);
            DrawWorldLine(_cleanFloorPixels, new Vector2(-17.5f, -3.25f), new Vector2(-17.5f, 11.75f), yellowAisle, 1);
            DrawWorldLine(_cleanFloorPixels, new Vector2(51.0f,  -3.25f), new Vector2(51.0f,  11.75f), yellowAisle, 1);
        }

        private void RedrawLiveMap(bool includeLiveActors)
        {
            Array.Copy(_cleanFloorPixels, _workPixels, _cleanFloorPixels.Length);

            // Traço do Diagrama Espaguete
            Color32 spCol = (runner != null && runner.Session != null && runner.Session.rodadaAtual == "Depois")
                ? new Color32(16, 185, 129, 255)
                : new Color32(34, 211, 238, 255);
            for (int i = 1; i < _spaghettiWorldPts.Count; i++)
            {
                DrawWorldLine(_workPixels, _spaghettiWorldPts[i - 1], _spaghettiWorldPts[i], spCol, 1);
            }

            if (includeLiveActors)
            {
                // Pontos interativos [E] (Ciano = Missões, Roxo = Chefias, Laranja = 5S)
                foreach (var it in MvpInteractable.All)
                {
                    if (it == null || !it.gameObject.activeInHierarchy) continue;
                    Color32 col = it.kind == InteractableKind.ChefiaNpc
                        ? new Color32(168, 85, 247, 255)
                        : (it.kind == InteractableKind.Obstacle5S ? new Color32(245, 158, 11, 255) : new Color32(34, 211, 238, 255));
                    DrawWorldDot(_workPixels, new Vector2(it.transform.position.x, it.transform.position.z), col, 3);
                }

                // AGV & Empilhadeira
                if (_agvTransform != null)
                    DrawWorldDot(_workPixels, new Vector2(_agvTransform.position.x, _agvTransform.position.z), new Color32(251, 146, 60, 255), 4);
                if (_forkliftTransform != null)
                    DrawWorldDot(_workPixels, new Vector2(_forkliftTransform.position.x, _forkliftTransform.position.z), new Color32(250, 204, 21, 255), 4);

                // Jogador (Verde brilhante + borda branca)
                if (player != null)
                {
                    Vector2 pp = new Vector2(player.transform.position.x, player.transform.position.z);
                    DrawWorldDot(_workPixels, pp, new Color32(255, 255, 255, 255), 6);
                    DrawWorldDot(_workPixels, pp, new Color32(34, 197, 94, 255), 4);
                }
            }

            LiveTexture.SetPixels32(_workPixels);
            LiveTexture.Apply(false);
        }

        public string ExportCleanFloorPlanPng(string folderPath = null)
        {
            string team = SimlabSerializer.SanitizeFilePart(runner != null && runner.Session != null ? runner.Session.equipe : "Aprendiz_01");
            string fileName = $"Planta_2D_Limpa_{team}.png";

            var tex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false);
            // Versão clara para impressão/Mapa de Riscos no PRAXIS ERP (T01)!
            Color32[] printPixels = new Color32[TexW * TexH];
            for (int i = 0; i < _cleanFloorPixels.Length; i++)
            {
                Color32 c = _cleanFloorPixels[i];
                printPixels[i] = new Color32(
                    (byte)Mathf.Clamp(255 - (255 - c.r) / 2, 175, 248),
                    (byte)Mathf.Clamp(255 - (255 - c.g) / 2, 175, 248),
                    (byte)Mathf.Clamp(255 - (255 - c.b) / 2, 175, 248),
                    255);
            }
            DrawRectOutline(printPixels, 2, 2, TexW - 4, TexH - 4, new Color32(15, 23, 42, 255), 2);
            tex.SetPixels32(printPixels);
            tex.Apply(false);
            byte[] pngBytes = tex.EncodeToPNG();
            Destroy(tex);
#if UNITY_WEBGL && !UNITY_EDITOR
            PraxisWebBridge.DownloadBinaryFile(fileName, pngBytes, "image/png");
            return $"Downloads/{fileName}";
#else
            string dir = ResolveExportDir(folderPath);
            string file = Path.Combine(dir, fileName);
            File.WriteAllBytes(file, pngBytes);
            return file;
#endif
        }

        public byte[] CaptureSpaghettiPngBytes()
        {
            if (LiveTexture == null) return null;
            RedrawLiveMap(includeLiveActors: false);
            return LiveTexture.EncodeToPNG();
        }

        public string ExportSpaghettiPng(string folderPath = null)
        {
            RedrawLiveMap(includeLiveActors: false);
            string team = SimlabSerializer.SanitizeFilePart(runner != null && runner.Session != null ? runner.Session.equipe : "Aprendiz_01");
            string round = SimlabSerializer.SanitizeFilePart(runner != null && runner.Session != null ? runner.Session.rodadaAtual : "Antes", "Antes");
            string fileName = $"Espaguete_{team}_{round}.png";
            byte[] pngBytes = LiveTexture.EncodeToPNG();
#if UNITY_WEBGL && !UNITY_EDITOR
            PraxisWebBridge.DownloadBinaryFile(fileName, pngBytes, "image/png");
            return $"Downloads/{fileName}";
#else
            string dir = ResolveExportDir(folderPath);
            string file = Path.Combine(dir, fileName);
            File.WriteAllBytes(file, pngBytes);
            return file;
#endif
        }

        private static string ResolveExportDir(string folderPath)
        {
            if (!string.IsNullOrEmpty(folderPath))
            {
                Directory.CreateDirectory(folderPath);
                return folderPath;
            }
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string dir = Directory.Exists(desktop) ? desktop : Application.persistentDataPath;
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static Vector2Int WorldToPixel(Vector2 wp)
        {
            float nx = Mathf.InverseLerp(WorldMinX, WorldMaxX, wp.x);
            float nz = Mathf.InverseLerp(WorldMaxZ, WorldMinZ, wp.y); // Norte (-Z) no topo da imagem!
            return new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(nx * (TexW - 1)), 0, TexW - 1),
                                  Mathf.Clamp(Mathf.RoundToInt(nz * (TexH - 1)), 0, TexH - 1));
        }

        private static void FillWorldRect(Color32[] buf, float x0, float z0, float x1, float z1, Color32 col)
        {
            var a = WorldToPixel(new Vector2(x0, z0));
            var b = WorldToPixel(new Vector2(x1, z1));
            int minX = Mathf.Min(a.x, b.x), maxX = Mathf.Max(a.x, b.x);
            int minY = Mathf.Min(a.y, b.y), maxY = Mathf.Max(a.y, b.y);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    buf[y * TexW + x] = col;
        }

        private static void DrawRectOutline(Color32[] buf, int x0, int y0, int w, int h, Color32 col, int thick)
        {
            for (int t = 0; t < thick; t++)
            {
                for (int x = x0; x < x0 + w; x++)
                {
                    SetPx(buf, x, y0 + t, col);
                    SetPx(buf, x, y0 + h - 1 - t, col);
                }
                for (int y = y0; y < y0 + h; y++)
                {
                    SetPx(buf, x0 + t, y, col);
                    SetPx(buf, x0 + w - 1 - t, y, col);
                }
            }
        }

        private static void DrawWorldDot(Color32[] buf, Vector2 wp, Color32 col, int r)
        {
            var p = WorldToPixel(wp);
            int r2 = r * r;
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (dx * dx + dy * dy <= r2)
                        SetPx(buf, p.x + dx, p.y + dy, col);
        }

        private static void DrawWorldLine(Color32[] buf, Vector2 w0, Vector2 w1, Color32 col, int r)
        {
            var p0 = WorldToPixel(w0);
            var p1 = WorldToPixel(w1);
            int steps = Mathf.Max(Mathf.Abs(p1.x - p0.x), Mathf.Abs(p1.y - p0.y));
            if (steps == 0) { SetPx(buf, p0.x, p0.y, col); return; }
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(p0.x, p1.x, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(p0.y, p1.y, t));
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                        SetPx(buf, x + dx, y + dy, col);
            }
        }

        private static void SetPx(Color32[] buf, int x, int y, Color32 col)
        {
            if (x >= 0 && x < TexW && y >= 0 && y < TexH) buf[y * TexW + x] = col;
        }
    }
}
