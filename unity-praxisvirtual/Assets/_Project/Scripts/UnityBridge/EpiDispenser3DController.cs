using UnityEngine;
using UnityEngine.UI;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador 3D do Dispenser Automático de EPIs NR-06:
    /// - Anima a tampa da bandeja de retirada ao liberar os EPIs
    /// - Controla o LED de status (Ciano standby -> Verde pulsante liberado / Vermelho piscante em erro)
    /// - Atualiza o status da tela touchscreen 3D e do sinalizador do Portão Bloco 1!
    /// </summary>
    public sealed class EpiDispenser3DController : MonoBehaviour
    {
        public Transform trayDoorTransform;
        public Renderer statusLedRenderer;
        public Renderer rfidLedRenderer;
        public Renderer gateIndicatorRenderer;
        public Text screenFooterText;
        public Image screenFooterBg;

        private Quaternion _trayClosedRot;
        private Quaternion _trayOpenRot;
        private bool _trayInit;
        private bool _isApproved;
        private float _errorFlashTimer;

        private Material _ledMat;
        private Material _rfidMat;
        private Material _gateMat;

        private static readonly Color ColStandby  = new Color(0.12f, 0.78f, 0.94f);
        private static readonly Color ColApproved = new Color(0.08f, 0.88f, 0.44f);
        private static readonly Color ColRejected = new Color(0.95f, 0.16f, 0.22f);

        private void Awake()
        {
            if (trayDoorTransform != null)
            {
                _trayClosedRot = trayDoorTransform.localRotation;
                _trayOpenRot = _trayClosedRot * Quaternion.Euler(-48f, 0f, 0f);
                _trayInit = true;
            }
            if (statusLedRenderer != null) _ledMat = statusLedRenderer.material;
            if (rfidLedRenderer != null) _rfidMat = rfidLedRenderer.material;
            if (gateIndicatorRenderer != null) _gateMat = gateIndicatorRenderer.material;
            ApplyVisualState(standby: true);
        }

        private void OnDestroy()
        {
            if (_ledMat != null) Destroy(_ledMat);
            if (_rfidMat != null) Destroy(_rfidMat);
            if (_gateMat != null) Destroy(_gateMat);
        }

        private void Update()
        {
            if (_trayInit && trayDoorTransform != null)
            {
                Quaternion target = _isApproved ? _trayOpenRot : _trayClosedRot;
                trayDoorTransform.localRotation = Quaternion.Slerp(trayDoorTransform.localRotation, target, Time.deltaTime * 6.5f);
            }

            if (_errorFlashTimer > 0f)
            {
                _errorFlashTimer -= Time.unscaledDeltaTime;
                bool flashOn = Mathf.Sin(Time.unscaledTime * 22f) > 0f;
                SetEmissive(_ledMat, ColRejected, flashOn ? 3.2f : 0.4f);
                SetEmissive(_rfidMat, ColRejected, flashOn ? 2.6f : 0.3f);
                if (_errorFlashTimer <= 0f)
                    ApplyVisualState(standby: !_isApproved);
                return;
            }

            if (_isApproved)
            {
                float pulse = 1.6f + 0.8f * Mathf.Sin(Time.unscaledTime * 3.5f);
                SetEmissive(_ledMat, ColApproved, pulse);
                SetEmissive(_rfidMat, ColApproved, 1.4f);
            }
        }

        public void TriggerRfidScanPulse()
        {
            SetEmissive(_rfidMat, ColStandby, 3.0f);
        }

        public void TriggerApproved()
        {
            _isApproved = true;
            _errorFlashTimer = 0f;
            ApplyVisualState(standby: false);
        }

        public void TriggerRejected()
        {
            _errorFlashTimer = 1.65f;
            if (screenFooterText != null) screenFooterText.text = "BLOQUEADO · CONFIRA CA NR-06 E CHECKLIST";
            if (screenFooterBg != null) screenFooterBg.color = new Color(0.76f, 0.16f, 0.20f, 1f);
        }

        public void ResetDispenser()
        {
            _isApproved = false;
            _errorFlashTimer = 0f;
            ApplyVisualState(standby: true);
        }

        private void ApplyVisualState(bool standby)
        {
            if (standby)
            {
                SetEmissive(_ledMat, ColStandby, 1.8f);
                SetEmissive(_rfidMat, ColStandby, 1.3f);
                SetEmissive(_gateMat, ColRejected, 2.2f);
                if (screenFooterText != null) screenFooterText.text = "PRESSIONE [E] PARA RETIRAR KIT NR-06";
                if (screenFooterBg != null) screenFooterBg.color = new Color(0.08f, 0.56f, 0.36f, 1f);
            }
            else
            {
                SetEmissive(_ledMat, ColApproved, 2.2f);
                SetEmissive(_rfidMat, ColApproved, 1.8f);
                SetEmissive(_gateMat, ColApproved, 2.4f);
                if (screenFooterText != null) screenFooterText.text = "KIT NR-06 LIBERADO · PORTÃO B1 ABERTO";
                if (screenFooterBg != null) screenFooterBg.color = new Color(0.06f, 0.64f, 0.38f, 1f);
            }
        }

        private static void SetEmissive(Material mat, Color col, float emissionIntensity)
        {
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", col * emissionIntensity);
            }
        }
    }
}
