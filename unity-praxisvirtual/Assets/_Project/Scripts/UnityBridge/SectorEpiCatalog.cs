using System.Collections.Generic;
using PraxisVirtual.Core;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Catálogo centralizado de EPIs Específicos por Setor / Máquina (NR-06, NR-10, NR-11, NR-12, CONAMA 275).
    /// Permite que o aprendiz comece sem EPI (roupa civil), equipe o Kit Básico de Circulação no Vestiário
    /// e retorne ao Dispenser NR-06 sob demanda para incluir EPIs específicos conforme os riscos de cada setor!
    /// </summary>
    public static class SectorEpiCatalog
    {
        public const string KeyUniformeVestido    = "VESTIARIO_UNIFORME_VESTIDO";
        public const string KeyEpiDevolvidoTurno  = "FIM_TURNO_EPI_DEVOLVIDO";
        public const string KeySstBriefingDone    = "SST_BRIEFING_FERNANDA_OK";
        public const string KeyNr11HelmetVest     = "EPI_SPEC_NR11_CAPACETE_COLETE";
        public const string KeyNr10InsulatingGlv  = "EPI_SPEC_NR10_LUVA_ISOLANTE";
        public const string KeyNr12CutGloves      = "EPI_SPEC_NR12_LUVA_ANTICORTE";
        public const string KeyConamaRespirator   = "EPI_SPEC_CONAMA_RESPIRADOR";

        public sealed class SpecificEpiSpec
        {
            public string Key;
            public string IconResource;
            public string ShortName;
            public string Title;
            public string CaLine;
            public string NormTag;
            public string RiskAndSectors;
        }

        public static readonly SpecificEpiSpec[] SpecificItems =
        {
            new SpecificEpiSpec
            {
                Key = KeyNr11HelmetVest,
                IconResource = "UI/Icons/epi_capacete_colete_ca31469",
                ShortName = "Capacete + Colete NR-11",
                Title = "Capacete Classe B + Colete Alta Visib.",
                CaLine = "CA 31469 · Val. 11/2029",
                NormTag = "NR-11 · LOGÍSTICA & EMPILHADEIRAS",
                RiskAndSectors = "Obrigatório p/ Empilhadeiras (Contrapeso/Retrátil), Docas e Conferência B2"
            },
            new SpecificEpiSpec
            {
                Key = KeyNr10InsulatingGlv,
                IconResource = "UI/Icons/epi_luva_isolante_ca28910",
                ShortName = "Luvas Isolantes NR-10",
                Title = "Luvas Isolantes Classe 0 (1000V)",
                CaLine = "CA 28910 · Val. 08/2028",
                NormTag = "NR-10 · MANUTENÇÃO & SUBESTAÇÃO 380V",
                RiskAndSectors = "Obrigatório p/ Bloqueio LOTO 380V e reparo de Fio Exposto (5S Depois)"
            },
            new SpecificEpiSpec
            {
                Key = KeyNr12CutGloves,
                IconResource = "UI/Icons/epi_luva_anticorte_ca35412",
                ShortName = "Luvas Anticorte NR-12",
                Title = "Luvas Anticorte Nível 5 (Kevlar)",
                CaLine = "CA 35412 · Val. 10/2029",
                NormTag = "NR-12 · PRODUÇÃO, SMED & ROBÔ",
                RiskAndSectors = "Obrigatório p/ Setup SMED (Linha B), Poka-Yoke e Célula Robótica (Linha C)"
            },
            new SpecificEpiSpec
            {
                Key = KeyConamaRespirator,
                IconResource = "UI/Icons/epi_respirador_pff2_ca38944",
                ShortName = "Respirador PFF2 + Luva Química",
                Title = "Respirador PFF2 + Luva Nitrílica Química",
                CaLine = "CA 38944 · Val. 05/2029",
                NormTag = "NR-06 / CONAMA 275 · QUÍMICOS & RESÍDUOS",
                RiskAndSectors = "Obrigatório p/ Ecoponto CONAMA 275 e limpeza de Óleo/Resíduos (5S Depois)"
            }
        };

        public static SpecificEpiSpec FindByKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < SpecificItems.Length; i++)
                if (SpecificItems[i].Key == key) return SpecificItems[i];
            return null;
        }

        public static bool HasSpecificEpi(SimSessionState session, string key)
        {
            if (session == null || session.missoesBlocos == null || string.IsNullOrEmpty(key)) return false;
            return session.missoesBlocos.TryGetValue(key, out object val) && val is bool b && b;
        }

        public static void SetSpecificEpi(SimSessionState session, string key, bool equipped)
        {
            if (session == null || session.missoesBlocos == null || string.IsNullOrEmpty(key)) return;
            if (equipped) session.missoesBlocos[key] = true;
            else session.missoesBlocos.Remove(key);
        }

        public static int CountEquippedSpecific(SimSessionState session)
        {
            if (session == null) return 0;
            int n = 0;
            for (int i = 0; i < SpecificItems.Length; i++)
                if (HasSpecificEpi(session, SpecificItems[i].Key)) n++;
            return n;
        }

        /// <summary>
        /// Retorna qual EPI específico é exigido por determinada estação/máquina/obstáculo (ou null se bastar o Kit Básico).
        /// </summary>
        public static SpecificEpiSpec GetRequiredSpecificEpi(InteractableKind kind, string itemId, string rodadaAtual)
        {
            switch (kind)
            {
                case InteractableKind.ForkliftDrive:
                case InteractableKind.ReachliftChecklist:
                case InteractableKind.B2Conferencia:
                    return FindByKey(KeyNr11HelmetVest);

                case InteractableKind.B5Loto:
                    return FindByKey(KeyNr10InsulatingGlv);

                case InteractableKind.B4Smed:
                case InteractableKind.B2PokaYoke:
                case InteractableKind.MachineInspectRobot:
                    return FindByKey(KeyNr12CutGloves);

                case InteractableKind.B4Conama:
                    return FindByKey(KeyConamaRespirator);

                case InteractableKind.Obstacle5S:
                    // Na Rodada Antes (diagnóstico visual) o Kit Básico basta; na Rodada Depois (intervenção física) exige EPI específico!
                    if (rodadaAtual == "Depois")
                    {
                        if (itemId == "Obs_FioExposto_01") return FindByKey(KeyNr10InsulatingGlv);
                        if (itemId == "Obs_OleoPiso_01" || itemId == "Obs_DescarteIrregular_01") return FindByKey(KeyConamaRespirator);
                    }
                    return null;

                default:
                    return null;
            }
        }

        /// <summary>
        /// Retorna true se o aprendiz já tem todos os EPIs necessários (Kit Básico + Específico do setor).
        /// Caso contrário, devolve a mensagem pedagógica clara orientando voltar ao Dispenser NR-06!
        /// </summary>
        public static bool CheckAccess(SimSessionState session, InteractableKind kind, string itemId, string stationLabel, out string blockMessage, out SpecificEpiSpec missingSpecific)
        {
            blockMessage = null;
            missingSpecific = null;
            if (session == null) return true;

            // Vestiário, Armário de Uniforme, Saída de Turno, Chefias, Porta do Mezanino, Assentos, Sanitários/Chuveiros, Centro SENAI e Carrinho Externo não exigem EPI!
            if (kind == InteractableKind.VestiarioNr06 || kind == InteractableKind.LockerUniformChange || kind == InteractableKind.FactoryExitDoor
                || kind == InteractableKind.ChefiaNpc || kind == InteractableKind.MezzanineDoor || kind == InteractableKind.SitSeat
                || kind == InteractableKind.RestroomStall || kind == InteractableKind.GolfCartDrive
                || kind == InteractableKind.TrainingProfessor || kind == InteractableKind.TrainingScreen || kind == InteractableKind.TrainingDeskTablet)
                return true;

            bool epiAtivo = session.epiEquipado && !HasSpecificEpi(session, KeyEpiDevolvidoTurno);
            if (!epiAtivo)
            {
                blockMessage = "BLOQUEADO NR-06: Você está sem EPI vestido. Vá à Estação Moderna de EPIs (Sala 1C) e retire/vista seu Kit Básico NR-06 [E]!";
                return false;
            }

            var req = GetRequiredSpecificEpi(kind, itemId, session.rodadaAtual);
            if (req != null && !HasSpecificEpi(session, req.Key))
            {
                missingSpecific = req;
                blockMessage = $"EPI ESPECÍFICO OBRIGATÓRIO ({req.NormTag}): Para realizar '{stationLabel}', volte ao Dispenser NR-06 no Vestiário (aba 'EPIs por Setor') e retire: {req.Title} ({req.CaLine})!";
                return false;
            }
            return true;
        }

        public static string BuildEquippedSummary(SimSessionState session)
        {
            if (session == null || !session.epiEquipado) return "SEM EPI (Civil)";
            if (HasSpecificEpi(session, KeyEpiDevolvidoTurno)) return "Devolvido (Fim)";
            int extra = CountEquippedSpecific(session);
            return extra > 0 ? $"Básico + {extra} Setor" : "Kit Básico OK";
        }
    }
}
