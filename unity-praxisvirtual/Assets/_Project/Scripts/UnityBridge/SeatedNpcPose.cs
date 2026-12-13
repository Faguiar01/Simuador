using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Posiciona um avatar Humanoid (Worker.prefab) sentado naturalmente em uma cadeira de escritório,
    /// com pernas dobradas, braços apoiados em direção ao teclado e leve movimento natural de digitação/leitura.
    /// Executa em LateUpdate() após o Animator para funcionar sobre qualquer clipe Idle existente.
    /// </summary>
    public sealed class SeatedNpcPose : MonoBehaviour
    {
        [Header("Ângulos de postura sentada (graus)")]
        public float thighPitchDeg = -80f;
        public float shinPitchDeg = 80f;
        public float upperArmPitchDeg = -34f;
        public float lowerArmPitchDeg = -46f;
        public float headPitchDeg = 8f;
        public float typingAmplitudeDeg = 2.8f;
        public float phaseOffset = 0f;

        private Animator _anim;
        private Transform _hips;
        private Transform _lUpperLeg, _rUpperLeg;
        private Transform _lLowerLeg, _rLowerLeg;
        private Transform _lUpperArm, _rUpperArm;
        private Transform _lLowerArm, _rLowerArm;
        private Transform _head;
        private bool _ready;

        private void Start()
        {
            _anim = GetComponentInChildren<Animator>();
            if (_anim == null || !_anim.isHuman) return;

            _hips      = _anim.GetBoneTransform(HumanBodyBones.Hips);
            _lUpperLeg = _anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            _rUpperLeg = _anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            _lLowerLeg = _anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            _rLowerLeg = _anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            _lUpperArm = _anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _rUpperArm = _anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _lLowerArm = _anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _rLowerArm = _anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
            _head      = _anim.GetBoneTransform(HumanBodyBones.Head);

            _ready = _lUpperLeg != null && _rUpperLeg != null;
            if (phaseOffset == 0f)
                phaseOffset = (GetInstanceID() & 255) * 0.05f;
        }

        private void LateUpdate()
        {
            if (!_ready) return;

            Vector3 rightAxis = transform.right;
            Vector3 upAxis = transform.up;
            float t = Time.time + phaseOffset;

            // 1. Coxas para frente e joelhos dobrados 90° para baixo
            RotateWorldDelta(_lUpperLeg, rightAxis, thighPitchDeg);
            RotateWorldDelta(_rUpperLeg, rightAxis, thighPitchDeg);
            RotateWorldDelta(_lLowerLeg, rightAxis, shinPitchDeg);
            RotateWorldDelta(_rLowerLeg, rightAxis, shinPitchDeg);

            // 2. Braços fechados naturalmente em direção ao teclado/mesa (corrige cotovelos abertos da animação Idle!)
            Vector3 fwdAxis = transform.forward;
            float typeL = Mathf.Sin(t * 5.8f) * typingAmplitudeDeg;
            float typeR = Mathf.Sin(t * 6.3f + 1.4f) * typingAmplitudeDeg;
            RotateWorldDelta(_lUpperArm, rightAxis, upperArmPitchDeg);
            RotateWorldDelta(_rUpperArm, rightAxis, upperArmPitchDeg);
            RotateWorldDelta(_lUpperArm, fwdAxis, -14f);
            RotateWorldDelta(_rUpperArm, fwdAxis,  14f);
            RotateWorldDelta(_lLowerArm, rightAxis, lowerArmPitchDeg + typeL);
            RotateWorldDelta(_rLowerArm, rightAxis, lowerArmPitchDeg + typeR);

            // 3. Cabeça alternando suavemente o olhar entre os dois monitores widescreen
            if (_head != null)
            {
                float scanYaw = Mathf.Sin(t * 0.55f) * 12f;
                RotateWorldDelta(_head, rightAxis, headPitchDeg);
                RotateWorldDelta(_head, upAxis, scanYaw);
            }
        }

        private static void RotateWorldDelta(Transform bone, Vector3 worldAxis, float angleDeg)
        {
            if (bone == null || Mathf.Abs(angleDeg) < 0.001f) return;
            bone.rotation = Quaternion.AngleAxis(angleDeg, worldAxis) * bone.rotation;
        }
    }
}
