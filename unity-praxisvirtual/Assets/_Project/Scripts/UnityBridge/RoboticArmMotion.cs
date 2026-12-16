using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador cinemático suave do Braço Robótico Industrial 6-Eixos (Célula Smart 4.0 · Linha C):
    /// - Suporta TANTO o Arm.prefab fotorrealista do Unity Factory (via IK Target com ArmIK real!)
    ///   quanto o fallback articulado
    /// - Sincronizado ao vivo com o estado da Linha_C no FactorySimEngine e com a Cortina de Luz NR-12 [E]!
    /// </summary>
    public sealed class RoboticArmMotion : MonoBehaviour
    {
        public SimulationRunner runner;
        public string lineId = "Linha_C";

        [Header("Modo Real Unity Factory (Arm.prefab + ArmIK)")]
        public Transform ikTarget;
        public Vector3 ikRadius = new Vector3(0.45f, 0.22f, 0.45f);

        [Header("Modo Articulado Fallback")]
        public Transform baseTurret;
        public Transform lowerArm;
        public Transform upperArm;
        public Transform wristHead;

        public float cycleSpeed = 1.25f;
        public bool nr12SafetyStopped;

        private float _phase;
        private Vector3 _ikCenterLocal;
        private bool _ikInit;

        private void Start()
        {
            if (ikTarget != null)
            {
                _ikCenterLocal = ikTarget.localPosition;
                _ikInit = true;
            }
        }

        private void Update()
        {
            if (nr12SafetyStopped || MaintenancePcmModal.IsLineStoppedForMaintenance(lineId)) return;

            float speedMult = 1.0f;
            if (runner != null && runner.LatestSnapshot != null && runner.LatestSnapshot.Lines.TryGetValue(lineId, out var line))
            {
                speedMult = line.VisualStatus switch
                {
                    AndonVisualStatus.Normal => 1.0f,
                    AndonVisualStatus.Alerta => 0.45f,
                    _ => 0f
                };
            }

            if (speedMult <= 0.001f) return;

            _phase += Time.deltaTime * cycleSpeed * speedMult;

            // Modo Real Arm.prefab (move o IK Target num arco industrial pick-and-place suave!)
            if (ikTarget != null)
            {
                if (!_ikInit)
                {
                    _ikCenterLocal = ikTarget.localPosition;
                    _ikInit = true;
                }
                float dx = Mathf.Sin(_phase) * ikRadius.x;
                float dy = Mathf.Abs(Mathf.Sin(_phase * 2f)) * ikRadius.y;
                float dz = Mathf.Cos(_phase) * ikRadius.z;
                ikTarget.localPosition = _ikCenterLocal + new Vector3(dx, dy, dz);
                return;
            }

            // Fallback articulado
            if (baseTurret != null)
                baseTurret.localRotation = Quaternion.Euler(0f, Mathf.Sin(_phase) * 58f, 0f);
            if (lowerArm != null)
                lowerArm.localRotation = Quaternion.Euler(14f + Mathf.Sin(_phase * 2f) * 18f, 0f, 0f);
            if (upperArm != null)
                upperArm.localRotation = Quaternion.Euler(-22f - Mathf.Cos(_phase * 2f) * 24f, 0f, 0f);
            if (wristHead != null)
                wristHead.localRotation = Quaternion.Euler(0f, _phase * 65f, 0f);
        }
    }
}
