using PraxisVirtual.Core;
using PraxisVirtual.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace PraxisVirtual.Editor
{
    /// <summary>
    /// Construtor arquitetônico realista do CENTRO DE TREINAMENTO SENAI (Sala de Aula 4.0 Multi-UC):
    /// - Encostado rente à Parede Norte do Galpão 1 (X: +6.0..+18.8, Z: -21.55..-5.60 -> 204 m², ZERO espaço ocioso atrás!)
    /// - Paredes panorâmicas de vidro temperado (Sul, Leste e Oeste) com faixa jateada corporativa SENAI e montantes slim grafite
    /// - Porta automática dupla de vidro com sensor de presença (SensorSlidingDoor)
    /// - Telão LED 4K Interativo ao vivo (TrainingScreenController) sincronizado com a UC selecionada
    /// - 6 Mesas Duplas Corporativas (12 postos) com 12 Tablets REAIS (Tablet.prefab) embutidos em suportes 22° clicáveis [E]
    /// - 12 Cadeiras Ergonômicas Esculpidas (malhas curvas lisas, base 5 rodízios, encosto lombar curvo, 100% sentáveis [E]!)
    /// - Mesa Executiva do Professor + Prof. Fabio (Docente SENAI, sem capacete, voz pt-BR e IA curricular!)
    /// - Faixa Verde de Visitantes no piso conectando direto à Recepção SST (Eng. Fernanda) & Vestiário NR-06!
    /// </summary>
    public static class SenaiTrainingCenterBuilder
    {
        private const string UfTabletPrefab = "Assets/UnityFactorySceneHDRP/Scene_Factory/AnimationSample/Prefabs/Tablet.prefab";
        private const string UwTabletPrefab = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/AnimationSample/Pefabs/Tablet.prefab";

        // Limites exatos da sala COLADA ao lado da Recepção SST (Z = -19.05 fica À FRENTE de todos os pilares amarelos/parede do galpão — ZERO objeto invadindo o Telão 4K!)
        public const float MinX = -11.20f;
        public const float MaxX =   1.60f;
        public const float MinZ = -19.05f;
        public const float MaxZ =  -5.60f;
        public const float CenterX = (MinX + MaxX) * 0.5f;   // -4.80
        public const float CenterZ = (MinZ + MaxZ) * 0.5f;   // -12.325
        public const float Width = MaxX - MinX;              // 12.80 m
        public const float Depth = MaxZ - MinZ;              // 13.45 m
        public const float Height = 3.45f;

        /// <summary>Ponto ideal de spawn seguro dentro da entrada da Sala de Aula SENAI olhando para o Prof. Fabio e Telão 4K!</summary>
        public static readonly Vector3 ClassroomSpawnPos = new Vector3(-4.80f, 0.05f, -7.25f);

        public static void BuildSenaiTrainingCenter(
            Transform root,
            SimulationRunner runner,
            JotaRadioClient jota,
            RuntimeAnimatorController acIdle,
            IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var room = new GameObject("Centro_Treinamento_SENAI_Sala40");
            room.transform.SetParent(root, false);

            Material senaiNavy = CreateSimplePbr("Mat_SENAI_Navy", new Color(0.05f, 0.16f, 0.38f), 0.10f, 0.42f);
            Material senaiBlue = CreateSimplePbr("Mat_SENAI_Blue", new Color(0.08f, 0.34f, 0.68f), 0.10f, 0.45f);
            Material woodSlats = CreateSimplePbr("Mat_SENAI_WoodSlat", new Color(0.56f, 0.40f, 0.25f), 0.04f, 0.42f);
            Material woodFloor = CreateSimplePbr("Mat_SENAI_VinylFloor", new Color(0.74f, 0.69f, 0.61f), 0.05f, 0.52f);
            Material chairMesh = CreateSimplePbr("Mat_SENAI_ChairMesh", new Color(0.14f, 0.17f, 0.22f), 0.04f, 0.28f);
            Material chairAccent = CreateSimplePbr("Mat_SENAI_ChairBlue", new Color(0.10f, 0.32f, 0.58f), 0.06f, 0.34f);
            Material frostedBand = CreateTransparentGlass("Mat_SENAI_FrostedBand", new Color(0.78f, 0.88f, 0.96f, 0.34f), 0.72f);
            Material safeGreenWalk = CreateSimplePbr("Mat_SENAI_VisitorWalk", new Color(0.10f, 0.58f, 0.34f), 0.04f, 0.38f);
            Material tabletScreenMat = CreateEmissiveMat("Mat_SENAI_TabletGlow", new Color(0.08f, 0.38f, 0.66f), new Color(0.12f, 0.58f, 0.86f) * 1.15f);

            // 1. PISO CORPORATIVO & FORRO ACÚSTICO SUSPENSO (Z = -19.05 rente à face interna limpa — ZERO pilar ou parede atravessando!)
            Box("Piso_Corporativo_SENAI", room.transform, new Vector3(CenterX, 0.015f, CenterZ), new Vector3(Width - 0.08f, 0.022f, Depth - 0.08f), woodFloor, false);
            Box("Tapete_Zona_Docente",    room.transform, new Vector3(CenterX, 0.028f, -16.85f), new Vector3(8.8f, 0.008f, 3.3f), senaiNavy, false);
            Box("Forro_Acustico_SENAI",   room.transform, new Vector3(CenterX, Height + 0.06f, CenterZ), new Vector3(Width + 0.22f, 0.14f, Depth + 0.22f), p.CeilingWhite, true);

            // 6 Luminárias LED Lineares embutidas no forro + 2 Point Lights suaves (dentro do orçamento URP!)
            float[] lightZs = { -16.8f, -12.3f, -7.9f };
            float[] lightXs = { CenterX - 3.1f, CenterX + 3.1f };
            foreach (float lz in lightZs)
            {
                foreach (float lx in lightXs)
                {
                    Box($"Lum_LED_{lx:0}_{lz:0}", room.transform, new Vector3(lx, Height - 0.02f, lz), new Vector3(2.4f, 0.03f, 0.42f), p.SkylightEmissive, false);
                }
            }
            AddRoomPointLight(room.transform, "Luz_SENAI_Frente", new Vector3(CenterX, 3.12f, -15.6f), 11.5f, 15.0f);
            AddRoomPointLight(room.transform, "Luz_SENAI_Fundo",  new Vector3(CenterX, 3.12f,  -9.2f), 11.5f, 15.0f);

            // 2. PAREDE NORTE SÓLIDA À FRENTE DOS PILARES AMARELOS DO GALPÃO (Z = -19.05 — 100% limpa p/ o Telão 4K!)
            Box("Parede_Norte_SENAI_Base",   room.transform, new Vector3(CenterX, Height * 0.5f, MinZ + 0.08f), new Vector3(Width, Height, 0.22f), senaiNavy, true);
            Box("Rodape_Norte_SENAI",        room.transform, new Vector3(CenterX, 0.08f, MinZ + 0.21f), new Vector3(Width - 0.2f, 0.16f, 0.04f), p.DarkFrame, false);

            // Painéis ripados acústicos amadeirados nas laterais esquerda e direita do Telão 4K!
            for (int side = -1; side <= 1; side += 2)
            {
                float panelCenter = CenterX + side * 4.55f;
                Box($"Fundo_Ripado_{side}", room.transform, new Vector3(panelCenter, 1.72f, MinZ + 0.20f), new Vector3(3.1f, 3.10f, 0.03f), p.DarkFrame, false);
                for (int s = -7; s <= 7; s++)
                {
                    Box($"Ripa_{side}_{s}", room.transform, new Vector3(panelCenter + s * 0.20f, 1.72f, MinZ + 0.23f), new Vector3(0.085f, 3.04f, 0.035f), woodSlats, false);
                }
            }

            // Letreiro institucional acima do Telão 4K (Single-sided HD!)
            IndustrialFactoryDetailsBuilder.BuildWallSign(room.transform, "Letreiro_Interno_SENAI",
                new Vector3(CenterX, 3.16f, MinZ + 0.24f), 180f,
                "SENAI · CENTRO DE TREINAMENTO INDUSTRIAL   |   SALA 4.0",
                new Color(0.05f, 0.24f, 0.56f), 5.60f, 0.42f, p, 92);

            // 3. PAREDES DE VIDRO PANORÂMICAS:
            // - Oeste (X = -11.20) dividida em Norte (Z: -19.05..-11.40 = 7.65m) + VÃO DO TÚNEL COBERTO (Z: -11.40..-8.60 = 2.80m) + Sul (Z: -8.60..-5.60 = 3.00m)!
            BuildPanoramicGlassWall(room.transform, "Parede_Vidro_Oeste_N", new Vector3(MinX, 0f, -15.225f), 7.65f, 90f, p, frostedBand, senaiBlue);
            BuildPanoramicGlassWall(room.transform, "Parede_Vidro_Oeste_S", new Vector3(MinX, 0f,  -7.10f),  3.00f, 90f, p, frostedBand, senaiBlue);
            Box("Verga_Portal_Tunel_SENAI", room.transform, new Vector3(MinX, 3.05f, -10.00f), new Vector3(0.16f, 0.80f, 2.90f), senaiNavy, true);
            // - Leste (X = +1.60) contínua panorâmica
            BuildPanoramicGlassWall(room.transform, "Parede_Vidro_Leste_SENAI", new Vector3(MaxX, 0f, CenterZ), Depth, 90f, p, frostedBand, senaiBlue);
            // - Fachada Sul (Z = -5.60): 100% VIDRO PANORÂMICO CONTÍNUO FECHADO (ZERO saída direta para o chão de fábrica sem EPI!)
            BuildPanoramicGlassWall(room.transform, "Fachada_Vidro_Sul_Completa", new Vector3(CenterX, 0f, MaxZ), Width, 0f, p, frostedBand, senaiBlue);

            // TÚNEL COBERTO ENVIDRAÇADO p/ Recepção SST (travado até concluir 5 slides + Avaliação 5 Questões no Tablet!)
            // + CORREDOR DE ACESSO EXTERNO ao fundo Norte com Porta Corporativa da futura Recepção da Fábrica!
            BuildCoveredGlassTunnelToSafety(room.transform, runner, p, senaiNavy, senaiBlue, frostedBand, woodFloor);

            // Pórtico / Letreiro Externo Corporativo SENAI voltado para o corredor da fábrica (+Z)
            IndustrialFactoryDetailsBuilder.BuildWallSign(room.transform, "Letreiro_Fachada_Centro_SENAI",
                new Vector3(CenterX, 3.06f, MaxZ + 0.12f), 180f,
                "CENTRO DE TREINAMENTO SENAI  ·  SALA DE AULA 4.0\nFORMAÇÃO INDUSTRIAL INTEGRADA · MULTI-UC",
                new Color(0.05f, 0.28f, 0.62f), 5.40f, 0.78f, p, 96);

            // 4. TELÃO LED 4K INTERATIVO (5,2 m x 2,25 m) NA PAREDE NORTE LIMPA!
            BuildInteractive4KScreen(room.transform, new Vector3(CenterX, 1.76f, MinZ + 0.28f), p);

            // 5. MESA EXECUTIVA DO PROFESSOR (à esquerda, fora da frente do Telão 4K!) + ESTANTE + AR-CONDICIONADO + PLANTAS!
            GameObject realTabletPref = LoadRealTabletPrefab();
            BuildTeacherDeskAndAccessories(room.transform, new Vector3(CenterX - 3.95f, 0f, -16.75f), realTabletPref, p, senaiNavy, senaiBlue, chairMesh, chairAccent, tabletScreenMat);

            // Estante técnica lateral com manuais NRs/MSEP + Vasos botânicos nas laterais do telão
            BuildTechnicalBookshelf(room.transform, new Vector3(MaxX - 0.65f, 0f, -17.55f), p, senaiBlue);
            IndustrialComplexBuilder.BuildOfficePlant(room.transform, "Planta_SENAI_NO", new Vector3(MinX + 0.65f, 0f, -18.25f), p);
            IndustrialComplexBuilder.BuildOfficePlant(room.transform, "Planta_SENAI_NE", new Vector3(MaxX - 0.85f, 0f, -18.25f), p);

            // Ar-Condicionado Split moderno na parede superior Nordeste da sala
            var ac = new GameObject("ArCondicionado_Split_SENAI");
            ac.transform.SetParent(room.transform, false);
            ac.transform.position = new Vector3(CenterX + 4.50f, 2.94f, MinZ + 0.30f);
            Box("AC_Corpo", ac.transform, Vector3.zero, new Vector3(1.18f, 0.30f, 0.24f), p.CeilingWhite, false);
            Box("AC_Aleta", ac.transform, new Vector3(0f, -0.10f, 0.12f), new Vector3(1.06f, 0.05f, 0.03f), p.DarkFrame, false);
            Box("AC_Led",   ac.transform, new Vector3(0.42f, 0.02f, 0.125f), new Vector3(0.10f, 0.03f, 0.01f), p.Cyan, false);

            // 6. 6 MESAS DUPLAS MODERNAS (12 POSTOS) + 12 CADEIRAS ERGONÔMICAS CURVAS SENTÁVEIS [E] + 12 TABLETS REAIS EMBUTIDOS!
            Mesh seatMesh = SmoothEpiMeshBuilder.BuildErgonomicSeatMesh();
            Mesh backMesh = SmoothEpiMeshBuilder.BuildErgonomicBackrestMesh(highBack: false);
            Mesh starMesh = SmoothEpiMeshBuilder.BuildChairFiveStarBaseMesh();
            Mesh headMesh = SmoothEpiMeshBuilder.BuildChairHeadrestMesh();

            // Espaçamento ergonômico deixando livre o corredor lateral Oeste (X = -11.2..-9.4) direto para o Túnel da Segurança!
            float[] rowZs = { -13.85f, -11.25f, -8.65f };
            float[] colXs = { CenterX - 2.90f, CenterX + 2.90f };
            int deskNum = 1;
            int seatNum = 1;
            for (int r = 0; r < rowZs.Length; r++)
            {
                for (int c = 0; c < colXs.Length; c++)
                {
                    BuildStudentDoubleDeskStation(
                        room.transform,
                        deskNum++,
                        ref seatNum,
                        new Vector3(colXs[c], 0f, rowZs[r]),
                        realTabletPref,
                        seatMesh, backMesh, starMesh,
                        p, senaiNavy, chairMesh, chairAccent, tabletScreenMat);
                }
            }

            // Cadeira executiva do professor (com apoio de cabeça curvo!) atrás da Mesa do Professor
            BuildErgonomicChair(room.transform, "Cadeira_Executiva_ProfFabio",
                new Vector3(CenterX - 3.95f, 0f, -17.52f), 0f, true, seatMesh, backMesh, starMesh, headMesh, p, chairMesh, senaiBlue, makeSittable: false);

            // 7. NPC PROF. FABIO posicionado à DIREITA do Telão 4K (X = CenterX + 3.45 = -1.35) — 100% FORA da frente da tela!
            BuildProfessorFabioNpc(room.transform, new Vector3(CenterX + 3.45f, 0f, -16.45f), jota, acIdle);

            // 8. MAQUETE DIDÁTICA EM ESCALA DA LINHA DE PRODUÇÃO PV-400 (canto panorâmico Sul-Leste da sala SENAI!)
            BuildProductionLineScaleMaquette(room.transform, new Vector3(MaxX - 2.05f, 0f, MaxZ - 1.25f), p, senaiNavy, senaiBlue);
        }

        private static void BuildProductionLineScaleMaquette(Transform parent, Vector3 pos,
            IndustrialFactoryDetailsBuilder.DetailPalette p, Material senaiNavy, Material senaiBlue)
        {
            var maq = new GameObject("Maquete_Linha_Producao_PV400");
            maq.transform.SetParent(parent, false);
            maq.transform.localPosition = pos;

            var col = maq.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.72f, 0f);
            col.size = new Vector3(2.58f, 1.44f, 1.18f);

            // Pedestal expositor moderno com filete ciano + mesa técnica
            Box("Pedestal_Base",  maq.transform, new Vector3(0f, 0.42f, 0f), new Vector3(2.44f, 0.84f, 1.04f), senaiNavy, false);
            Box("Pedestal_Tampo", maq.transform, new Vector3(0f, 0.86f, 0f), new Vector3(2.54f, 0.05f, 1.14f), p.DarkFrame, false);
            Box("Pedestal_LED",   maq.transform, new Vector3(0f, 0.835f, 0.55f), new Vector3(2.46f, 0.025f, 0.02f), p.Cyan, false);
            Box("Base_Chao_Maq",  maq.transform, new Vector3(0f, 0.895f, 0f), new Vector3(2.34f, 0.02f, 0.94f), p.OfficeFloor, false);

            // Miniatura Fase 1: Injetora PA66 + Funil
            Box("Mini_Injetora_Base",  maq.transform, new Vector3(-0.88f, 1.00f, 0f), new Vector3(0.42f, 0.18f, 0.28f), p.MachineBlue, false);
            Box("Mini_Injetora_Cab",   maq.transform, new Vector3(-0.82f, 1.12f, 0f), new Vector3(0.24f, 0.14f, 0.24f), p.Yellow, false);
            Cyl("Mini_Injetora_Funil", maq.transform, new Vector3(-1.00f, 1.15f, 0f), new Vector3(0.08f, 0.08f, 0.08f), p.Steel, false);

            // Miniatura Esteira Contínua Fases 1 -> 2 -> 3 + 5 Mini Atuadores PV-400
            Box("Mini_Esteira_Trilho", maq.transform, new Vector3(-0.02f, 0.97f, 0f), new Vector3(1.38f, 0.05f, 0.16f), p.DarkFrame, false);
            Box("Mini_Esteira_Faixa",  maq.transform, new Vector3(-0.02f, 0.998f, 0f), new Vector3(1.34f, 0.01f, 0.12f), p.Green, false);
            for (int k = 0; k < 5; k++)
                Box($"Mini_Peca_PV400_{k}", maq.transform, new Vector3(-0.56f + k * 0.27f, 1.028f, 0f), new Vector3(0.08f, 0.045f, 0.07f), senaiBlue, false);

            // Miniatura Fase 2: Portal Poka-Yoke + Torre Andon Verde
            Box("Mini_Portal_E",   maq.transform, new Vector3(-0.08f, 1.08f, -0.14f), new Vector3(0.05f, 0.34f, 0.05f), p.Yellow, false);
            Box("Mini_Portal_D",   maq.transform, new Vector3(-0.08f, 1.08f,  0.14f), new Vector3(0.05f, 0.34f, 0.05f), p.Yellow, false);
            Box("Mini_Portal_Top", maq.transform, new Vector3(-0.08f, 1.24f,  0.00f), new Vector3(0.08f, 0.05f, 0.34f), p.Yellow, false);
            Cyl("Mini_Andon",      maq.transform, new Vector3(-0.08f, 1.31f,  0.00f), new Vector3(0.03f, 0.06f, 0.03f), p.Green, false);

            // Miniatura Fase 3: Célula Robótica 6-Eixos + Mini Palete de Expedição + Mini AGV
            Cyl("Mini_Robo_Base",  maq.transform, new Vector3(0.68f, 0.96f, 0.10f), new Vector3(0.14f, 0.08f, 0.14f), p.MonitorDark, false);
            var mArm1 = Box("Mini_Robo_A1", maq.transform, new Vector3(0.68f, 1.09f, 0.08f), new Vector3(0.05f, 0.22f, 0.05f), p.Yellow, false);
            mArm1.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            var mArm2 = Box("Mini_Robo_A2", maq.transform, new Vector3(0.68f, 1.18f, -0.02f), new Vector3(0.045f, 0.18f, 0.045f), p.Yellow, false);
            mArm2.transform.localRotation = Quaternion.Euler(-78f, 0f, 0f);
            Box("Mini_Palete",     maq.transform, new Vector3(0.95f, 0.93f, -0.18f), new Vector3(0.24f, 0.04f, 0.22f), p.DeskWood, false);
            Box("Mini_Caixa_Exp1", maq.transform, new Vector3(0.95f, 1.00f, -0.18f), new Vector3(0.18f, 0.10f, 0.16f), p.DeskWood, false);
            Box("Mini_AGV",        maq.transform, new Vector3(0.35f, 0.94f, -0.32f), new Vector3(0.22f, 0.06f, 0.15f), p.Cyan, false);

            // Cúpula expositora transparente de acrílico + Placa frontal descritiva
            Box("Cupula_Acrilico_Maq", maq.transform, new Vector3(0f, 1.18f, 0f), new Vector3(2.38f, 0.56f, 0.98f), p.AcrylicClear, false);
            IndustrialFactoryDetailsBuilder.BuildWallSign(maq.transform, "Placa_Maquete_PV400",
                new Vector3(0f, 0.52f, -0.54f), 0f,
                "MAQUETE DIDÁTICA (1:15) · LINHA PV-400\nFASE 1 INJEÇÃO · FASE 2 POKA-YOKE · FASE 3 ROBÓTICA",
                new Color(0.05f, 0.24f, 0.54f), 1.96f, 0.34f, p, 58);
        }

        private static void BuildPanoramicGlassWall(Transform parent, string name, Vector3 pos, float length, float rotY,
            IndustrialFactoryDetailsBuilder.DetailPalette p, Material frostedBand, Material accentMat, float wallHeight = Height)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            float glassH = wallHeight - 0.27f;
            Box("Rodape_Aluminio", g.transform, new Vector3(0f, 0.08f, 0f), new Vector3(length, 0.16f, 0.12f), p.DarkFrame, true);
            Box("Vidro_Panoramico", g.transform, new Vector3(0f, 0.16f + glassH * 0.5f, 0f), new Vector3(length, glassH, 0.045f), p.OfficeGlass, true);
            Box("Faixa_Jateada_SENAI", g.transform, new Vector3(0f, 1.25f, 0f), new Vector3(length - 0.06f, 0.52f, 0.052f), frostedBand, false);
            Box("Filete_Azul_SENAI", g.transform, new Vector3(0f, 1.52f, 0f), new Vector3(length - 0.06f, 0.035f, 0.056f), accentMat, false);
            Box("Perfil_Superior", g.transform, new Vector3(0f, wallHeight - 0.07f, 0f), new Vector3(length, 0.14f, 0.14f), p.DarkFrame, false);

            // Montantes verticais slim a cada ~2.4m (estética corporativa moderna real!)
            int bays = Mathf.Max(2, Mathf.RoundToInt(length / 2.4f));
            for (int i = 0; i <= bays; i++)
            {
                float x = -length * 0.5f + (i / (float)bays) * length;
                Box($"Montante_{i}", g.transform, new Vector3(x, wallHeight * 0.5f, 0f), new Vector3(0.065f, wallHeight, 0.11f), p.DarkFrame, false);
            }
        }

        private static void BuildInteractive4KScreen(Transform parent, Vector3 pos, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var scr = new GameObject("Telao_LED_4K_SENAI");
            scr.transform.SetParent(parent, false);
            scr.transform.localPosition = pos;

            float w = 5.20f;
            float h = 2.28f;

            // Gabinete ultrafino + moldura grafite + barra soundbar inferior + câmera de videoconferência superior
            Box("Moldura_Telao",  scr.transform, new Vector3(0f, 0f, -0.04f), new Vector3(w + 0.16f, h + 0.14f, 0.08f), p.MonitorDark, true);
            Box("Soundbar_Inf",   scr.transform, new Vector3(0f, -h * 0.5f - 0.12f, 0.02f), new Vector3(2.40f, 0.10f, 0.10f), p.DarkFrame, false);
            Box("Camera_Barra",   scr.transform, new Vector3(0f,  h * 0.5f + 0.09f, 0.02f), new Vector3(0.32f, 0.07f, 0.08f), p.MonitorDark, false);
            Cyl("Camera_Lente",   scr.transform, new Vector3(0f,  h * 0.5f + 0.09f, 0.065f), new Vector3(0.045f, 0.015f, 0.045f), p.Cyan, false, Quaternion.Euler(90f, 0f, 0f));

            // Canvas World-Space 1920x840 voltado para +Z (SUL — direção dos alunos!) -> rotY = 180°!
            var cGo = new GameObject("Telao_Canvas_4K");
            cGo.transform.SetParent(scr.transform, false);
            cGo.transform.localPosition = new Vector3(0f, 0f, 0.015f);
            cGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            cGo.transform.localScale = new Vector3(w / 1920f, h / 840f, 0.001f);

            var canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var crt = cGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(1920f, 840f);

            // Fonte embutida LegacyRuntime.ttf garante renderização nítida em Windows e WebGL (Vercel) sem perder referência de fonte OS!
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font boldFont = font;

            // Fundo dark corporativo SENAI
            var bgImg = MakeScreenPanel("BG", cGo.transform, new Color(0.035f, 0.075f, 0.155f, 1f));
            Stretch(bgImg);

            // Barra superior azul SENAI
            var topBar = MakeScreenPanel("TopBar", cGo.transform, new Color(0.05f, 0.25f, 0.56f, 1f));
            AnchorRect(topBar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 86));
            var txtHdr = MakeScreenText("HdrTxt", topBar.transform, "SENAI · CENTRO DE TREINAMENTO   |   APRIMORAMENTO PROFISSIONAL (80h)", boldFont, 34, Color.white, TextAnchor.MiddleLeft);
            AnchorRect(txtHdr.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(22, 0), new Vector2(-44, 0));

            // Tag + Título + Subtítulo do Slide
            var txtTag = MakeScreenText("SlideTag", cGo.transform, "SLIDE 1 DE 5  ·  BOAS-VINDAS", boldFont, 26, new Color(0.13f, 0.85f, 0.62f, 1f), TextAnchor.MiddleLeft);
            AnchorRect(txtTag.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -104), new Vector2(-96, 38));

            var txtTitle = MakeScreenText("SlideTitle", cGo.transform, "UC: APRIMORAMENTO PROFISSIONAL (80h)", boldFont, 48, Color.white, TextAnchor.MiddleLeft);
            AnchorRect(txtTitle.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -148), new Vector2(-96, 62));

            var txtSub = MakeScreenText("SlideSub", cGo.transform, "Curso AIAP · CBO 7842-05 · SENAI/SC Joinville Norte I", font, 28, new Color(0.68f, 0.82f, 0.96f, 1f), TextAnchor.MiddleLeft);
            AnchorRect(txtSub.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -214), new Vector2(-96, 40));

            // Card central de conteúdo
            var bodyCard = MakeScreenPanel("BodyCard", cGo.transform, new Color(0.065f, 0.120f, 0.220f, 0.96f));
            AnchorRect(bodyCard, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(-96, -345));
            var txtBody = MakeScreenText("SlideBody", bodyCard.transform, "", font, 30, new Color(0.94f, 0.97f, 1f, 1f), TextAnchor.UpperLeft);
            AnchorRect(txtBody.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-56, -42));

            // Rodapé + 5 bolinhas de progresso dos slides
            var footBar = MakeScreenPanel("FootBar", cGo.transform, new Color(0.025f, 0.055f, 0.115f, 1f));
            AnchorRect(footBar, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 68));
            var txtFoot = MakeScreenText("FootTxt", footBar.transform, "Pressione [E] no Prof. Fabio, no Telão ou no Tablet da carteira para conduzir a aula!", boldFont, 24, new Color(0.32f, 0.86f, 0.96f, 1f), TextAnchor.MiddleLeft);
            AnchorRect(txtFoot.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-90, 0), new Vector2(-280, 0));

            var dots = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var dotGo = MakeScreenPanel($"Dot_{i}", footBar.transform, i == 0 ? new Color(0.13f, 0.83f, 0.93f) : new Color(0.28f, 0.36f, 0.48f));
                AnchorRect(dotGo, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-42 - (4 - i) * 38, 0), new Vector2(22, 22));
                dots[i] = dotGo.GetComponent<Image>();
            }

            var ctrl = scr.AddComponent<TrainingScreenController>();
            ctrl.txtHeaderUc = txtHdr;
            ctrl.txtSlideTag = txtTag;
            ctrl.txtSlideTitle = txtTitle;
            ctrl.txtSlideSubtitle = txtSub;
            ctrl.txtSlideBody = txtBody;
            ctrl.txtFooterHint = txtFoot;
            ctrl.stepDots = dots;
            ctrl.ShowSlide(0);

            // Ponto interativo [E] direto no Telão 4K
            var scrInter = scr.AddComponent<MvpInteractable>();
            scrInter.kind = InteractableKind.TrainingScreen;
            scrInter.itemId = "Telao_4K_SENAI";
            scrInter.displayLabel = "Telão Interativo 4K · Apresentação da UC (SENAI)";
            scrInter.interactRadius = 4.2f;
        }

        private static void BuildTeacherDeskAndAccessories(Transform parent, Vector3 pos, GameObject tabletPref,
            IndustrialFactoryDetailsBuilder.DetailPalette p, Material senaiNavy, Material senaiBlue,
            Material chairMesh, Material chairAccent, Material tabletScreenMat)
        {
            var desk = new GameObject("Mesa_Professor_SENAI");
            desk.transform.SetParent(parent, false);
            desk.transform.localPosition = pos;

            // Colisor sólido único cobrindo a mesa docente (evita atravessar!)
            var col = desk.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.48f, 0f);
            col.size = new Vector3(2.26f, 0.96f, 0.96f);

            // Tampo amadeirado chanfrado + Painel frontal azul institucional SENAI + Faixa ciano
            Box("Tampo_Professor",    desk.transform, new Vector3(0f, 0.76f, 0f),     new Vector3(2.20f, 0.055f, 0.88f), p.DeskWood, false);
            Box("Painel_Frontal_Prof",desk.transform, new Vector3(0f, 0.39f, 0.41f),  new Vector3(2.14f, 0.70f, 0.055f), senaiNavy, false);
            Box("Faixa_LED_Prof",     desk.transform, new Vector3(0f, 0.62f, 0.445f), new Vector3(2.04f, 0.045f, 0.015f), p.Cyan, false);
            Box("Pe_Esq_Prof",        desk.transform, new Vector3(-1.04f, 0.38f, 0f), new Vector3(0.06f, 0.74f, 0.80f), p.DarkFrame, false);
            Box("Pe_Dir_Prof",        desk.transform, new Vector3( 1.04f, 0.38f, 0f), new Vector3(0.06f, 0.74f, 0.80f), p.DarkFrame, false);

            // Placa frontal institucional na mesa do professor
            IndustrialFactoryDetailsBuilder.BuildWallSign(desk.transform, "Placa_Mesa_ProfFabio",
                new Vector3(0f, 0.42f, 0.455f), 180f, "PROF. FABIO  ·  DOCENTE SENAI",
                new Color(0.06f, 0.28f, 0.60f), 1.48f, 0.24f, p, 72);

            // Notebook corporativo + Tablet docente real (Tablet.prefab) + Microfone gooseneck + Garrafa térmica!
            Box("Notebook_Base", desk.transform, new Vector3(-0.48f, 0.798f, -0.04f), new Vector3(0.38f, 0.016f, 0.26f), p.Steel, false);
            var nbLid = new GameObject("Notebook_Tela");
            nbLid.transform.SetParent(desk.transform, false);
            nbLid.transform.localPosition = new Vector3(-0.48f, 0.90f, 0.09f);
            nbLid.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            Box("Tela_Borda", nbLid.transform, Vector3.zero, new Vector3(0.38f, 0.24f, 0.014f), p.MonitorDark, false);
            Box("Tela_Glow",  nbLid.transform, new Vector3(0f, 0f, -0.009f), new Vector3(0.34f, 0.20f, 0.004f), tabletScreenMat, false);

            SpawnEmbeddedDeskTablet(desk.transform, "Tablet_Docente", new Vector3(0.32f, 0.788f, -0.06f), 180f, tabletPref, p, tabletScreenMat);

            // Microfone de mesa gooseneck
            Cyl("Mic_Base",  desk.transform, new Vector3(0.76f, 0.798f, 0.14f), new Vector3(0.10f, 0.018f, 0.10f), p.MonitorDark, false);
            Cyl("Mic_Haste", desk.transform, new Vector3(0.76f, 0.93f,  0.10f), new Vector3(0.014f, 0.15f, 0.014f), p.DarkFrame, false, Quaternion.Euler(-22f, 0f, 0f));
            var micCap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            micCap.name = "Mic_Capsula";
            micCap.transform.SetParent(desk.transform, false);
            micCap.transform.localPosition = new Vector3(0.76f, 1.05f, 0.04f);
            micCap.transform.localScale = new Vector3(0.036f, 0.048f, 0.036f);
            micCap.GetComponent<Renderer>().sharedMaterial = p.MonitorDark;
            Object.DestroyImmediate(micCap.GetComponent<Collider>());

            // Garrafa térmica inox
            Cyl("Garrafa_Prof", desk.transform, new Vector3(-0.90f, 0.89f, 0.18f), new Vector3(0.075f, 0.11f, 0.075f), senaiBlue, false);
            Cyl("Garrafa_Tampa",desk.transform, new Vector3(-0.90f, 1.01f, 0.18f), new Vector3(0.068f, 0.025f, 0.068f), p.Steel, false);
        }

        private static void BuildStudentDoubleDeskStation(
            Transform parent, int deskIndex, ref int seatIndex, Vector3 pos, GameObject tabletPref,
            Mesh seatMesh, Mesh backMesh, Mesh starMesh,
            IndustrialFactoryDetailsBuilder.DetailPalette p, Material senaiNavy,
            Material chairMesh, Material chairAccent, Material tabletScreenMat)
        {
            var desk = new GameObject($"Mesa_Alunos_SENAI_0{deskIndex}");
            desk.transform.SetParent(parent, false);
            desk.transform.localPosition = pos;

            // Colisor sólido da mesa (impede avatar de atravessar!)
            var dCol = desk.AddComponent<BoxCollider>();
            dCol.center = new Vector3(0f, 0.42f, 0f);
            dCol.size = new Vector3(2.74f, 0.84f, 0.82f);

            // Tampo corporativo moderno (2.70m × 0.78m) + estrutura tubular metálica + painel frontal modéstia + caixa de tomadas USB
            Box("Tampo_Mesa",     desk.transform, new Vector3(0f, 0.74f, 0f),     new Vector3(2.70f, 0.042f, 0.78f), p.DeskWood, false);
            Box("Painel_Frente",  desk.transform, new Vector3(0f, 0.49f, -0.35f), new Vector3(2.58f, 0.44f, 0.03f), senaiNavy, false);
            Box("Travessa_Aco",   desk.transform, new Vector3(0f, 0.69f, 0f),     new Vector3(2.56f, 0.045f, 0.05f), p.DarkFrame, false);
            // Pernas metálicas em "U" invertido (Esquerda, Centro e Direita)
            float[] legXs = { -1.26f, 0f, 1.26f };
            for (int l = 0; l < legXs.Length; l++)
            {
                float lx = legXs[l];
                Box($"Pe_F_{l}",   desk.transform, new Vector3(lx, 0.36f, -0.32f), new Vector3(0.045f, 0.72f, 0.045f), p.DarkFrame, false);
                Box($"Pe_T_{l}",   desk.transform, new Vector3(lx, 0.36f,  0.32f), new Vector3(0.045f, 0.72f, 0.045f), p.DarkFrame, false);
                Box($"Pe_Base_{l}",desk.transform, new Vector3(lx, 0.025f, 0f),    new Vector3(0.052f, 0.04f, 0.70f),  p.Steel, false);
            }
            // Calha embutida de tomadas/USB no tampo
            Box("Hub_USB_Esq", desk.transform, new Vector3(-0.68f, 0.764f, -0.26f), new Vector3(0.24f, 0.012f, 0.09f), p.MonitorDark, false);
            Box("Hub_USB_Dir", desk.transform, new Vector3( 0.68f, 0.764f, -0.26f), new Vector3(0.24f, 0.012f, 0.09f), p.MonitorDark, false);

            // 2 Tablets REAIS embutidos em suportes ergonômicos inclinados 22° voltados para os alunos (+Z)!
            float[] seatOffsets = { -0.68f, 0.68f };
            for (int s = 0; s < 2; s++)
            {
                float sx = seatOffsets[s];
                var tabGo = SpawnEmbeddedDeskTablet(desk.transform, $"Tablet_Embutido_Posto_{seatIndex:00}",
                    new Vector3(sx, 0.762f, -0.02f), 0f, tabletPref, p, tabletScreenMat);

                // Caderno técnico + caneta ao lado do tablet para realismo de sala SENAI!
                Box($"Caderno_{s}", desk.transform, new Vector3(sx + 0.34f, 0.768f, 0.08f), new Vector3(0.20f, 0.014f, 0.27f), p.CeilingWhite, false);
                Cyl($"Caneta_{s}",  desk.transform, new Vector3(sx + 0.47f, 0.768f, 0.08f), new Vector3(0.011f, 0.075f, 0.011f), chairAccent, false, Quaternion.Euler(90f, 8f, 0f));

                // Interação [E] direta no Tablet da carteira para consultar a UC / Capacidades / Slides!
                var tInter = tabGo.AddComponent<MvpInteractable>();
                tInter.kind = InteractableKind.TrainingDeskTablet;
                tInter.itemId = $"Tablet_SENAI_{seatIndex:00}";
                tInter.displayLabel = $"Tablet da Carteira #{seatIndex:00} · Consultar Objetivo & Capacidades da UC";
                tInter.interactRadius = 2.0f;

                // Cadeira Ergonômica Curva Realista posicionada atrás da mesa olhando para o Telão 4K (rotY = 180° = Norte -Z!)
                BuildErgonomicChair(parent, $"Cadeira_Ergonomica_SENAI_{seatIndex:00}",
                    new Vector3(pos.x + sx, 0f, pos.z + 0.64f), 180f, false,
                    seatMesh, backMesh, starMesh, null, p, chairMesh, chairAccent, makeSittable: true, seatNumber: seatIndex);

                seatIndex++;
            }
        }

        private static GameObject SpawnEmbeddedDeskTablet(Transform parent, string name, Vector3 localPos, float yaw,
            GameObject tabletPref, IndustrialFactoryDetailsBuilder.DetailPalette p, Material screenGlow)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            // Base dock embutida inclinada em alumínio anodizado (22° ergonômico NR-17!)
            Box("Dock_Base",  holder.transform, new Vector3(0f, 0.012f, 0f), new Vector3(0.26f, 0.024f, 0.19f), p.DarkFrame, false);
            Box("Dock_Apoio", holder.transform, new Vector3(0f, 0.055f, -0.055f), new Vector3(0.20f, 0.09f, 0.025f), p.Steel, false);

            var tilt = new GameObject("Tablet_Inclinado_22deg");
            tilt.transform.SetParent(holder.transform, false);
            tilt.transform.localPosition = new Vector3(0f, 0.088f, -0.005f);
            tilt.transform.localRotation = Quaternion.Euler(52f, 0f, 0f); // Tela inclinada olhando p/ cima e p/ o aluno (+Z)!

            bool usedReal = false;
            if (tabletPref != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(tabletPref);
                if (inst != null)
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(inst))
                        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    inst.name = "Tablet_Prefab_Real";
                    inst.transform.SetParent(tilt.transform, false);
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    inst.transform.localScale = Vector3.one * 0.92f;
                    foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                    usedReal = true;
                }
            }
            if (!usedReal)
            {
                Box("Tablet_Chassi", tilt.transform, Vector3.zero, new Vector3(0.29f, 0.015f, 0.20f), p.MonitorDark, false);
            }
            // Camada de tela acesa azul SENAI (sutil, rente ao vidro do tablet!)
            Box("Tablet_Tela_SENAI", tilt.transform, new Vector3(0f, 0.010f, 0f), new Vector3(0.245f, 0.004f, 0.165f), screenGlow, false);

            return holder;
        }

        private static void BuildErgonomicChair(
            Transform parent, string name, Vector3 pos, float rotY, bool executive,
            Mesh seatMesh, Mesh backMesh, Mesh starMesh, Mesh headMesh,
            IndustrialFactoryDetailsBuilder.DetailPalette p, Material cushionMat, Material accentMat,
            bool makeSittable, int seatNumber = 0)
        {
            var ch = new GameObject(name);
            ch.transform.SetParent(parent, false);
            ch.transform.localPosition = pos;
            ch.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            // Base estrela giratória de 5 hastes (malha suave!) + 5 rodízios duplos apoiados em Y = 0!
            AttachMesh("Base_5Hastes", ch.transform, starMesh, new Vector3(0f, 0.048f, 0f), Quaternion.identity, p.DarkFrame);
            for (int w = 0; w < 5; w++)
            {
                float ang = (w / 5f) * Mathf.PI * 2f;
                Vector3 wp = new Vector3(Mathf.Cos(ang) * 0.275f, 0.025f, Mathf.Sin(ang) * 0.275f);
                Cyl($"Rodizio_{w}", ch.transform, wp, new Vector3(0.050f, 0.022f, 0.050f), p.MonitorDark, false, Quaternion.Euler(90f, ang * Mathf.Rad2Deg, 0f));
            }

            // Pistão pneumático cromado + capa telescópica + mecanismo basculante sob o assento
            Cyl("Pistao_Cromado", ch.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.046f, 0.18f, 0.046f), p.Steel, false);
            Cyl("Capa_Pistao",    ch.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.068f, 0.09f, 0.068f), p.MonitorDark, false);
            Box("Mecanismo_Base", ch.transform, new Vector3(0f, 0.42f, 0.01f), new Vector3(0.22f, 0.055f, 0.24f), p.MonitorDark, false);

            // Assento anatômico curvo (borda frontal cascata NR-17!)
            AttachMesh("Assento_Ergonomico", ch.transform, seatMesh, new Vector3(0f, 0.455f, 0f), Quaternion.identity, cushionMat);

            // Haste lombar em L + Encosto anatômico curvo em tela respirável + Faixa lombar azul SENAI
            Box("Haste_Lombar_Bot", ch.transform, new Vector3(0f, 0.43f, -0.22f), new Vector3(0.085f, 0.032f, 0.18f), p.DarkFrame, false);
            Box("Haste_Lombar_Up",  ch.transform, new Vector3(0f, 0.62f, -0.275f), new Vector3(0.085f, 0.36f, 0.032f), p.DarkFrame, false);
            AttachMesh("Encosto_Ergonomico", ch.transform, backMesh, new Vector3(0f, 0.50f, -0.235f), Quaternion.identity, executive ? accentMat : cushionMat);
            Box("Suporte_Lombar_Accent", ch.transform, new Vector3(0f, 0.64f, -0.255f), new Vector3(0.38f, 0.065f, 0.025f), accentMat, false);

            if (executive && headMesh != null)
            {
                Box("Haste_Cabeca", ch.transform, new Vector3(0f, 1.07f, -0.255f), new Vector3(0.07f, 0.10f, 0.024f), p.Steel, false);
                AttachMesh("Apoio_Cabeca_Exec", ch.transform, headMesh, new Vector3(0f, 1.13f, -0.24f), Quaternion.identity, cushionMat);
            }

            // Apoios de braço ergonômicos em "T" (Esquerdo e Direito)
            for (int side = -1; side <= 1; side += 2)
            {
                float ax = side * 0.275f;
                Box($"Braco_Haste_{side}", ch.transform, new Vector3(ax, 0.56f, -0.02f), new Vector3(0.032f, 0.21f, 0.042f), p.DarkFrame, false);
                Box($"Braco_Apoio_{side}", ch.transform, new Vector3(ax, 0.675f, 0.01f), new Vector3(0.072f, 0.032f, 0.28f), p.MonitorDark, false);
            }

            // Colisor compacto na cadeira (evita atravessar mas permite andar livremente no corredor entre fileiras!)
            var cCol = ch.AddComponent<BoxCollider>();
            cCol.center = new Vector3(0f, 0.50f, -0.03f);
            cCol.size = new Vector3(0.56f, 1.00f, 0.54f);

            if (makeSittable)
            {
                var seat = ch.AddComponent<SittableSeat>();
                seat.seatLabel = $"Carteira #{seatNumber:00} (Sala SENAI)";
                seat.seatLocalOffset = new Vector3(0f, -0.22f, 0.02f);
                seat.standLocalOffset = new Vector3(0f, 0.06f, -0.78f); // Ao levantar, sai para trás no corredor livre!
                seat.seatFacingLocalYaw = 0f; // Olhando para a frente da cadeira (= Norte -Z, direto para Prof. Fabio e Telão 4K!)
                seat.openSenaiTabletOnSit = true;

                var sInt = ch.AddComponent<MvpInteractable>();
                sInt.kind = InteractableKind.SitSeat;
                sInt.itemId = $"Cadeira_SENAI_{seatNumber:00}";
                sInt.displayLabel = $"Sentar na Carteira #{seatNumber:00} · Assistir Aula SENAI";
                sInt.interactRadius = 1.65f;
                sInt.sittableSeat = seat;
            }
        }

        private static void BuildTechnicalBookshelf(Transform parent, Vector3 pos, IndustrialFactoryDetailsBuilder.DetailPalette p, Material senaiBlue)
        {
            var sh = new GameObject("Estante_Normas_SENAI");
            sh.transform.SetParent(parent, false);
            sh.transform.localPosition = pos;
            var col = sh.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.95f, 0f);
            col.size = new Vector3(0.46f, 1.90f, 1.54f);

            Box("Fundo_Estante", sh.transform, new Vector3(0.20f, 0.95f, 0f), new Vector3(0.03f, 1.88f, 1.50f), p.DarkFrame, false);
            Box("Lat_N",         sh.transform, new Vector3(0f, 0.95f, -0.74f), new Vector3(0.42f, 1.88f, 0.04f), p.DarkFrame, false);
            Box("Lat_S",         sh.transform, new Vector3(0f, 0.95f,  0.74f), new Vector3(0.42f, 1.88f, 0.04f), p.DarkFrame, false);
            float[] ys = { 0.06f, 0.52f, 0.98f, 1.44f, 1.88f };
            for (int i = 0; i < ys.Length; i++)
                Box($"Prat_{i}", sh.transform, new Vector3(0f, ys[i], 0f), new Vector3(0.40f, 0.035f, 1.48f), p.DeskWood, false);

            // Pastas técnicas NR-06 / MSEP / Lean coloridas nas prateleiras
            Material[] bookMats = { senaiBlue, p.Green, p.Yellow, p.Red, p.Cyan };
            for (int r = 1; r <= 3; r++)
            {
                for (int b = 0; b < 5; b++)
                {
                    Box($"Pasta_{r}_{b}", sh.transform, new Vector3(0.02f, ys[r] + 0.16f, -0.52f + b * 0.24f),
                        new Vector3(0.24f, 0.28f, 0.08f), bookMats[(r + b) % bookMats.Length], false);
                }
            }
        }

        private static void BuildProfessorFabioNpc(Transform parent, Vector3 pos, JotaRadioClient jota, RuntimeAnimatorController acIdle)
        {
            // Prof. Fabio: Jaleco Azul Royal SENAI (Worker.prefab do Factory -> UV exato: SENAI pequeno no peito + grande nas costas!)
            var fabioGo = MvpFactorySceneGenerator.SpawnStyledWorker(
                "NPC_ProfFabio", parent, pos, Quaternion.Euler(0f, -24f, 0f),
                Color.white, new Color(0.10f, 0.32f, 0.66f),
                acIdle, false, true, false);

            if (fabioGo == null) return;

            var senaiTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Resources/Textures/EPI/Worker_Body_SenaiProf.png");
            foreach (var r in fabioGo.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string mn = mats[i].name.ToLowerInvariant();
                    if (mn.Contains("helnet") || mn.Contains("helmet"))
                    {
                        r.enabled = false;
                    }
                    else if (mn.Contains("body") && senaiTex != null)
                    {
                        var bodyMat = CreateSimplePbr("Mat_ProfFabio_SenaiProf", Color.white, 0.04f, 0.24f);
                        bodyMat.SetTexture("_BaseMap", senaiTex);
                        if (bodyMat.HasProperty("_MainTex")) bodyMat.SetTexture("_MainTex", senaiTex);
                        mats[i] = bodyMat;
                        r.sharedMaterials = mats;
                    }
                }
            }
            var styler = fabioGo.GetComponent<NpcAppearanceStyler>();
            if (styler != null)
            {
                styler.wearingHelmet = false;
                styler.isFemale = false;
            }

            // Anel diegético suave no piso diante do professor
            var marker = fabioGo.AddComponent<DiegeticStationMarker>();
            marker.ringRadius = 0.85f;
            marker.localOffset = new Vector3(0f, 0.03f, 0.35f);

            var inter = fabioGo.AddComponent<MvpInteractable>();
            inter.kind = InteractableKind.TrainingProfessor;
            inter.itemId = "NPC_ProfFabio";
            inter.displayLabel = "Falar com Prof. Fabio (Docente SENAI · Apresentação da UC)";
            inter.interactRadius = 3.8f;
            inter.npcPersona = "Prof. Fabio (Docente SENAI · UC Aprimoramento Profissional)";
            inter.jotaClient = jota;
        }

        /// <summary>
        /// Corredor Coberto Envidraçado tipo Túnel Corporativo ligando:
        /// 1) Centro de Treinamento SENAI (X=-11.2) <-> Recepção SST / Eng. Fernanda (X=-13.5), travado até concluir slides + Avaliação 5 Questões no Tablet!
        /// 2) Hall Norte até a parede externa (Z=-19.05) com a PORTA DE ACESSO EXTERNO (futura portaria/recepção da fábrica — sem frestas azuis!).
        /// </summary>
        private static void BuildCoveredGlassTunnelToSafety(Transform parent, SimulationRunner runner,
            IndustrialFactoryDetailsBuilder.DetailPalette p, Material senaiNavy, Material senaiBlue,
            Material frostedBand, Material floorMat)
        {
            var tun = new GameObject("Tunel_Coberto_SENAI_Seguranca");
            tun.transform.SetParent(parent, false);

            // Liga X: -13.50 (parede Leste da Recepção SST) até X: -11.20 (parede Oeste da Sala SENAI), Z: -11.40..-8.60!
            float tMidX = -12.35f;
            float tLen  = 2.34f;
            float tZ    = -10.00f;
            float tW    = 2.80f;
            float tH    = 3.12f;

            // Piso e forro contínuos desde o túnel (Z=-8.60) até a parede externa Norte (Z=-19.05) p/ a futura Portaria/Acesso Externo!
            float hallMinZ = -19.05f;
            float hallMaxZ = -8.60f;
            float hallMidZ = (hallMinZ + hallMaxZ) * 0.5f;
            float hallLenZ = hallMaxZ - hallMinZ;

            Box("Tunel_Piso",    tun.transform, new Vector3(tMidX, 0.016f, hallMidZ), new Vector3(tLen, 0.022f, hallLenZ), floorMat, false);
            Box("Tunel_Tapete",  tun.transform, new Vector3(tMidX, 0.029f, tZ), new Vector3(tLen - 0.1f, 0.008f, 1.50f), senaiNavy, false);
            Box("Tunel_Teto",    tun.transform, new Vector3(tMidX, tH + 0.06f, hallMidZ), new Vector3(tLen + 0.16f, 0.14f, hallLenZ + 0.16f), p.CeilingWhite, true);
            Box("Tunel_LED_1",   tun.transform, new Vector3(tMidX, tH - 0.01f, tZ), new Vector3(1.60f, 0.03f, 0.36f), p.SkylightEmissive, false);
            Box("Tunel_LED_2",   tun.transform, new Vector3(tMidX, tH - 0.01f, -15.4f), new Vector3(0.45f, 0.03f, 2.20f), p.SkylightEmissive, false);

            // Fechamento Sul em vidro panorâmico do túnel (Z=-8.60) — lado Norte fica aberto formando o Hall até a Porta Externa (Z=-19.05)!
            BuildPanoramicGlassWall(tun.transform, "Tunel_Vidro_Sul", new Vector3(tMidX, 0f, tZ + tW * 0.5f), tLen, 0f, p, frostedBand, senaiBlue, tH);

            // Arcos metálicos estruturais ao longo do túnel/corredor
            float[] archXs = { -13.40f, -12.35f, -11.30f };
            for (int a = 0; a < archXs.Length; a++)
                Box($"Tunel_Arco_Top_{a}", tun.transform, new Vector3(archXs[a], tH - 0.05f, tZ), new Vector3(0.08f, 0.10f, tW + 0.10f), senaiNavy, false);

            // Parede externa Norte ao fundo do corredor (Z = -19.05) com VÃO ABERTO e PORTA AUTOMÁTICA DUPLA conectando à Área Externa & Portaria (Etapa C)!
            Box("Parede_Fundo_Hall_O", tun.transform, new Vector3(tMidX - 1.38f, tH * 0.5f, hallMinZ), new Vector3(0.46f, tH, 0.18f), senaiNavy, true);
            Box("Parede_Fundo_Hall_L", tun.transform, new Vector3(tMidX + 1.38f, tH * 0.5f, hallMinZ), new Vector3(0.46f, tH, 0.18f), senaiNavy, true);
            Box("Parede_Fundo_Hall_S", tun.transform, new Vector3(tMidX,         2.75f,     hallMinZ), new Vector3(2.40f, 0.70f, 0.18f), senaiNavy, true);
            var extDoorGo = IndustrialComplexBuilder.BuildAutomaticSensorDoor(tun.transform, "Porta_Acesso_Externo_Fabrica",
                new Vector3(tMidX, 0f, hallMinZ + 0.04f), 0f, 2.30f, p, requireBasicEpi: false, runner: runner);
            if (extDoorGo != null)
            {
                var esd = extDoorGo.GetComponent<SensorSlidingDoor>();
                if (esd != null) { esd.openRadius = 2.60f; esd.closeRadius = 3.20f; }
            }
            IndustrialFactoryDetailsBuilder.BuildWallSign(tun.transform, "Placa_Acesso_Externo_Portaria",
                new Vector3(tMidX, 2.74f, hallMinZ + 0.16f), 180f, "ACESSO EXTERNO · PORTARIA & PÁTIO PRAXIS / SENAI",
                new Color(0.06f, 0.34f, 0.62f), 2.35f, 0.44f, p, 78);

            // 1) Porta Automática de Entrada do Centro SENAI (X = MinX = -11.20): SEMPRE ABERTA por sensor para quem chega de fora escolher o SENAI!
            var senaiInGo = IndustrialComplexBuilder.BuildAutomaticSensorDoor(tun.transform, "Porta_Sensor_Entrada_SENAI",
                new Vector3(MinX, 0f, tZ), 90f, 2.76f, p, requireBasicEpi: false, runner: runner);
            if (senaiInGo != null)
            {
                var ssd = senaiInGo.GetComponent<SensorSlidingDoor>();
                if (ssd != null) { ssd.openRadius = 1.85f; ssd.closeRadius = 2.35f; }
            }

            // 2) Porta Automática de Entrada da Recepção SST (X = -13.50):
            //    - No Encontro 1 (B1_DIAG): TRAVADA até concluir os 5 slides + Avaliação 5 Questões no Tablet do SENAI!
            //    - A partir do Encontro 2 (ENC 02+): ABERTA automaticamente (unlockAfterEncounter1 = true)!
            var tunnelDoorGo = IndustrialComplexBuilder.BuildAutomaticSensorDoor(tun.transform, "Porta_Sensor_Tunel_SENAI_SST",
                new Vector3(-13.50f, 0f, tZ), 90f, 2.76f, p, requireBasicEpi: false, runner: runner);
            if (tunnelDoorGo != null)
            {
                var sd = tunnelDoorGo.GetComponent<SensorSlidingDoor>();
                if (sd != null)
                {
                    sd.requiredSessionFlag = TrainingBriefingModal.KeySenaiQuizPassed;
                    sd.unlockAfterEncounter1 = true;
                    sd.openRadius = 1.05f; // Só dispara alerta de trava se o aluno realmente se aproximar da porta da SST!
                    sd.closeRadius = 1.50f;
                    sd.customLockMessage = "PORTA DA SST TRAVADA (ENCONTRO 1): Entre primeiro no Centro de Treinamento SENAI à frente, veja os 5 slides com o Prof. Fabio e conclua a Avaliação (5 questões) no Tablet!";
                }
            }

            // Placas de orientação nos 2 sentidos do Túnel / Hall de Entrada!
            IndustrialFactoryDetailsBuilder.BuildWallSign(tun.transform, "Placa_Tunel_Para_SENAI",
                new Vector3(MinX - 0.12f, 2.68f, tZ), 90f, "CENTRO DE TREINAMENTO SENAI →",
                new Color(0.06f, 0.32f, 0.64f), 2.55f, 0.40f, p, 84);
            IndustrialFactoryDetailsBuilder.BuildWallSign(tun.transform, "Placa_Tunel_Para_SST",
                new Vector3(-13.38f, 2.68f, tZ), -90f, "← RECEPÇÃO SST (ENC 01: APÓS AVALIAÇÃO SENAI)",
                new Color(0.06f, 0.44f, 0.34f), 2.65f, 0.40f, p, 78);
        }

        private static GameObject LoadRealTabletPrefab()
        {
            var p1 = AssetDatabase.LoadAssetAtPath<GameObject>(UfTabletPrefab);
            if (p1 != null) return p1;
            return AssetDatabase.LoadAssetAtPath<GameObject>(UwTabletPrefab);
        }

        private static void AddRoomPointLight(Transform parent, string name, Vector3 pos, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.97f, 0.98f, 1.0f);
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static void AttachMesh(string name, Transform parent, Mesh mesh, Vector3 localPos, Quaternion localRot, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
        }

        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        private static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        private static GameObject MakeScreenPanel(string name, Transform parent, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return go;
        }

        private static Text MakeScreenText(string name, Transform parent, string text, Font font, int size, Color col, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Normal;
            t.color = col;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.lineSpacing = 1.12f;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        private static void Stretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void AnchorRect(GameObject go, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        private static Material CreateSimplePbr(string name, Color col, float metallic, float smoothness)
        {
            const string dir = "Assets/_Project/Materials";
            System.IO.Directory.CreateDirectory(dir);
            string path = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateEmissiveMat(string name, Color baseCol, Color emissiveCol)
        {
            var mat = CreateSimplePbr(name, baseCol, 0.05f, 0.80f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissiveCol);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTransparentGlass(string name, Color col, float smoothness)
        {
            var mat = CreateSimplePbr(name, col, 0.0f, smoothness);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
