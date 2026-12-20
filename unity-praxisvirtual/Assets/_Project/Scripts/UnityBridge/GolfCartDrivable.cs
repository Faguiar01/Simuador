using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Carrinho Elétrico Utilitário (tipo Golfe) para circulação no Anel Viário 360° da Área Externa do Complexo PRAXIS / SENAI!
    /// Controles: W/S Acelerar/Ré · A/D Direção (rodas dianteiras esterçam!) · B Buzina · L Faróis LED · V 1ª/3ª Pessoa · E/ESC Estacionar.
    /// </summary>
    public sealed class GolfCartDrivable : MonoBehaviour
    {
        public static GolfCartDrivable ActiveDriver { get; private set; }
        public static int LastToggleFrame { get; private set; }

        [Header("Parâmetros do Carrinho Elétrico")]
        public string vehicleLabel = "Carrinho Elétrico PRAXIS · Tour Externo";
        public float maxForwardSpeed = 10.5f;
        public float maxReverseSpeed = 4.6f;
        public float acceleration = 9.5f;
        public float brakingDecel = 14.0f;
        public float turnSpeedDeg = 76f;
        public Vector3 driverSeatOffset = new Vector3(-0.34f, 0.24f, -0.14f);

        [Header("Referências Visuais Animadas")]
        public Transform frontLeftSteerPivot;
        public Transform frontRightSteerPivot;
        public Transform steeringWheelTransform;
        public Transform beaconTransform;
        public List<Transform> wheelRollNodes = new List<Transform>();
        public List<Light> headlightSpots = new List<Light>();
        public List<Renderer> headlightLensRenderers = new List<Renderer>();

        private MvpPlayerController _driver;
        private CharacterController _driverCc;
        private Transform _boneSpine, _boneLUpLeg, _boneRUpLeg, _boneLLowLeg, _boneRLowLeg;
        private Transform _boneLUpArm, _boneRUpArm, _boneLLowArm, _boneRLowArm;
        private float _currentSpeed;
        private float _steerVisualAngle;
        private bool _headlightsOn = true;
        private bool _firstPersonCam;
        private float _camYaw;
        private float _camPitch = 16f;
        private float _camDist = 5.4f;

        // Limites externos seguros do Anel Viário 360° (dentro do gradil perimetral sólido!)
        private const float MinCampusX = -50.8f;
        private const float MaxCampusX = 137.4f;
        private const float MinCampusZ = -46.5f;
        private const float MaxCampusZ = 37.6f;

        public void EnterCart(MvpPlayerController player)
        {
            if (ActiveDriver != null || ForkliftDrivable.ActiveDriver != null || Time.frameCount <= LastToggleFrame) return;
            if (player == null) return;

            ActiveDriver = this;
            LastToggleFrame = Time.frameCount;
            _driver = player;
            _driverCc = player.GetComponent<CharacterController>();
            if (_driverCc != null) _driverCc.enabled = false;

            _driver.transform.SetParent(transform, true);
            _driver.transform.localPosition = driverSeatOffset;
            _driver.transform.localRotation = Quaternion.identity;
            _firstPersonCam = false;
            _driver.SetForceBodyVisible(true);

            if (_driver.characterAnimator != null)
            {
                _driver.characterAnimator.SetFloat("Speed", 0f);
                CacheDriverHumanoidBones(_driver.characterAnimator);
            }

            _currentSpeed = 0f;
            _camYaw = transform.eulerAngles.y;
            IndustrialAudioEngine.PlayChime(true);
            _driver.ShowToast(
                "[CARRINHO ELÉTRICO PRAXIS LIGADO · ANEL VIÁRIO 360°]\n" +
                "W/S: Acelerar/Ré | A/D: Virar | V: Câmera 1ª/3ª | L: Farol | B: Buzina | E/ESC: Descer", 7.0f);
        }

        public void ExitCart()
        {
            if (ActiveDriver != this || _driver == null) return;

            Transform oldRoot = transform.root;
            _driver.transform.SetParent(oldRoot, true);

            Vector3 exitPos = transform.position - transform.right * 1.45f;
            if (IsExitPointBlocked(exitPos))
                exitPos = transform.position + transform.right * 1.45f;
            if (IsExitPointBlocked(exitPos))
                exitPos = transform.position - transform.forward * 2.15f;

            exitPos.x = Mathf.Clamp(exitPos.x, MinCampusX, MaxCampusX);
            exitPos.z = Mathf.Clamp(exitPos.z, MinCampusZ, MaxCampusZ);
            exitPos.y = SampleGroundY(exitPos, transform.position.y) + 0.08f;

            _driver.transform.position = exitPos;
            _driver.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (_driverCc != null) _driverCc.enabled = true;
            _driver.SetForceBodyVisible(false);

            IndustrialAudioEngine.PlayChime(true);
            _driver.ShowToast("Carrinho Elétrico estacionado com freio de mão acionado.", 3.5f);

            _currentSpeed = 0f;
            _driver = null;
            ActiveDriver = null;
            LastToggleFrame = Time.frameCount;
        }

        private void CacheDriverHumanoidBones(Animator anim)
        {
            _boneSpine = _boneLUpLeg = _boneRUpLeg = _boneLLowLeg = _boneRLowLeg = null;
            _boneLUpArm = _boneRUpArm = _boneLLowArm = _boneRLowArm = null;
            if (anim == null || !anim.isHuman) return;
            _boneSpine   = anim.GetBoneTransform(HumanBodyBones.Spine);
            _boneLUpLeg  = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            _boneRUpLeg  = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            _boneLLowLeg = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            _boneRLowLeg = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            _boneLUpArm  = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _boneRUpArm  = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _boneLLowArm = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _boneRLowArm = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
        }

        private void LateUpdate()
        {
            if (ActiveDriver != this || _driver == null) return;
            Quaternion seatThigh = Quaternion.AngleAxis(-82f, transform.right);
            Quaternion seatKnee  = Quaternion.AngleAxis( 82f, transform.right);
            Quaternion leanFwd   = Quaternion.AngleAxis(  4f, transform.right);
            Quaternion reachArm  = Quaternion.AngleAxis(-44f, transform.right);
            Quaternion bendElbow = Quaternion.AngleAxis(-24f, transform.right);

            if (_boneSpine != null) _boneSpine.rotation = leanFwd * _boneSpine.rotation;
            if (_boneLUpLeg != null) _boneLUpLeg.rotation = seatThigh * _boneLUpLeg.rotation;
            if (_boneRUpLeg != null) _boneRUpLeg.rotation = seatThigh * _boneRUpLeg.rotation;
            if (_boneLLowLeg != null) _boneLLowLeg.rotation = seatKnee * _boneLLowLeg.rotation;
            if (_boneRLowLeg != null) _boneRLowLeg.rotation = seatKnee * _boneRLowLeg.rotation;
            if (_boneLUpArm != null) _boneLUpArm.rotation = reachArm * _boneLUpArm.rotation;
            if (_boneRUpArm != null) _boneRUpArm.rotation = reachArm * _boneRUpArm.rotation;
            if (_boneLLowArm != null) _boneLLowArm.rotation = bendElbow * _boneLLowArm.rotation;
            if (_boneRLowArm != null) _boneRLowArm.rotation = bendElbow * _boneRLowArm.rotation;
        }

        private void Update()
        {
            if (beaconTransform != null && ActiveDriver == this)
                beaconTransform.Rotate(Vector3.up, 260f * Time.deltaTime, Space.Self);

            if (ActiveDriver != this || _driver == null) return;
            if (Time.frameCount <= LastToggleFrame) return;

            ReadInput(out float throttle, out float steer, out bool exitPressed, out bool hornPressed,
                out bool lightsPressed, out bool camToggle, out float mdx, out float mdy, out float scroll);

            if (exitPressed)
            {
                ExitCart();
                return;
            }

            if (hornPressed)
            {
                IndustrialAudioEngine.PlayChime(false);
                _driver.ShowToast("BEEP-BEEP! Buzina elétrica acionada no pátio externo.", 2.2f);
            }

            if (lightsPressed)
            {
                _headlightsOn = !_headlightsOn;
                ApplyHeadlightsState();
                _driver.ShowToast(_headlightsOn ? "Faróis LED LIGADOS." : "Faróis LED DESLIGADOS.", 2.0f);
            }

            if (camToggle)
            {
                _firstPersonCam = !_firstPersonCam;
                _driver.SetForceBodyVisible(!_firstPersonCam);
                _driver.ShowToast(_firstPersonCam ? "Câmera do Motorista (1ª Pessoa)" : "Câmera Externa Orbital (3ª Pessoa)", 2.2f);
            }

            // Aceleração elétrica suave e frenagem regenerativa
            if (Mathf.Abs(throttle) > 0.05f)
            {
                float targetSpeed = throttle > 0f ? throttle * maxForwardSpeed : throttle * maxReverseSpeed;
                float rate = (Mathf.Sign(targetSpeed) != Mathf.Sign(_currentSpeed) && Mathf.Abs(_currentSpeed) > 0.2f)
                    ? brakingDecel
                    : acceleration;
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, rate * Time.deltaTime);
            }
            else
            {
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, 0f, brakingDecel * 0.65f * Time.deltaTime);
            }

            // Esterçamento visual das rodas dianteiras e do volante
            float targetSteer = steer * 28f;
            _steerVisualAngle = Mathf.Lerp(_steerVisualAngle, targetSteer, Time.deltaTime * 10f);
            if (frontLeftSteerPivot != null) frontLeftSteerPivot.localRotation = Quaternion.Euler(0f, _steerVisualAngle, 0f);
            if (frontRightSteerPivot != null) frontRightSteerPivot.localRotation = Quaternion.Euler(0f, _steerVisualAngle, 0f);
            if (steeringWheelTransform != null) steeringWheelTransform.localRotation = Quaternion.Euler(28f, 0f, -_steerVisualAngle * 2.4f);

            // Direção do chassi proporcional à velocidade
            if (Mathf.Abs(_currentSpeed) > 0.15f)
            {
                float dirSign = _currentSpeed >= 0f ? 1f : -1f;
                float speedFactor = Mathf.Clamp01(Mathf.Abs(_currentSpeed) / 3.2f);
                float yawDelta = steer * turnSpeedDeg * speedFactor * dirSign * Time.deltaTime;
                transform.Rotate(0f, yawDelta, 0f);
                if (!_firstPersonCam) _camYaw += yawDelta * 0.65f;
            }

            float moveStep = _currentSpeed * Time.deltaTime;
            Vector3 nextPos = transform.position + transform.forward * moveStep;
            nextPos.x = Mathf.Clamp(nextPos.x, MinCampusX, MaxCampusX);
            nextPos.z = Mathf.Clamp(nextPos.z, MinCampusZ, MaxCampusZ);
            float targetGroundY = SampleGroundY(nextPos, transform.position.y);
            nextPos.y = Mathf.Lerp(transform.position.y, targetGroundY, Time.deltaTime * 14f);

            bool blocked = Mathf.Abs(moveStep) > 0.0005f && HasSolidObstacle(nextPos);
            if (!blocked)
            {
                transform.position = nextPos;
                float rollDeg = (moveStep / 0.23f) * Mathf.Rad2Deg;
                for (int i = 0; i < wheelRollNodes.Count; i++)
                {
                    if (wheelRollNodes[i] != null)
                        wheelRollNodes[i].Rotate(Vector3.right, rollDeg, Space.Self);
                }
            }
            else
            {
                _currentSpeed = 0f;
            }

            UpdateCamera(mdx, mdy, scroll);
        }

        private void ApplyHeadlightsState()
        {
            for (int i = 0; i < headlightSpots.Count; i++)
                if (headlightSpots[i] != null) headlightSpots[i].enabled = _headlightsOn;
            for (int i = 0; i < headlightLensRenderers.Count; i++)
            {
                var r = headlightLensRenderers[i];
                if (r != null && r.material != null)
                    r.material.SetColor("_EmissionColor", _headlightsOn ? new Color(1.0f, 0.96f, 0.84f) * 2.5f : Color.black);
            }
        }

        private void UpdateCamera(float mdx, float mdy, float scroll)
        {
            var cam = _driver.orbitalCamera != null ? _driver.orbitalCamera : Camera.main;
            if (cam == null) return;

            if (_firstPersonCam)
            {
                _camYaw += mdx * 0.22f;
                _camPitch = Mathf.Clamp(_camPitch - mdy * 0.18f, -20f, 30f);
                Vector3 eye = transform.TransformPoint(driverSeatOffset + new Vector3(0f, 1.18f, 0.12f));
                cam.transform.position = eye;
                cam.transform.rotation = Quaternion.Euler(_camPitch, transform.eulerAngles.y + Mathf.DeltaAngle(transform.eulerAngles.y, _camYaw) * 0.15f, 0f);
                return;
            }

            _camYaw += mdx * 0.26f;
            _camPitch = Mathf.Clamp(_camPitch - mdy * 0.20f, 8f, 55f);
            _camDist = Mathf.Clamp(_camDist - scroll * 0.5f, 3.6f, 11.0f);

            Vector3 pivot = transform.position + Vector3.up * 1.48f;
            Quaternion rot = Quaternion.Euler(_camPitch, _camYaw, 0f);
            Vector3 backDir = -(rot * Vector3.forward);
            float safeDist = _camDist;
            if (Physics.SphereCast(pivot, 0.25f, backDir, out RaycastHit hit, _camDist))
            {
                if (!hit.transform.IsChildOf(transform))
                    safeDist = Mathf.Max(2.2f, hit.distance - 0.20f);
            }
            Vector3 camPos = pivot + backDir * safeDist;
            camPos.x = Mathf.Clamp(camPos.x, MinCampusX - 1.5f, MaxCampusX + 1.5f);
            camPos.y = Mathf.Clamp(camPos.y, targetGroundSafeY(camPos.y), 12.0f);
            camPos.z = Mathf.Clamp(camPos.z, MinCampusZ - 1.5f, MaxCampusZ + 1.5f);
            cam.transform.position = camPos;
            cam.transform.LookAt(pivot);
        }

        private float targetGroundSafeY(float y) => Mathf.Max(transform.position.y + 0.65f, y);

        private float SampleGroundY(Vector3 xzPos, float fallbackY)
        {
            Vector3 origin = new Vector3(xzPos.x, fallbackY + 1.6f, xzPos.z);
            var hits = Physics.RaycastAll(origin, Vector3.down, 4.0f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = -100f;
            for (int i = 0; i < hits.Length; i++)
            {
                var tr = hits[i].transform;
                if (tr == null || tr.IsChildOf(transform)) continue;
                if (_driver != null && tr.IsChildOf(_driver.transform)) continue;
                if (hits[i].point.y > bestY && hits[i].point.y <= fallbackY + 0.65f)
                    bestY = hits[i].point.y;
            }
            return bestY > -50f ? Mathf.Clamp(bestY, -0.50f, 0.30f) : fallbackY;
        }

        private bool IsExitPointBlocked(Vector3 worldPos)
        {
            Collider[] hits = Physics.OverlapSphere(worldPos + Vector3.up * 1.0f, 0.45f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i];
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (_driver != null && c.transform.IsChildOf(_driver.transform)) continue;
                string cn = c.name.ToLowerInvariant();
                if (IsDrivableSurfaceName(cn)) continue;
                return true;
            }
            return false;
        }

        private bool HasSolidObstacle(Vector3 testPos)
        {
            Vector3 halfExt = new Vector3(0.64f, 0.62f, 1.18f);
            Collider[] hits = Physics.OverlapBox(testPos + Vector3.up * 0.92f, halfExt, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i];
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (_driver != null && c.transform.IsChildOf(_driver.transform)) continue;
                string cn = c.name.ToLowerInvariant();
                if (IsDrivableSurfaceName(cn)) continue;
                return true;
            }
            return false;
        }

        private static bool IsDrivableSurfaceName(string cn)
        {
            return cn.Contains("asfalto") || cn.Contains("patio") || cn.Contains("piso") || cn.Contains("floor")
                || cn.Contains("rampa") || cn.Contains("calcada") || cn.Contains("balanca") || cn.Contains("gramado")
                || cn.Contains("anel_viario") || cn.Contains("seguranca_campus");
        }

        private static void ReadInput(out float throttle, out float steer, out bool exitPressed, out bool hornPressed,
            out bool lightsPressed, out bool camToggle, out float mdx, out float mdy, out float scroll)
        {
            throttle = steer = mdx = mdy = scroll = 0f;
            exitPressed = hornPressed = lightsPressed = camToggle = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                exitPressed   = kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame;
                hornPressed   = kb.bKey.wasPressedThisFrame;
                lightsPressed = kb.lKey.wasPressedThisFrame;
                camToggle     = kb.vKey.wasPressedThisFrame;
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (!MobileTouchControlsHud.IsEnabled && (mouse.rightButton.isPressed || mouse.leftButton.isPressed))
                {
                    Vector2 d = mouse.delta.ReadValue();
                    mdx = d.x; mdy = d.y;
                }
                scroll = mouse.scroll.ReadValue().y * 0.01f;
            }
