using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.EventSystems;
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
        public Material epiActiveBodyMat;
        public Material epiActiveHelmetMat;
        public LineRenderer spaghettiLine;
        public bool showSpaghettiTrail = false; // Opcional (desligado por padrão — ativar com [T] ou no Minimapa!)
        public Animator characterAnimator;

        [Header("Movimentação & Câmera")]
        public float moveSpeed = 4.6f;
        public float gravity = -18f;
        public float camDist = 4.4f;
        public float camPitch = 18f;
        public float camYaw = 180f;
        public bool firstPersonMode;
        public bool mouseLookLocked;

        public MvpInteractable NearestInteractable { get; private set; }
        public string LastToastMessage { get; private set; }
        public float ToastTimer { get; private set; }

        private CharacterController _cc;
        private float _velY;
        private Vector3 _spawnPos;
        private Quaternion _spawnRot;
        private Vector3 _lastSpaghettiPos;
        private int _spaghettiCount;
        private Renderer[] _playerRenderers;
        private PlayerEpiVisualController _epiVisuals;
        private readonly System.Collections.Generic.List<Material> _clonedBodyMats = new System.Collections.Generic.List<Material>();
        private readonly System.Collections.Generic.List<Material> _clonedHelmetMats = new System.Collections.Generic.List<Material>();
        private bool _materialsCached;
        private bool _hasCustomAvatarPreset;
        private Color _presetBodyColor = new Color(0.18f, 0.44f, 0.86f);
        private Color _presetHelmetColor = new Color(0.96f, 0.78f, 0.10f);

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (orbitalCamera == null) orbitalCamera = Camera.main;
            _epiVisuals = GetComponent<PlayerEpiVisualController>();
            if (_epiVisuals == null) _epiVisuals = gameObject.AddComponent<PlayerEpiVisualController>();
            _spawnPos = transform.position;
            _spawnRot = transform.rotation;
            _lastSpaghettiPos = transform.position;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _clonedBodyMats.Count; i++)
                if (_clonedBodyMats[i] != null) Destroy(_clonedBodyMats[i]);
            for (int i = 0; i < _clonedHelmetMats.Count; i++)
                if (_clonedHelmetMats[i] != null) Destroy(_clonedHelmetMats[i]);
            _clonedBodyMats.Clear();
            _clonedHelmetMats.Clear();
        }

        public void ResetToLockerRoomSpawn()
        {
            if (SittableSeat.ActiveSeat != null) SittableSeat.ActiveSeat.StandUp();
            if (_cc != null) _cc.enabled = false;
            transform.position = _spawnPos;
            transform.rotation = _spawnRot;
            if (_cc != null) _cc.enabled = true;
            _velY = 0f;
            camYaw = _spawnRot.eulerAngles.y;
            camPitch = 15f;
            _lastSpaghettiPos = _spawnPos;
            if (spaghettiLine != null)
            {
                spaghettiLine.alignment = LineAlignment.TransformZ;
                spaghettiLine.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                spaghettiLine.positionCount = 1;
                spaghettiLine.SetPosition(0, new Vector3(_spawnPos.x, 0.04f, _spawnPos.z));
                spaghettiLine.enabled = showSpaghettiTrail;
                _spaghettiCount = 1;
            }
            ApplyEpiVisual(false);
        }

        private void Start()
        {
            _playerRenderers = GetComponentsInChildren<Renderer>(true);
            if (epiVisualGroup != null) epiVisualGroup.SetActive(false);
            if (_epiVisuals != null)
            {
                _epiVisuals.InitializeIfNeeded();
                _epiVisuals.SyncFromSession(runner != null ? runner.Session : null);
            }
            if (spaghettiLine != null)
            {
                spaghettiLine.alignment = LineAlignment.TransformZ;
                spaghettiLine.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                spaghettiLine.positionCount = 1;
                spaghettiLine.SetPosition(0, new Vector3(transform.position.x, 0.04f, transform.position.z));
                spaghettiLine.enabled = showSpaghettiTrail;
                _spaghettiCount = 1;
            }
            if (FindFirstObjectByType<MobileTouchControlsHud>() == null)
                gameObject.AddComponent<MobileTouchControlsHud>();
            if (GetComponent<PlayerCarryAndWristTablet>() == null)
                gameObject.AddComponent<PlayerCarryAndWristTablet>();
            if (GetComponent<WaypointArrowGuide>() == null)
                gameObject.AddComponent<WaypointArrowGuide>();
            ShowToast("PraxisVirtual Pro (Unity 6)! Arraste o mouse (esq/dir) ou use Q/R para girar a câmera · [V] 1ª/3ª Pessoa · [T] Linha Espaguete · [E] Interagir.");
        }

        public bool ToggleSpaghettiTrail()
        {
            showSpaghettiTrail = !showSpaghettiTrail;
            if (spaghettiLine != null) spaghettiLine.enabled = showSpaghettiTrail;
            if (showSpaghettiTrail && runner != null && runner.Session != null && runner.Session.missoesBlocos != null)
                runner.Session.missoesBlocos["B1_E03_TRAIL_ON"] = true;
            ShowToast(showSpaghettiTrail
                ? "Trilha Espaguete 3D ATIVADA no piso! (Aperte [T] para ocultar novamente)"
                : "Trilha Espaguete 3D OCULTADA (distância e mapa 2D continuam sendo registrados).", 4.0f);
            return showSpaghettiTrail;
        }

        public void ToggleFirstPerson()
        {
            firstPersonMode = !firstPersonMode;
            if (firstPersonMode)
            {
                camYaw = transform.eulerAngles.y;
                camPitch = 2f;
            }
            else
            {
                camPitch = Mathf.Clamp(camPitch, 6f, 65f);
            }
            SetSelfVisible(!firstPersonMode);
            UpdateCameraTransform(SittableSeat.ActiveSeat != null);
            ShowToast(firstPersonMode
                ? "Câmera: 1ª Pessoa (Olhos do Aprendiz) — arraste o mouse ou aperte C para girar livre!"
                : "Câmera: 3ª Pessoa Orbital.", 3.5f);
        }

        private void EnsureMaterialInstancesCached()
        {
            if (_materialsCached) return;
            if (_playerRenderers == null || _playerRenderers.Length == 0)
                _playerRenderers = GetComponentsInChildren<Renderer>(true);
            if (_playerRenderers == null) return;

            foreach (var r in _playerRenderers)
            {
                if (r == null) continue;
                var shared = r.sharedMaterials;
                bool needsClone = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    string mn = shared[i].name.ToLowerInvariant();
                    if (mn.Contains("body") || mn.Contains("helmet") || mn.Contains("helnet"))
                    {
                        needsClone = true;
                        break;
                    }
                }
                if (!needsClone) continue;

                var inst = r.materials; // instancia UMA única vez!
                for (int i = 0; i < inst.Length; i++)
                {
                    if (inst[i] == null) continue;
                    string mn = inst[i].name.ToLowerInvariant();
                    if (mn.Contains("body")) _clonedBodyMats.Add(inst[i]);
                    else if (mn.Contains("helmet") || mn.Contains("helnet")) _clonedHelmetMats.Add(inst[i]);
                }
            }
            _materialsCached = true;
        }

        public void ApplyAvatarTintPreset(Color bodyTint, Color helmetTint)
        {
            _hasCustomAvatarPreset = true;
            _presetBodyColor = bodyTint;
            _presetHelmetColor = helmetTint;
            if (_epiVisuals != null)
            {
                _epiVisuals.SetUniformPreset(bodyTint, helmetTint);
                _epiVisuals.SyncFromSession(runner != null ? runner.Session : null);
                return;
            }
            EnsureMaterialInstancesCached();

            for (int i = 0; i < _clonedBodyMats.Count; i++)
            {
                var m = _clonedBodyMats[i];
                if (m == null) continue;
                m.SetColor("_BaseColor", bodyTint);
                if (m.HasProperty("_Color")) m.SetColor("_Color", bodyTint);
            }
            for (int i = 0; i < _clonedHelmetMats.Count; i++)
            {
                var m = _clonedHelmetMats[i];
                if (m == null) continue;
                m.SetColor("_BaseColor", helmetTint);
                if (m.HasProperty("_Color")) m.SetColor("_Color", helmetTint);
            }
        }

        public void ApplyAvatarAppearance(bool isFemale, Color skinTint, string hairToneName)
        {
            if (_epiVisuals != null)
                _epiVisuals.SetAppearance(isFemale, skinTint, hairToneName);
        }

        public void SyncEpiVisualsFromSession()
        {
            if (_epiVisuals != null)
                _epiVisuals.SyncFromSession(runner != null ? runner.Session : null);
        }

        public void ApplyEpiVisual(bool equipped)
        {
            if (epiVisualGroup != null) epiVisualGroup.SetActive(equipped);
            if (_epiVisuals != null)
            {
                if (runner != null && runner.Session != null) _epiVisuals.SyncFromSession(runner.Session);
                else _epiVisuals.SetBasicEquipped(equipped);
                return;
            }
            if (!equipped) return;
            if (_playerRenderers == null || _playerRenderers.Length == 0)
                _playerRenderers = GetComponentsInChildren<Renderer>(true);
            if (_playerRenderers == null) return;

            // Preserva o perfil escolhido pelo aprendiz no Login! Apenas realça nitidez/EPI sem sobrescrever para azul/amarelo padrão.
            if (_hasCustomAvatarPreset)
            {
                ApplyAvatarTintPreset(_presetBodyColor, _presetHelmetColor);
                return;
            }

            foreach (var r in _playerRenderers)
            {
                if (r == null) continue;
                var shared = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    string mn = shared[i].name.ToLowerInvariant();
                    if (mn.Contains("body") && epiActiveBodyMat != null)
                    {
                        shared[i] = epiActiveBodyMat;
                        changed = true;
                    }
                    else if ((mn.Contains("helmet") || mn.Contains("helnet")) && epiActiveHelmetMat != null)
                    {
                        shared[i] = epiActiveHelmetMat;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = shared;
            }
        }

        public void SetForceBodyVisible(bool forceVisible)
        {
            SetSelfVisible(forceVisible || !firstPersonMode);
        }

        private void SetSelfVisible(bool visible)
        {
            var carry = GetComponent<PlayerCarryAndWristTablet>();
            if (carry != null) carry.SetHiddenForFirstPerson(!visible);
            if (_epiVisuals != null)
            {
                _epiVisuals.SetHiddenForFirstPerson(!visible);
                return;
            }
            if (_playerRenderers == null) return;
            foreach (var r in _playerRenderers)
            {
                if (r != null) r.enabled = visible;
            }
        }

        public void ShowToast(string msg, float seconds = 5.0f)
        {
            LastToastMessage = msg;
            ToastTimer = seconds;
        }

        private void Update()
        {
            if (ToastTimer > 0f) ToastTimer -= Time.deltaTime;

            // Pausa movimentação WASD quando um painel de missão, Diálogo NPC, Dispenser EPI, Vistoria 5S/E03, Login/Analytics/Docente está aberto ou dirigindo veículo!
            if (MissionStationModal.IsAnyOpen || NpcDialogOverlay.IsOpen || EpiDispenserModal.IsOpen || Audit5SModal.IsOpen || DiagnosticStopModal.IsOpen || MaintenancePcmModal.IsAnyOpen || InstrumentationLabModal.IsAnyOpen || InjectionMachineModal.IsAnyOpen || ProductionStationsModal.IsAnyOpen || MvpIndustrialHud.IsUiBlockingMovement || ForkliftDrivable.ActiveDriver != null || GolfCartDrivable.ActiveDriver != null)
            {
                if (mouseLookLocked)
                {
                    mouseLookLocked = false;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                if (characterAnimator != null) characterAnimator.SetFloat("Speed", 0f, 0.1f, Time.deltaTime);
                return;
            }

            // Quando sentado em poltrona/banco/cadeira SENAI, mantém câmera 1ª/3ª pessoa 100% responsiva e pausa WASD!
            if (SittableSeat.ActiveSeat != null)
            {
                ReadInput(out _, out _, out _, out float sDx, out float sDy, out float sScroll, out float sYaw, out bool sToggleView, out _);
                if (sToggleView) ToggleFirstPerson();
                camYaw += sDx * 0.28f + sYaw * 95f * Time.deltaTime;
                camPitch = Mathf.Clamp(camPitch - sDy * 0.22f, firstPersonMode ? -45f : -8f, 65f);
                camDist = Mathf.Clamp(camDist - sScroll * 0.5f, 1.6f, 10.0f);
                if (characterAnimator != null) characterAnimator.SetFloat("Speed", 0f, 0.1f, Time.deltaTime);
                NearestInteractable = null;
                UpdateCameraTransform(true);
                return;
            }

            ReadInput(out float moveX, out float moveZ, out bool interactPressed, out float mouseDx, out float mouseDy, out float scroll, out float keyYaw, out bool toggleView, out bool toggleMouseLock);

            if (toggleView) ToggleFirstPerson();

            if (toggleMouseLock)
            {
                mouseLookLocked = !mouseLookLocked;
                Cursor.lockState = mouseLookLocked ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !mouseLookLocked;
                ShowToast(mouseLookLocked
                    ? "Mouse Livre ATIVADO (mova o mouse para olhar 360° · aperte C ou ESC para soltar o cursor)."
                    : "Cursor liberado para clicar no HUD.", 3.5f);
            }

            // Girar câmera com arraste do mouse (botão esquerdo OU direito), mouse livre (C) ou teclas Q / R!
            camYaw += mouseDx * 0.28f + keyYaw * 95f * Time.deltaTime;
            float minPitch = firstPersonMode ? -55f : -8f;
            float maxPitch = firstPersonMode ? 55f : 68f;
            camPitch = Mathf.Clamp(camPitch - mouseDy * 0.22f, minPitch, maxPitch);
            camDist = Mathf.Clamp(camDist - scroll * 0.5f, 1.8f, 14.0f);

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

            // Rede de proteção anti-queda: impede permanentemente qualquer queda para fora do cenário!
            if (transform.position.y < -2.2f)
            {
                _velY = 0f;
                _cc.enabled = false;
                transform.position = new Vector3(-12.35f, 0.12f, -29.20f);
                _cc.enabled = true;
                ShowToast("Retornando à Portaria Principal da Fábrica (limite perimetral de segurança).", 4.0f);
            }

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
                    spaghettiLine.SetPosition(_spaghettiCount - 1, new Vector3(transform.position.x, 0.04f, transform.position.z));
                }
            }

            // Detecta ponto interativo [E] mais próximo (se estiver empurrando carrinho, [E] solta o carrinho primeiro!)
            NearestInteractable = PushCartInteractable.ActiveCart != null ? null : FindNearestInteractable();
            if (interactPressed && PushCartInteractable.ActiveCart == null && NearestInteractable != null)
            {
                NearestInteractable.TriggerInteract(this, runner);
            }

            UpdateCameraTransform(false);
        }

        private void UpdateCameraTransform(bool isSeated)
        {
            // Posiciona câmera: 1ª Pessoa (Olhos do Aprendiz) OU 3ª Pessoa Orbital com SphereCast anti-parede/anti-teto!
            if (orbitalCamera == null) return;

            Quaternion rot = Quaternion.Euler(camPitch, camYaw, 0f);
            if (firstPersonMode)
            {
                float eyeH = isSeated ? 1.32f : 1.62f;
                Vector3 eyePos = transform.position + Vector3.up * eyeH + (rot * Vector3.forward) * 0.10f;
                orbitalCamera.transform.position = eyePos;
                orbitalCamera.transform.rotation = rot;
                if (!isSeated) transform.rotation = Quaternion.Euler(0f, camYaw, 0f);
            }
            else
            {
                Vector3 pivot = transform.position + Vector3.up * (isSeated ? 1.25f : 1.55f);
                Vector3 backDir = -(rot * Vector3.forward);
                float safeDist = camDist;
                if (Physics.SphereCast(pivot, 0.22f, backDir, out RaycastHit hit, camDist))
                {
                    if (!hit.transform.IsChildOf(transform))
                        safeDist = Mathf.Max(0.85f, hit.distance - 0.18f);
                }
                Vector3 desiredPos = pivot + backDir * safeDist;
                desiredPos.x = Mathf.Clamp(desiredPos.x, -54.0f, 142.0f);
                desiredPos.y = Mathf.Clamp(desiredPos.y, 0.5f, 12.0f);
                desiredPos.z = Mathf.Clamp(desiredPos.z, -50.0f, 43.0f);
                orbitalCamera.transform.position = desiredPos;
                orbitalCamera.transform.LookAt(pivot);
            }
        }

        private MvpInteractable FindNearestInteractable()
        {
            MvpInteractable best = null;
            float bestDist = float.MaxValue;
            Vector3 fromEye = transform.position + Vector3.up * 1.48f;
            string activeCen = (runner != null && runner.Session != null) ? runner.Session.cenarioAtivo : "";
            int curE03Step = (activeCen == "B1_ANTES" && runner != null && runner.Session != null)
                ? DiagnosticStopModal.GetCurrentStepNumber(runner.Session) : 0;
            int curE04Step = (activeCen == "B1_DEPOIS" && runner != null && runner.Session != null)
                ? DiagnosticStopModal.GetCurrentE04StepNumber(runner.Session) : 0;
            foreach (var item in MvpInteractable.All)
            {
                if (item == null || !item.isActiveAndEnabled) continue;
                // No ENC 04 (B1_DEPOIS), os pontos 5S do ENC 02 ficam ocultos para não confundir com as 4 Melhorias Pareto!
                if (item.kind == InteractableKind.Obstacle5S && activeCen == "B1_DEPOIS") continue;

                // Etapas da Jornada E03 (B1_ANTES) e 4 Melhorias Pareto E04 (B1_DEPOIS): apenas o anel ativo em sequência!
                if (item.kind == InteractableKind.DiagnosticStopE03)
                {
                    if (activeCen == "B1_ANTES")
                    {
                        var mk = item.GetComponent<DiegeticStationMarker>();
                        if (mk != null && mk.sequenceNumber > 0 && mk.sequenceNumber != curE03Step) continue;
                    }
                    else if (activeCen == "B1_DEPOIS")
                    {
                        int e04Seq = DiagnosticStopModal.GetE04StepNumberForItemId(item.itemId);
                        if (e04Seq <= 0 || e04Seq != curE04Step) continue;
                    }
                    else continue;
                }
                float d = Vector3.Distance(transform.position, item.transform.position);
                if (d <= item.interactRadius && d < bestDist)
                {
                    // Checa se existe parede sólida bloqueando a linha de visão (evita falar com Fernanda atrás da parede do banheiro!)
                    if (IsBlockedByWall(fromEye, item)) continue;
                    bestDist = d;
                    best = item;
                }
            }
            return best;
        }

        private bool IsBlockedByWall(Vector3 fromEye, MvpInteractable target)
        {
            Vector3 toEye = target.transform.position + Vector3.up * 1.48f;
            Vector3 dir = toEye - fromEye;
            float len = dir.magnitude;
            if (len < 0.35f) return false;

            var hits = Physics.RaycastAll(fromEye, dir / len, len - 0.15f);
            for (int i = 0; i < hits.Length; i++)
            {
                var tr = hits[i].transform;
                if (tr == null) continue;
                if (tr.IsChildOf(transform) || tr.IsChildOf(target.transform)) continue;
                string low = tr.name.ToLowerInvariant();
                if (low.Contains("parede") || low.Contains("div_") || low.Contains("vidro") || low.Contains("mureta") || low.Contains("wall"))
                    return true;
            }
            return false;
        }

        private void ReadInput(out float mx, out float mz, out bool interact, out float dx, out float dy, out float scroll,
            out float keyYaw, out bool toggleView, out bool toggleMouseLock)
        {
            mx = 0f; mz = 0f; interact = false; dx = 0f; dy = 0f; scroll = 0f; keyYaw = 0f; toggleView = false; toggleMouseLock = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) mz += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) mz -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mx += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mx -= 1f;
                if (kb.qKey.isPressed) keyYaw -= 1f;
                if (kb.rKey.isPressed) keyYaw += 1f;
                interact = kb.eKey.wasPressedThisFrame;
                toggleView = kb.vKey.wasPressedThisFrame;
                toggleMouseLock = kb.cKey.wasPressedThisFrame || (mouseLookLocked && kb.escapeKey.wasPressedThisFrame);
            }
            var ms = Mouse.current;
            if (ms != null)
            {
                Vector2 mPos = ms.position.ReadValue();
                bool overLeftHud = mPos.x < 245f && mPos.y > Screen.height - 460f;
                bool overTopHud = mPos.y > Screen.height - 96f;
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                bool dragLeft = !MobileTouchControlsHud.IsEnabled && ms.leftButton.isPressed && !overLeftHud && !overTopHud && !overUi;
                if (mouseLookLocked || ms.rightButton.isPressed || dragLeft)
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
            if (Input.GetKey(KeyCode.Q)) keyYaw -= 1f;
            if (Input.GetKey(KeyCode.R)) keyYaw += 1f;
            interact = Input.GetKeyDown(KeyCode.E);
            toggleView = Input.GetKeyDown(KeyCode.V);
            toggleMouseLock = Input.GetKeyDown(KeyCode.C) || (mouseLookLocked && Input.GetKeyDown(KeyCode.Escape));
            bool overUiLegacy = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool dragLeft = !MobileTouchControlsHud.IsEnabled && Input.GetMouseButton(0) && !overUiLegacy && Input.mousePosition.x > 245f && Input.mousePosition.y < Screen.height - 96f;
            if (mouseLookLocked || Input.GetMouseButton(1) || dragLeft)
            {
                dx = Input.GetAxis("Mouse X") * 12f;
                dy = Input.GetAxis("Mouse Y") * 12f;
            }
            scroll = Input.GetAxis("Mouse ScrollWheel") * 4f;
#endif
            // Fusão com Controles Táteis Mobile / Tablet (Joystick Virtual + Arraste de Câmera + Botões)
            if (MobileTouchControlsHud.IsEnabled)
            {
                Vector2 tMove = MobileTouchControlsHud.MoveInput;
                mx = Mathf.Clamp(mx + tMove.x, -1f, 1f);
                mz = Mathf.Clamp(mz + tMove.y, -1f, 1f);
                keyYaw += MobileTouchControlsHud.KeyYawInput;
                Vector2 tLook = MobileTouchControlsHud.ConsumeLookDelta();
                dx += tLook.x;
                dy += tLook.y;
                scroll += MobileTouchControlsHud.ConsumeZoomDelta();
                if (MobileTouchControlsHud.ConsumeInteractPressed()) interact = true;
                if (MobileTouchControlsHud.ConsumeCameraTogglePressed()) toggleView = true;
            }
        }
    }
}
