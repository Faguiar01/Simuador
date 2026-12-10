using PraxisVirtual.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador 3ª pessoa jogável para o MVP Unity 6 (compatível com New Input System e Legacy Input):
    /// - WASD / Setas para caminhar, botão direito do mouse para orbitar câmera, scroll para zoom
    /// - Tecla E para interagir com Vestiário NR-06, 8 desvios 5S e 4 Chefias (JOTA)
    /// - Registra distância real e desenha o Diagrama Espaguete 3D no piso!
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class MvpPlayerController : MonoBehaviour
    {
        public SimulationRunner runner;
        public Camera orbitalCamera;
        public GameObject epiVisualGroup;
        public LineRenderer spaghettiLine;
        public Animator characterAnimator;

        [Header("Movimentação & Câmera")]
        public float moveSpeed = 4.6f;
        public float gravity = -18f;
        public float camDist = 5.4f;
        public float camPitch = 20f;
        public float camYaw = 180f;

        public MvpInteractable NearestInteractable { get; private set; }
        public string LastToastMessage { get; private set; }
        public float ToastTimer { get; private set; }

        private CharacterController _cc;
        private float _velY;
        private Vector3 _lastSpaghettiPos;
        private int _spaghettiCount;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (orbitalCamera == null) orbitalCamera = Camera.main;
            _lastSpaghettiPos = transform.position;
        }

        private void Start()
        {
            if (epiVisualGroup != null) epiVisualGroup.SetActive(false);
            if (spaghettiLine != null)
            {
                spaghettiLine.positionCount = 1;
                spaghettiLine.SetPosition(0, new Vector3(transform.position.x, 0.08f, transform.position.z));
                _spaghettiCount = 1;
            }
            ShowToast("Bem-vindo ao PraxisVirtual Pro (Unity 6)! Vá até o Vestiário NR-06 [E] para equipar EPIs.");
        }

        public void ShowToast(string msg, float seconds = 5.0f)
        {
            LastToastMessage = msg;
            ToastTimer = seconds;
        }

        private void Update()
        {
            if (ToastTimer > 0f) ToastTimer -= Time.deltaTime;

            ReadInput(out float moveX, out float moveZ, out bool interactPressed, out float mouseDx, out float mouseDy, out float scroll);

            // Câmera orbital (segurar botão direito do mouse para girar)
            camYaw += mouseDx * 0.25f;
            camPitch = Mathf.Clamp(camPitch - mouseDy * 0.2f, 12f, 68f);
            camDist = Mathf.Clamp(camDist - scroll * 0.5f, 3.0f, 14.0f);

            // Movimentação relativa à câmera
            Quaternion yawRot = Quaternion.Euler(0f, camYaw, 0f);
            Vector3 fwd = yawRot * Vector3.forward;
            Vector3 right = yawRot * Vector3.right;
            Vector3 move = (fwd * moveZ + right * moveX);
            if (move.sqrMagnitude > 1f) move.Normalize();

            if (move.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(move, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 10f);
            }

            if (_cc.isGrounded && _velY < 0f) _velY = -2f;
            _velY += gravity * Time.deltaTime;

            Vector3 velocity = move * moveSpeed + Vector3.up * _velY;
            _cc.Move(velocity * Time.deltaTime);

            if (characterAnimator != null)
            {
                float animSpeed = move.magnitude;
                characterAnimator.SetFloat("Speed", animSpeed, 0.1f, Time.deltaTime);
            }

            // Atualiza Diagrama Espaguete & Distância
            Vector3 flatNow = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 flatPrev = new Vector3(_lastSpaghettiPos.x, 0f, _lastSpaghettiPos.z);
            float step = Vector3.Distance(flatNow, flatPrev);
            if (step >= 0.35f)
            {
                _lastSpaghettiPos = transform.position;
                if (runner != null && runner.Session != null)
                {
                    if (runner.Session.rodadaAtual == "Antes") runner.Session.distanciaAntesM += step;
                    else runner.Session.distanciaDepoisM += step;
                }
                if (spaghettiLine != null && _spaghettiCount < 2000)
                {
                    _spaghettiCount++;
                    spaghettiLine.positionCount = _spaghettiCount;
                    spaghettiLine.SetPosition(_spaghettiCount - 1, new Vector3(transform.position.x, 0.08f, transform.position.z));
                }
            }

            // Detecta ponto interativo [E] mais próximo
            NearestInteractable = FindNearestInteractable();
            if (interactPressed && NearestInteractable != null)
            {
                NearestInteractable.TriggerInteract(this, runner);
            }

            // Posiciona câmera orbital (mantendo dentro dos limites internos do galpão 68x44m)
            if (orbitalCamera != null)
            {
                Quaternion rot = Quaternion.Euler(camPitch, camYaw, 0f);
                Vector3 pivot = transform.position + Vector3.up * 1.55f;
                Vector3 desiredPos = pivot - (rot * Vector3.forward * camDist);
                desiredPos.x = Mathf.Clamp(desiredPos.x, -33.2f, 33.2f);
                desiredPos.y = Mathf.Clamp(desiredPos.y, 0.7f, 8.6f);
                desiredPos.z = Mathf.Clamp(desiredPos.z, -20.8f, 21.8f);
                orbitalCamera.transform.position = desiredPos;
                orbitalCamera.transform.LookAt(pivot);
            }
        }

        private MvpInteractable FindNearestInteractable()
        {
            MvpInteractable best = null;
            float bestDist = float.MaxValue;
            foreach (var item in MvpInteractable.All)
            {
                if (item == null || !item.isActiveAndEnabled) continue;
                float d = Vector3.Distance(transform.position, item.transform.position);
                if (d <= item.interactRadius && d < bestDist)
                {
                    bestDist = d;
                    best = item;
                }
            }
            return best;
        }

        private static void ReadInput(out float mx, out float mz, out bool interact, out float dx, out float dy, out float scroll)
        {
            mx = 0f; mz = 0f; interact = false; dx = 0f; dy = 0f; scroll = 0f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) mz += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) mz -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mx += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mx -= 1f;
                interact = kb.eKey.wasPressedThisFrame;
            }
            var ms = Mouse.current;
            if (ms != null)
            {
                if (ms.rightButton.isPressed)
                {
                    Vector2 delta = ms.delta.ReadValue();
                    dx = delta.x;
                    dy = delta.y;
                }
                scroll = ms.scroll.ReadValue().y * 0.01f;
            }
#else
            mx = Input.GetAxisRaw("Horizontal");
            mz = Input.GetAxisRaw("Vertical");
            interact = Input.GetKeyDown(KeyCode.E);
            if (Input.GetMouseButton(1))
            {
                dx = Input.GetAxis("Mouse X") * 12f;
                dy = Input.GetAxis("Mouse Y") * 12f;
            }
            scroll = Input.GetAxis("Mouse ScrollWheel") * 4f;
#endif
        }
    }
}
