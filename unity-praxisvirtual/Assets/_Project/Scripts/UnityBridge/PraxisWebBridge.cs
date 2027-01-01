using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Ponte nativa WebGL (PraxisWebBridge.jslib) para rodar 100% no navegador (Vercel):
    /// - Download direto de arquivos .simlab v3, .csv e .png (Planta 2D / Espaguete)
    /// - Síntese de voz humana pt-BR via Web Speech API (Masculino / Feminino)
    /// - Leitura de parâmetros ?enc=XX&amp;cenario=... vindos do PRAXIS ERP
    /// - Abertura segura de links externos (PRAXIS ERP) em nova aba
    /// </summary>
    public static class PraxisWebBridge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void PraxisWeb_DownloadTextFile(string filename, string content, string mime);
        [DllImport("__Internal")] private static extern void PraxisWeb_DownloadBase64File(string filename, string base64, string mime);
        [DllImport("__Internal")] private static extern void PraxisWeb_SpeakPtBr(string text, int preferFemale);
        [DllImport("__Internal")] private static extern void PraxisWeb_StopSpeech();
        [DllImport("__Internal")] private static extern int  PraxisWeb_IsSpeaking();
        [DllImport("__Internal")] private static extern string PraxisWeb_GetQueryParam(string name);
        [DllImport("__Internal")] private static extern void PraxisWeb_OpenUrl(string url);
        [DllImport("__Internal")] private static extern int  PraxisWeb_IsTouchDevice();
        [DllImport("__Internal")] private static extern void PraxisWeb_SaveSimSyncToErp(int encId, string simlabJson, string spaghettiB64);
        [DllImport("__Internal")] private static extern void PraxisWeb_SaveAndCloseSimulator(int encId, string simlabJson, string spaghettiB64);
#endif

        public static bool IsWebGlRuntime
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        public static void DownloadTextFile(string filename, string content, string mime = "text/plain;charset=utf-8")
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { PraxisWeb_DownloadTextFile(filename, content ?? "", mime); }
            catch (Exception ex) { Debug.LogWarning($"[PraxisWebBridge] DownloadTextFile: {ex.Message}"); }
#endif
        }

        public static void DownloadBinaryFile(string filename, byte[] bytes, string mime = "application/octet-stream")
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                if (bytes == null || bytes.Length == 0) return;
                PraxisWeb_DownloadBase64File(filename, Convert.ToBase64String(bytes), mime);
            }
            catch (Exception ex) { Debug.LogWarning($"[PraxisWebBridge] DownloadBinaryFile: {ex.Message}"); }
#endif
        }

        public static void SpeakPtBr(string text, bool preferFemale)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { PraxisWeb_SpeakPtBr(text ?? "", preferFemale ? 1 : 0); }
            catch (Exception ex) { Debug.LogWarning($"[PraxisWebBridge] SpeakPtBr: {ex.Message}"); }
#endif
        }

        public static void StopSpeech()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { PraxisWeb_StopSpeech(); } catch { }
#endif
        }

        public static bool IsSpeaking()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { return PraxisWeb_IsSpeaking() != 0; } catch { return false; }
#else
            return false;
#endif
        }

        public static string GetQueryParam(string paramName)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { return PraxisWeb_GetQueryParam(paramName) ?? ""; }
            catch { return ""; }
#else
            return "";
#endif
        }

        public static void OpenUrl(string url)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { PraxisWeb_OpenUrl(url); }
            catch { Application.OpenURL(url); }
#else
            Application.OpenURL(url);
#endif
        }

        public static bool IsTouchDevice()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { return PraxisWeb_IsTouchDevice() != 0; } catch { return Application.isMobilePlatform; }
#else
            return Application.isMobilePlatform;
#endif
        }

        /// <summary>
        /// Sincroniza automaticamente a sessão (.simlab v3 SHA-256 + Espaguete PNG) no localStorage
        /// compartilhado com o PRAXIS ERP do aluno — eliminando a necessidade de baixar e subir arquivos!
        /// </summary>
        public static void SaveSimSyncToErp(int encId, string simlabJson, byte[] spaghettiPngBytes = null)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                string spB64 = (spaghettiPngBytes != null && spaghettiPngBytes.Length > 0)
                    ? Convert.ToBase64String(spaghettiPngBytes)
                    : "";
                PraxisWeb_SaveSimSyncToErp(encId, simlabJson ?? "", spB64);
            }
            catch (Exception ex) { Debug.LogWarning($"[PraxisWebBridge] SaveSimSyncToErp: {ex.Message}"); }
#endif
        }

        /// <summary>
        /// Salva e sincroniza todo o progresso final no PRAXIS ERP e fecha a janela/aba do Simulador 3D
        /// (com fallback seguro redirecionando para erp.html?enc=XX caso o navegador bloqueie window.close).
        /// </summary>
        public static void SaveAndCloseSimulator(int encId, string simlabJson, byte[] spaghettiPngBytes = null)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                string spB64 = (spaghettiPngBytes != null && spaghettiPngBytes.Length > 0)
                    ? Convert.ToBase64String(spaghettiPngBytes)
                    : "";
                PraxisWeb_SaveAndCloseSimulator(encId, simlabJson ?? "", spB64);
            }
            catch (Exception ex) { Debug.LogWarning($"[PraxisWebBridge] SaveAndCloseSimulator: {ex.Message}"); }
#else
            Debug.Log($"[PraxisWebBridge] SaveAndCloseSimulator (Editor) — ENC {encId:00} salvo com sucesso.");
#endif
        }
    }
}
