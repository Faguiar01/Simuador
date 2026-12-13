using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Marcador espacial diegético 3D no piso (inspirado em Factory I/O e Visual Components):
    /// - Exibe um anel luminoso discreto ao redor das estações interativas [E] quando o aprendiz se aproxima (< 16 m)
    /// - Alterna automaticamente para verde esmeralda quando a estação é concluída!
    /// </summary>
    public sealed class DiegeticStationMarker : MonoBehaviour
    {
        public Color activeColor = new Color(0.13f, 0.83f, 0.93f, 0.85f);
        public Color doneColor = new Color(0.06f, 0.72f, 0.50f, 0.75f);
        public float ringRadius = 1.05f;
        public Vector3 localOffset = Vector3.zero;
        public bool isCompleted;

        private LineRenderer _lr;
        private Transform _playerTf;
        private Material _mat;

        private void Awake()
        {
            var ringGo = new GameObject("Anel_Diegetico_3D");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(localOffset.x, Mathf.Max(0.025f, localOffset.y), localOffset.z);

            _lr = ringGo.AddComponent<LineRenderer>();
            _lr.useWorldSpace = false;
            _lr.loop = true;
            _lr.positionCount = 32;
            _lr.startWidth = 0.06f;
            _lr.endWidth = 0.06f;
            _lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _lr.receiveShadows = false;

            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _mat = new Material(sh);
            _mat.color = activeColor;
            _lr.sharedMaterial = _mat;

            for (int i = 0; i < 32; i++)
            {
                float a = (i / 32f) * Mathf.PI * 2f;
                _lr.SetPosition(i, new Vector3(Mathf.Cos(a) * ringRadius, 0f, Mathf.Sin(a) * ringRadius));
            }
        }

        private void Start()
        {
            var p = FindFirstObjectByType<MvpPlayerController>();
            if (p != null) _playerTf = p.transform;
        }

        private void Update()
        {
            if (_lr == null || _mat == null) return;
            float dist = _playerTf != null ? Vector3.Distance(_playerTf.position, transform.position) : 8f;
            bool visible = dist <= 18f;
            _lr.enabled = visible;
            if (!visible) return;

            float pulse = 0.88f + Mathf.Sin(Time.time * 3.2f) * 0.12f;
            Color c = isCompleted ? doneColor : activeColor;
            _mat.color = new Color(c.r * pulse, c.g * pulse, c.b * pulse, c.a);
        }

        public void SetCompleted(bool done)
        {
            isCompleted = done;
        }

        private void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }
    }
}
