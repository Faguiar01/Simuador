using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Porta automática industrial dupla de correr acionada por sensor infravermelho de presença:
    /// - Abre suavemente as 2 folhas quando o aprendiz se aproxima (< openRadius) e FECHA automaticamente ao se afastar (> closeRadius)!
    /// - Modo biométrico NR-06 (requireBasicEpi = true -> Portão Bloco 1): SEMPRE trava em VERMELHO em TODOS os 20 encontros
    ///   enquanto o aprendiz tentar sair do Vestiário para a fábrica sem EPI ativo! (Se vier de dentro da fábrica voltando
    ///   para o Vestiário, abre normalmente para nunca prender ninguém.)
    /// - Túnel da Sala SENAI (requiredSessionFlag == KeySenaiQuizPassed): SEMPRE exige assistir à aula do encontro no Telão 4K
    ///   e responder às 5 questões (ou Pular em Modo Docente) em TODOS os 20 encontros!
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
            SetLeafColliders(leftLeaf, true);
            SetLeafColliders(rightLeaf, true);
            UpdateLedVisual();
        }

        private bool IsLockedByEpi()
        {
            if (!requireBasicEpi && string.IsNullOrEmpty(requiredSessionFlag)) return false;
            if (runner == null) runner = FindFirstObjectByType<SimulationRunner>();
            if (runner == null || runner.Session == null) return true;

            // 1. PORTÃO BIOMÉTRICO NR-06 (VESTIÁRIO -> FÁBRICA): OBRIGATÓRIO EM TODOS OS 20 ENCONTROS!
            // Jamais permite entrar no chão de fábrica sem EPI ativo (apenas libera se o jogador já estiver
            // do lado da fábrica Z > porta.z + 0.45 voltando para o Vestiário, evitando ficar preso!).
            if (requireBasicEpi)
            {
                bool epiAtivo = runner.Session.epiEquipado
                    && !SectorEpiCatalog.HasSpecificEpi(runner.Session, SectorEpiCatalog.KeyEpiDevolvidoTurno);
                if (epiAtivo) return false;

                bool returningFromFactoryFloor = _player != null && _player.transform.position.z > transform.position.z + 0.45f;
                return !returningFromFactoryFloor;
            }

            // 2. TÚNEL DA SALA SENAI -> RECEPÇÃO/VESTIÁRIO: OBRIGATÓRIO EM TODOS OS 20 ENCONTROS!
            // Destrava assim que o aluno conclui a aula no Telão 4K + 5 questões do encontro (ou Pular no Modo Docente).
            if (requiredSessionFlag == TrainingBriefingModal.KeySenaiQuizPassed)
            {
                return !SectorEpiCatalog.HasSpecificEpi(runner.Session, TrainingBriefingModal.KeySenaiQuizPassed);
            }

            // 3. Demais travas de integração (ex.: entrevista obrigatória com Eng. Fernanda na Recepção) valem no Encontro 01!
            bool isEncounter1 = string.IsNullOrEmpty(runner.Session.cenarioAtivo) || runner.Session.cenarioAtivo == "B1_DIAG";
            if (unlockAfterEncounter1 && !isEncounter1) return false;

            if (!string.IsNullOrEmpty(requiredSessionFlag) && !SectorEpiCatalog.HasSpecificEpi(runner.Session, requiredSessionFlag))
                return true;

            return false;
        }

        private string BuildLockMessage()
        {
            if (requireBasicEpi)
            {
                return "PORTÃO NR-06 TRAVADO! Ninguém entra na fábrica sem EPI: vista o uniforme no Armário [E] e retire seu Kit Básico na Máquina de EPIs ao lado [E]!";
            }
            if (requiredSessionFlag == TrainingBriefingModal.KeySenaiQuizPassed)
            {
                int enc = runner != null ? runner.GetCurrentEncounterNumber() : 1;
                return $"SALA DE AULA SENAI OBRIGATÓRIA (ENC {enc:00}): Entre na Sala SENAI, sente na carteira [E], assista aos slides do Prof. Fabio no Telão 4K e responda às 5 questões para liberar a fábrica!";
            }
            return !string.IsNullOrEmpty(customLockMessage)
                ? customLockMessage
                : "PORTA AUTOMÁTICA TRAVADA: Conclua a etapa obrigatória antes de prosseguir!";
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
                    _lockToastCooldown = 4.2f;
                    IndustrialAudioEngine.PlayDispenserVend(false);
                    _player.ShowToast(BuildLockMessage(), 7.0f);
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
                bool solid = _openAmount < 0.65f;
                SetLeafColliders(leftLeaf, solid);
                SetLeafColliders(rightLeaf, solid);
            }
            else if (locked && _openAmount <= 0.001f)
            {
                // Garante colisor 100% sólido enquanto trancada (impossível atravessar correndo sem EPI!)
                SetLeafColliders(leftLeaf, true);
                SetLeafColliders(rightLeaf, true);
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
                ? new Color(0.94f, 0.18f, 0.22f)
                : (_isOpen ? new Color(0.08f, 0.90f, 0.52f) : new Color(0.95f, 0.64f, 0.08f));
            if (_ledMat.HasProperty("_BaseColor")) _ledMat.SetColor("_BaseColor", c);
            if (_ledMat.HasProperty("_Color")) _ledMat.SetColor("_Color", c);
            _ledMat.EnableKeyword("_EMISSION");
            if (_ledMat.HasProperty("_EmissionColor")) _ledMat.SetColor("_EmissionColor", c * 2.2f);
        }
    }
}
