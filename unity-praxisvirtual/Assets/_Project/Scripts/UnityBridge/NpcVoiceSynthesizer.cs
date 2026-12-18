using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Síntese de Voz Humana pt-BR 100% gratuita (R$ 0) com distinção real de gênero (Masculino / Feminino):
    /// - Prioridade 1 (Voz Neural Ultra-Natural): Microsoft Edge Neural TTS (pt-BR-FranciscaNeural / pt-BR-AntonioNeural)
    ///   caso 'edge-tts' esteja disponível no Python.
    /// - Prioridade 2 (Nativo Windows 10/11 — zero instalação): Windows WinRT OneCore SpeechSynthesizer
    ///   com voz MASCULINA real (Microsoft Daniel pt-BR) e voz FEMININA real (Microsoft Maria pt-BR)!
    /// - Prioridade 3 (Fallback legado): System.Speech SAPI5.
    /// Expõe IsSpeaking e CurrentSpeechEnergy em tempo real para animar o medidor de frequência no modal da chefia!
    /// </summary>
    public static class NpcVoiceSynthesizer
    {
        public static bool VoiceEnabled { get; set; } = true;
        private static Process _activeProcess;
        private static float _speakStartUnscaled;
        private static float _estimatedDuration;

        public static bool IsSpeaking
        {
            get
            {
                if (!VoiceEnabled || IndustrialAudioEngine.IsMuted) return false;
#if UNITY_WEBGL && !UNITY_EDITOR
                return PraxisWebBridge.IsSpeaking();
#else
                if (_activeProcess != null)
                {
                    try
                    {
                        if (!_activeProcess.HasExited) return true;
                    }
                    catch { /* processo já finalizado */ }
                }
                return false;
#endif
            }
        }

        /// <summary>
        /// Energia instantânea normalizada (0..1) para animar as barras de frequência vocal na janela do supervisor.
        /// </summary>
        public static float GetFrequencyBarLevel(int barIndex, int totalBars, float time)
        {
            if (!IsSpeaking) return 0.08f;
            float elapsed = Mathf.Max(0f, time - _speakStartUnscaled);
            // Pequena latência natural de síntese (~0.25s) seguida de modulação silábica orgânica
            float ramp = Mathf.Clamp01(elapsed / 0.30f);
            float centerDist = Mathf.Abs((barIndex + 0.5f) / Mathf.Max(1, totalBars) - 0.5f) * 2f;
            float env = Mathf.Lerp(1.0f, 0.42f, centerDist);
            float syllable = 0.55f + 0.45f * Mathf.Sin(time * 9.5f + Mathf.Sin(time * 3.1f) * 2.0f);
            float waveA = 0.5f + 0.5f * Mathf.Sin(time * (11.0f + barIndex * 1.37f) + barIndex * 0.9f);
            float waveB = 0.5f + 0.5f * Mathf.Cos(time * (16.5f - barIndex * 0.83f) + barIndex * 1.7f);
            float val = ramp * env * syllable * (0.28f + 0.72f * (waveA * 0.62f + waveB * 0.38f));
            return Mathf.Clamp(val, 0.10f, 0.98f);
        }

        public static void ToggleVoice()
        {
            VoiceEnabled = !VoiceEnabled;
            if (!VoiceEnabled) StopSpeaking();
        }

        public static void Speak(string text, bool preferFemale)
        {
            StopSpeaking();
            if (!VoiceEnabled || IndustrialAudioEngine.IsMuted || string.IsNullOrWhiteSpace(text))
                return;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                string clean = CleanForSpeech(text);
                if (string.IsNullOrEmpty(clean)) return;

                string edgeVoice = preferFemale ? "pt-BR-FranciscaNeural" : "pt-BR-AntonioNeural";
                string winName = preferFemale ? "Maria" : "Daniel";
                string genderHint = preferFemale ? "Female" : "Male";
                string tempDir = Path.GetTempPath();
                CleanupOldVoiceTempFiles(tempDir);
                string uid = Guid.NewGuid().ToString("N").Substring(0, 8);
                string tempTxtPath = Path.Combine(tempDir, $"praxis_npc_voice_{uid}.txt");
                string tempMp3Path = Path.Combine(tempDir, $"praxis_npc_voice_{uid}.mp3");
                string tempWavPath = Path.Combine(tempDir, $"praxis_npc_voice_{uid}.wav");
                File.WriteAllText(tempTxtPath, clean, new UTF8Encoding(false));

                string safeTxt = tempTxtPath.Replace("'", "''");
                string safeMp3 = tempMp3Path.Replace("'", "''");
                string safeWav = tempWavPath.Replace("'", "''");

                // 1) Edge Neural TTS (se python + edge-tts estiverem instalados)
                // 2) WinRT OneCore SpeechSynthesizer nativo (Microsoft Daniel MASCULINO / Microsoft Maria FEMININO!)
                // 3) Fallback SAPI5 System.Speech
                string psScript =
                    "$ErrorActionPreference = 'SilentlyContinue'; " +
                    $"$text = [System.IO.File]::ReadAllText('{safeTxt}', [System.Text.Encoding]::UTF8); " +
                    "$done = $false; " +
                    "try { " +
                    $"  & python -m edge_tts --voice '{edgeVoice}' --file '{safeTxt}' --write-media '{safeMp3}' 2>$null; " +
                    $"  if ($LASTEXITCODE -eq 0 -and (Test-Path '{safeMp3}') -and (Get-Item '{safeMp3}').Length -gt 800) {{ " +
                    "    Add-Type -AssemblyName presentationCore; " +
                    "    $mp = New-Object System.Windows.Media.MediaPlayer; " +
                    $"    $mp.Open([Uri]'{safeMp3}'); $mp.Volume = 0.95; $mp.Play(); " +
                    "    Start-Sleep -Milliseconds 350; " +
                    "    $waited = 0; while (($mp.NaturalDuration.HasTimeSpan -eq $false -or $mp.Position -lt $mp.NaturalDuration.TimeSpan) -and $waited -lt 28000) { Start-Sleep -Milliseconds 160; $waited += 160 }; " +
                    "    $mp.Close(); $done = $true; " +
                    "  } " +
                    "} catch { } " +
                    "if (-not $done) { " +
                    "  try { " +
                    "    [Windows.Media.SpeechSynthesis.SpeechSynthesizer, Windows.Media.SpeechSynthesis, ContentType=WindowsRuntime] | Out-Null; " +
                    "    Add-Type -AssemblyName System.Runtime.WindowsRuntime; " +
                    "    $asTaskGen = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]; " +
                    "    $synth = New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer; " +
                    "    $all = [Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices; " +
                    $"    $v = $all | Where-Object {{ $_.Language -like 'pt*' -and $_.DisplayName -like '*{winName}*' }} | Select-Object -First 1; " +
                    $"    if (-not $v) {{ $v = $all | Where-Object {{ $_.Language -like 'pt*' -and $_.Gender.ToString() -eq '{genderHint}' }} | Select-Object -First 1 }}; " +
                    $"    if (-not $v) {{ $v = $all | Where-Object {{ $_.Gender.ToString() -eq '{genderHint}' }} | Select-Object -First 1 }}; " +
                    "    if ($v) { $synth.Voice = $v }; " +
                    "    try { $synth.Options.SpeakingRate = 1.06 } catch { }; " +
                    "    $op = $synth.SynthesizeTextToStreamAsync($text); " +
                    "    $asTask = $asTaskGen.MakeGenericMethod([Windows.Media.SpeechSynthesis.SpeechSynthesisStream]); " +
                    "    $task = $asTask.Invoke($null, @($op)); $task.Wait(-1) | Out-Null; " +
                    "    $netStream = [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($task.Result); " +
                    $"    $fs = [System.IO.File]::Create('{safeWav}'); $netStream.CopyTo($fs); $fs.Close(); $netStream.Close(); " +
                    $"    if ((Test-Path '{safeWav}') -and (Get-Item '{safeWav}').Length -gt 1000) {{ " +
                    $"      $sp = New-Object System.Media.SoundPlayer '{safeWav}'; $sp.PlaySync(); $sp.Dispose(); $done = $true; " +
                    "    } " +
                    "  } catch { } " +
                    "} " +
                    "if (-not $done) { " +
                    "  try { " +
                    "    Add-Type -AssemblyName System.Speech; " +
                    "    $s = New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
                    "    $s.Rate = 1; $s.Volume = 95; " +
                    "    $voices = $s.GetInstalledVoices() | Where-Object { $_.Enabled }; " +
                    $"    $v = $voices | Where-Object {{ $_.VoiceInfo.Culture.Name -like 'pt*' -and $_.VoiceInfo.Name -like '*{winName}*' }} | Select-Object -First 1; " +
                    $"    if (-not $v) {{ $v = $voices | Where-Object {{ $_.VoiceInfo.Culture.Name -like 'pt*' -and $_.VoiceInfo.Gender.ToString() -eq '{genderHint}' }} | Select-Object -First 1 }}; " +
                    "    if (-not $v) { $v = $voices | Where-Object { $_.VoiceInfo.Culture.Name -like 'pt*' } | Select-Object -First 1 }; " +
                    "    if ($v) { $s.SelectVoice($v.VoiceInfo.Name) }; " +
                    "    $s.Speak($text); " +
                    "  } catch { } " +
                    "}; " +
                    $"Remove-Item -LiteralPath '{safeTxt}','{safeMp3}','{safeWav}' -Force -ErrorAction SilentlyContinue";

                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(psScript));
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand {encoded}",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = false,
                    RedirectStandardError = false
                };
                _speakStartUnscaled = Time.realtimeSinceStartup;
                _estimatedDuration = Mathf.Clamp(clean.Length * 0.065f, 1.5f, 26f);
                _activeProcess = Process.Start(psi);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PraxisVirtual] Voz TTS indisponível neste ambiente: {ex.Message}");
            }
