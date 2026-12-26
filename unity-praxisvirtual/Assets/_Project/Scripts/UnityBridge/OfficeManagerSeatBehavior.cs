using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Faz gerentes e coordenadores de escritório (Financeiro, RH, Marketing, etc.) trabalharem
    /// sentados atrás da própria mesa e se levantarem suavemente virando-se para receber o aprendiz
    /// quando ele se aproxima — voltando a se sentar quando o aprendiz sai da sala.
    /// </summary>
    public sealed class OfficeManagerSeatBehavior : MonoBehaviour
    {
        [Header("Posições locais (no pai da sala/ala)")]
        public Vector3 seatedLocalPos;
        public Quaternion seatedLocalRot = Quaternion.identity;
        public Vector3 standLocalPos;
        public Quaternion standLocalRot = Quaternion.identity;

        [Header("Raios e velocidades de transição")]
        public float greetRadius = 3.7f;
        public float sitBackRadius = 5.0f;
        public float moveSpeed = 3.0f;
        public float turnSpeed = 6.5f;

        private SeatedNpcPose _seatedPose;
        private MvpPlayerController _player;
        private bool _isStanding;

        private void Awake()
        {
            _seatedPose = GetComponent<SeatedNpcPose>();
            transform.localPosition = seatedLocalPos;
            transform.localRotation = seatedLocalRot;
            if (_seatedPose != null) _seatedPose.enabled = true;
            _isStanding = false;
        }

        private void Update()
        {
            if (_player == null)
            {
                _player = FindFirstObjectByType<MvpPlayerController>();
                if (_player == null) return;
            }

            Vector3 pWorld = _player.transform.position;
            Vector3 myWorld = transform.position;
            float dy = Mathf.Abs(pWorld.y - myWorld.y);
            float dx = pWorld.x - myWorld.x;
            float dz = pWorld.z - myWorld.z;
            float distXZ = Mathf.Sqrt(dx * dx + dz * dz);

            bool sameFloor = dy < 1.85f;
            bool dialogOpen = NpcDialogOverlay.IsOpen;

            if (!_isStanding)
            {
                if (sameFloor && distXZ <= greetRadius)
                {
                    _isStanding = true;
                    if (_seatedPose != null) _seatedPose.enabled = false;
                }
            }
            else
            {
                if ((!sameFloor || distXZ >= sitBackRadius) && !dialogOpen)
                {
                    _isStanding = false;
                }
            }

            float dt = Time.deltaTime;
            if (_isStanding)
            {
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, standLocalPos, moveSpeed * dt);

                Vector3 lookDir = new Vector3(pWorld.x - transform.position.x, 0f, pWorld.z - transform.position.z);
                if (lookDir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetWorldRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetWorldRot, turnSpeed * dt);
                }
            }
            else
            {
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, seatedLocalPos, moveSpeed * dt);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, seatedLocalRot, turnSpeed * dt);

                if (Vector3.Distance(transform.localPosition, seatedLocalPos) < 0.04f &&
                    Quaternion.Angle(transform.localRotation, seatedLocalRot) < 4.5f)
                {
                    transform.localPosition = seatedLocalPos;
                    transform.localRotation = seatedLocalRot;
                    if (_seatedPose != null && !_seatedPose.enabled)
                        _seatedPose.enabled = true;
                }
            }
        }
    }
}
