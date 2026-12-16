using UnityEngine;
using UnityEngine.UI;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Painel Digital PCM / CMMS ao vivo montado na parede do Setor S5 Manutenção (Canvas World-Space 4K):
    /// Atualiza automaticamente em tempo real sempre que o aluno emite uma OS, para/religa uma máquina,
    /// retira/devolve o Kit LOTO ou conclui uma manutenção em campo!
    /// </summary>
    public sealed class MaintenancePcmBoardController : MonoBehaviour
    {
        public Text headerSubText;
        public Text lotoStatusText;
        public Image lotoStatusBg;
        public Text[] machineStatusTexts = new Text[3];
        public Image[] machineStatusBgs = new Image[3];
        public Text[] machineDetailTexts = new Text[3];
        public Text footerSummaryText;

        private int _lastVersion = -1;
        private float _pollTimer;

        private static readonly (string LineId, string ShortName, string DefaultPlan)[] Slots =
        {
            ("Linha_A", "FASE 1 · INJETORA PA66 (LINHA A)",       "Preventiva: Troca bico & calibração 265 °C"),
            ("Linha_B", "FASE 2 · PORTAL POKA-YOKE (LINHA B)",     "Preditiva: Vibração motorredutor & sensor M18"),
            ("Linha_C", "FASE 3 · CÉLULA ROBÓTICA NR-12 (LINHA C)","Preventiva: Lubrificação eixo 3 & cortina NR-12")
        };

        private void OnEnable()
        {
            _lastVersion = -1;
            RefreshBoard();
        }

        private void Update()
        {
            _pollTimer += Time.unscaledDeltaTime;
            if (_pollTimer < 0.25f) return;
            _pollTimer = 0f;

            if (_lastVersion != MaintenancePcmModal.StateVersion)
            {
                RefreshBoard();
            }
        }

        public void RefreshBoard()
        {
            _lastVersion = MaintenancePcmModal.StateVersion;

            int activeCount = 0;
            for (int i = 0; i < Slots.Length; i++)
            {
                var wo = MaintenancePcmModal.GetActiveWorkOrder(Slots[i].LineId);
                bool stopped = wo != null;
                if (stopped) activeCount++;

                if (machineStatusTexts != null && i < machineStatusTexts.Length && machineStatusTexts[i] != null)
                {
                    machineStatusTexts[i].text = stopped
                        ? $"PARADA · {wo.OrderCode} ({wo.Type.ToString().ToUpper()})"
                        : "OPERANDO NORMAL";
                    machineStatusTexts[i].color = Color.white;
                }
                if (machineStatusBgs != null && i < machineStatusBgs.Length && machineStatusBgs[i] != null)
                {
                    machineStatusBgs[i].color = stopped
                        ? new Color(0.78f, 0.16f, 0.14f, 1f)
                        : new Color(0.08f, 0.52f, 0.32f, 1f);
                }
                if (machineDetailTexts != null && i < machineDetailTexts.Length && machineDetailTexts[i] != null)
                {
                    machineDetailTexts[i].text = stopped
                        ? $"OS ATIVA: {wo.Step2Description}  →  Pressione [E] na máquina!"
                        : Slots[i].DefaultPlan;
                    machineDetailTexts[i].color = stopped
                        ? new Color(1.00f, 0.86f, 0.56f, 1f)
                        : new Color(0.74f, 0.86f, 0.96f, 1f);
                }
            }

            bool hasLoto = MaintenancePcmModal.HasLotoKit;
            if (lotoStatusText != null)
                lotoStatusText.text = hasLoto ? "KIT LOTO: EM CAMPO" : "KIT LOTO: NA ESTAÇÃO";
            if (lotoStatusBg != null)
                lotoStatusBg.color = hasLoto ? new Color(0.08f, 0.54f, 0.34f, 1f) : new Color(0.68f, 0.42f, 0.06f, 1f);

            int doneCount = MaintenancePcmModal.CompletedCount;
            if (headerSubText != null)
            {
                headerSubText.text = activeCount > 0
                    ? $"ALERTA PCM: {activeCount} MÁQUINA(S) EM INTERVENÇÃO LOTO  ·  OS CONCLUÍDAS NO TURNO: {doneCount}"
                    : $"PLANTA 100% DISPONÍVEL  ·  USE O TERMINAL PCM [E] PARA PROGRAMAR PARADA  ·  OS CONCLUÍDAS: {doneCount}";
            }

            if (footerSummaryText != null)
            {
                string last = MaintenancePcmModal.LastCompletedSummary;
                footerSummaryText.text = string.IsNullOrEmpty(last)
                    ? "CRONOGRAMA PREVENTIVO ATIVO  ·  NENHUMA OS CONCLUÍDA AINDA NESTE TURNO"
                    : $"ÚLTIMA OS CONCLUÍDA: {last}   |   TOTAL NO TURNO: {doneCount}";
            }
        }
    }
}
