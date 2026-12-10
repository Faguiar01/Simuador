using System.Collections.Generic;
using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    public enum InteractableKind
    {
        VestiarioNr06,
        Obstacle5S,
        ChefiaNpc
    }

    /// <summary>
    /// Ponto interativo [E] do MVP Unity 6 (Vestiário NR-06, 8 desvios 5S e 4 Chefias JOTA).
    /// </summary>
    public sealed class MvpInteractable : MonoBehaviour
    {
        public static readonly List<MvpInteractable> All = new List<MvpInteractable>();

        public InteractableKind kind;
        public string itemId;
        public string displayLabel = "Interagir";
        public float interactRadius = 2.6f;

        [Header("Referências Opcionais")]
        public GameObject gateToUnlock;
        public GameObject problemVisual;
        public GameObject fixedVisual;
        public JotaRadioClient jotaClient;
        public string npcPersona;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void TriggerInteract(MvpPlayerController player, SimulationRunner runner)
        {
            if (runner == null || runner.Session == null) return;
            var s = runner.Session;

            if (kind == InteractableKind.VestiarioNr06)
            {
                s.epiEquipado = true;
                s.epiJustificativa = "Calçado biqueira, óculos antirrisco e protetor auricular com CA válido (NR-06).";
                CriteriaEvaluator.Evaluate(s);
                if (player.epiVisualGroup != null) player.epiVisualGroup.SetActive(true);
                if (gateToUnlock != null) gateToUnlock.SetActive(false);
                player.ShowToast("EPIs NR-06 validados e equipados! Portão B1 liberado para acesso ao galpão.");
            }
            else if (kind == InteractableKind.Obstacle5S)
            {
                s.obstaculosInspecionados[itemId] = true;
                if (s.rodadaAtual == "Depois")
                {
                    s.obstaculosCorrigidos[itemId] = true;
                    if (problemVisual != null) problemVisual.SetActive(false);
                    if (fixedVisual != null) fixedVisual.SetActive(true);
                    runner.Engine.SyncModifiers(s);
                    CriteriaEvaluator.Evaluate(s);
                    runner.SyncSessionOee();
                    player.ShowToast($"[5S CORRIGIDO] {displayLabel} — OEE atualizado: {runner.LatestSnapshot.Oee.GlobalPct:0.0}%!");
                }
                else
                {
                    CriteriaEvaluator.Evaluate(s);
                    player.ShowToast($"[DIAGNÓSTICO ANTES] {displayLabel} registrado! Alterne para Rodada 'Depois' no HUD para corrigir.");
                }
            }
            else if (kind == InteractableKind.ChefiaNpc)
            {
                player.ShowToast($"Conectando no Rádio JOTA com {displayLabel}...");
                if (jotaClient != null)
                {
                    jotaClient.AskManager(itemId, npcPersona, "Qual a prioridade técnica do nosso Squad agora?", reply =>
                    {
                        player.ShowToast($"{displayLabel}: {reply}", 9.0f);
                    });
                }
            }
        }
    }
}
