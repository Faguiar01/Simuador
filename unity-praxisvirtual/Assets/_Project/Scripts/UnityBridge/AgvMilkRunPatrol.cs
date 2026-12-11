using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador realista do AGV autônomo (Palletrobot.prefab) realizando rota Milk Run
    /// contínua entre Galpão 2 (Picking/Kanban) e Galpão 1 (Linhas A, B e C):
    /// - Nunca trava em colisores laterais fixos do prédio/estantes (sensor LiDAR focado em pessoas, empilhadeiras e obstáculos no corredor!)
    /// - Freia instantaneamente com farol vermelho piscante se o aprendiz ou empilhadeira entrar na frente e retoma ao liberar!
    /// - Reage ao estado do FactorySimEngine (pausa em falha Milk Run / Crise Total).
    /// </summary>
    public sealed class AgvMilkRunPatrol : MonoBehaviour
    {
        public SimulationRunner runner;
        public Vector3[] waypoints;
        public float cruiseSpeed = 2.35f;
        public float turnSpeed = 5.5f;
        public float safetySensorRange = 1.95f;
        public float stationStopSeconds = 2.0f;
        public Light beaconLight;

        private int _index;
        private bool _blockedByActor;
        private float _stationPauseTimer;
        private Transform _playerTf;

        private void Start()
        {
            if (runner == null) runner = FindFirstObjectByType<SimulationRunner>();
            var player = FindFirstObjectByType<MvpPlayerController>();
            if (player != null) _playerTf = player.transform;
            if (waypoints != null && waypoints.Length >= 2)
            {
                // Inicia mirando no próximo waypoint adiante do ponto de nascimento
                _index = 1;
            }
        }

        private void Update()
        {
            if (waypoints == null || waypoints.Length < 2) return;

            bool broken = runner != null && runner.LatestSnapshot != null && runner.LatestSnapshot.MilkRunPaused;
            bool paused = runner != null && runner.Session != null && runner.Session.rodadaStatus == "pausada";

            if (beaconLight != null)
            {
                bool stoppingAtStation = _stationPauseTimer > 0f && !broken && !_blockedByActor;
                beaconLight.color = (broken || _blockedByActor)
                    ? Color.red
                    : (stoppingAtStation ? new Color(0.10f, 0.85f, 0.45f) : new Color(1.0f, 0.65f, 0.05f));
                beaconLight.intensity = (broken || _blockedByActor)
                    ? 2.6f + Mathf.Sin(Time.time * 12f) * 1.2f
                    : 1.6f + Mathf.Sin(Time.time * 4f) * 0.4f;
            }

            if (broken || paused) return;

            if (_stationPauseTimer > 0f)
            {
                _stationPauseTimer -= Time.deltaTime;
                return;
            }

            Vector3 target = waypoints[_index];
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude < 0.20f)
            {
                _index = (_index + 1) % waypoints.Length;
                _stationPauseTimer = stationStopSeconds;
                return;
            }

            Vector3 dir = toTarget.normalized;
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);

            // Sensor LiDAR NR-12 calibrado: freia diante do aprendiz, empilhadeiras ou NPCs cruzando a faixa — nunca trava em paredes/piso!
            _blockedByActor = DetectDynamicActorAhead(dir);
            if (_blockedByActor) return;

            Vector3 next = transform.position + dir * (cruiseSpeed * Time.deltaTime);
            next.y = 0f;
            transform.position = next;
        }

        private bool DetectDynamicActorAhead(Vector3 dir)
        {
            // 1. Checagem direta do aprendiz (garante freio suave NR-12 antes de encostar!)
            if (_playerTf != null && ForkliftDrivable.ActiveDriver == null)
            {
                Vector3 toP = _playerTf.position - transform.position;
                toP.y = 0f;
                float dist = toP.magnitude;
                if (dist < safetySensorRange && dist > 0.01f)
                {
                    float dot = Vector3.Dot(dir, toP / dist);
                    if (dot > 0.40f || dist < 1.05f) return true;
                }
            }

            // 2. Checagem via SphereCast estritamente para empilhadeiras e NPCs caminhantes à frente no corredor
            Vector3 origin = transform.position + Vector3.up * 0.78f;
            RaycastHit[] hits = Physics.SphereCastAll(origin, 0.36f, dir, safetySensorRange, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                if (col.transform.IsChildOf(transform)) continue;

                if (col.GetComponentInParent<MvpPlayerController>() != null) return true;
                if (col.GetComponentInParent<ForkliftDrivable>() != null) return true;
                if (col.GetComponentInParent<NpcPatrolWalker>() != null) return true;
            }
            return false;
        }
    }
}
