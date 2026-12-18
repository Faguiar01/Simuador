using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Porta automática industrial dupla de correr acionada por sensor infravermelho de presença:
    /// - Abre suavemente as 2 folhas quando o aprendiz se aproxima (< openRadius) e FECHA automaticamente ao se afastar (> closeRadius)!
    /// - Modo biométrico opcional (requireBasicEpi = true para o Portão Bloco 1): trava em VERMELHO sem EPI NR-06 e destrava
    ///   automaticamente por sensor assim que o Kit Básico é retirado (abrindo e fechando na saída E na volta do turno!).
    /// </summary>
    public sealed class SensorSlidingDoor : MonoBehaviour
    {
        public Transform leftLeaf;
        public Transform rightLeaf;
        public Renderer sensorLedRenderer;
        public SimulationRunner runner;
        public bool requireBasicEpi;
        public bool unlockAfterEncounter1 = true;
        public string requiredSessionFlag;
        public string customLockMessage;
        public float slideDistance = 1.15f;
        public float openRadius = 1.85f;
        public float closeRadius = 2.35f;
        public float slideSpeed = 4.6f;

        private Vector3 _leftClosedPos;
        private Vector3 _rightClosedPos;
        private bool _isOpen;
        private bool _wasLockedVisual;
        private float _openAmount;
        private float _lockToastCooldown;
        private MvpPlayerController _player;
        private Material _ledMat;

        private void Start()
        {
            if (leftLeaf != null)  _leftClosedPos  = leftLeaf.localPosition;
            if (rightLeaf != null) _rightClosedPos = rightLeaf.localPosition;
            if (runner == null) runner = FindFirstObjectByType<SimulationRunner>();
            _player = FindFirstObjectByType<MvpPlayerController>();

            if (sensorLedRenderer != null)
            {
                _ledMat = sensorLedRenderer.material;
                UpdateLedVisual();
            }
        }

        private void OnDestroy()
        {
            if (_ledMat != null) Destroy(_ledMat);
        }

        public void ForceCloseAndRefresh()
        {
            _isOpen = false;
            _openAmount = 0f;
            if (leftLeaf != null)  leftLeaf.localPosition  = _leftClosedPos;
            if (rightLeaf != null) rightLeaf.localPosition = _rightClosedPos;
            UpdateLedVisual();
        }

        private bool IsLockedByEpi()
        {
            if (!requireBasicEpi && string.IsNullOrEmpty(requiredSessionFlag)) return false;
            if (runner == null) runner = FindFirstObjectByType<SimulationRunner>();
            if (runner == null || runner.Session == null) return true;
            // A partir do Encontro 2 (cenarioAtivo != B1_DIAG), todas as portas por sensor podem abrir livremente!
            bool isEncounter1 = string.IsNullOrEmpty(runner.Session.cenarioAtivo) || runner.Session.cenarioAtivo == "B1_DIAG";
            if (unlockAfterEncounter1 && !isEncounter1) return false;
            if (!string.IsNullOrEmpty(requiredSessionFlag) && !SectorEpiCatalog.HasSpecificEpi(runner.Session, requiredSessionFlag))
                return true;
            if (requireBasicEpi)
            {
                bool epiAtivo = runner.Session.epiEquipado
                    && !SectorEpiCatalog.HasSpecificEpi(runner.Session, SectorEpiCatalog.KeyEpiDevolvidoTurno);
                if (!epiAtivo) return true;
            }
            return false;
        }

        private void Update()
        {
            if (_player == null)
            {
                _player = FindFirstObjectByType<MvpPlayerController>();
                if (_player == null) return;
            }
            if (_lockToastCooldown > 0f) _lockToastCooldown -= Time.deltaTime;

            bool locked = IsLockedByEpi();
            if (locked != _wasLockedVisual)
            {
                _wasLockedVisual = locked;
                UpdateLedVisual();
            }

            Vector3 delta = _player.transform.position - transform.position;
            delta.y = 0f;
            float dist = delta.magnitude;

            if (locked)
            {
                if (_isOpen)
                {
                    _isOpen = false;
                    UpdateLedVisual();
                }
                if (dist < openRadius && _lockToastCooldown <= 0f)
                {
                    _lockToastCooldown = 4.5f;
                    IndustrialAudioEngine.PlayDispenserVend(false);
                    string lockMsg = !string.IsNullOrEmpty(customLockMessage)
                        ? customLockMessage
                        : "PORTA AUTOMÁTICA TRAVADA (NR-06): Retire seu Kit Básico na Máquina de EPIs ao lado [E] para liberar o sensor!";
                    _player.ShowToast(lockMsg, 6.5f);
                }
            }
            else
            {
                bool nextOpen = _isOpen ? (dist < closeRadius) : (dist < openRadius);
                if (nextOpen != _isOpen)
                {
                    _isOpen = nextOpen;
                    UpdateLedVisual();
                    IndustrialAudioEngine.PlayUiClick();
                }
            }

            float target = _isOpen ? 1f : 0f;
            if (Mathf.Abs(_openAmount - target) > 0.001f)
            {
                _openAmount = Mathf.MoveTowards(_openAmount, target, Time.deltaTime * slideSpeed);
                if (leftLeaf != null)
                    leftLeaf.localPosition = _leftClosedPos + Vector3.left * (slideDistance * _openAmount);
                if (rightLeaf != null)
                    rightLeaf.localPosition = _rightClosedPos + Vector3.right * (slideDistance * _openAmount);
                // Desativa colisores das folhas quando >65% abertas para passagem fluida sem enroscar ao correr!
                bool solid = _openAmount < 0.65f;
                SetLeafColliders(leftLeaf, solid);
                SetLeafColliders(rightLeaf, solid);
            }
        }

        private static void SetLeafColliders(Transform leaf, bool enabled)
        {
            if (leaf == null) return;
            var cols = leaf.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
                if (cols[i] != null && cols[i].enabled != enabled) cols[i].enabled = enabled;
        }

        private void UpdateLedVisual()
        {
            if (_ledMat == null) return;
            bool locked = IsLockedByEpi();
            Color c = locked
                ? new Color(0.94f, 0.18f, 0.22f) // Vermelho: travada aguardando EPI NR-06
                : (_isOpen ? new Color(0.08f, 0.90f, 0.52f) : new Color(0.95f, 0.64f, 0.08f)); // Verde aberta / Âmbar pronta
            if (_ledMat.HasProperty("_BaseColor")) _ledMat.SetColor("_BaseColor", c);
            if (_ledMat.HasProperty("_Color")) _ledMat.SetColor("_Color", c);
            _ledMat.EnableKeyword("_EMISSION");
            if (_ledMat.HasProperty("_EmissionColor")) _ledMat.SetColor("_EmissionColor", c * 2.2f);
        }
    }
}
