using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Espelho em tempo real leve para URP (Unity 6):
    /// - Reflete o Avatar do Aprendiz (cabelo, uniforme com logo, óculos, abafador, colete e capacete) ao vivo!
    /// - Renderiza apenas quando o jogador está próximo (< 7 m) e na frente do espelho (30 FPS, custo mínimo de GPU)
    /// - Limpa RenderTexture e Material no OnDestroy() sem vazamento de memória!
    /// </summary>
    public sealed class RealtimeMirror : MonoBehaviour
    {
        [Header("Configuração do Espelho")]
        public Vector3 localOutwardNormal = Vector3.forward;
        public float mirrorWidth = 1.0f;
        public float mirrorHeight = 1.5f;
        public float activationDistance = 7.0f;
        public int textureResolution = 512;

        private Camera _mirrorCam;
        private RenderTexture _rt;
        private Material _mirrorMat;
        private Renderer _rend;
        private Transform _playerTf;
        private PlayerEpiVisualController _playerEpi;
        private float _renderTimer;

        private void Start()
        {
            _rend = GetComponent<Renderer>();
            if (_rend == null) return;

            int resW = Mathf.Clamp(textureResolution, 256, 768);
            int resH = Mathf.Clamp(Mathf.RoundToInt(resW * (mirrorHeight / Mathf.Max(0.2f, mirrorWidth))), 256, 768);
            _rt = new RenderTexture(resW, resH, 16, RenderTextureFormat.ARGB32)
            {
                name = $"RT_Mirror_{name}",
                filterMode = FilterMode.Bilinear,
                antiAliasing = 2
            };
            _rt.Create();

            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            _mirrorMat = new Material(sh);
            if (_mirrorMat.HasProperty("_BaseMap"))
            {
                _mirrorMat.SetTexture("_BaseMap", _rt);
                _mirrorMat.SetTextureScale("_BaseMap", new Vector2(-1f, 1f));
                _mirrorMat.SetTextureOffset("_BaseMap", new Vector2(1f, 0f));
                _mirrorMat.SetColor("_BaseColor", new Color(0.92f, 0.96f, 1.00f, 1f));
            }
            else
            {
                _mirrorMat.mainTexture = _rt;
                _mirrorMat.mainTextureScale = new Vector2(-1f, 1f);
                _mirrorMat.mainTextureOffset = new Vector2(1f, 0f);
            }
            _rend.sharedMaterial = _mirrorMat;

            var camGo = new GameObject("Mirror_Reflection_Camera");
            camGo.transform.SetParent(transform, false);
            Vector3 nLocal = localOutwardNormal.sqrMagnitude > 0.01f ? localOutwardNormal.normalized : Vector3.forward;
            camGo.transform.localPosition = nLocal * 0.08f;
            camGo.transform.localRotation = Quaternion.LookRotation(nLocal, Vector3.up);

            _mirrorCam = camGo.AddComponent<Camera>();
            _mirrorCam.targetTexture = _rt;
            _mirrorCam.enabled = false; // Renderização controlada sob demanda a 30 FPS!
            _mirrorCam.fieldOfView = 52f;
            _mirrorCam.aspect = Mathf.Max(0.3f, mirrorWidth / Mathf.Max(0.2f, mirrorHeight));
            _mirrorCam.nearClipPlane = 0.12f;
            _mirrorCam.farClipPlane = 22f;
            _mirrorCam.clearFlags = CameraClearFlags.SolidColor;
            _mirrorCam.backgroundColor = new Color(0.10f, 0.13f, 0.17f, 1f);

            var player = FindFirstObjectByType<MvpPlayerController>();
            if (player != null)
            {
                _playerTf = player.transform;
                _playerEpi = player.GetComponent<PlayerEpiVisualController>();
            }

            // Renderiza 1 frame inicial para nunca começar cinza
            _mirrorCam.Render();
        }

        private void LateUpdate()
        {
            if (_mirrorCam == null || _rt == null) return;
            if (_playerTf == null)
            {
                var p = FindFirstObjectByType<MvpPlayerController>();
                if (p != null)
                {
                    _playerTf = p.transform;
                    _playerEpi = p.GetComponent<PlayerEpiVisualController>();
                }
                if (_playerTf == null) return;
            }

            Vector3 toPlayer = _playerTf.position - transform.position;
            if (toPlayer.sqrMagnitude > activationDistance * activationDistance) return;

            Vector3 worldNormal = transform.TransformDirection(localOutwardNormal).normalized;
            if (Vector3.Dot(toPlayer, worldNormal) < -0.25f) return;

            _renderTimer += Time.deltaTime;
            if (_renderTimer < 0.033f) return; // ~30 FPS suave e super leve
            _renderTimer = 0f;

            // Aponta suavemente na direção do avatar mantendo sensação natural de espelho real
            Vector3 lookTarget = _playerTf.position + Vector3.up * 1.38f;
            Vector3 camWorldPos = transform.position + worldNormal * 0.06f;
            Vector3 flatDir = (lookTarget - camWorldPos);
            // Mantém câmera alinhada ao plano do espelho com leve inclinação p/ enquadrar rosto e tronco!
            Vector3 blendedDir = Vector3.Slerp(worldNormal, flatDir.normalized, 0.35f);
            _mirrorCam.transform.position = camWorldPos;
            _mirrorCam.transform.rotation = Quaternion.LookRotation(blendedDir, Vector3.up);

            // Garante que o avatar e EPIs apareçam no espelho MESMO em câmera de 1ª Pessoa!
            if (_playerEpi != null) _playerEpi.SetMirrorRenderOverride(true);
            _mirrorCam.Render();
            if (_playerEpi != null) _playerEpi.SetMirrorRenderOverride(false);
        }

        private void OnDestroy()
        {
            if (_mirrorCam != null) _mirrorCam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            if (_mirrorMat != null) Destroy(_mirrorMat);
        }
    }
}
