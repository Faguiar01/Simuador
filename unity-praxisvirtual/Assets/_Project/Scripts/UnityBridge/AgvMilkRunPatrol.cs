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
        public float cruiseSpeed = 2.1f;
        public float turnSpeed = 5.0f;
        public Light beaconLight;

        private int _index;

        private void Update()
        {
            if (waypoints == null || waypoints.Length < 2) return;

            bool broken = runner != null && runner.LatestSnapshot != null && runner.LatestSnapshot.MilkRunPaused;
            bool paused = runner != null && runner.Session != null && runner.Session.rodadaStatus == "pausada";

            if (beaconLight != null)
            {
                beaconLight.color = broken ? Color.red : new Color(1.0f, 0.65f, 0.05f);
                beaconLight.intensity = broken
                    ? 2.2f + Mathf.Sin(Time.time * 12f) * 1.2f
                    : 1.4f + Mathf.Sin(Time.time * 4f) * 0.4f;
            }

            if (broken || paused) return;

            Vector3 target = waypoints[_index];
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude < 0.12f)
            {
                _index = (_index + 1) % waypoints.Length;
                return;
            }

            Vector3 dir = toTarget.normalized;
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
            transform.position += dir * (cruiseSpeed * Time.deltaTime);
        }
    }
}
