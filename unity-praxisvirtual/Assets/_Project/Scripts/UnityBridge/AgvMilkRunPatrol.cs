using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador leve do AGV autônomo (Palletrobot.prefab) realizando rota Milk Run
    /// contínua entre Almoxarifado S3 e Linhas A, B e C, reagindo ao estado do FactorySimEngine
    /// (pausa durante falha de Milk Run / Crise Total e gira farol de alerta).
    /// </summary>
    public sealed class AgvMilkRunPatrol : MonoBehaviour
    {
        public SimulationRunner runner;
        public Vector3[] waypoints;
        public float cruiseSpeed = 2.0f;
        public float turnSpeed = 5.0f;
        public float safetySensorRange = 2.35f;
        public float stationStopSeconds = 2.2f;
        public Light beaconLight;

        private int _index;
        private bool _blockedByObstacle;
        private float _stationPauseTimer;

        private void Update()
        {
            if (waypoints == null || waypoints.Length < 2) return;

            bool broken = runner != null && runner.LatestSnapshot != null && runner.LatestSnapshot.MilkRunPaused;
            bool paused = runner != null && runner.Session != null && runner.Session.rodadaStatus == "pausada";

            if (beaconLight != null)
            {
                bool stoppingAtStation = _stationPauseTimer > 0f && !broken && !_blockedByObstacle;
                beaconLight.color = (broken || _blockedByObstacle)
                    ? Color.red
                    : (stoppingAtStation ? new Color(0.10f, 0.85f, 0.45f) : new Color(1.0f, 0.65f, 0.05f));
                beaconLight.intensity = (broken || _blockedByObstacle)
                    ? 2.4f + Mathf.Sin(Time.time * 12f) * 1.2f
                    : 1.5f + Mathf.Sin(Time.time * 4f) * 0.4f;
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

            if (toTarget.sqrMagnitude < 0.16f)
            {
                _index = (_index + 1) % waypoints.Length;
                _stationPauseTimer = stationStopSeconds;
                return;
            }

            Vector3 dir = toTarget.normalized;
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);

            // Sensor LiDAR de segurança NR-12: freia automaticamente diante de empilhadeira, aprendiz, paletes ou colunas!
            _blockedByObstacle = DetectObstacleAhead(dir);
            if (_blockedByObstacle) return;

            transform.position += dir * (cruiseSpeed * Time.deltaTime);
        }

        private bool DetectObstacleAhead(Vector3 dir)
        {
            Vector3 origin = transform.position + Vector3.up * 0.65f;
            RaycastHit[] hits = Physics.SphereCastAll(origin, 0.62f, dir, safetySensorRange, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                if (col.transform.IsChildOf(transform)) continue;
                string cn = col.name.ToLowerInvariant();
                if (cn.Contains("piso") || cn.Contains("floor") || cn.Contains("faixa")) continue;
                return true;
            }
            return false;
        }
    }
}
