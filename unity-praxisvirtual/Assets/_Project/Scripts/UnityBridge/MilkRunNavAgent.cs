using UnityEngine;
using UnityEngine.AI;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador NavMesh do Rebocador Milk Run / Empilhadeira na planta Unity 6:
    /// - Percorre os waypoints do corredor amarelo (S3 -> Linhas A/B/C -> S3)
    /// - Pausa automaticamente quando há crise de atraso Milk Run no FactorySimEngine
    /// - Desacelera e freia por segurança NR-11 quando o avatar do aprendiz está à frente!
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class MilkRunNavAgent : MonoBehaviour
    {
        public SimulationRunner runner;
        public Transform playerTransform;
        public Transform[] routeWaypoints;
        public float baseSpeed = 2.4f;
        public float safetyStopDistance = 2.3f;
        public float safetySlowDistance = 4.2f;
        public AudioSource warningBeepAudio;

        private NavMeshAgent _agent;
        private int _currentIdx;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = baseSpeed;
        }

        private void Start()
        {
            if (routeWaypoints != null && routeWaypoints.Length > 0)
            {
                _agent.SetDestination(routeWaypoints[0].position);
            }
        }

        private void Update()
        {
            if (routeWaypoints == null || routeWaypoints.Length == 0) return;

            bool crisisPaused = runner != null && runner.LatestSnapshot != null && runner.LatestSnapshot.MilkRunPaused;
            float distPlayer = playerTransform != null
                ? Vector3.Distance(transform.position, playerTransform.position)
                : 99f;

            if (crisisPaused || distPlayer < safetyStopDistance)
            {
                _agent.isStopped = true;
                if (distPlayer < safetyStopDistance && warningBeepAudio != null && !warningBeepAudio.isPlaying)
                    warningBeepAudio.Play();
                return;
            }

            _agent.isStopped = false;
            bool kanbanBoost = runner != null && runner.Engine != null && runner.Engine.Modifiers.B4KanbanOk;
            float speedMult = kanbanBoost ? 1.25f : 0.95f;
            if (distPlayer < safetySlowDistance) speedMult *= 0.45f;
            _agent.speed = baseSpeed * speedMult;

            if (!_agent.pathPending && _agent.remainingDistance < 0.6f)
            {
                _currentIdx = (_currentIdx + 1) % routeWaypoints.Length;
                _agent.SetDestination(routeWaypoints[_currentIdx].position);
            }
        }
    }
}
