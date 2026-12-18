using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador 3D operacional completo da Fase 1 · Injetora Termoplástica PA66 (Linha A):
    /// - Ligar / Desligar máquina (com trava real de segurança NR-12 se a porta amarela estiver aberta ou PCM ativa)
    /// - Programação de produção: molde alvo (PV-400 A / B / C), meta do lote, tempo de ciclo e temperatura do barril
    /// - Abertura / fechamento animado da Porta Amarela NR-12 (compartimento de troca de molde)
    /// - Talha Monovia aérea 3D controlada manualmente (◄ ► ▲ ▼ + Engatar/Soltar) OU por Troca Assistida SMED
    /// - Geração de peças reais PA66 na cor/formato do molde instalado percorrendo a esteira Linha A até o Operador Coletor no Buffer 1!
    /// </summary>
    public sealed class InjectionMoldingController : MonoBehaviour
    {
        public static InjectionMoldingController Instance { get; private set; }

        public static readonly string[] MoldNames =
        {
            "PV-400 A · Carcaça 24V (Azul/Grafite)",
            "PV-400 B · Bucha PA66 12mm (Creme)",
            "PV-400 C · Tampa Estanque IP65 (Verde)"
        };

        public static readonly Color[] MoldPartColors =
        {
            new Color(0.18f, 0.44f, 0.78f, 1f),
            new Color(0.88f, 0.84f, 0.72f, 1f),
            new Color(0.16f, 0.62f, 0.42f, 1f)
        };

        [Header("Referências 3D da Injetora")]
        public Transform safetyDoorPivot;
        public float doorClosedLocalX = 0f;
        public float doorOpenLocalX = -1.38f;
        public Transform movingPlaten;
        public float platenOpenLocalX = -0.62f;
        public float platenClosedLocalX = -0.34f;
        public Renderer andonGreenLens;
        public Renderer andonAmberLens;
        public Renderer andonRedLens;
        public Text ihmBodyText;

        [Header("Referências 3D da Talha Monovia de Moldes (SMED)")]
        public Transform hoistTrolley;
        public Transform hoistChain;
        public Transform hoistHook;
        public Transform hoistAnchorParent; // Parent (normalmente a própria Injetora)
        public float trolleyMinLocalZ = 0.0f;   // Sobre o compartimento do molde dentro da injetora
        public float trolleyMaxLocalZ = 2.25f;  // Sobre a mesa lateral SMED
        public float trolleyMinLocalX = -1.15f; // Slot 0 na mesa SMED
        public float trolleyMaxLocalX =  0.75f; // Slot 2 na mesa SMED
        public float hookMinLocalY = 1.62f;     // Altura para engatar o olhal do molde
        public float hookMaxLocalY = 2.75f;     // Altura elevada p/ transportar por cima da carenagem
        public float beamLocalY = 3.45f;

        [Header("Moldes 3D & Posições")]
        public Transform[] moldObjects;        // 3 moldes 3D (0=A, 1=B, 2=C)
        public Vector3 machineMoldLocalPos = new Vector3(-0.22f, 1.38f, 0.0f);
        public Vector3[] tableSlotLocalPos =
        {
            new Vector3(-1.05f, 0.90f, 2.25f),
            new Vector3(-0.22f, 0.90f, 2.25f),
            new Vector3( 0.61f, 0.90f, 2.25f)
        };

        [Header("Fluxo de Peças na Esteira Linha A -> Buffer FIFO 1 (Roletes Gravitacionais)")]
        public Vector3 beltStartWorld = new Vector3(-18.25f, 1.03f, 3.80f);
        public Vector3 beltEndWorld   = new Vector3(-10.04f, 1.03f, 3.80f);
        public float beltPartSpeed = 1.45f;
        public InjectionLineCollectorNpc collectorNpc;

        // Estado operacional
        public bool isRunning = true;
        public bool isDoorOpen;
        public int installedMoldIndex = 0; // -1 se nenhum molde instalado!
        public int programmedMoldIndex = 0;
        public int batchTarget = 20;
        public int producedCount;
        public float cycleTimeSec = 5.0f;
        public int barrelTempC = 265;
        public string statusMessage = "Em ciclo automático · Produzindo PA66";

        // Estado da Talha
        public int carriedMoldIndex = -1;
        private Vector3 _trolleyPos; // x = localX, z = localZ
        private float _hookLocalY = 2.65f;
        private bool _autoSwapActive;
        private int _autoSwapTargetMold = -1;
        private int _autoSwapStep;
        private float _autoSwapTimer;

        // Estado do ciclo de injeção & peças na esteira
        private float _cycleTimer;
        private float _doorSlideT;
        private Material[] _partMaterials;

        private sealed class ActiveBeltPart
        {
            public GameObject Go;
            public int MoldIdx;
            public float Progress; // 0..1
            public bool WaitingAtExit;
        }
        private readonly List<ActiveBeltPart> _activeParts = new List<ActiveBeltPart>(8);

        public bool IsEffectivelyRunning =>
            isRunning && !isDoorOpen && installedMoldIndex >= 0 &&
            !MaintenancePcmModal.IsLineStoppedForMaintenance("Linha_A");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            _trolleyPos = new Vector3(machineMoldLocalPos.x, 0f, trolleyMinLocalZ);
            _hookLocalY = hookMaxLocalY;

            // Cria materiais limpos para os 3 tipos de peças injetadas PA66
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            _partMaterials = new Material[3];
            for (int i = 0; i < 3; i++)
            {
                var mat = new Material(lit);
                mat.SetColor("_BaseColor", MoldPartColors[i]);
                mat.SetFloat("_Metallic", 0.08f);
                mat.SetFloat("_Smoothness", 0.42f);
                _partMaterials[i] = mat;
            }
        }

        private void Start()
        {
            if (collectorNpc == null) collectorNpc = FindFirstObjectByType<InjectionLineCollectorNpc>();
            SyncInitialMoldPlacements();
            ApplyHoistVisuals();
            UpdateAndonAndIhm();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void SyncInitialMoldPlacements()
        {
            if (moldObjects == null) return;
            for (int i = 0; i < moldObjects.Length; i++)
            {
                if (moldObjects[i] == null) continue;
                moldObjects[i].localPosition = (i == installedMoldIndex)
                    ? machineMoldLocalPos
                    : tableSlotLocalPos[Mathf.Clamp(i, 0, tableSlotLocalPos.Length - 1)];
            }
        }

        public bool TrySetRunning(bool run, out string feedback)
        {
            if (run)
            {
                if (MaintenancePcmModal.IsLineStoppedForMaintenance("Linha_A"))
                {
                    feedback = "BLOQUEADO PCM/LOTO: Linha A em manutenção ativa! Libere a Ordem de Serviço antes de religar.";
                    IndustrialAudioEngine.PlayChime(false);
                    return false;
                }
                if (isDoorOpen)
                {
                    feedback = "BLOQUEIO NR-12: Feche a porta amarela de proteção antes de ligar a Injetora PA66!";
                    IndustrialAudioEngine.PlayChime(false);
                    return false;
                }
                if (installedMoldIndex < 0)
                {
                    feedback = "SEM MOLDE: Instale um molde (PV-400 A/B/C) usando a Talha SMED antes de ligar a máquina!";
                    IndustrialAudioEngine.PlayChime(false);
                    return false;
                }
                if (carriedMoldIndex >= 0)
                {
                    feedback = "TALHA EM USO: Solte o molde que está pendurado no gancho da talha antes de ligar!";
                    IndustrialAudioEngine.PlayChime(false);
                    return false;
                }
                if (producedCount >= batchTarget)
                {
                    producedCount = 0; // Reinicia novo lote automaticamente ao religar após concluir o anterior
                }
                isRunning = true;
                _autoSwapActive = false;
                statusMessage = $"Em ciclo automático · Molde {ShortMoldCode(installedMoldIndex)}";
                feedback = $"✔ Injetora PA66 LIGADA! Produzindo {ShortMoldCode(installedMoldIndex)} (Lote 0/{batchTarget}).";
                IndustrialAudioEngine.PlayChime(true);
                return true;
            }
            else
            {
                isRunning = false;
                statusMessage = "Máquina DESLIGADA (Standby / Setup SMED)";
                feedback = "Injetora PA66 DESLIGADA com segurança. Você já pode abrir a porta NR-12 para troca de molde!";
                IndustrialAudioEngine.PlayUiClick();
                return true;
            }
        }

        public bool TrySetDoorOpen(bool open, out string feedback)
        {
            if (open && isRunning)
            {
                feedback = "BLOQUEIO NR-12: Desligue a Injetora PA66 antes de abrir o compartimento do molde!";
                IndustrialAudioEngine.PlayChime(false);
                return false;
            }
            if (!open && _autoSwapActive)
            {
                feedback = "Aguarde a Talha concluir a troca do molde antes de fechar a porta!";
                IndustrialAudioEngine.PlayChime(false);
                return false;
            }
            if (!open && _trolleyPos.z < 0.75f && _hookLocalY < 2.25f)
            {
                feedback = "SUBA A TALHA: Eleve o gancho acima do compartimento (▲) antes de fechar a porta NR-12!";
                IndustrialAudioEngine.PlayChime(false);
                return false;
            }
            isDoorOpen = open;
            statusMessage = open ? "Porta NR-12 ABERTA · Pronto para troca de molde" : "Porta NR-12 FECHADA · Pronta p/ ligar";
            feedback = open
                ? "Porta amarela NR-12 ABERTA! Use a aba 'Talha SMED' para movimentar o gancho e trocar o molde."
                : "Porta amarela NR-12 FECHADA e travada. Máquina pronta para ligar!";
            IndustrialAudioEngine.PlayUiClick();
            return true;
        }

        public void SetProductionProgram(int moldIdx, int target, float cycleSec, int tempC)
        {
            programmedMoldIndex = Mathf.Clamp(moldIdx, 0, 2);
            batchTarget = Mathf.Clamp(target, 5, 100);
            cycleTimeSec = Mathf.Clamp(cycleSec, 3.0f, 10.0f);
            barrelTempC = Mathf.Clamp(tempC, 240, 290);
            if (producedCount >= batchTarget) producedCount = 0;
            IndustrialAudioEngine.PlayUiClick();
        }

        public Vector3 CurrentTrolleyLocalPos => _trolleyPos;
        public float CurrentHookLocalY => _hookLocalY;

        // --- CONTROLES MANUAIS DA TALHA ---
        public bool ManualMoveTrolley(float deltaX, float deltaZ, out string feedback)
        {
            feedback = null;
            _autoSwapActive = false;

            // Se estiver dentro da máquina com o gancho baixo, não deixa raspar lateralmente
            if (_hookLocalY < 2.28f && _trolleyPos.z < 0.85f && (Mathf.Abs(deltaZ) > 0.0001f || Mathf.Abs(deltaX) > 0.0001f))
            {
                feedback = "SUBA O GANCHO (▲) antes de puxar a talha para fora do compartimento da injetora!";
                statusMessage = feedback;
                return false;
            }

            if (Mathf.Abs(deltaX) > 0.0001f && _trolleyPos.z < 0.70f)
            {
                feedback = "Sobre a Injetora o eixo X é centralizado. Clique em '⬇ IR P/ MESA SMED' para mover entre os slots (◄ ►)!";
                statusMessage = feedback;
                return false;
            }

            float prevX = _trolleyPos.x;
            float prevZ = _trolleyPos.z;
            _trolleyPos.x = Mathf.Clamp(_trolleyPos.x + deltaX, trolleyMinLocalX, trolleyMaxLocalX);
            _trolleyPos.z = Mathf.Clamp(_trolleyPos.z + deltaZ, trolleyMinLocalZ, trolleyMaxLocalZ);

            // Ao retornar sobre a máquina (em Z), alinha suavemente com o centro do compartimento
            if (deltaZ < -0.0001f && _trolleyPos.z < 0.70f)
                _trolleyPos.x = Mathf.MoveTowards(_trolleyPos.x, machineMoldLocalPos.x, Mathf.Abs(deltaZ) * 1.4f + 0.08f);

            ApplyHoistVisuals();

            bool moved = Mathf.Abs(_trolleyPos.x - prevX) > 0.0005f || Mathf.Abs(_trolleyPos.z - prevZ) > 0.0005f;
            if (!moved)
            {
                if (deltaZ < 0f && _trolleyPos.z <= trolleyMinLocalZ + 0.01f)
                    feedback = "Talha já está posicionada sobre o compartimento da Injetora!";
                else if (deltaZ > 0f && _trolleyPos.z >= trolleyMaxLocalZ - 0.01f)
                    feedback = "Talha já chegou sobre a Mesa SMED! Use ◄ ► para escolher o slot e ▼ para descer.";
                else if (deltaX < 0f)
                    feedback = "Talha no limite esquerdo (Slot PV-400 A).";
                else if (deltaX > 0f)
                    feedback = "Talha no limite direito (Slot PV-400 C).";
                return false;
            }

            string zone = _trolleyPos.z < 0.75f ? "Injetora" : (_trolleyPos.z > 1.65f ? "Mesa SMED" : "Trilho Monovia");
            statusMessage = $"Talha Manual: {zone} (X={_trolleyPos.x:0.00}m, Z={_trolleyPos.z:0.00}m)";
            return true;
        }

        public void ManualMoveTrolley(float deltaX, float deltaZ)
        {
            ManualMoveTrolley(deltaX, deltaZ, out _);
        }

        public bool ManualMoveHook(float deltaY, out string feedback)
        {
            feedback = null;
            _autoSwapActive = false;
            if (deltaY < 0f && _trolleyPos.z < 0.85f && !isDoorOpen)
            {
                feedback = "BLOQUEIO NR-12: Clique em 'ABRIR / FECHAR PORTA NR-12' antes de descer a talha na injetora!";
                statusMessage = feedback;
                return false;
            }
            float minY = _trolleyPos.z < 1.0f ? 1.62f : 1.18f;
            float prevY = _hookLocalY;
            _hookLocalY = Mathf.Clamp(_hookLocalY + deltaY, minY, hookMaxLocalY);
            ApplyHoistVisuals();

            bool moved = Mathf.Abs(_hookLocalY - prevY) > 0.0005f;
            if (!moved)
            {
                feedback = deltaY > 0f
                    ? "Gancho já está na altura máxima de transporte!"
                    : "Gancho já está na altura de engate! Clique em 'ENGATAR / SOLTAR MOLDE NO GANCHO'.";
                return false;
            }

            statusMessage = $"Talha Manual: Altura do gancho {_hookLocalY:0.00}m";
            return true;
        }

        public void ManualMoveHook(float deltaY)
        {
            ManualMoveHook(deltaY, out _);
        }

        public string ToggleLatchMoldManual()
        {
            _autoSwapActive = false;
            Vector3 hookPos = new Vector3(_trolleyPos.x, _hookLocalY, _trolleyPos.z);

            if (carriedMoldIndex < 0)
            {
                // Procura o molde mais próximo abaixo do gancho
                int best = -1;
                float bestDist = 0.72f;
                if (moldObjects != null)
                {
                    for (int i = 0; i < moldObjects.Length; i++)
                    {
                        if (moldObjects[i] == null) continue;
                        Vector3 mTop = moldObjects[i].localPosition + Vector3.up * 0.28f;
                        float d = Vector3.Distance(hookPos, mTop);
                        if (d < bestDist)
                        {
                            bestDist = d;
                            best = i;
                        }
                    }
                }
                if (best < 0)
                {
                    IndustrialAudioEngine.PlayChime(false);
                    return "Aproxime e desça o gancho (▼) sobre um molde antes de engatar!";
                }
                if (best == installedMoldIndex && !isDoorOpen)
                {
                    IndustrialAudioEngine.PlayChime(false);
                    return "NR-12: Abra a porta amarela da injetora antes de remover o molde!";
                }
                carriedMoldIndex = best;
                if (best == installedMoldIndex) installedMoldIndex = -1;
                IndustrialAudioEngine.PlayUiClick();
                statusMessage = $"Talha engatada em {ShortMoldCode(best)} · Eleve (▲) e transporte!";
                return $"✔ Molde {ShortMoldCode(best)} ENGATADO na talha!";
            }
            else
            {
                int releasing = carriedMoldIndex;
                // Verifica se está sobre o compartimento da injetora
                if (_trolleyPos.z < 0.85f && isDoorOpen && installedMoldIndex < 0)
                {
                    installedMoldIndex = releasing;
                    carriedMoldIndex = -1;
                    if (moldObjects != null && moldObjects[releasing] != null)
                        moldObjects[releasing].localPosition = machineMoldLocalPos;
                    programmedMoldIndex = releasing;
                    producedCount = 0;
                    IndustrialAudioEngine.PlayChime(true);
                    statusMessage = $"Molde {ShortMoldCode(releasing)} instalado! Suba a talha e feche a porta.";
                    return $"✔ Molde {ShortMoldCode(releasing)} INSTALADO na Injetora! Suba a talha (▲) e feche a porta.";
                }
                // Verifica se está sobre a mesa SMED
                if (_trolleyPos.z > 1.45f)
                {
                    carriedMoldIndex = -1;
                    if (moldObjects != null && moldObjects[releasing] != null)
                        moldObjects[releasing].localPosition = tableSlotLocalPos[Mathf.Clamp(releasing, 0, tableSlotLocalPos.Length - 1)];
                    IndustrialAudioEngine.PlayUiClick();
                    statusMessage = $"Molde {ShortMoldCode(releasing)} pousado na mesa SMED.";
                    return $"✔ Molde {ShortMoldCode(releasing)} pousado com segurança na mesa SMED!";
                }

                IndustrialAudioEngine.PlayChime(false);
                return "Posicione a talha sobre a Injetora (porta aberta) ou sobre a Mesa SMED para soltar o molde!";
            }
        }

        public bool StartAutoMoldSwap(int targetMoldIdx, out string feedback)
        {
            targetMoldIdx = Mathf.Clamp(targetMoldIdx, 0, 2);
            if (isRunning)
            {
                feedback = "BLOQUEIO NR-12: Desligue a Injetora PA66 antes de trocar o molde!";
                IndustrialAudioEngine.PlayChime(false);
                return false;
            }
            if (!isDoorOpen)
            {
                isDoorOpen = true;
            }
            if (installedMoldIndex == targetMoldIdx && carriedMoldIndex < 0)
            {
                feedback = $"O molde {ShortMoldCode(targetMoldIdx)} já está instalado na Injetora!";
                return true;
            }
            if (carriedMoldIndex >= 0)
            {
                // Solta na mesa primeiro se o jogador tinha um molde pendurado
                if (moldObjects != null && moldObjects[carriedMoldIndex] != null)
                    moldObjects[carriedMoldIndex].localPosition = tableSlotLocalPos[carriedMoldIndex];
                carriedMoldIndex = -1;
            }
            _autoSwapActive = true;
            _autoSwapTargetMold = targetMoldIdx;
            _autoSwapStep = installedMoldIndex >= 0 ? 0 : 4; // Se já está sem molde, pula direto para buscar o novo!
            _autoSwapTimer = 0f;
            statusMessage = $"Talha SMED: Trocando para {ShortMoldCode(targetMoldIdx)}...";
            feedback = $"✔ Troca Assistida SMED iniciada! Acompanhe a Talha movendo o molde {ShortMoldCode(targetMoldIdx)} em 3D.";
            IndustrialAudioEngine.PlayUiClick();
            return true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || dt > 0.25f) return;

            // 1. Animação suave da Porta Amarela NR-12
            float targetDoor = isDoorOpen ? 1f : 0f;
            _doorSlideT = Mathf.MoveTowards(_doorSlideT, targetDoor, dt * 2.2f);
            if (safetyDoorPivot != null)
            {
                var dp = safetyDoorPivot.localPosition;
                safetyDoorPivot.localPosition = new Vector3(Mathf.Lerp(doorClosedLocalX, doorOpenLocalX, _doorSlideT), dp.y, dp.z);
            }

            // 2. Coreografia automática assistida da Talha SMED (se ativa)
            if (_autoSwapActive)
            {
                TickAutoSwap(dt);
            }
            ApplyHoistVisuals();

            // 3. Ciclo produtivo real da Injetora PA66 + Movimentação da Placa Móvel
            if (IsEffectivelyRunning)
            {
                _cycleTimer += dt;
                float norm = Mathf.Clamp01(_cycleTimer / Mathf.Max(2.0f, cycleTimeSec));
                // 0..0.22 fecha molde, 0.22..0.72 injeta/resfria fechado, 0.72..1.0 abre molde e ejeta peça!
                float closeFactor = norm < 0.22f
                    ? (norm / 0.22f)
                    : (norm < 0.72f ? 1f : Mathf.Clamp01(1f - (norm - 0.72f) / 0.28f));
                if (movingPlaten != null)
                {
                    var mp = movingPlaten.localPosition;
                    movingPlaten.localPosition = new Vector3(Mathf.Lerp(platenOpenLocalX, platenClosedLocalX, closeFactor), mp.y, mp.z);
                }

                if (_cycleTimer >= cycleTimeSec)
                {
                    _cycleTimer = 0f;
                    SpawnMoldedPartOnBelt(installedMoldIndex);
                    producedCount++;
                    if (producedCount >= batchTarget)
                    {
                        isRunning = false;
                        statusMessage = $"✔ Lote concluído ({producedCount}/{batchTarget})! Máquina em Standby.";
                        IndustrialAudioEngine.PlayChime(true);
                    }
                    else
                    {
                        statusMessage = $"Ciclo OK · {ShortMoldCode(installedMoldIndex)} ({producedCount}/{batchTarget})";
                    }
                }
            }
            else if (movingPlaten != null)
            {
                var mp = movingPlaten.localPosition;
                movingPlaten.localPosition = new Vector3(Mathf.MoveTowards(mp.x, platenOpenLocalX, dt * 0.8f), mp.y, mp.z);
            }

            // 4. Avanço das peças PA66 reais na esteira Linha A até o Operador Coletor junto ao Buffer 1!
            TickBeltParts(dt);

            // 5. Atualiza Torre Andon & IHM ao vivo na máquina
            UpdateAndonAndIhm();
        }

        private void TickAutoSwap(float dt)
        {
            float moveSpd = 1.65f;
            float liftSpd = 1.25f;
            int oldIdx = installedMoldIndex;

            switch (_autoSwapStep)
            {
                case 0: // Vai p/ cima da injetora (gancho alto)
                    if (MoveHoistTowards(machineMoldLocalPos.x, trolleyMinLocalZ, hookMaxLocalY, moveSpd, liftSpd, dt))
                        _autoSwapStep = 1;
                    break;
                case 1: // Desce até o molde antigo e engata
                    if (MoveHoistTowards(machineMoldLocalPos.x, trolleyMinLocalZ, 1.66f, moveSpd, liftSpd, dt))
                    {
                        if (oldIdx >= 0) { carriedMoldIndex = oldIdx; installedMoldIndex = -1; }
                        IndustrialAudioEngine.PlayUiClick();
                        _autoSwapStep = 2;
                    }
                    break;
                case 2: // Sobe com o molde antigo e leva até o slot dele na mesa SMED
                    Vector3 oldSlot = tableSlotLocalPos[Mathf.Clamp(carriedMoldIndex, 0, 2)];
                    if (_hookLocalY < hookMaxLocalY - 0.05f && _trolleyPos.z < 0.8f)
                        MoveHoistTowards(machineMoldLocalPos.x, trolleyMinLocalZ, hookMaxLocalY, moveSpd, liftSpd, dt);
                    else if (MoveHoistTowards(oldSlot.x, oldSlot.z, hookMaxLocalY, moveSpd, liftSpd, dt))
                        _autoSwapStep = 3;
                    break;
                case 3: // Desce o molde antigo na mesa SMED e solta
                    Vector3 dropSlot = tableSlotLocalPos[Mathf.Clamp(carriedMoldIndex, 0, 2)];
                    if (MoveHoistTowards(dropSlot.x, dropSlot.z, 1.22f, moveSpd, liftSpd, dt))
                    {
                        if (carriedMoldIndex >= 0 && moldObjects != null && moldObjects[carriedMoldIndex] != null)
                            moldObjects[carriedMoldIndex].localPosition = dropSlot;
                        carriedMoldIndex = -1;
                        IndustrialAudioEngine.PlayUiClick();
                        _autoSwapStep = 4;
                    }
                    break;
                case 4: // Sobe e posiciona sobre o NOVO molde na mesa SMED
                    Vector3 newSlot = tableSlotLocalPos[Mathf.Clamp(_autoSwapTargetMold, 0, 2)];
                    if (MoveHoistTowards(newSlot.x, newSlot.z, hookMaxLocalY, moveSpd, liftSpd, dt))
                        _autoSwapStep = 5;
                    break;
                case 5: // Desce e engata o NOVO molde
                    Vector3 pickSlot = tableSlotLocalPos[Mathf.Clamp(_autoSwapTargetMold, 0, 2)];
                    if (MoveHoistTowards(pickSlot.x, pickSlot.z, 1.22f, moveSpd, liftSpd, dt))
                    {
                        carriedMoldIndex = _autoSwapTargetMold;
                        IndustrialAudioEngine.PlayUiClick();
                        _autoSwapStep = 6;
                    }
                    break;
                case 6: // Sobe com o NOVO molde e leva até sobre o compartimento da Injetora
                    if (_hookLocalY < hookMaxLocalY - 0.05f && _trolleyPos.z > 1.0f)
                        MoveHoistTowards(_trolleyPos.x, _trolleyPos.z, hookMaxLocalY, moveSpd, liftSpd, dt);
                    else if (MoveHoistTowards(machineMoldLocalPos.x, trolleyMinLocalZ, hookMaxLocalY, moveSpd, liftSpd, dt))
                        _autoSwapStep = 7;
                    break;
                case 7: // Desce e encaixa o NOVO molde na Injetora!
                    if (MoveHoistTowards(machineMoldLocalPos.x, trolleyMinLocalZ, 1.66f, moveSpd, liftSpd, dt))
                    {
                        installedMoldIndex = _autoSwapTargetMold;
                        programmedMoldIndex = _autoSwapTargetMold;
                        producedCount = 0;
                        if (moldObjects != null && moldObjects[installedMoldIndex] != null)
                            moldObjects[installedMoldIndex].localPosition = machineMoldLocalPos;
                        carriedMoldIndex = -1;
                        IndustrialAudioEngine.PlayChime(true);
                        _autoSwapStep = 8;
                    }
                    break;
                case 8: // Recolhe o gancho para o topo e encerra!
                    if (MoveHoistTowards(machineMoldLocalPos.x, trolleyMinLocalZ, hookMaxLocalY, moveSpd, liftSpd, dt))
                    {
                        _autoSwapActive = false;
                        statusMessage = $"✔ Troca SMED concluída! Molde {ShortMoldCode(installedMoldIndex)} pronto. Feche a porta e ligue!";
                    }
                    break;
            }
            _autoSwapTimer += dt;
            if (_autoSwapTimer > 35f) _autoSwapActive = false;
        }

        private bool MoveHoistTowards(float tx, float tz, float ty, float moveSpd, float liftSpd, float dt)
        {
            _trolleyPos.x = Mathf.MoveTowards(_trolleyPos.x, tx, moveSpd * dt);
            _trolleyPos.z = Mathf.MoveTowards(_trolleyPos.z, tz, moveSpd * dt);
            _hookLocalY   = Mathf.MoveTowards(_hookLocalY,   ty, liftSpd * dt);
            return Mathf.Abs(_trolleyPos.x - tx) < 0.015f
                && Mathf.Abs(_trolleyPos.z - tz) < 0.015f
                && Mathf.Abs(_hookLocalY   - ty) < 0.015f;
        }

        private void ApplyHoistVisuals()
        {
            if (hoistTrolley != null)
                hoistTrolley.localPosition = new Vector3(_trolleyPos.x, beamLocalY - 0.14f, _trolleyPos.z);

            if (hoistHook != null)
                hoistHook.localPosition = new Vector3(_trolleyPos.x, _hookLocalY, _trolleyPos.z);

            if (hoistChain != null)
            {
                float topY = beamLocalY - 0.22f;
                float chainLen = Mathf.Max(0.12f, topY - _hookLocalY);
                hoistChain.localPosition = new Vector3(_trolleyPos.x, _hookLocalY + chainLen * 0.5f, _trolleyPos.z);
                hoistChain.localScale = new Vector3(0.022f, chainLen * 0.5f, 0.022f);
            }

            if (carriedMoldIndex >= 0 && moldObjects != null && carriedMoldIndex < moldObjects.Length && moldObjects[carriedMoldIndex] != null)
            {
                moldObjects[carriedMoldIndex].localPosition = new Vector3(_trolleyPos.x, _hookLocalY - 0.30f, _trolleyPos.z);
            }
        }

        private void SpawnMoldedPartOnBelt(int moldIdx)
        {
            if (_activeParts.Count >= 6) return; // Evita acúmulo infinito se a saída estiver cheia
            int idx = Mathf.Clamp(moldIdx, 0, 2);
            var part = CreateMoldedPartVisual($"Peca_PA66_{ShortMoldCode(idx)}", idx);
            part.transform.position = beltStartWorld;
            _activeParts.Add(new ActiveBeltPart { Go = part, MoldIdx = idx, Progress = 0f });
        }

        public GameObject CreateMoldedPartVisual(string name, int moldIdx)
        {
            int idx = Mathf.Clamp(moldIdx, 0, 2);
            GameObject go;
            if (idx == 1)
            {
                // Bucha cilíndrica PA66
                go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.transform.localScale = new Vector3(0.22f, 0.09f, 0.22f);
            }
            else if (idx == 2)
            {
                // Tampa IP65 compacta
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.localScale = new Vector3(0.28f, 0.10f, 0.24f);
            }
            else
            {
                // Carcaça PV-400 A
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.localScale = new Vector3(0.28f, 0.16f, 0.22f);
            }
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = go.GetComponent<Renderer>();
            if (r != null && _partMaterials != null && idx < _partMaterials.Length)
                r.sharedMaterial = _partMaterials[idx];
            return go;
        }

        private void TickBeltParts(float dt)
        {
            float dist = Vector3.Distance(beltStartWorld, beltEndWorld);
            if (dist < 0.1f) return;
            bool beltMoves = IsEffectivelyRunning;

            for (int i = _activeParts.Count - 1; i >= 0; i--)
            {
                var p = _activeParts[i];
                if (p.Go == null)
                {
                    _activeParts.RemoveAt(i);
                    continue;
                }
                if (!p.WaitingAtExit && beltMoves)
                {
                    p.Progress = Mathf.Min(1f, p.Progress + (beltPartSpeed / dist) * dt);
                    p.Go.transform.position = Vector3.Lerp(beltStartWorld, beltEndWorld, p.Progress);
                    if (p.Progress >= 0.995f)
                        p.WaitingAtExit = true;
                }
                if (p.WaitingAtExit)
                {
                    if (ProductionSpineFlowController.Instance != null)
                    {
                        if (ProductionSpineFlowController.Instance.AcceptPartFromLineA(p.Go, p.MoldIdx))
                            _activeParts.RemoveAt(i);
                    }
                    else if (collectorNpc != null && collectorNpc.TryAcceptPartForCollection(p.Go, p.MoldIdx))
                    {
                        _activeParts.RemoveAt(i);
                    }
                }
            }
        }

        private void UpdateAndonAndIhm()
        {
            bool maintStop = MaintenancePcmModal.IsLineStoppedForMaintenance("Linha_A");
            bool green = IsEffectivelyRunning;
            bool red   = maintStop;
            bool amber = !green && !red;

            SetLensEmission(andonGreenLens, new Color(0.08f, 0.85f, 0.28f), green ? 2.2f : 0.08f);
            SetLensEmission(andonAmberLens, new Color(0.98f, 0.72f, 0.06f), amber ? 2.2f : 0.08f);
            SetLensEmission(andonRedLens,   new Color(0.95f, 0.14f, 0.14f), red   ? 2.4f : 0.08f);

            if (ihmBodyText != null)
            {
                string st = maintStop ? "PARADA PCM/LOTO" : (IsEffectivelyRunning ? "EM PRODUÇÃO" : (isDoorOpen ? "PORTA ABERTA NR-12" : "DESLIGADA (STANDBY)"));
                string mCode = installedMoldIndex >= 0 ? ShortMoldCode(installedMoldIndex) : "NENHUM";
                ihmBodyText.text = $"STATUS  : {st}\nMOLDE   : {mCode} | {barrelTempC} °C\nLOTE    : {producedCount}/{batchTarget} un | [E] IHM";
            }
        }

        private static void SetLensEmission(Renderer r, Color col, float mult)
        {
            if (r == null) return;
            var mat = r.material;
            if (mat == null) return;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", col * mult);
        }

        public static string ShortMoldCode(int idx)
        {
            if (idx == 0) return "PV-400 A";
            if (idx == 1) return "PV-400 B";
            if (idx == 2) return "PV-400 C";
            return "SEM MOLDE";
        }
    }
}
