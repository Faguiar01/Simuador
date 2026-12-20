using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Interação [E] para pegar, empurrar e estacionar qualquer Carrinho Plataforma (Trolley), Gaiola Logística (Cart)
    /// ou Paleteira Manual (HandPalletJack) pelo chão de fábrica!
    /// </summary>
    public sealed class PushCartInteractable : MonoBehaviour
    {
        public static PushCartInteractable ActiveCart { get; private set; }
        public static int LastToggleFrame { get; private set; }

        public string cartLabel = "Carrinho Logístico";
        public float holdDistance = 1.05f;
        public float holdYawOffset = 0f;

        private MvpPlayerController _holder;
        private Collider[] _cartColliders;
        private Transform _boneLUpArm, _boneRUpArm, _boneLLowArm, _boneRLowArm;
        private Vector3 _lastValidPos;
        private Quaternion _lastValidRot;
        private float _baseWorldY;
        private float _effectiveHoldDist = 1.15f;
        private Vector2 _localBoundsCenterXZ;
        private Vector3 _wallCheckHalfExtents = new Vector3(0.32f, 0.42f, 0.40f);

        private void Awake()
        {
            _cartColliders = GetComponentsInChildren<Collider>(true);
            _lastValidPos = transform.position;
            _lastValidRot = transform.rotation;
            _baseWorldY = transform.position.y;
            MeasureCartFootprint();
        }

        private void MeasureCartFootprint()
        {
            var rends = GetComponentsInChildren<Renderer>(false);
            bool hasBounds = false;
            Bounds localB = default;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null) continue;
                string rn = r.name.ToLowerInvariant();
                if (rn.Contains("ring") || rn.Contains("marker") || rn.Contains("canvas")) continue;
                Bounds wb = r.bounds;
                Vector3 c = transform.InverseTransformPoint(wb.center);
                Vector3 ext = wb.extents;
                // Aproximação segura em espaço local (rotaciona os 8 cantos para medir largura/profundidade reais!)
                Vector3[] corners =
                {
                    wb.center + new Vector3(-ext.x, -ext.y, -ext.z),
                    wb.center + new Vector3( ext.x, -ext.y, -ext.z),
                    wb.center + new Vector3(-ext.x,  ext.y, -ext.z),
                    wb.center + new Vector3( ext.x,  ext.y, -ext.z),
                    wb.center + new Vector3(-ext.x, -ext.y,  ext.z),
                    wb.center + new Vector3( ext.x, -ext.y,  ext.z),
                    wb.center + new Vector3(-ext.x,  ext.y,  ext.z),
                    wb.center + new Vector3( ext.x,  ext.y,  ext.z)
                };
                for (int k = 0; k < corners.Length; k++)
                {
                    Vector3 lp = transform.InverseTransformPoint(corners[k]);
                    if (!hasBounds) { localB = new Bounds(lp, Vector3.zero); hasBounds = true; }
                    else localB.Encapsulate(lp);
                }
                _ = c;
            }

            if (hasBounds)
            {
                _localBoundsCenterXZ = new Vector2(localB.center.x, localB.center.z);
                float maxHalfHoriz = Mathf.Max(localB.extents.x, localB.extents.z);
                // Garante mãos na borda externa do carrinho/gaiola (zero invasão no peito ou cabeça do avatar!)
                _effectiveHoldDist = Mathf.Clamp(Mathf.Max(holdDistance, maxHalfHoriz + 0.58f), 1.02f, 1.56f);
                _wallCheckHalfExtents = new Vector3(
                    Mathf.Clamp(localB.extents.x * 0.72f, 0.24f, 0.52f),
                    0.40f,
                    Mathf.Clamp(localB.extents.z * 0.72f, 0.24f, 0.58f));
            }
            else
            {
                _localBoundsCenterXZ = Vector2.zero;
                _effectiveHoldDist = Mathf.Max(holdDistance, 1.12f);
            }
        }

        public void ToggleGrab(MvpPlayerController player)
        {
            if (Time.frameCount <= LastToggleFrame) return;
            if (ActiveCart == this)
            {
                ReleaseCart();
                return;
            }
            if (ActiveCart != null) ActiveCart.ReleaseCart();
            if (player == null) return;

            ActiveCart = this;
            LastToggleFrame = Time.frameCount;
            _holder = player;
            SetCartCollidersEnabled(false);

            if (_holder.characterAnimator != null && _holder.characterAnimator.isHuman)
            {
                _boneLUpArm  = _holder.characterAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                _boneRUpArm  = _holder.characterAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                _boneLLowArm = _holder.characterAnimator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                _boneRLowArm = _holder.characterAnimator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            }

            _lastValidPos = transform.position;
            _lastValidRot = transform.rotation;
            IndustrialAudioEngine.PlayChime(true);
            _holder.ShowToast($"[{cartLabel.ToUpperInvariant()} ACOPLADO] Caminhe com WASD para movimentar · Aperte [E] ou [ESC] para soltar!", 5.0f);
        }

        public void ReleaseCart()
        {
            if (ActiveCart != this) return;
            SetCartCollidersEnabled(true);
            if (_holder != null)
            {
                IndustrialAudioEngine.PlayUiClick();
                _holder.ShowToast($"{cartLabel} estacionado no local.", 3.0f);
            }
            _holder = null;
            ActiveCart = null;
            LastToggleFrame = Time.frameCount;
        }

        private void SetCartCollidersEnabled(bool on)
        {
            if (_cartColliders == null) return;
            for (int i = 0; i < _cartColliders.Length; i++)
                if (_cartColliders[i] != null) _cartColliders[i].enabled = on;
        }

        private void Update()
        {
            if (ActiveCart != this || _holder == null) return;
            if (Time.frameCount <= LastToggleFrame) return;

            bool releasePressed = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null) releasePressed = kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame;
