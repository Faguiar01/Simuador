using System.Collections.Generic;
using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// SETA VERDE 3D PULSANTE DE NAVEGAÇÃO GUIADA (TODOS OS 20 ENCONTROS):
    /// - Flutua ~2,0 m à frente do aprendiz apontando suavemente na direção do próximo destino obrigatório!
    /// - Pulsa (aparece brilhando em verde esmeralda, avança suavemente apontando o caminho e desaparece em ciclo rítmico)
    ///   até o aprendiz chegar ao ponto (< 3,2 m), ocultando-se ao chegar e reaparecendo para o passo seguinte!
    /// - Cobre TODO o ciclo do expediente industrial:
    ///   Sala SENAI (Carteira) -> Recepção SST (E01) -> Armários Vestiário -> Dispenser EPIs NR-06
    ///   -> Etapas do Encontro (E01–E20) -> Devolver EPIs -> Vestir Roupa Civil -> Saída (Salvar e Sair)!
    /// </summary>
    public sealed class WaypointArrowGuide : MonoBehaviour
    {
        public static WaypointArrowGuide Instance { get; private set; }

        private SimulationRunner _runner;
        private MvpPlayerController _player;

        private GameObject _arrowRoot;
        private MeshRenderer _arrowRenderer;
        private Material _arrowMat;

        private GameObject _pillCanvasGo;
        private GameObject _pillRoot;
        private Text _txtPill;

        private bool _hasTarget;
        private Vector3 _targetPos;
        private string _targetLabel = "";
        private float _resolveTimer;
        private float _pulseTime;
        private string _lastTargetKey = "";

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            _player = GetComponent<MvpPlayerController>();
            if (_player == null) _player = FindFirstObjectByType<MvpPlayerController>();
            _runner = _player != null && _player.runner != null ? _player.runner : FindFirstObjectByType<SimulationRunner>();
            Build3DArrowMesh();
            BuildFloatingHintPill();
        }

        private void OnDestroy()
        {
            if (_arrowRoot != null) Destroy(_arrowRoot);
            if (_arrowMat != null) Destroy(_arrowMat);
            if (_pillCanvasGo != null) Destroy(_pillCanvasGo);
            if (Instance == this) Instance = null;
        }

        private void Build3DArrowMesh()
        {
            _arrowRoot = new GameObject("Praxis_WaypointArrow3D_Green");
            var mf = _arrowRoot.AddComponent<MeshFilter>();
            _arrowRenderer = _arrowRoot.AddComponent<MeshRenderer>();
            _arrowRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _arrowRenderer.receiveShadows = false;

            // Seta 3D elegante (haste + ponta triangular chanfrada apontando em +Z local!)
            mf.sharedMesh = BuildExtrudedArrowMesh();

            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            if (sh == null) sh = Shader.Find("Standard");
            _arrowMat = new Material(sh);
            // Habilita transparência suave em URP Unlit para efeito aparecer/sumir contínuo!
            if (_arrowMat.HasProperty("_Surface")) _arrowMat.SetFloat("_Surface", 1f);
            if (_arrowMat.HasProperty("_Blend")) _arrowMat.SetFloat("_Blend", 0f);
            if (_arrowMat.HasProperty("_SrcBlend")) _arrowMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (_arrowMat.HasProperty("_DstBlend")) _arrowMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (_arrowMat.HasProperty("_ZWrite")) _arrowMat.SetInt("_ZWrite", 0);
            _arrowMat.renderQueue = (int)RenderQueue.Transparent + 10;
            SetArrowAlpha(0.9f);
            _arrowRenderer.sharedMaterial = _arrowMat;
            _arrowRoot.SetActive(false);
        }

        private static Mesh BuildExtrudedArrowMesh()
        {
            // Polígono 2D de seta apontando para +Z (comprimento total ~1,05 m, largura ponta 0,56 m)
            Vector2[] poly =
            {
                new Vector2(-0.11f, -0.45f), // base trás esq
                new Vector2( 0.11f, -0.45f), // base trás dir
                new Vector2( 0.11f,  0.08f), // pescoço dir
                new Vector2( 0.30f,  0.08f), // asa dir
                new Vector2( 0.00f,  0.58f), // ponta (+Z)
                new Vector2(-0.30f,  0.08f), // asa esq
                new Vector2(-0.11f,  0.08f)  // pescoço esq
            };

            float halfH = 0.065f;
            int n = poly.Length;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Topo (y = +halfH) e Fundo (y = -halfH)
            for (int i = 0; i < n; i++) verts.Add(new Vector3(poly[i].x,  halfH, poly[i].y));
            for (int i = 0; i < n; i++) verts.Add(new Vector3(poly[i].x, -halfH, poly[i].y));

            // Triangulação limpa da seta: haste (0,1,2,6) + cabeça triangular (3,4,5)
            // Topo (+Y normal -> sentido horário visto de cima em Unity)
            AddTri(tris, 0, 6, 2); AddTri(tris, 0, 2, 1);
            AddTri(tris, 5, 4, 3);
            // Fundo (-Y normal)
            AddTri(tris, n + 0, n + 2, n + 6); AddTri(tris, n + 0, n + 1, n + 2);
            AddTri(tris, n + 5, n + 3, n + 4);

            // Paredes laterais
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                int t0 = i, t1 = j, b0 = n + i, b1 = n + j;
                AddTri(tris, t0, t1, b1);
                AddTri(tris, t0, b1, b0);
            }

            var mesh = new Mesh { name = "Praxis_WaypointArrow3D_Mesh" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddTri(List<int> list, int a, int b, int c)
        {
            list.Add(a); list.Add(b); list.Add(c);
        }

        private void BuildFloatingHintPill()
        {
            _pillCanvasGo = new GameObject("PraxisVirtual_WaypointHint_Canvas");
            var cv = _pillCanvasGo.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.pixelPerfect = true;
            cv.sortingOrder = 55;
            var sc = _pillCanvasGo.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f);
            sc.matchWidthOrHeight = 0.5f;

            _pillRoot = PraxisUiKit.MakeRoundedPanel("WaypointPill", _pillCanvasGo.transform, new Color(0.03f, 0.22f, 0.16f, 0.90f), useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(_pillRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(560f, 34f));
            PraxisUiKit.AddBorderOutline(_pillRoot.transform, new Color(0.10f, 0.90f, 0.54f, 0.85f));
            _txtPill = PraxisUiKit.MakeText("TxtWaypoint", _pillRoot.transform, "", 14, FontStyle.Bold, new Color(0.84f, 1f, 0.92f), TextAnchor.MiddleCenter);
            _pillRoot.SetActive(false);
        }

        private void SetArrowAlpha(float alpha)
        {
            if (_arrowMat == null) return;
            Color c = new Color(0.08f, 0.95f, 0.50f, Mathf.Clamp01(alpha));
            if (_arrowMat.HasProperty("_BaseColor")) _arrowMat.SetColor("_BaseColor", c);
            if (_arrowMat.HasProperty("_Color")) _arrowMat.SetColor("_Color", c);
        }

        private void LateUpdate()
        {
            if (_player == null) _player = FindFirstObjectByType<MvpPlayerController>();
            if (_runner == null) _runner = FindFirstObjectByType<SimulationRunner>();
            if (_player == null || _runner == null || _runner.Session == null || !_runner.SessionConfiguredByUser)
            {
                SetVisible(false);
                return;
            }

            // Oculta seta quando modal/login aberto, sentado na carteira ou dirigindo veículo
            bool blocked = MvpIndustrialHud.IsUiBlockingMovement
                || MissionStationModal.IsAnyOpen
                || MaintenancePcmModal.IsAnyOpen
                || InstrumentationLabModal.IsAnyOpen
                || InjectionMachineModal.IsAnyOpen
                || ProductionStationsModal.IsAnyOpen
                || SittableSeat.ActiveSeat != null
                || ForkliftDrivable.ActiveDriver != null
                || GolfCartDrivable.ActiveDriver != null;

            if (blocked)
            {
                SetVisible(false);
                return;
            }

            _resolveTimer -= Time.unscaledDeltaTime;
            if (_resolveTimer <= 0f)
            {
                _resolveTimer = 0.40f;
                ResolveCurrentTarget();
            }

            if (!_hasTarget)
            {
                SetVisible(false);
                return;
            }

            Vector3 pPos = _player.transform.position;
            Vector3 toTarget = _targetPos - pPos;
            Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
            float dist = flat.magnitude;

            // Chegou ao destino (< 3,0 m): apaga seta e deixa o aprendiz interagir tranquilo!
            if (dist < 3.0f)
            {
                SetVisible(false);
                return;
            }

            Vector3 dir = flat / Mathf.Max(0.001f, dist);

            // Ciclo suave "aparece e some várias vezes até chegar":
            // 2.65s de ciclo: ~1.85s visível deslizando à frente apontando o caminho + ~0.80s oculta!
            _pulseTime += Time.unscaledDeltaTime;
            const float cycle = 2.65f;
            float phase = _pulseTime % cycle;
            float alpha;
            float forwardDrift;
            if (phase < 0.28f)
            {
                alpha = phase / 0.28f;
                forwardDrift = Mathf.Lerp(-0.18f, 0.0f, alpha);
            }
            else if (phase < 1.55f)
            {
                float mid = (phase - 0.28f) / 1.27f;
                alpha = 0.88f + 0.12f * Mathf.Sin(mid * Mathf.PI * 2f);
                forwardDrift = Mathf.Lerp(0.0f, 0.36f, mid);
            }
            else if (phase < 1.90f)
            {
                float outT = (phase - 1.55f) / 0.35f;
                alpha = 1f - outT;
                forwardDrift = Mathf.Lerp(0.36f, 0.50f, outT);
            }
            else
            {
                alpha = 0f;
                forwardDrift = 0f;
            }

            // Posiciona a seta 3D à frente do avatar na direção do destino (nunca tampa a câmera!)
            float baseAhead = _player.firstPersonMode ? 2.55f : 2.10f;
            Vector3 arrowPos = pPos + dir * (baseAhead + forwardDrift);
            arrowPos.y = pPos.y + (_player.firstPersonMode ? 1.28f : 1.58f) + Mathf.Sin(_pulseTime * 3.5f) * 0.06f;

            if (_arrowRoot != null)
            {
                bool showMesh = alpha > 0.03f;
                if (_arrowRoot.activeSelf != showMesh) _arrowRoot.SetActive(showMesh);
                if (showMesh)
                {
                    _arrowRoot.transform.position = arrowPos;
                    _arrowRoot.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                    float sc = Mathf.Lerp(0.85f, 1.05f, alpha);
                    _arrowRoot.transform.localScale = new Vector3(sc, sc, sc);
                    SetArrowAlpha(alpha * 0.92f);
                }
            }

            if (_pillRoot != null && _txtPill != null)
            {
                if (!_pillRoot.activeSelf) _pillRoot.SetActive(true);
                _txtPill.text = $">> Siga a seta verde: {_targetLabel} ({dist:0} m)";
            }
        }

        private void SetVisible(bool show)
        {
            if (_arrowRoot != null && _arrowRoot.activeSelf != show) _arrowRoot.SetActive(show);
            if (_pillRoot != null && _pillRoot.activeSelf != show) _pillRoot.SetActive(show);
        }

        private void ResolveCurrentTarget()
        {
            var s = _runner.Session;
            string cen = s.cenarioAtivo ?? "B1_DIAG";
            string nextKey = "";
            Vector3 pos = Vector3.zero;
            string lbl = "";
            bool found = false;

            bool quizDone    = SectorEpiCatalog.HasSpecificEpi(s, TrainingBriefingModal.KeySenaiQuizPassed);
            bool sstDone     = SectorEpiCatalog.HasSpecificEpi(s, SectorEpiCatalog.KeySstBriefingDone);
            bool epiReturned = SectorEpiCatalog.HasSpecificEpi(s, SectorEpiCatalog.KeyEpiDevolvidoTurno);
            bool epiActive   = s.epiEquipado && !epiReturned;
            bool uniformOn   = SectorEpiCatalog.HasSpecificEpi(s, SectorEpiCatalog.KeyUniformeVestido) || epiActive;
            bool shiftExited = s.missoesBlocos != null && s.missoesBlocos.TryGetValue("TURNO_ENCERRADO_SAIDA", out var se) && se is bool seb && seb;

            if (shiftExited)
            {
                _hasTarget = false;
                return;
            }

            // PASSO 1 (TODOS OS 20 ENCONTROS): Assistir Aula + 5 Questões na Sala de Aula SENAI!
            if (!quizDone)
            {
                nextKey = "STEP_SENAI_CLASS";
                found = true;
                pos = new Vector3(-4.80f, 0.9f, -11.25f);
                lbl = "Sala de Aula SENAI (Sente na carteira [E] -> Telão 4K + 5 Questões)";
            }
            // PASSO 2 (ENC 01): Conversar com Eng. Fernanda na Recepção SST
            else if (cen == "B1_DIAG" && !sstDone)
            {
                nextKey = "STEP_SST_FERNANDA";
                found = FindInteractableById("NPC_Fernanda", out pos) || true;
                if (pos == Vector3.zero) pos = new Vector3(-15.5f, 1.0f, -10.5f);
                lbl = "Recepção SST · Eng. Fernanda [E]";
            }
            // PASSO 3 (INÍCIO DO TURNO): Vestir uniforme no Armário + Retirar EPIs no Dispenser!
            else if (!s.epiEquipado)
            {
                if (!uniformOn && FindInteractableByKind(InteractableKind.LockerUniformChange, out pos))
                {
                    nextKey = "STEP_LOCKER_IN";
                    found = true;
                    lbl = "Vestiário · Armários (Vestir Uniforme [E])";
                }
                else if (FindInteractableByKind(InteractableKind.VestiarioNr06, out pos))
                {
                    nextKey = "STEP_EPI_DISPENSER_IN";
                    found = true;
                    lbl = "Máquina Dispenser de EPIs NR-06 [E]";
                }
            }
            // PASSO 4 (TURNO EM ANDAMENTO COM EPI ATIVO): Missão do Encontro atual!
            else if (epiActive)
            {
                found = ResolveEncounterMissionTarget(s, cen, out nextKey, out pos, out lbl);

                // Se concluiu as missões principais do encontro, guia o aluno para o FIM DE TURNO (Devolver EPIs)!
                if (!found)
                {
                    if (FindInteractableByKind(InteractableKind.VestiarioNr06, out pos))
                    {
                        nextKey = "STEP_EPI_RETURN";
                        found = true;
                        lbl = "Fim de Turno (1/3): Devolver EPIs no Dispenser NR-06 [E]";
                    }
                }
            }
            // PASSO 5 (FIM DE TURNO — EPIs JÁ DEVOLVIDOS): Trocar uniforme por roupa civil -> Sair da Fábrica!
            else if (epiReturned)
            {
                if (uniformOn && FindInteractableByKind(InteractableKind.LockerUniformChange, out pos))
                {
                    nextKey = "STEP_LOCKER_OUT";
                    found = true;
                    lbl = "Fim de Turno (2/3): Armários do Vestiário (Vestir Roupa Civil [E])";
                }
                else if (FindInteractableByKind(InteractableKind.FactoryExitDoor, out pos))
                {
                    nextKey = "STEP_EXIT_SAVE";
                    found = true;
                    lbl = "Fim de Turno (3/3): Porta de Saída da Fábrica [E] (Salvar e Sair)";
                }
                else
                {
                    nextKey = "STEP_EXIT_EXT";
                    found = true;
                    pos = new Vector3(-12.35f, 0.5f, -21.5f);
                    lbl = "Fim de Turno (3/3): Saída Principal -> Salvar e Sair";
                }
            }

            if (nextKey != _lastTargetKey)
            {
                _lastTargetKey = nextKey;
                _pulseTime = 0f; // Reaparece imediatamente ao trocar para o próximo alvo!
            }

            _hasTarget = found;
            _targetPos = pos;
            _targetLabel = lbl;
        }

        private bool ResolveEncounterMissionTarget(SimSessionState s, string cen, out string key, out Vector3 pos, out string lbl)
        {
            key = ""; pos = Vector3.zero; lbl = "";

            if (cen == "B1_5S")
            {
                // Próximo ponto 5S ainda não auditado (dos 8!)
                MvpInteractable best = null;
                float bestDist = float.MaxValue;
                Vector3 p = _player.transform.position;
                for (int i = 0; i < MvpInteractable.All.Count; i++)
                {
                    var it = MvpInteractable.All[i];
                    if (it == null || !it.gameObject.activeInHierarchy || it.kind != InteractableKind.Obstacle5S) continue;
                    bool done = s.obstaculosInspecionados != null && s.obstaculosInspecionados.TryGetValue(it.itemId, out bool v) && v;
                    if (done) continue;
                    float d = Vector3.Distance(p, it.transform.position);
                    if (d < bestDist) { bestDist = d; best = it; }
                }
                if (best != null)
                {
                    key = "E02_" + best.itemId;
                    pos = best.transform.position;
                    lbl = $"Ponto 5S: {best.displayLabel}";
                    return true;
                }
                return false;
            }

            if (cen == "B1_ANTES")
            {
                int step = DiagnosticStopModal.GetCurrentStepNumber(s);
                if (step >= 1 && step <= 8)
                {
                    string[] ids =
                    {
                        "E03_Step_1_DocasG2", "E03_Step_2_BaiaWms", "E03_Step_3_Almox", "E03_Step_4_Pcp",
                        "E03_Step_5_Fase1Inj", "E03_Step_6_Manutencao", "E03_Step_7_Qualidade", "E03_Step_8_ExpedicaoG2"
                    };
                    string[] names =
                    {
                        "Etapa 1/8 · Docas de Recebimento (Galpão 2)",
                        "Etapa 2/8 · Baia de Controle WMS (Galpão 2)",
                        "Etapa 3/8 · Almoxarifado MRO (Galpão 1)",
                        "Etapa 4/8 · Sala PCP (Mezanino 2º Andar)",
                        "Etapa 5/8 · Fase 1 Injetora PA66",
                        "Etapa 6/8 · Oficina de Manutenção (Oeste)",
                        "Etapa 7/8 · Sala de Qualidade (Norte)",
                        "Etapa 8/8 · Expedição Final (Galpão 2)"
                    };
                    if (FindInteractableById(ids[step - 1], out pos))
                    {
                        key = ids[step - 1];
                        lbl = names[step - 1];
                        return true;
                    }
                }
                return false;
            }

            if (cen == "B1_DEPOIS")
            {
                int step = DiagnosticStopModal.GetCurrentE04StepNumber(s);
                if (step >= 1 && step <= 4)
                {
                    string[] anchorIds = { "E03_Step_5_Fase1Inj", "E03_Step_8_ExpedicaoG2", "E03_Step_6_Manutencao", "E03_Step_7_Qualidade" };
                    string[] names =
                    {
                        "Melhoria 1/4 (Pareto) · Fase 1 Injetora (150s -> 45s)",
                        "Melhoria 2/4 (Pareto) · Expedição Galpão 2 (60s -> 15s)",
                        "Melhoria 3/4 (Pareto) · Manutenção / Gargalo (45s -> 15s)",
                        "Melhoria 4/4 (Pareto) · Sala de Qualidade (30s -> 10s)"
                    };
                    if (FindInteractableById(anchorIds[step - 1], out pos))
                    {
                        key = "E04_" + step;
                        lbl = names[step - 1];
                        return true;
                    }
                }
                return false;
            }

            if (cen == "B2_CONF" && !IsMissionDone(s, "B2_CONF_OP") && FindInteractableByKind(InteractableKind.B2Conferencia, out pos))
            { key = "B2_CONF"; lbl = "Sala de Qualidade · Conferência 6 Lotes PV-400 [E]"; return true; }

            if (cen == "B2_POKAYOKE" && !IsMissionDone(s, "B2_POKAYOKE") && FindInteractableByKind(InteractableKind.B2PokaYoke, out pos))
            { key = "B2_POKA"; lbl = "Sala de Qualidade · Bancada Poka-Yoke [E]"; return true; }

            if (cen == "B3_ERGO" && !IsMissionDone(s, "B3_ERGO") && FindInteractableByKind(InteractableKind.B3Ergonomia, out pos))
            { key = "B3_ERGO"; lbl = "Fase 2 · Estação Ergonômica NR-17 [E]"; return true; }

            if (cen == "S5A_LOTO" && !IsMissionDone(s, "B5_LOTO") && FindInteractableByKind(InteractableKind.B5Loto, out pos))
            { key = "S5A_LOTO"; lbl = "Subestação Externa 380V (Porta Oeste) · Bloqueio LOTO [E]"; return true; }

            if (cen == "B4_KANBAN" && !IsMissionDone(s, "B4_KANBAN") && FindInteractableByKind(InteractableKind.B4Kanban, out pos))
            { key = "B4_KANBAN"; lbl = "Galpão 2 · Estação Kanban / FIFO / Milk Run [E]"; return true; }

            if (cen == "B4_SMED" && !IsMissionDone(s, "B4_MILKRUN_SMED") && FindInteractableByKind(InteractableKind.B4Smed, out pos))
            { key = "B4_SMED"; lbl = "Fase 1 · Injetora PA66 / Troca Rápida SMED [E]"; return true; }

            if (cen == "B4_RESIDUOS" && !IsMissionDone(s, "B4_RESIDUOS") && FindInteractableByKind(InteractableKind.B4Conama, out pos))
            { key = "B4_CONAMA"; lbl = "Galpão 2 · Central Ambiental CONAMA 275 [E]"; return true; }

            if (cen == "B5_SMART40" && !IsMissionDone(s, "B5_SMART40") && FindInteractableByKind(InteractableKind.B5Smart40Terminal, out pos))
            { key = "B5_SMART40"; lbl = "CCO / Lab. Smart 4.0 · Terminal CLP & PDCA [E]"; return true; }

            if (cen == "B5_CRISE" && !IsMissionDone(s, "B5_CRISE"))
            {
                if (!IsMissionDone(s, "B5_LOTO") && FindInteractableByKind(InteractableKind.B5Loto, out pos))
                { key = "CRISE_LOTO"; lbl = "CRISE · Subestação 380V (LOTO NR-10) [E]"; return true; }
                if (!IsMissionDone(s, "B5_SMART40") && FindInteractableByKind(InteractableKind.B5Smart40Terminal, out pos))
                { key = "CRISE_SMART"; lbl = "CRISE · Lab. Smart 4.0 / CCO [E]"; return true; }
                if (!IsMissionDone(s, "B4_KANBAN") && FindInteractableByKind(InteractableKind.B4Kanban, out pos))
                { key = "CRISE_KAN"; lbl = "CRISE · Galpão 2 Kanban (NR-11) [E]"; return true; }
            }

            if (cen == "B5_AUDIT")
            {
                if (!IsMissionDone(s, "B2_CONF_OP") && FindInteractableByKind(InteractableKind.B2Conferencia, out pos)) { key = "AU_CONF"; lbl = "Auditoria C2 · Conferência PV-400 [E]"; return true; }
                if (!IsMissionDone(s, "B2_POKAYOKE") && FindInteractableByKind(InteractableKind.B2PokaYoke, out pos)) { key = "AU_POKA"; lbl = "Auditoria C2 · Poka-Yoke [E]"; return true; }
                if (!IsMissionDone(s, "B3_ERGO") && FindInteractableByKind(InteractableKind.B3Ergonomia, out pos)) { key = "AU_ERGO"; lbl = "Auditoria C1 · Ergonomia NR-17 [E]"; return true; }
                if (!IsMissionDone(s, "B5_LOTO") && FindInteractableByKind(InteractableKind.B5Loto, out pos)) { key = "AU_LOTO"; lbl = "Auditoria C1 · LOTO Subestação 380V [E]"; return true; }
                if (!IsMissionDone(s, "B4_KANBAN") && FindInteractableByKind(InteractableKind.B4Kanban, out pos)) { key = "AU_KAN"; lbl = "Auditoria C3 · Kanban Galpão 2 [E]"; return true; }
                if (!IsMissionDone(s, "B4_MILKRUN_SMED") && FindInteractableByKind(InteractableKind.B4Smed, out pos)) { key = "AU_SMED"; lbl = "Auditoria C3 · SMED Injetora [E]"; return true; }
                if (!IsMissionDone(s, "B4_RESIDUOS") && FindInteractableByKind(InteractableKind.B4Conama, out pos)) { key = "AU_CON"; lbl = "Auditoria C4 · Central CONAMA [E]"; return true; }
                if (!IsMissionDone(s, "B5_SMART40") && FindInteractableByKind(InteractableKind.B5Smart40Terminal, out pos)) { key = "AU_SM40"; lbl = "Auditoria C5 · Lab. Smart 4.0 [E]"; return true; }
                if (!IsMissionDone(s, "B5_AUDIT") && FindInteractableByKind(InteractableKind.B5Auditoria, out pos)) { key = "AU_FIN"; lbl = "Auditoria C6 · Estação Final CCO [E]"; return true; }
                return false;
            }

            // Encontros exploratórios / entrevistas (E01, E06, E07, E14, E18, E19, E20):
            // guia até o ponto de referência principal enquanto o aluno ainda não percorreu a planta (< 45 m)
            if (s.distanciaAntesM + s.distanciaDepoisM < 45.0)
            {
                if (cen == "B1_DIAG") { key = "E01_TOUR"; pos = new Vector3(0f, 1.0f, 2.0f); lbl = "Chão de Fábrica · Percorra os Galpões 1 e 2 mapeando riscos"; return true; }
                if (cen == "B2_INSP" || cen == "B2_CSI") { key = "E06_QUAL"; pos = new Vector3(6.8f, 1.0f, -9.5f); lbl = "Sala de Qualidade (Helena) & Fase 2"; return true; }
                if (cen == "B4_FECHAMENTO" || cen == "B5_SABATINA") { key = "E14_MEZ"; pos = new Vector3(-31.5f, 3.8f, -12.0f); lbl = "Mezanino 2º Andar (PCP · Financeiro · Marketing)"; return true; }
                if (cen == "B5_HACKATHON" || cen == "B5_BANCA") { key = "E18_CCO"; pos = new Vector3(17.5f, 1.0f, -9.0f); lbl = "CCO 4.0 & Chão de Fábrica (Evidências do Projeto)"; return true; }
            }

            return false;
        }

        private static bool IsMissionDone(SimSessionState s, string missionKey)
        {
            return s.missoesBlocos != null && s.missoesBlocos.TryGetValue(missionKey, out var v) && v is bool b && b;
        }

        private static bool FindInteractableByKind(InteractableKind kind, out Vector3 pos)
        {
            for (int i = 0; i < MvpInteractable.All.Count; i++)
            {
                var it = MvpInteractable.All[i];
                if (it != null && it.gameObject.activeInHierarchy && it.kind == kind)
                {
                    pos = it.transform.position;
                    return true;
                }
            }
            pos = Vector3.zero;
            return false;
        }

        private static bool FindInteractableById(string itemId, out Vector3 pos)
        {
            for (int i = 0; i < MvpInteractable.All.Count; i++)
            {
                var it = MvpInteractable.All[i];
                if (it != null && it.itemId == itemId)
                {
                    pos = it.transform.position;
                    return true;
                }
            }
            pos = Vector3.zero;
            return false;
        }
    }
}
