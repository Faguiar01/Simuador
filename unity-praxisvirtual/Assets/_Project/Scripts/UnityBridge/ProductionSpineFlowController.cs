using System.Collections.Generic;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador contínuo do Miolo Produtivo (Fluxo Contínuo FIFO + Paletização NR-12):
    /// - Conecta fisicamente: Fase 1 (Linha A) -> Buffer FIFO 1 (Roletes Inclinados) ->
    ///   Fase 2 (Linha B Submontagem) -> Buffer FIFO 2 (Roletes Inclinados) ->
    ///   Fase 3 (Linha C Fechamento) -> Célula Robótica NR-12 -> Esteira de Saída de Paletes (Baia Empilhadeira)!
    /// - Elimina mão de obra de transferência manual entre fases: peças deslizam por gravidade nos roletes,
    ///   acumulam em fila FIFO real quando a fase seguinte está parada (PCM/NR-12) e transformam-se em Atuador PV-400 completo.
    /// - Ao completar 6 caixas no palete interno do robô, o palete desliza pela Cortina de Luz Leste até a Baia Externa da Empilhadeira!
    /// </summary>
    public sealed class ProductionSpineFlowController : MonoBehaviour
    {
        public static ProductionSpineFlowController Instance { get; private set; }

        [Header("Coordenadas do Fluxo Contínuo (Eixo X, Z = 3.80)")]
        public float spineZ = 3.80f;
        public float fifo1StartX = -10.04f;
        public float fifo1EndX   =  -3.92f;
        public float lineBEndX   =   4.96f;
        public float fifo2StartX =   4.96f;
        public float fifo2EndX   =  11.08f;
        public float lineCEndX   =  22.05f; // Ponto de coleta do Robô 6-Eixos dentro da Célula NR-12

        public float rollerHighY = 1.03f;
        public float rollerLowY  = 0.94f;
        public float beltTopY    = 1.03f;

        [Header("Velocidades & Capacidade FIFO")]
        public float gravityRollerSpeed = 1.15f;
        public float lineBSpeed = 1.10f;
        public float lineCSpeed = 1.15f;
        public float fifoPartSpacing = 0.56f;
        public int maxFifoCapacity = 6;
        public float feedIntervalLineB = 2.4f;
        public float feedIntervalLineC = 2.6f;

        [Header("Indicadores LED FIFO (Verde / Amarelo / Vermelho)")]
        public Renderer fifo1LedBar;
        public Renderer fifo2LedBar;

        [Header("Célula Robótica NR-12 · Paletização & Esteira de Saída de Paletes")]
        public RoboticArmMotion roboticCellMotion;
        public Transform formingPalletRoot;      // Palete sendo preenchido dentro da grade (X ~ 23.95)
        public GameObject[] formingPalletBoxes;  // 6 caixas progressivas no palete interno
        public GameObject readyPalletOutside;    // Palete pronto na Baia Externa da Empilhadeira (X ~ 27.25)
        public Renderer lightCurtainStatusLed;
        public float palletInsideWorldX = 23.95f;
        public float palletOutsideWorldX = 27.25f;

        private enum Stage { Fifo1, LineB, Fifo2, LineC }

        private sealed class SpinePart
        {
            public GameObject Go;
            public int MoldIdx;
            public Stage CurrentStage;
            public float WorldX;
            public bool SubassemblyUpgraded;
            public bool PackedBoxUpgraded;
        }

        private readonly List<SpinePart> _parts = new List<SpinePart>(24);
        private float _feedTimerB;
        private float _feedTimerC;
        private int _formingBoxesCount = 2;
        private int _dispatchedPalletsCount = 1;
        private int _testedActuatorsCount = 14;
        private bool _indexingPalletOut;

        public int Fifo1Count => CountInStage(Stage.Fifo1);
        public int Fifo2Count => CountInStage(Stage.Fifo2);
        public int LineBCount => CountInStage(Stage.LineB);
        public int LineCCount => CountInStage(Stage.LineC);
        public int FormingBoxesCount => _formingBoxesCount;
        public int DispatchedPalletsCount => _dispatchedPalletsCount;
        public int TestedActuatorsCount => _testedActuatorsCount;
        public bool IsIndexingPalletOut => _indexingPalletOut;
        private float _palletSlideT;
        private Material _metalSubMat;
        private Material _cardboardBoxMat;
        private Material _ledFifo1Mat;
        private Material _ledFifo2Mat;
        private Material _ledCurtainMat;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");

            _metalSubMat = new Material(lit);
            _metalSubMat.SetColor("_BaseColor", new Color(0.80f, 0.83f, 0.86f, 1f));
            _metalSubMat.SetFloat("_Metallic", 0.24f);
            _metalSubMat.SetFloat("_Smoothness", 0.48f);

            _cardboardBoxMat = new Material(lit);
            _cardboardBoxMat.SetColor("_BaseColor", new Color(0.72f, 0.56f, 0.36f, 1f));
            _cardboardBoxMat.SetFloat("_Smoothness", 0.18f);
        }

        private void Start()
        {
            if (roboticCellMotion == null) roboticCellMotion = FindFirstObjectByType<RoboticArmMotion>();
            if (fifo1LedBar != null) _ledFifo1Mat = fifo1LedBar.material;
            if (fifo2LedBar != null) _ledFifo2Mat = fifo2LedBar.material;
            if (lightCurtainStatusLed != null) _ledCurtainMat = lightCurtainStatusLed.material;

            ApplyFormingPalletVisuals();
            SeedInitialFlow();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_metalSubMat != null) Destroy(_metalSubMat);
            if (_cardboardBoxMat != null) Destroy(_cardboardBoxMat);
            if (_ledFifo1Mat != null) Destroy(_ledFifo1Mat);
            if (_ledFifo2Mat != null) Destroy(_ledFifo2Mat);
            if (_ledCurtainMat != null) Destroy(_ledCurtainMat);
        }

        /// <summary>
        /// Recebe uma peça recém-injetada saindo da Fase 1 (Linha A) direto para os roletes gravitacionais do Buffer FIFO 1.
        /// </summary>
        public bool AcceptPartFromLineA(GameObject partGo, int moldIdx)
        {
            if (partGo == null) return false;
            if (CountInStage(Stage.Fifo1) >= maxFifoCapacity) return false;

            partGo.transform.SetParent(transform, true);
            partGo.transform.position = new Vector3(fifo1StartX, rollerHighY, spineZ);
            _parts.Add(new SpinePart
            {
                Go = partGo,
                MoldIdx = moldIdx,
                CurrentStage = Stage.Fifo1,
                WorldX = fifo1StartX
            });
            return true;
        }

        private void SeedInitialFlow()
        {
            var inj = InjectionMoldingController.Instance;
            if (inj == null) return;

            // Pré-popula peças ao longo dos roletes e linhas para a fábrica começar viva desde t = 0!
            SpawnSeedPart(inj, 0, Stage.Fifo1, -5.80f, false, false);
            SpawnSeedPart(inj, 0, Stage.Fifo1, -4.60f, false, false);
            SpawnSeedPart(inj, 0, Stage.LineB, -1.20f, false, false);
            SpawnSeedPart(inj, 0, Stage.LineB,  2.40f, true,  false);
            SpawnSeedPart(inj, 0, Stage.Fifo2,  9.20f, true,  false);
            SpawnSeedPart(inj, 0, Stage.LineC, 15.80f, true,  true);
        }

        private void SpawnSeedPart(InjectionMoldingController inj, int moldIdx, Stage st, float worldX, bool subAsm, bool packed)
        {
            var go = inj.CreateMoldedPartVisual($"Peca_Fluxo_{st}_{_parts.Count}", moldIdx);
            go.transform.SetParent(transform, false);
            var sp = new SpinePart
            {
                Go = go,
                MoldIdx = moldIdx,
                CurrentStage = st,
                WorldX = worldX
            };
            if (subAsm) UpgradeToSubassembly(sp);
            if (packed) UpgradeToPackedActuator(sp);
            sp.Go.transform.position = new Vector3(worldX, ComputeStageY(st, worldX), spineZ);
            _parts.Add(sp);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool lineBRunning = !MaintenancePcmModal.IsLineStoppedForMaintenance("Linha_B");
            bool lineCRunning = !MaintenancePcmModal.IsLineStoppedForMaintenance("Linha_C")
                && (roboticCellMotion == null || !roboticCellMotion.nr12SafetyStopped);

            _feedTimerB += dt;
            _feedTimerC += dt;

            // 1. Atualiza Buffer FIFO 1 (da frente para trás para fila real sem sobreposição!)
            UpdateGravityFifoStage(Stage.Fifo1, fifo1StartX, fifo1EndX, dt, lineBRunning, Stage.LineB, ref _feedTimerB, feedIntervalLineB, 4);

            // 2. Atualiza Linha B (Submontagem PV-400)
            for (int i = _parts.Count - 1; i >= 0; i--)
            {
                var p = _parts[i];
                if (p.Go == null) { _parts.RemoveAt(i); continue; }
                if (p.CurrentStage != Stage.LineB) continue;

                if (lineBRunning)
                {
                    p.WorldX += lineBSpeed * dt;
                    // Ao cruzar o posto de submontagem (X >= +0.5), acopla o conjunto metálico + conector 24V!
                    if (!p.SubassemblyUpgraded && p.WorldX >= 0.50f)
                        UpgradeToSubassembly(p);

                    if (p.WorldX >= lineBEndX)
                    {
                        if (CountInStage(Stage.Fifo2) < maxFifoCapacity)
                        {
                            p.CurrentStage = Stage.Fifo2;
                            p.WorldX = fifo2StartX;
                        }
                        else
                        {
                            p.WorldX = lineBEndX;
                        }
                    }
                }
                p.Go.transform.position = new Vector3(p.WorldX, ComputeStageY(p.CurrentStage, p.WorldX), spineZ);
            }

            // 3. Atualiza Buffer FIFO 2 (Roletes Gravitacionais -> Linha C)
            UpdateGravityFifoStage(Stage.Fifo2, fifo2StartX, fifo2EndX, dt, lineCRunning, Stage.LineC, ref _feedTimerC, feedIntervalLineC, 4);

            // 4. Atualiza Linha C (Fechamento & Teste 4.0 -> Robô Paletizador NR-12)
            for (int i = _parts.Count - 1; i >= 0; i--)
            {
                var p = _parts[i];
                if (p.Go == null) { _parts.RemoveAt(i); continue; }
                if (p.CurrentStage != Stage.LineC) continue;

                if (lineCRunning)
                {
                    p.WorldX += lineCSpeed * dt;
                    // Ao passar pelo operador da Linha C (X >= 15.5), fecha/embala em caixa pronta p/ teste e paletização!
                    if (!p.PackedBoxUpgraded && p.WorldX >= 15.50f)
                        UpgradeToPackedActuator(p);

                    if (p.WorldX >= lineCEndX)
                    {
                        // Robô 6-Eixos coleta a caixa aprovada e empilha no palete sobre os roletes de saída!
                        if (!_indexingPalletOut)
                        {
                            Destroy(p.Go);
                            _parts.RemoveAt(i);
                            OnRobotPalletizedOneBox();
                            continue;
                        }
                        p.WorldX = lineCEndX;
                    }
                }
                p.Go.transform.position = new Vector3(p.WorldX, ComputeStageY(p.CurrentStage, p.WorldX), spineZ);
            }

            // 5. Atualiza animação da Esteira de Saída de Paletes pela Cortina de Luz Leste
            UpdatePalletOutfeed(dt, lineCRunning);

            // 6. Atualiza barras LED de nível FIFO e LED da Cortina de Luz NR-12
            UpdateStatusLeds(lineCRunning);
        }

        private void UpdateGravityFifoStage(Stage fifoStage, float startX, float endX, float dt,
            bool nextLineRunning, Stage nextStage, ref float feedTimer, float feedInterval, int nextLineMax)
        {
            // Ordena índices das peças neste FIFO da mais próxima da saída (maior X) para a entrada
            var indices = new List<int>(maxFifoCapacity);
            for (int i = 0; i < _parts.Count; i++)
            {
                if (_parts[i].Go != null && _parts[i].CurrentStage == fifoStage)
                    indices.Add(i);
            }
            indices.Sort((a, b) => _parts[b].WorldX.CompareTo(_parts[a].WorldX));

            float blockingX = endX + fifoPartSpacing;
            for (int k = 0; k < indices.Count; k++)
            {
                var p = _parts[indices[k]];
                float maxAllowedX = Mathf.Min(endX, blockingX - fifoPartSpacing);
                if (p.WorldX < maxAllowedX)
                {
                    p.WorldX = Mathf.Min(maxAllowedX, p.WorldX + gravityRollerSpeed * dt);
                }

                // Peça líder (k == 0) chegou ao batente de saída do FIFO -> libera automaticamente na próxima fase!
                if (k == 0 && p.WorldX >= endX - 0.04f && nextLineRunning && feedTimer >= feedInterval && CountInStage(nextStage) < nextLineMax)
                {
                    p.CurrentStage = nextStage;
                    p.WorldX = endX + 0.08f;
                    feedTimer = 0f;
                    p.Go.transform.position = new Vector3(p.WorldX, ComputeStageY(nextStage, p.WorldX), spineZ);
                    continue;
                }

                blockingX = p.WorldX;
                p.Go.transform.position = new Vector3(p.WorldX, ComputeStageY(fifoStage, p.WorldX), spineZ);
            }
        }

        private float ComputeStageY(Stage st, float worldX)
        {
            if (st == Stage.Fifo1)
            {
                float t = Mathf.InverseLerp(fifo1StartX, fifo1EndX, worldX);
                return Mathf.Lerp(rollerHighY, rollerLowY, t);
            }
            if (st == Stage.Fifo2)
            {
                float t = Mathf.InverseLerp(fifo2StartX, fifo2EndX, worldX);
                return Mathf.Lerp(rollerHighY, rollerLowY, t);
            }
            return beltTopY;
        }

        private int CountInStage(Stage st)
        {
            int c = 0;
            for (int i = 0; i < _parts.Count; i++)
                if (_parts[i].Go != null && _parts[i].CurrentStage == st) c++;
            return c;
        }

        private void UpgradeToSubassembly(SpinePart p)
        {
            p.SubassemblyUpgraded = true;
            if (p.Go == null) return;
            // Acopla suporte metálico SAE 1020 + conector 24V no topo da carcaça PA66
            var bracket = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bracket.name = "Submont_Suporte_24V";
            var c = bracket.GetComponent<Collider>();
            if (c != null) Destroy(c);
            bracket.transform.SetParent(p.Go.transform, false);
            bracket.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            bracket.transform.localScale = new Vector3(0.75f, 0.48f, 0.72f);
            var r = bracket.GetComponent<Renderer>();
            if (r != null && _metalSubMat != null) r.sharedMaterial = _metalSubMat;
        }

        private void UpgradeToPackedActuator(SpinePart p)
        {
            p.PackedBoxUpgraded = true;
            if (p.Go == null) return;
            // Embala o atuador PV-400 aprovado na caixa unitária de expedição antes do robô paletizador
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Caixa_PV400_Pronta";
            var c = box.GetComponent<Collider>();
            if (c != null) Destroy(c);
            box.transform.SetParent(p.Go.transform, false);
            box.transform.localPosition = new Vector3(0f, 0.28f, 0f);
            box.transform.localScale = new Vector3(1.18f, 1.38f, 1.24f);
            var r = box.GetComponent<Renderer>();
            if (r != null && _cardboardBoxMat != null) r.sharedMaterial = _cardboardBoxMat;
        }

        private void OnRobotPalletizedOneBox()
        {
            if (formingPalletBoxes == null || formingPalletBoxes.Length == 0) return;
            _testedActuatorsCount++;
            _formingBoxesCount++;
            ApplyFormingPalletVisuals();

            if (_formingBoxesCount >= formingPalletBoxes.Length)
            {
                // Palete cheio! Inicia avanço pela esteira motorizada através da Cortina de Luz Leste -> Baia Empilhadeira!
                _indexingPalletOut = true;
                _palletSlideT = 0f;
            }
        }

        /// <summary>
        /// Executa 1 ciclo instantâneo de Teste Funcional 24V (Torque · Corrente · IP65) e empilha +1 caixa PV-400 no palete do robô!
        /// </summary>
        public bool TriggerSingleActuatorTestAndPalletize(out string feedback)
        {
            if (roboticCellMotion != null && roboticCellMotion.nr12SafetyStopped)
            {
                feedback = "BLOQUEIO NR-12: Rearme a Cortina de Luz antes de executar o Teste Funcional 24V!";
                return false;
            }
            if (MaintenancePcmModal.IsLineStoppedForMaintenance("Linha_C"))
            {
                feedback = "BLOQUEIO PCM/LOTO: Linha C em manutenção ativa! Libere a OS antes de testar.";
                return false;
            }
            if (_indexingPalletOut)
            {
                feedback = "Aguarde a esteira de saída concluir a entrega do palete atual na Baia da Empilhadeira...";
                return false;
            }
            OnRobotPalletizedOneBox();
            feedback = _indexingPalletOut
                ? "✔ PV-400 APROVADO (24,0V · 1,84A · 42 N·m · IP65)! Palete 6/6 completo -> saindo pela Cortina Leste!"
                : $"✔ PV-400 APROVADO (24,0V · 1,84A · 42 N·m · IP65)! Palete em formação: {_formingBoxesCount}/6 caixas.";
            return true;
        }

        /// <summary>
        /// Aciona imediatamente a esteira motorizada de saída para entregar o palete atual na Baia da Empilhadeira!
        /// </summary>
        public bool ForceIndexCurrentPalletOut(out string feedback)
        {
            if (roboticCellMotion != null && roboticCellMotion.nr12SafetyStopped)
            {
                feedback = "BLOQUEIO NR-12: Rearme a Cortina de Luz antes de movimentar a esteira de saída!";
                return false;
            }
            if (_indexingPalletOut)
            {
                feedback = "Palete já está em trânsito pela Cortina de Luz Leste...";
                return false;
            }
            if (_formingBoxesCount < 1) _formingBoxesCount = 1;
            ApplyFormingPalletVisuals();
            _indexingPalletOut = true;
            _palletSlideT = 0f;
            feedback = "✔ Esteira motorizada acionada! Palete atravessando a Cortina Leste -> Baia de Empilhadeira.";
            return true;
        }

        /// <summary>
        /// Simula uma peça defeituosa (NOK) passando na Fase 2 (Linha B):
        /// se Poka-Yoke ativo, ejeta fisicamente na calha vermelha; se inativo, deixa escapar na linha!
        /// </summary>
        public void SpawnSimulatedNokEjection(bool pokaYokeActive)
        {
            var nok = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nok.name = "Sim_Peca_NOK_PokaYoke";
            nok.transform.position = new Vector3(-0.85f, 1.18f, spineZ);
            nok.transform.localScale = new Vector3(0.28f, 0.16f, 0.24f);
            var r = nok.GetComponent<Renderer>();
            if (r != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                var m = new Material(sh);
                m.SetColor("_BaseColor", new Color(0.92f, 0.14f, 0.14f, 1f));
                r.material = m;
            }
            var rb = nok.AddComponent<Rigidbody>();
            rb.mass = 0.6f;
            Vector3 impulse = pokaYokeActive
                ? new Vector3(0.45f, 1.35f, -2.55f) // Desvia para a calha vermelha Poka-Yoke (lado Norte -Z da Linha B!)
                : new Vector3(2.80f, 0.35f,  0.00f); // Sem Poka-Yoke: peça NOK escapa adiante rumo ao Buffer 2!
            rb.AddForce(impulse, ForceMode.VelocityChange);
            Destroy(nok, 4.5f);
        }

        private void UpdatePalletOutfeed(float dt, bool cellRunning)
        {
            if (!_indexingPalletOut || formingPalletRoot == null) return;
            if (!cellRunning) return;

            _palletSlideT += dt * 0.34f; // ~3 segundos deslizando pelos roletes até a Baia da Empilhadeira
            float curX = Mathf.Lerp(palletInsideWorldX, palletOutsideWorldX, Mathf.SmoothStep(0f, 1f, _palletSlideT));
            Vector3 pos = formingPalletRoot.position;
            pos.x = curX;
            formingPalletRoot.position = pos;

            if (_palletSlideT >= 1f)
            {
                // Entrega concluída na Baia Externa da Empilhadeira!
                // Se o aluno já retirou o palete anterior com a Empilhadeira NR-11 [G], cria um novo palete carregável na Baia!
                bool bayOccupied = false;
                if (readyPalletOutside != null)
                {
                    var carry = readyPalletOutside.GetComponent<ForkliftCarryablePallet>();
                    float distFromBay = Mathf.Abs(readyPalletOutside.transform.position.x - palletOutsideWorldX);
                    if ((carry == null || !carry.IsCarried) && distFromBay < 1.35f)
                    {
                        readyPalletOutside.SetActive(true);
                        bayOccupied = true;
                    }
                }
                if (!bayOccupied && formingPalletRoot != null)
                {
                    var fresh = Instantiate(formingPalletRoot.gameObject,
                        new Vector3(palletOutsideWorldX, formingPalletRoot.position.y, spineZ),
                        Quaternion.identity);
                    fresh.name = "Palete_Pronto_Expedicao_G2";
                    if (fresh.GetComponent<ForkliftCarryablePallet>() == null)
                        fresh.AddComponent<ForkliftCarryablePallet>();
                    if (fresh.GetComponentInChildren<Collider>() == null)
                    {
                        var bc = fresh.AddComponent<BoxCollider>();
                        bc.center = new Vector3(0f, 0.42f, 0f);
                        bc.size   = new Vector3(1.18f, 0.84f, 0.96f);
                    }
                    readyPalletOutside = fresh;
                }

                _dispatchedPalletsCount++;
                _formingBoxesCount = 1;
                ApplyFormingPalletVisuals();
                pos.x = palletInsideWorldX;
                formingPalletRoot.position = pos;
                _indexingPalletOut = false;
                _palletSlideT = 0f;
            }
        }

        private void ApplyFormingPalletVisuals()
        {
            if (formingPalletBoxes == null) return;
            for (int i = 0; i < formingPalletBoxes.Length; i++)
            {
                if (formingPalletBoxes[i] != null)
                    formingPalletBoxes[i].SetActive(i < _formingBoxesCount);
            }
        }

        private void UpdateStatusLeds(bool cellRunning)
        {
            SetLedColor(_ledFifo1Mat, GetFifoLedColor(CountInStage(Stage.Fifo1)));
            SetLedColor(_ledFifo2Mat, GetFifoLedColor(CountInStage(Stage.Fifo2)));
            Color curtainCol = !cellRunning
                ? new Color(0.95f, 0.16f, 0.16f)
                : (_indexingPalletOut ? new Color(0.98f, 0.72f, 0.08f) : new Color(0.10f, 0.88f, 0.36f));
            SetLedColor(_ledCurtainMat, curtainCol);
        }

        private Color GetFifoLedColor(int count)
        {
            if (count >= maxFifoCapacity - 1) return new Color(0.95f, 0.18f, 0.18f);
            if (count >= 3) return new Color(0.98f, 0.74f, 0.08f);
            return new Color(0.10f, 0.88f, 0.38f);
        }

        private static void SetLedColor(Material mat, Color col)
        {
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", col * 2.2f);
            }
        }
    }
}