#else
            releasePressed = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape);
#endif
            if (MobileTouchControlsHud.IsEnabled && MobileTouchControlsHud.ConsumeInteractPressed())
                releasePressed = true;
            if (releasePressed || ForkliftDrivable.ActiveDriver != null || GolfCartDrivable.ActiveDriver != null || SittableSeat.ActiveSeat != null)
            {
                ReleaseCart();
                return;
            }

            Vector3 fwd = _holder.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            Quaternion desiredRot = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(0f, holdYawOffset, 0f);
            Vector3 centerOffsetWorld = desiredRot * new Vector3(_localBoundsCenterXZ.x, 0f, _localBoundsCenterXZ.y);
            Vector3 desiredCenter = _holder.transform.position + fwd * _effectiveHoldDist;
            Vector3 desiredPos = desiredCenter - centerOffsetWorld;
            desiredPos.y = _holder.transform.position.y < 1.5f ? _baseWorldY : _holder.transform.position.y;

            Vector3 curCenter = transform.position + transform.rotation * new Vector3(_localBoundsCenterXZ.x, 0f, _localBoundsCenterXZ.y);
            bool curInWall = IsCartPositionBlocked(curCenter, transform.rotation);

            // Impede empurrar o carrinho para dentro de paredes estruturais, mas NUNCA trava perto de bancadas/NPCs nem prende carrinho estacionado junto à parede!
            if (!IsCartPositionBlocked(desiredCenter, desiredRot) || curInWall)
            {
                transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 16f);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * 14f);
                _lastValidPos = transform.position;
                _lastValidRot = transform.rotation;
            }
            else
            {
                // Tenta deslizar suavemente nos eixos X ou Z separados antes de travar
                Vector3 slideXCenter = new Vector3(desiredCenter.x, desiredCenter.y, curCenter.z);
                Vector3 slideZCenter = new Vector3(curCenter.x, desiredCenter.y, desiredCenter.z);
                if (!IsCartPositionBlocked(slideXCenter, desiredRot))
                {
                    Vector3 slideXPos = slideXCenter - centerOffsetWorld;
                    slideXPos.y = desiredPos.y;
                    transform.position = Vector3.Lerp(transform.position, slideXPos, Time.deltaTime * 14f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * 12f);
                    _lastValidPos = transform.position;
                    _lastValidRot = transform.rotation;
                }
                else if (!IsCartPositionBlocked(slideZCenter, desiredRot))
                {
                    Vector3 slideZPos = slideZCenter - centerOffsetWorld;
                    slideZPos.y = desiredPos.y;
                    transform.position = Vector3.Lerp(transform.position, slideZPos, Time.deltaTime * 14f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * 12f);
                    _lastValidPos = transform.position;
                    _lastValidRot = transform.rotation;
                }
                else
                {
                    transform.position = _lastValidPos;
                    transform.rotation = _lastValidRot;
                }
            }
        }

        private void LateUpdate()
        {
            if (ActiveCart != this || _holder == null) return;
            // Postura natural de empurrar carrinho (braços à frente segurando a alça!)
            Quaternion reachArm  = Quaternion.AngleAxis(-42f, _holder.transform.right);
            Quaternion bendElbow = Quaternion.AngleAxis(-18f, _holder.transform.right);
            if (_boneLUpArm != null) _boneLUpArm.rotation = reachArm * _boneLUpArm.rotation;
            if (_boneRUpArm != null) _boneRUpArm.rotation = reachArm * _boneRUpArm.rotation;
            if (_boneLLowArm != null) _boneLLowArm.rotation = bendElbow * _boneLLowArm.rotation;
            if (_boneRLowArm != null) _boneRLowArm.rotation = bendElbow * _boneRLowArm.rotation;
        }

        private bool IsCartPositionBlocked(Vector3 centerPos, Quaternion rot)
        {
            Collider[] hits = Physics.OverlapBox(centerPos + Vector3.up * 0.72f, _wallCheckHalfExtents, rot, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i];
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (_holder != null && c.transform.IsChildOf(_holder.transform)) continue;
                string cn = c.name.ToLowerInvariant();
                if (cn.Contains("piso") || cn.Contains("floor") || cn.Contains("asfalto") || cn.Contains("calcada") || cn.Contains("rampa")) continue;
                // Bloqueia apenas em paredes, vidros, colunas, portões e grades estruturais (não trava em bancadas, NPCs ou prateleiras adjacentes!)
                bool isWallBarrier = cn.Contains("parede") || cn.Contains("wall") || cn.Contains("colisor")
                                  || cn.Contains("muro") || cn.Contains("fach_") || cn.Contains("vidro")
                                  || cn.Contains("glass") || cn.Contains("pilar") || cn.Contains("column")
                                  || cn.Contains("gradil") || cn.Contains("grade_") || cn.Contains("cerca")
                                  || cn.Contains("portao") || cn.Contains("fechamento");
                if (isWallBarrier) return true;
            }
            return false;
        }
    }
}
