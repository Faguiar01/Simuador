using System.Collections.Generic;
using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Esteira industrial em fluxo produtivo contínuo sincronizada em tempo real com o FactorySimEngine:
    /// - Pré-popula 4 peças/produtos reais sobre a correia desde t = 0 (esteira NUNCA fica vazia!)
    /// - Transporta peças da Estação Alimentadora (Entrada) até o Acúmulo/Paletizador (Saída) acompanhando a velocidade real da linha
    /// - Para imediatamente quando a linha entra em Setup SMED / Falha / Falta de Peça e rola a textura UV em sincronia
    /// - Mantém inscrição automática caso o SimulationRunner reinicie a sessão no Login e desvia peças NOK na calha Poka-Yoke!
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ConveyorBeltPhysX : MonoBehaviour
    {
        [Header("Identificação da Linha (Linha_A / Linha_B / Linha_C)")]
        public string lineId = "Linha_A";
        public SimulationRunner runner;

        [Header("Física & Visual da Correia")]
        public float normalSpeedMetersPerSec = 0.90f;
        public float alertSpeedMetersPerSec = 0.28f;
        public float beltHalfLength = 4.05f;
        public float beltSurfaceLocalY = 0.08f;
        public Vector3 localFlowDirection = Vector3.forward;
        public Renderer beltRenderer;
        public string textureProperty = "_BaseMap";
        public float uvMetersPerTile = 1.0f;

        [Header("Peças, Buffer & Rejeito NOK")]
        [Tooltip("Desativado temporariamente até o refinamento dedicado do setor de Produção (evita peças esticadas atravessando a planta).")]
        public bool enableMovingWorkpieces = false;
        public GameObject okPartPrefab;
        public GameObject nokPartPrefab;
        public Transform spawnPoint;
        public GameObject[] inputBufferVisualSlots;
        public GameObject[] outputPalletVisualSlots;
        public Light andonGreenLight;
        public Light andonAmberLight;
        public Light andonRedLight;
        public Renderer andonGreenLens;
        public Renderer andonAmberLens;
        public Renderer andonRedLens;

        private sealed class BeltCarrierItem
        {
            public Transform Tf;
            public float TravelZ; // -beltHalfLength .. +beltHalfLength
        }

        private Rigidbody _beltRb;
        private Material _beltMat;
        private Material _greenLensMat;
        private Material _amberLensMat;
        private Material _redLensMat;
        private FactorySimEngine _subscribedEngine;
        private Vector2 _uvOffset;
        private float _currentSpeed;
        private readonly List<BeltCarrierItem> _beltItems = new List<BeltCarrierItem>(4);

        private void Awake()
        {
            _beltRb = GetComponent<Rigidbody>();
            _beltRb.isKinematic = true;
            _beltRb.useGravity = false;
        }

        private void Start()
        {
            if (runner == null) runner = FindFirstObjectByType<SimulationRunner>();
            if (beltRenderer != null) _beltMat = beltRenderer.material;
            if (andonGreenLens != null) _greenLensMat = andonGreenLens.material;
            if (andonAmberLens != null) _amberLensMat = andonAmberLens.material;
            if (andonRedLens != null) _redLensMat = andonRedLens.material;
            EnsureEngineSubscription();
            SeedInitialWorkpiecesOnBelt();
        }

        private void OnDestroy()
        {
            if (_beltMat != null) Destroy(_beltMat);
            if (_greenLensMat != null) Destroy(_greenLensMat);
            if (_amberLensMat != null) Destroy(_amberLensMat);
            if (_redLensMat != null) Destroy(_redLensMat);
        }

        private void OnEnable()
        {
            EnsureEngineSubscription();
        }

        private void OnDisable()
        {
            if (_subscribedEngine != null)
            {
                _subscribedEngine.OnPartCompleted -= HandlePartCompleted;
                _subscribedEngine = null;
            }
        }

        private void EnsureEngineSubscription()
        {
            if (runner == null || runner.Engine == null) return;
            if (_subscribedEngine == runner.Engine) return;
            if (_subscribedEngine != null) _subscribedEngine.OnPartCompleted -= HandlePartCompleted;
            _subscribedEngine = runner.Engine;
            _subscribedEngine.OnPartCompleted += HandlePartCompleted;
        }

        private void SeedInitialWorkpiecesOnBelt()
        {
            if (!enableMovingWorkpieces) return;
            if (_beltItems.Count > 0 || okPartPrefab == null) return;
            const int count = 4;
            for (int i = 0; i < count; i++)
            {
                float frac = (i + 0.35f) / count;
                float z = Mathf.Lerp(-beltHalfLength, beltHalfLength, frac);
                var go = Instantiate(okPartPrefab, transform);
                go.name = $"Peca_Esteira_{lineId}_{i + 1}";
                // Desativa física livre para o fluxo contínuo da linha nunca cair nem travar em borda
                var prb = go.GetComponent<Rigidbody>();
                if (prb != null) Destroy(prb);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                go.transform.localScale = Vector3.one * 0.95f;
                go.transform.localPosition = new Vector3(0f, beltSurfaceLocalY, z);
                go.transform.localRotation = Quaternion.identity;
                _beltItems.Add(new BeltCarrierItem { Tf = go.transform, TravelZ = z });
            }
        }

        private void FixedUpdate()
        {
            EnsureEngineSubscription();
            if (runner == null || runner.LatestSnapshot == null) return;
            if (!runner.LatestSnapshot.Lines.TryGetValue(lineId, out var lineSnap)) return;

            // Se a linha foi parada pelo Terminal PCM do Setor S5 Manutenção (OS Ativa / LOTO), trava esteira e acende Andon VERMELHO!
            if (MaintenancePcmModal.IsLineStoppedForMaintenance(lineId))
            {
                UpdateAndonLights(AndonVisualStatus.Parada);
                _currentSpeed = 0f;
                return;
            }

            // Na Linha A (Fase 1), sincroniza esteira e torre Andon diretamente com a Injetora PA66 operacional (ligada/desligada/porta aberta)!
            if (lineId == "Linha_A" && InjectionMoldingController.Instance != null && !InjectionMoldingController.Instance.IsEffectivelyRunning)
            {
                UpdateAndonLights(AndonVisualStatus.Alerta);
                _currentSpeed = 0f;
                return;
            }

            UpdateAndonLights(lineSnap.VisualStatus);
            UpdateBufferSlots(lineSnap.InputBuffer);
            UpdateOutputPalletSlots(lineSnap.GoodCount);

            bool paused = runner.Session != null && runner.Session.rodadaStatus == "pausada";
            if (paused)
            {
                _currentSpeed = 0f;
                return;
            }

            _currentSpeed = lineSnap.VisualStatus switch
            {
                AndonVisualStatus.Normal => normalSpeedMetersPerSec,
                AndonVisualStatus.Alerta => alertSpeedMetersPerSec,
                _ => 0f
            };

            if (_currentSpeed <= 0.001f) return;

            float step = _currentSpeed * Time.fixedDeltaTime;

            // Avança todas as peças continuamente da entrada (-Z) para a saída (+Z) sobre a correia!
            for (int i = 0; i < _beltItems.Count; i++)
            {
                var item = _beltItems[i];
                if (item == null || item.Tf == null) continue;
                item.TravelZ += step;
                if (item.TravelZ > beltHalfLength)
                {
                    item.TravelZ -= beltHalfLength * 2f;
                }
                item.Tf.localPosition = new Vector3(0f, beltSurfaceLocalY, item.TravelZ);
            }

            if (_beltMat != null && _beltMat.HasProperty(textureProperty))
            {
                _uvOffset.y = (_uvOffset.y + step / Mathf.Max(0.1f, uvMetersPerTile)) % 1f;
                _beltMat.SetTextureOffset(textureProperty, _uvOffset);
            }
        }

        private void HandlePartCompleted(string completedLineId, bool isGood)
        {
            if (!enableMovingWorkpieces) return;
            if (completedLineId != lineId || spawnPoint == null) return;
            // Peças boas já fluem continuamente na correia e acumulam no palete de saída;
            // quando surge uma peça NOK com Poka-Yoke instalado, ejeta fisicamente uma caixa vermelha na calha lateral!
            if (isGood) return;

            GameObject prefab = nokPartPrefab != null ? nokPartPrefab : okPartPrefab;
            if (prefab == null) return;

            Vector3 ejectPos = transform.TransformPoint(new Vector3(0f, beltSurfaceLocalY + 0.14f, -1.6f));
            var obj = Instantiate(prefab, ejectPos, transform.rotation);
            var prb = obj.GetComponent<Rigidbody>();
            if (prb != null)
            {
                bool pokaOk = runner != null && runner.Engine != null && runner.Engine.Modifiers.B2PokaYokeOk;
                Vector3 impulse = pokaOk
                    ? (transform.right * 2.4f + Vector3.up * 1.15f)
                    : (transform.forward * 1.4f + Vector3.up * 0.35f);
                prb.AddForce(impulse, ForceMode.VelocityChange);
            }
            Destroy(obj, 6f);
        }

        private void UpdateAndonLights(AndonVisualStatus st)
        {
            bool g = st == AndonVisualStatus.Normal;
            bool a = st == AndonVisualStatus.Alerta;
            bool r = st == AndonVisualStatus.Parada;
            if (andonGreenLight != null) andonGreenLight.enabled = g;
            if (andonAmberLight != null) andonAmberLight.enabled = a;
            if (andonRedLight != null) andonRedLight.enabled = r;
            SetLensEmission(_greenLensMat, new Color(0.08f, 0.92f, 0.36f), g);
            SetLensEmission(_amberLensMat, new Color(0.98f, 0.72f, 0.08f), a);
            SetLensEmission(_redLensMat,   new Color(0.96f, 0.16f, 0.16f), r);
        }

        private static void SetLensEmission(Material mat, Color col, bool lit)
        {
            if (mat == null) return;
            Color baseC = lit ? col : col * 0.22f;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseC);
            if (mat.HasProperty("_EmissionColor"))
            {
                if (lit) mat.EnableKeyword("_EMISSION");
                else mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", lit ? col * 3.4f : Color.black);
            }
        }

        private void UpdateBufferSlots(int level)
        {
            if (inputBufferVisualSlots == null) return;
            int vis = Mathf.Clamp(Mathf.Max(2, level), 0, inputBufferVisualSlots.Length);
            for (int i = 0; i < inputBufferVisualSlots.Length; i++)
            {
                if (inputBufferVisualSlots[i] != null)
                    inputBufferVisualSlots[i].SetActive(i < vis);
            }
        }

        private void UpdateOutputPalletSlots(int goodCount)
        {
            if (outputPalletVisualSlots == null || outputPalletVisualSlots.Length == 0) return;
            // Começa com 2 caixas já paletizadas e empilha até 6 conforme o motor DES completa peças!
            int visible = ((goodCount + 1) % outputPalletVisualSlots.Length) + 1;
            for (int i = 0; i < outputPalletVisualSlots.Length; i++)
            {
                if (outputPalletVisualSlots[i] != null)
                    outputPalletVisualSlots[i].SetActive(i < visible);
            }
        }
    }
}
