using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador dirigível NR-11 compatível com AMBAS as Empilhadeiras do Galpão 2:
    /// - Empilhadeira Contrapeso (Forklift.prefab): postura sentada no assento sob a gaiola NR-11
    /// - Empilhadeira Retrátil (Reachlift.prefab): postura em pé na cabine lateral + elevação alta do mastro!
    /// Controles: W/S Avançar/Ré · A/D Direção · R/F Elevar/Abaixar Garfos · G Engatar/Soltar Palete · B Buzina · E/ESC Sair.
    /// </summary>
    public sealed class ForkliftDrivable : MonoBehaviour
    {
        public static ForkliftDrivable ActiveDriver { get; private set; }
        public static int LastToggleFrame { get; private set; }

        [Header("Tipo & Parâmetros NR-11")]
        public bool isReachlift;
        public string vehicleLabel = "Empilhadeira Contrapeso NR-11";
        public float maxSpeed = 5.2f;
        public float turnSpeedDeg = 68f;
        public float forkLiftSpeed = 0.95f;
        public float maxForkHeight = 1.85f;
        public Vector3 driverSeatOffset = new Vector3(0f, 0.22f, -0.78f);
        public Vector3 forkCarryOffset = new Vector3(0f, 0.08f, 1.95f);

        private MvpPlayerController _driver;
        private CharacterController _driverCc;
        private Transform _forkNode;
        private Transform _secondaryMastNode;
        private Vector3 _forkBaseLocalPos;
        private Vector3 _secondaryMastBaseLocalPos;
        private float _forkHeight;
        private ForkliftCarryablePallet _carriedPallet;
        private readonly List<MeshRenderer> _wheelRenderers = new List<MeshRenderer>();
        private MeshRenderer _beaconRenderer;
        private Transform _boneSpine, _boneLUpLeg, _boneRUpLeg, _boneLLowLeg, _boneRLowLeg;
        private Transform _boneLUpArm, _boneRUpArm, _boneLLowArm, _boneRLowArm;
        private float _camYaw;
        private float _camPitch = 20f;
        private float _camDist = 6.2f;

        private void Awake()
        {
            if (isReachlift)
            {
                if (maxForkHeight < 2.2f) maxForkHeight = 2.65f;
                if (string.IsNullOrEmpty(vehicleLabel) || vehicleLabel.Contains("Contrapeso"))
                    vehicleLabel = "Empilhadeira Retrátil NR-11";
            }

            // Localiza mastro dos garfos, mastro telescópico, rodas e giroflex tanto no Forklift quanto no Reachlift!
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                string low = t.name.ToLowerInvariant();
                if (isReachlift)
                {
                    if (low == "rig4mast_4") _forkNode = t;
                    else if (_forkNode == null && low == "rig_mast_3") _forkNode = t;
                    if (low == "rig_mast_2") _secondaryMastNode = t;
                }
                else
                {
                    if (low == "rig_mast_2") _forkNode = t;
                    else if (_forkNode == null && low == "lift_mast_2") _forkNode = t;
                }
            }
            if (_forkNode != null) _forkBaseLocalPos = _forkNode.localPosition;
            if (_secondaryMastNode != null) _secondaryMastBaseLocalPos = _secondaryMastNode.localPosition;

            foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
            {
                string low = mr.name.ToLowerInvariant();
                if (low == "lift_tire_f" || low == "lift_tire_rl" || low == "lift_tire_rr" || low.Contains("tire") || low.Contains("wheel"))
                {
                    _wheelRenderers.Add(mr);
                }
                else if (_beaconRenderer == null && (low == "lift_patolamp_light" || low.Contains("patolamp")))
                {
                    _beaconRenderer = mr;
                }
            }
        }

        public void EnterForklift(MvpPlayerController player, SimulationRunner runner)
        {
            if (ActiveDriver != null || Time.frameCount <= LastToggleFrame) return;
            if (runner != null && runner.Session != null)
            {
                if (!runner.Session.epiEquipado)
                {
                    runner.RecordEpiViolation($"Tentativa de operar {vehicleLabel} sem Kit Básico NR-06");
                    IndustrialAudioEngine.PlayDispenserVend(false);
                    player.ShowToast("BLOQUEADO NR-06 / NR-11: Você ainda está sem EPI! Vá ao Vestiário (Sala 1B), troque-se e retire o Kit Básico NR-06 primeiro.", 7.5f);
                    return;
                }
                if (!SectorEpiCatalog.HasSpecificEpi(runner.Session, SectorEpiCatalog.KeyNr11HelmetVest))
                {
                    EpiDispenserModal.LastRecommendedSpecificKey = SectorEpiCatalog.KeyNr11HelmetVest;
                    runner.RecordAuditEvent("ORIENTACAO_EPI_SETOR", $"{vehicleLabel} exigiu Capacete Classe B + Colete Alta Visibilidade NR-11 (CA 31469).");
                    IndustrialAudioEngine.PlayDispenserVend(false);
                    player.ShowToast($"EPI ESPECÍFICO NR-11 OBRIGATÓRIO: Para operar a {vehicleLabel}, volte ao Dispenser NR-06 no Vestiário (Aba 2) e retire: Capacete Classe B + Colete Alta Visibilidade (CA 31469)!", 8.5f);
                    return;
                }
            }

            ActiveDriver = this;
            LastToggleFrame = Time.frameCount;
            _driver = player;
            _driverCc = player.GetComponent<CharacterController>();
            if (_driverCc != null) _driverCc.enabled = false;

            _driver.transform.SetParent(transform, true);
            _driver.transform.localPosition = driverSeatOffset;
            _driver.transform.localRotation = isReachlift ? Quaternion.Euler(0f, -20f, 0f) : Quaternion.identity;
            if (_driver.characterAnimator != null)
            {
                _driver.characterAnimator.SetFloat("Speed", 0f);
                CacheDriverHumanoidBones(_driver.characterAnimator);
            }

            _camYaw = transform.eulerAngles.y;
            IndustrialAudioEngine.PlayChime(true);
            string checklist = isReachlift
                ? "[CHECKLIST NR-11 OK · RETRÁTIL · Bateria 88% · Buzina/Garfos OK]\nW/S: Andar | A/D: Virar | R/F: Elevar Mastro | G: Engatar Palete | B: Buzina | E: Descer"
                : "[CHECKLIST NR-11 OK · EMPILHADEIRA CONTRAPESO]\nW/S: Andar | A/D: Virar | R/F: Garfos | G: Engatar Palete | B: Buzina | E: Descer";
            _driver.ShowToast(checklist, 7.5f);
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
            Quaternion reachArm  = Quaternion.AngleAxis(-46f, transform.right);
            Quaternion bendElbow = Quaternion.AngleAxis(-22f, transform.right);

            if (!isReachlift)
            {
                // Postura sentada na Empilhadeira Contrapeso
                Quaternion seatThigh = Quaternion.AngleAxis(-84f, transform.right);
                Quaternion seatKnee  = Quaternion.AngleAxis( 84f, transform.right);
                Quaternion leanFwd   = Quaternion.AngleAxis(  6f, transform.right);
                if (_boneSpine != null) _boneSpine.rotation = leanFwd * _boneSpine.rotation;
                if (_boneLUpLeg != null) _boneLUpLeg.rotation = seatThigh * _boneLUpLeg.rotation;
                if (_boneRUpLeg != null) _boneRUpLeg.rotation = seatThigh * _boneRUpLeg.rotation;
                if (_boneLLowLeg != null) _boneLLowLeg.rotation = seatKnee * _boneLLowLeg.rotation;
                if (_boneRLowLeg != null) _boneRLowLeg.rotation = seatKnee * _boneRLowLeg.rotation;
            }
            // Braços estendidos aos comandos/volante em ambos os modelos
            if (_boneLUpArm != null) _boneLUpArm.rotation = reachArm * _boneLUpArm.rotation;
            if (_boneRUpArm != null) _boneRUpArm.rotation = reachArm * _boneRUpArm.rotation;
            if (_boneLLowArm != null) _boneLLowArm.rotation = bendElbow * _boneLLowArm.rotation;
            if (_boneRLowArm != null) _boneRLowArm.rotation = bendElbow * _boneRLowArm.rotation;
        }

        public void ExitForklift()
        {
            if (ActiveDriver != this || _driver == null) return;

            Transform oldRoot = transform.root;
            _driver.transform.SetParent(oldRoot, true);
            Vector3 exitPos = transform.position + transform.right * 1.85f;
            exitPos.y = Mathf.Max(0.08f, transform.position.y + 0.08f);
            exitPos.x = Mathf.Clamp(exitPos.x, -37.5f, 106.0f);
            exitPos.z = Mathf.Clamp(exitPos.z, -19.5f, 20.5f);
            _driver.transform.position = exitPos;
            _driver.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            if (_driverCc != null) _driverCc.enabled = true;
            IndustrialAudioEngine.PlayChime(true);
            _driver.ShowToast($"{vehicleLabel} estacionada com freio acionado (NR-11).", 4.0f);

            _driver = null;
            ActiveDriver = null;
            LastToggleFrame = Time.frameCount;
        }

        private void Update()
        {
            if (_beaconRenderer != null)
            {
                _beaconRenderer.transform.RotateAround(_beaconRenderer.bounds.center, Vector3.up, 240f * Time.deltaTime);
            }

            if (ActiveDriver != this || _driver == null) return;
            if (Time.frameCount <= LastToggleFrame) return;

            ReadDriveInput(out float throttle, out float steer, out float forkDelta, out bool exitPressed, out bool hornPressed, out bool grabPressed, out float mdx, out float mdy, out float scroll);

            if (exitPressed)
            {
                ExitForklift();
                return;
            }

            if (hornPressed)
            {
                IndustrialAudioEngine.PlayChime(false);
                _driver.ShowToast("BEEP! Buzina NR-11 acionada em cruzamento de corredor.", 2.2f);
            }

            if (grabPressed)
            {
                ToggleCarryPallet();
            }

            float moveStep = throttle * maxSpeed * Time.deltaTime;
            if (Mathf.Abs(throttle) > 0.05f)
            {
                float dirSign = throttle >= 0f ? 1f : -1f;
                transform.Rotate(0f, steer * turnSpeedDeg * dirSign * Time.deltaTime, 0f);
            }

            Vector3 nextPos = transform.position + transform.forward * moveStep;
            nextPos.x = Mathf.Clamp(nextPos.x, -37.5f, 106.0f);
            nextPos.z = Mathf.Clamp(nextPos.z, -19.5f, 20.5f);
            nextPos.y = 0f;

            bool blocked = Mathf.Abs(moveStep) > 0.0005f && HasSolidObstacle(nextPos);
            if (!blocked)
            {
                transform.position = nextPos;

                if (Mathf.Abs(moveStep) > 0.0001f)
                {
                    foreach (var mr in _wheelRenderers)
                    {
                        if (mr != null)
                            mr.transform.RotateAround(mr.bounds.center, transform.right, moveStep * 165f);
                    }
                }
            }

            if (_forkNode != null && Mathf.Abs(forkDelta) > 0.01f)
            {
                _forkHeight = Mathf.Clamp(_forkHeight + forkDelta * forkLiftSpeed * Time.deltaTime, 0f, maxForkHeight);
                _forkNode.localPosition = _forkBaseLocalPos + Vector3.up * _forkHeight;
                if (_secondaryMastNode != null)
                    _secondaryMastNode.localPosition = _secondaryMastBaseLocalPos + Vector3.up * (_forkHeight * 0.45f);
            }
            if (_carriedPallet != null)
            {
                Vector3 carryLocal = new Vector3(forkCarryOffset.x, forkCarryOffset.y + _forkHeight, forkCarryOffset.z);
                _carriedPallet.transform.position = transform.TransformPoint(carryLocal);
                _carriedPallet.transform.rotation = transform.rotation;
            }

            _camYaw += mdx * 0.25f;
            _camPitch = Mathf.Clamp(_camPitch - mdy * 0.2f, 12f, 62f);
            _camDist = Mathf.Clamp(_camDist - scroll * 0.5f, 4.2f, 12.0f);

            var cam = _driver.orbitalCamera != null ? _driver.orbitalCamera : Camera.main;
            if (cam != null)
            {
                Vector3 pivot = transform.position + Vector3.up * 1.9f;
                Quaternion rot = Quaternion.Euler(_camPitch, _camYaw, 0f);
                Vector3 backDir = -(rot * Vector3.forward);
                float safeDist = _camDist;
                if (Physics.SphereCast(pivot, 0.28f, backDir, out RaycastHit hit, _camDist))
                {
                    if (!hit.transform.IsChildOf(transform))
                        safeDist = Mathf.Max(2.6f, hit.distance - 0.25f);
                }
                Vector3 camPos = pivot + backDir * safeDist;
                camPos.x = Mathf.Clamp(camPos.x, -40.0f, 108.5f);
                camPos.y = Mathf.Clamp(camPos.y, 0.8f, 8.6f);
                camPos.z = Mathf.Clamp(camPos.z, -21.5f, 22.5f);
                cam.transform.position = camPos;
                cam.transform.LookAt(pivot);
            }
        }

        private bool HasSolidObstacle(Vector3 testPos)
        {
            Vector3 halfExt = isReachlift ? new Vector3(0.52f, 0.72f, 0.92f) : new Vector3(0.56f, 0.72f, 1.05f);
            Collider[] hits = Physics.OverlapBox(testPos + Vector3.up * 0.95f, halfExt, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i];
                if (c == null) continue;
                if (c.transform.IsChildOf(transform)) continue;
                if (_driver != null && c.transform.IsChildOf(_driver.transform)) continue;
                if (_carriedPallet != null && c.transform.IsChildOf(_carriedPallet.transform)) continue;
                string cn = c.name.ToLowerInvariant();
                if (cn.Contains("piso") || cn.Contains("floor") || cn.Contains("rampa")) continue;
                return true;
            }
            return false;
        }

        private void ToggleCarryPallet()
        {
            if (_carriedPallet != null)
            {
                Vector3 dropPos = transform.TransformPoint(new Vector3(0f, 0f, forkCarryOffset.z + 0.10f));
                dropPos.y = 0f;
                _carriedPallet.transform.position = dropPos;
                _carriedPallet.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                _carriedPallet.SetCarried(false);
                _carriedPallet = null;
                IndustrialAudioEngine.PlayChime(true);
                _driver.ShowToast("Palete depositado com segurança no piso (NR-11)!", 4.5f);
                return;
            }

            Vector3 forkTip = transform.TransformPoint(new Vector3(0f, 0.2f, forkCarryOffset.z));
            ForkliftCarryablePallet best = null;
            float bestDist = 2.75f;
            for (int i = 0; i < ForkliftCarryablePallet.All.Count; i++)
            {
                var p = ForkliftCarryablePallet.All[i];
                if (p == null || p.IsCarried) continue;
                float d = Vector3.Distance(forkTip, p.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }

            if (best != null)
            {
                _carriedPallet = best;
                _carriedPallet.SetCarried(true);
                IndustrialAudioEngine.PlayChime(true);
                _driver.ShowToast("Palete engatado nos garfos! Eleve um pouco com [R], transporte com cuidado e aperte [G] para depositar.", 5.5f);
            }
            else
            {
                IndustrialAudioEngine.PlayChime(false);
                _driver.ShowToast("Aproxime os garfos de um Palete de Doca (< 2,5 m) e aperte [G] para engatar.", 4.0f);
            }
        }

        private static void ReadDriveInput(out float throttle, out float steer, out float forkDelta,
            out bool exit, out bool horn, out bool grab, out float dx, out float dy, out float scroll)
        {
            throttle = 0f; steer = 0f; forkDelta = 0f; exit = false; horn = false; grab = false; dx = 0f; dy = 0f; scroll = 0f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                if (kb.rKey.isPressed) forkDelta += 1f;
                if (kb.fKey.isPressed) forkDelta -= 1f;
                exit = kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame;
                horn = kb.bKey.wasPressedThisFrame;
                grab = kb.gKey.wasPressedThisFrame;
            }
            var ms = Mouse.current;
            if (ms != null)
            {
                if (ms.rightButton.isPressed || ms.leftButton.isPressed)
                {
                    Vector2 d = ms.delta.ReadValue();
                    dx = d.x; dy = d.y;
                }
                scroll = ms.scroll.ReadValue().y * 0.01f;
            }
#else
            throttle = Input.GetAxisRaw("Vertical");
            steer = Input.GetAxisRaw("Horizontal");
            if (Input.GetKey(KeyCode.R)) forkDelta += 1f;
            if (Input.GetKey(KeyCode.F)) forkDelta -= 1f;
            exit = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape);
            horn = Input.GetKeyDown(KeyCode.B);
            grab = Input.GetKeyDown(KeyCode.G);
            if (Input.GetMouseButton(1) || Input.GetMouseButton(0))
            {
                dx = Input.GetAxis("Mouse X") * 12f;
                dy = Input.GetAxis("Mouse Y") * 12f;
            }
            scroll = Input.GetAxis("Mouse ScrollWheel") * 4f;
#endif
        }
    }
}
