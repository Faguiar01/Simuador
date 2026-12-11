using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador leve de caminhada autônoma para NPCs (Engenheiros do CCO, Operadores de Chão de Fábrica e Logística):
    /// - Alterna suavemente entre Walking.fbx e Standing2.fbx via parâmetro "Speed" do Animator
    /// - Faz pequenas pausas naturais em cada ponto de inspeção/estação e espera educadamente se o aprendiz passar na frente!
    /// - Custo quase zero de CPU (sem NavMeshAgent pesado — mantém 60+ FPS).
    /// </summary>
    public sealed class NpcPatrolWalker : MonoBehaviour
    {
        public Vector3[] waypoints;
        public float walkSpeed = 1.35f;
        public float turnSpeed = 6.5f;
        public float pauseAtPointSec = 2.8f;

        private Animator _anim;
        private Transform _playerTf;
        private int _index;
        private float _pauseTimer;

        private void Awake()
        {
            _anim = GetComponentInChildren<Animator>();
        }

        private void Start()
        {
            var p = FindFirstObjectByType<MvpPlayerController>();
            if (p != null) _playerTf = p.transform;
            _pauseTimer = Random.Range(0.4f, 1.8f);
        }

        private void Update()
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                SetAnimSpeed(0f);
                return;
            }

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= Time.deltaTime;
                SetAnimSpeed(0f);
                return;
            }

            Vector3 target = waypoints[_index];
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude < 0.09f)
            {
                _index = (_index + 1) % waypoints.Length;
                _pauseTimer = pauseAtPointSec + Random.Range(-0.5f, 1.2f);
                SetAnimSpeed(0f);
                return;
            }

            Vector3 dir = toTarget.normalized;

            // Respeita espaço pessoal do aprendiz (para suavemente se o aprendiz estiver bem na frente)
            if (_playerTf != null)
            {
                Vector3 toPlayer = _playerTf.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude < 1.35f * 1.35f && Vector3.Dot(dir, toPlayer.normalized) > 0.35f)
                {
                    SetAnimSpeed(0f);
                    return;
                }
            }

            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
            transform.position += dir * (walkSpeed * Time.deltaTime);
            SetAnimSpeed(1f);
        }

        private void SetAnimSpeed(float spd)
        {
            if (_anim != null)
            {
                _anim.SetFloat("Speed", spd, 0.12f, Time.deltaTime);
            }
        }
    }
}