#elif UNITY_WEBGL && !UNITY_EDITOR
            string cleanWeb = CleanForSpeech(text);
            if (!string.IsNullOrEmpty(cleanWeb))
            {
                _speakStartUnscaled = Time.realtimeSinceStartup;
                _estimatedDuration = Mathf.Clamp(cleanWeb.Length * 0.065f, 1.5f, 26f);
                PraxisWebBridge.SpeakPtBr(cleanWeb, preferFemale);
            }
#endif
        }

        public static void StopSpeaking()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PraxisWebBridge.StopSpeech();
#endif
            if (_activeProcess == null) return;
            try
            {
                if (!_activeProcess.HasExited) _activeProcess.Kill();
            }
            catch { /* ignora se já finalizou */ }
            finally
            {
                try { _activeProcess.Dispose(); } catch { }
                _activeProcess = null;
            }
        }

        private static void CleanupOldVoiceTempFiles(string tempDir)
        {
            try
            {
                DateTime cutoff = DateTime.UtcNow.AddMinutes(-2);
                foreach (string f in Directory.GetFiles(tempDir, "praxis_npc_voice*"))
                {
                    try
                    {
                        if (File.GetLastWriteTimeUtc(f) < cutoff) File.Delete(f);
                    }
                    catch { /* arquivo ainda em uso por outra instância */ }
                }
            }
            catch { /* ignora erro de listagem */ }
        }

        private static string CleanForSpeech(string raw)
        {
            string s = raw
                .Replace("\n", ". ")
                .Replace("\r", " ")
                .Replace("*", "")
                .Replace("→", " para ")
                .Replace("->", " para ")
                .Replace("≤", " menor ou igual a ")
                .Replace("≥", " maior ou igual a ")
                .Replace("[E]", "tecla E")
                .Replace("[G]", "tecla G")
                .Replace("[ESC]", "tecla Escape")
                .Replace("|", ", ");
            int colon = s.IndexOf(':');
            if (colon > 0 && colon < 48 &&
                (s.StartsWith("Fernanda") || s.StartsWith("Carlos") || s.StartsWith("Helena")
                 || s.StartsWith("Roberto") || s.StartsWith("Marcos") || s.StartsWith("Juliana")
                 || s.StartsWith("Paulo")))
            {
                s = s.Substring(colon + 1).Trim();
            }
            if (s.Length > 520) s = s.Substring(0, 520);
            return s.Trim();
        }
    }
}