#else
            throttle = Input.GetAxis("Vertical");
            steer = Input.GetAxis("Horizontal");
            exitPressed   = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape);
            hornPressed   = Input.GetKeyDown(KeyCode.B);
            lightsPressed = Input.GetKeyDown(KeyCode.L);
            camToggle     = Input.GetKeyDown(KeyCode.V);
            if (!MobileTouchControlsHud.IsEnabled && (Input.GetMouseButton(1) || Input.GetMouseButton(0)))
            {
                mdx = Input.GetAxis("Mouse X") * 10f;
                mdy = Input.GetAxis("Mouse Y") * 10f;
            }
            scroll = Input.GetAxis("Mouse ScrollWheel");
#endif
            if (MobileTouchControlsHud.IsEnabled)
            {
                Vector2 tm = MobileTouchControlsHud.MoveInput;
                throttle = Mathf.Clamp(throttle + tm.y, -1f, 1f);
                steer    = Mathf.Clamp(steer + tm.x, -1f, 1f);
                Vector2 tl = MobileTouchControlsHud.ConsumeLookDelta();
                mdx += tl.x + MobileTouchControlsHud.KeyYawInput * 18f;
                mdy += tl.y;
                scroll += MobileTouchControlsHud.ConsumeZoomDelta();
                if (MobileTouchControlsHud.ConsumeInteractPressed()) exitPressed = true;
                if (MobileTouchControlsHud.ConsumeHornPressed()) hornPressed = true;
                if (MobileTouchControlsHud.ConsumeLightsPressed()) lightsPressed = true;
                if (MobileTouchControlsHud.ConsumeCameraTogglePressed()) camToggle = true;
            }
        }
    }
}
