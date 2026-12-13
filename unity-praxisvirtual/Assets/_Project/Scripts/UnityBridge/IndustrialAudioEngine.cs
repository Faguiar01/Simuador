using UnityEngine;
using PraxisVirtual.Core;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Motor de Áudio Industrial 3D 100% Procedural (zero arquivos .wav/.mp3 externos):
    /// - Gera ruído suave de motor/esteira (3D espacial nas 3 linhas)
    /// - Gera bip periódico do AGV Milk Run (3D espacial no robô)
    /// - Gera alarme intermitente de parada/crise Andon e chimes de confirmação pedagógica.
    /// </summary>
    public sealed class IndustrialAudioEngine : MonoBehaviour
    {
        public static IndustrialAudioEngine Instance { get; private set; }
        public static bool IsMuted { get; private set; }

        public SimulationRunner runner;
        public Transform[] conveyorAudioAnchors;
        public Transform agvAudioAnchor;

        private AudioSource _uiSource;
        private AudioSource _alarmSource;
        private AudioSource[] _conveyorSources;
        private AudioSource _agvSource;

        private AudioClip _humClip;
        private AudioClip _agvBeepClip;
        private AudioClip _alarmClip;
        private AudioClip _okChimeClip;
        private AudioClip _errChimeClip;
        private AudioClip _rfidBeepClip;
        private AudioClip _uiClickClip;
        private AudioClip _vendApproveClip;
        private AudioClip _vendDenyClip;

        private void Awake()
        {
            Instance = this;
            _humClip = CreateMotorHumClip();
            _agvBeepClip = CreateBeepLoopClip(880f, 0.08f, 1.8f);
            _alarmClip = CreateBeepLoopClip(520f, 0.25f, 1.1f);
            _okChimeClip = CreateTwoToneChime(660f, 990f, 0.22f);
            _errChimeClip = CreateTwoToneChime(320f, 220f, 0.28f);
            _rfidBeepClip = CreateTwoToneChime(1320f, 1760f, 0.14f);
            _uiClickClip = CreateUiClickClip();
            _vendApproveClip = CreateDispenserVendClip();
            _vendDenyClip = CreateTwoToneChime(240f, 180f, 0.34f);

            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.spatialBlend = 0f;
            _uiSource.volume = 0.28f;

            _alarmSource = gameObject.AddComponent<AudioSource>();
            _alarmSource.clip = _alarmClip;
            _alarmSource.loop = true;
            _alarmSource.spatialBlend = 0f;
            _alarmSource.volume = 0.10f;

            if (conveyorAudioAnchors != null)
            {
                _conveyorSources = new AudioSource[conveyorAudioAnchors.Length];
                for (int i = 0; i < conveyorAudioAnchors.Length; i++)
                {
                    if (conveyorAudioAnchors[i] == null) continue;
                    var src = conveyorAudioAnchors[i].gameObject.AddComponent<AudioSource>();
                    src.clip = _humClip;
                    src.loop = true;
                    src.spatialBlend = 1.0f;
                    src.rolloffMode = AudioRolloffMode.Linear;
                    src.minDistance = 2.0f;
                    src.maxDistance = 13.0f;
                    src.volume = 0.14f;
                    src.Play();
                    _conveyorSources[i] = src;
                }
            }

            if (agvAudioAnchor != null)
            {
                _agvSource = agvAudioAnchor.gameObject.AddComponent<AudioSource>();
                _agvSource.clip = _agvBeepClip;
                _agvSource.loop = true;
                _agvSource.spatialBlend = 1.0f;
                _agvSource.rolloffMode = AudioRolloffMode.Linear;
                _agvSource.minDistance = 1.5f;
                _agvSource.maxDistance = 12.0f;
                _agvSource.volume = 0.12f;
                _agvSource.Play();
            }

            ApplyMuteState();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_humClip != null) Destroy(_humClip);
            if (_agvBeepClip != null) Destroy(_agvBeepClip);
            if (_alarmClip != null) Destroy(_alarmClip);
            if (_okChimeClip != null) Destroy(_okChimeClip);
            if (_errChimeClip != null) Destroy(_errChimeClip);
            if (_rfidBeepClip != null) Destroy(_rfidBeepClip);
            if (_uiClickClip != null) Destroy(_uiClickClip);
            if (_vendApproveClip != null) Destroy(_vendApproveClip);
            if (_vendDenyClip != null) Destroy(_vendDenyClip);
        }

        private void Update()
        {
            if (runner == null || runner.LatestSnapshot == null) return;
            var snap = runner.LatestSnapshot;

            // Ajusta zumbido 3D de cada esteira conforme status real do motor DES
            string[] ids = { "Linha_A", "Linha_B", "Linha_C" };
            if (_conveyorSources != null)
            {
                for (int i = 0; i < _conveyorSources.Length && i < ids.Length; i++)
                {
                    var src = _conveyorSources[i];
                    if (src == null) continue;
                    if (snap.Lines.TryGetValue(ids[i], out var l))
                    {
                        float targetVol = l.VisualStatus == AndonVisualStatus.Normal ? 0.14f
                                        : l.VisualStatus == AndonVisualStatus.Alerta ? 0.08f : 0.0f;
                        src.volume = IsMuted ? 0f : targetVol;
                        src.pitch = l.VisualStatus == AndonVisualStatus.Alerta ? 0.78f : 1.0f;
                    }
                }
            }

            if (_agvSource != null)
            {
                bool paused = snap.MilkRunPaused || (runner.Session != null && runner.Session.rodadaStatus == "pausada");
                _agvSource.volume = (IsMuted || paused) ? 0f : 0.10f;
            }

            // Alarme suave quando houver falha ativa de crise
            bool hasCrisis = snap.ActiveFailures != null && snap.ActiveFailures.Count > 0;
            if (hasCrisis && !IsMuted)
            {
                if (!_alarmSource.isPlaying) _alarmSource.Play();
            }
            else if (_alarmSource.isPlaying)
            {
                _alarmSource.Stop();
            }
        }

        public static void ToggleMute()
        {
            IsMuted = !IsMuted;
            if (IsMuted) NpcVoiceSynthesizer.StopSpeaking();
            if (Instance != null) Instance.ApplyMuteState();
        }

        public static void PlayChime(bool positive)
        {
            if (IsMuted || Instance == null || Instance._uiSource == null) return;
            Instance._uiSource.PlayOneShot(positive ? Instance._okChimeClip : Instance._errChimeClip, 0.35f);
        }

        public static void PlayRfidBeep()
        {
            if (IsMuted || Instance == null || Instance._uiSource == null || Instance._rfidBeepClip == null) return;
            Instance._uiSource.PlayOneShot(Instance._rfidBeepClip, 0.32f);
        }

        public static void PlayUiClick()
        {
            if (IsMuted || Instance == null || Instance._uiSource == null || Instance._uiClickClip == null) return;
            Instance._uiSource.PlayOneShot(Instance._uiClickClip, 0.22f);
        }

        public static void PlayDispenserVend(bool approved)
        {
            if (IsMuted || Instance == null || Instance._uiSource == null) return;
            AudioClip clip = approved ? Instance._vendApproveClip : Instance._vendDenyClip;
            if (clip != null) Instance._uiSource.PlayOneShot(clip, approved ? 0.48f : 0.40f);
        }

        private void ApplyMuteState()
        {
            AudioListener.volume = IsMuted ? 0f : 1f;
        }

        // Síntese PCM limpa (44.1 kHz)
        private static AudioClip CreateMotorHumClip()
        {
            const int sr = 22050;
            int len = sr * 2;
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float hum = Mathf.Sin(2f * Mathf.PI * 62f * t) * 0.45f
                          + Mathf.Sin(2f * Mathf.PI * 124f * t) * 0.22f
                          + Mathf.Sin(2f * Mathf.PI * 186f * t) * 0.10f;
                float noise = (Mathf.PerlinNoise(t * 240f, 0.3f) - 0.5f) * 0.16f;
                data[i] = Mathf.Clamp((hum + noise) * 0.5f, -1f, 1f);
            }
            var clip = AudioClip.Create("Procedural_ConveyorHum", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateBeepLoopClip(float freq, float beepDur, float period)
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * period);
            var data = new float[len];
            int beepSamples = Mathf.RoundToInt(sr * beepDur);
            for (int i = 0; i < beepSamples && i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Sin(Mathf.PI * (i / (float)beepSamples));
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f;
            }
            var clip = AudioClip.Create($"Procedural_Beep_{freq}", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTwoToneChime(float f1, float f2, float dur)
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * dur);
            int half = len / 2;
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float f = i < half ? f1 : f2;
                float env = 1f - (i / (float)len);
                data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.55f;
            }
            var clip = AudioClip.Create($"Procedural_Chime_{f1}", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateUiClickClip()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.032f);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Pow(1f - (i / (float)len), 2f);
                data[i] = Mathf.Sin(2f * Mathf.PI * 580f * t) * env * 0.45f;
            }
            var clip = AudioClip.Create("Procedural_UiClick", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateDispenserVendClip()
        {
            // Som realista: trava solenoide (0..0.09s) + gaveta deslizando (0.09..0.34s) + confirmação harmônica (0.34..0.68s)
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.68f);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float sample = 0f;
                if (t < 0.09f)
                {
                    float e = Mathf.Exp(-t * 42f);
                    sample = (Mathf.Sin(2f * Mathf.PI * 190f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 480f * t)) * e * 0.65f;
                }
                else if (t < 0.34f)
                {
                    float u = (t - 0.09f) / 0.25f;
                    float e = Mathf.Sin(Mathf.PI * u);
                    float slide = (Mathf.PerlinNoise(t * 420f, 1.7f) - 0.5f) * 0.42f + Mathf.Sin(2f * Mathf.PI * (140f + u * 80f) * t) * 0.14f;
                    sample = slide * e;
                }
                else
                {
                    float u = (t - 0.34f) / 0.34f;
                    float e = (1f - u) * Mathf.Clamp01(u * 12f);
                    float f = u < 0.45f ? 784f : 1046.5f;
                    sample = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * f * 1.5f * t) * 0.22f) * e;
                }
                data[i] = Mathf.Clamp(sample, -1f, 1f);
            }
            var clip = AudioClip.Create("Procedural_DispenserVend", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
