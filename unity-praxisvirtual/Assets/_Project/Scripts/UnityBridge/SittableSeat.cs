using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Permite ao Avatar do Aprendiz sentar naturalmente em poltronas da Recepção, bancos do Vestiário
    /// e sofás do Escritório PCP ao apertar [E], e levantar ao apertar [E], [ESC] ou mover WASD!
    /// Mantém câmera livre para observar o ambiente enquanto sentado (zero atravessamento!).
    /// </summary>
    public sealed class SittableSeat : MonoBehaviour
    {
        public static SittableSeat ActiveSeat { get; private set; }
        public static int LastToggleFrame { get; private set; }

        [Header("Configuração do Assento")]
        public string seatLabel = "Poltrona";
        public Vector3 seatLocalOffset = new Vector3(0f, -0.22f, 0.06f);
        public Vector3 standLocalOffset = new Vector3(0f, 0.06f, 0.85f);
        public float seatFacingLocalYaw = 0f;
        public bool openSenaiTabletOnSit;

        private MvpPlayerController _sitter;
        private CharacterController _cc;
        private Transform _boneLUpLeg, _boneRUpLeg, _boneLLowLeg, _boneRLowLeg;
        private Transform _boneLUpArm, _boneRUpArm, _boneLLowArm, _boneRLowArm;
        private int _satFrame;

        public void SitDown(MvpPlayerController player)
        {
            if (player == null || Time.frameCount <= LastToggleFrame) return;
            if (ActiveSeat != null)
            {
                ActiveSeat.StandUp();
                return;
            }

            ActiveSeat = this;
            LastToggleFrame = Time.frameCount;
            _satFrame = Time.frameCount;
            _sitter = player;
            _cc = player.GetComponent<CharacterController>();
            if (_cc != null) _cc.enabled = false;

            Quaternion worldSeatRot = transform.rotation * Quaternion.Euler(0f, seatFacingLocalYaw, 0f);
            Vector3 worldSeatPos = transform.TransformPoint(seatLocalOffset);
            _sitter.transform.position = worldSeatPos;
            _sitter.transform.rotation = worldSeatRot;

            if (_sitter.characterAnimator != null)
            {
                _sitter.characterAnimator.SetFloat("Speed", 0f);
                CacheBones(_sitter.characterAnimator);
            }

            IndustrialAudioEngine.PlayUiClick();
            if (openSenaiTabletOnSit && TrainingBriefingModal.Instance != null)
            {
                // Enquadra suavemente a câmera para o aprendiz assistir ao Prof. Fabio e ao Telão 4K na frente da sala!
                _sitter.camYaw = worldSeatRot.eulerAngles.y;
                _sitter.camPitch = 6f;
                var runner = FindFirstObjectByType<SimulationRunner>();
                TrainingBriefingModal.Instance.Open(runner, _sitter, openedFromTablet: true, autoSpeak: true);
                _sitter.ShowToast($"Sentado na Sala SENAI ({seatLabel}). Assista ao Prof. Fabio e aos slides no Telão 4K e responda às 5 questões para liberar a fábrica!", 7.0f);
            }
            else
            {
                _sitter.ShowToast($"Sentado em: {seatLabel}. Gire a câmera livremente ou aperte [W/A/S/D], [E] ou [ESC] para levantar.", 5.0f);
            }
        }

        public void StandUp()
        {
            if (ActiveSeat != this || _sitter == null) return;
            LastToggleFrame = Time.frameCount;

            Vector3 worldStandPos = transform.TransformPoint(standLocalOffset);
            worldStandPos.y = Mathf.Max(0.05f, transform.position.y + 0.05f);
            _sitter.transform.position = worldStandPos;
            if (_cc != null) _cc.enabled = true;

            IndustrialAudioEngine.PlayUiClick();
            _sitter.ShowToast($"Levantou de: {seatLabel}.", 2.5f);
            _sitter = null;
            _cc = null;
            ActiveSeat = null;
        }

        private void CacheBones(Animator anim)
        {
            _boneLUpLeg = _boneRUpLeg = _boneLLowLeg = _boneRLowLeg = null;
            _boneLUpArm = _boneRUpArm = _boneLLowArm = _boneRLowArm = null;
            if (anim == null || !anim.isHuman) return;
            _boneLUpLeg  = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            _boneRUpLeg  = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            _boneLLowLeg = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            _boneRLowLeg = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            _boneLUpArm  = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _boneRUpArm  = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _boneLLowArm = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _boneRLowArm = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
        }

        private void Update()
        {
            if (ActiveSeat != this || _sitter == null || Time.frameCount <= _satFrame + 2) return;
            if (MissionStationModal.IsAnyOpen || NpcDialogOverlay.IsOpen || EpiDispenserModal.IsOpen || MaintenancePcmModal.IsAnyOpen || InstrumentationLabModal.IsAnyOpen || InjectionMachineModal.IsAnyOpen || ProductionStationsModal.IsAnyOpen || MvpIndustrialHud.IsUiBlockingMovement)
                return;

            bool wantStand = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                wantStand = kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame
                    || kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame
                    || kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame
                    || kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame
                    || kb.spaceKey.wasPressedThisFrame;
            }
#else
            wantStand = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape)
                || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.S)
                || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.D)
                || Input.GetKeyDown(KeyCode.Space);
#endif
            if (MobileTouchControlsHud.IsEnabled)
            {
                if (MobileTouchControlsHud.ConsumeInteractPressed() || MobileTouchControlsHud.MoveInput.sqrMagnitude > 0.25f)
                    wantStand = true;
            }
            if (wantStand) StandUp();
        }

        private void LateUpdate()
        {
            if (ActiveSeat != this || _sitter == null) return;
            Vector3 right = _sitter.transform.right;
            Vector3 fwd   = _sitter.transform.forward;

            RotateDelta(_boneLUpLeg, right, -82f);
            RotateDelta(_boneRUpLeg, right, -82f);
            RotateDelta(_boneLLowLeg, right, 82f);
            RotateDelta(_boneRLowLeg, right, 82f);
            // Braços relaxados apoiados suavemente sobre o colo/braços da poltrona
            RotateDelta(_boneLUpArm, right, -26f);
            RotateDelta(_boneRUpArm, right, -26f);
            RotateDelta(_boneLUpArm, fwd,   -10f);
            RotateDelta(_boneRUpArm, fwd,    10f);
            RotateDelta(_boneLLowArm, right, -32f);
            RotateDelta(_boneRLowArm, right, -32f);
        }

        private static void RotateDelta(Transform bone, Vector3 axis, float deg)
        {
            if (bone == null || Mathf.Abs(deg) < 0.001f) return;
            bone.rotation = Quaternion.AngleAxis(deg, axis) * bone.rotation;
        }
    }
}
