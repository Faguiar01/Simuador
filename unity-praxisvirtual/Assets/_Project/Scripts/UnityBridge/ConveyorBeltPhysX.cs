using System.Collections.Generic;
using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Esteira industrial com física PhysX real (Rigidbody.MovePosition) sincronizada com o FactorySimEngine:
    /// - Move caixas fisicamente na velocidade da linha (para em DownFail/Setup/Starved)
    /// - Rola textura UV da correia de borracha em sincronia exata com a velocidade física
    /// - Mostra visualmente as caixas no rack de buffer de entrada (0..6) e desvia peças NOK na calha vermelha!
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ConveyorBeltPhysX : MonoBehaviour
    {
        [Header("Identificação da Linha (Linha_A / Linha_B / Linha_C)")]
        public string lineId = "Linha_A";
        public SimulationRunner runner;

        [Header("Física & Visual da Correia")]
        public float normalSpeedMetersPerSec = 0.85f;
        public float alertSpeedMetersPerSec = 0.25f;
        public Vector3 localFlowDirection = Vector3.forward;
        public Renderer beltRenderer;
        public string textureProperty = "_BaseMap";
        public float uvMetersPerTile = 1.0f;

        [Header("Peças, Buffer & Rejeito NOK")]
        public GameObject okPartPrefab;
        public GameObject nokPartPrefab;
        public Transform spawnPoint;
        public GameObject[] inputBufferVisualSlots; // 6 caixas no rack de entrada
        public GameObject[] outputPalletVisualSlots; // 6 caixas empilhando no palete de saída!
        public Light andonGreenLight;
        public Light andonAmberLight;
        public Light andonRedLight;

        private Rigidbody _beltRb;
        private Vector2 _uvOffset;
        private float _currentSpeed;
        private readonly HashSet<Rigidbody> _onBelt = new HashSet<Rigidbody>();

        private void Awake()
        {
            _beltRb = GetComponent<Rigidbody>();
            _beltRb.isKinematic = true;
            _beltRb.useGravity = false;
        }

        private void OnEnable()
        {
            if (runner != null && runner.Engine != null)
            {
                runner.Engine.OnPartCompleted += HandlePartCompleted;
            }
        }

        private void OnDisable()
        {
            if (runner != null && runner.Engine != null)
            {
                runner.Engine.OnPartCompleted -= HandlePartCompleted;
            }
        }

        private void FixedUpdate()
        {
            if (runner == null || runner.LatestSnapshot == null) return;
            if (!runner.LatestSnapshot.Lines.TryGetValue(lineId, out var lineSnap)) return;

            UpdateAndonLights(lineSnap.VisualStatus);
            UpdateBufferSlots(lineSnap.InputBuffer);
            UpdateOutputPalletSlots(lineSnap.GoodCount);

            _currentSpeed = lineSnap.VisualStatus switch
            {
                AndonVisualStatus.Normal => normalSpeedMetersPerSec,
                AndonVisualStatus.Alerta => alertSpeedMetersPerSec,
                _ => 0f
            };

            if (_currentSpeed <= 0.001f) return;

            // Técnica oficial PhysX de esteira sem teleporte: recua e MovePosition de volta empurrando caixas!
            Vector3 worldDir = transform.TransformDirection(localFlowDirection.normalized);
            Vector3 delta = worldDir * (_currentSpeed * Time.fixedDeltaTime);
            Vector3 origPos = _beltRb.position;
            _beltRb.position = origPos - delta;
            _beltRb.MovePosition(origPos);

            if (beltRenderer != null && beltRenderer.material.HasProperty(textureProperty))
            {
                _uvOffset.y = (_uvOffset.y + (_currentSpeed * Time.fixedDeltaTime) / Mathf.Max(0.1f, uvMetersPerTile)) % 1f;
                beltRenderer.material.SetTextureOffset(textureProperty, _uvOffset);
            }
        }

        private void HandlePartCompleted(string completedLineId, bool isGood)
        {
            if (completedLineId != lineId || spawnPoint == null) return;
            GameObject prefab = isGood ? okPartPrefab : (nokPartPrefab != null ? nokPartPrefab : okPartPrefab);
            if (prefab == null) return;
            var obj = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);

            // Se o Poka-Yoke (Bloco 2) estiver instalado, peças NOK são fisicamente desviadas para a lateral de quarentena!
            if (!isGood && runner != null && runner.Engine != null && runner.Engine.Modifiers.B2PokaYokeOk)
            {
                var prb = obj.GetComponent<Rigidbody>();
                if (prb != null)
                {
                    prb.AddForce(transform.right * 2.8f + Vector3.up * 1.1f, ForceMode.VelocityChange);
                }
            }
            Destroy(obj, 18f);
        }

        private void UpdateAndonLights(AndonVisualStatus st)
        {
            if (andonGreenLight != null) andonGreenLight.enabled = st == AndonVisualStatus.Normal;
            if (andonAmberLight != null) andonAmberLight.enabled = st == AndonVisualStatus.Alerta;
            if (andonRedLight != null) andonRedLight.enabled = st == AndonVisualStatus.Parada;
        }

        private void UpdateBufferSlots(int level)
        {
            if (inputBufferVisualSlots == null) return;
            for (int i = 0; i < inputBufferVisualSlots.Length; i++)
            {
                if (inputBufferVisualSlots[i] != null)
                    inputBufferVisualSlots[i].SetActive(i < level);
            }
        }

        private void UpdateOutputPalletSlots(int goodCount)
        {
            if (outputPalletVisualSlots == null || outputPalletVisualSlots.Length == 0) return;
            int visible = goodCount == 0 ? 0 : ((goodCount - 1) % outputPalletVisualSlots.Length) + 1;
            for (int i = 0; i < outputPalletVisualSlots.Length; i++)
            {
                if (outputPalletVisualSlots[i] != null)
                    outputPalletVisualSlots[i].SetActive(i < visible);
            }
        }
    }
}
