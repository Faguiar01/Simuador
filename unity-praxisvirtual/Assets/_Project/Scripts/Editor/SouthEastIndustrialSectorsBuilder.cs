using PraxisVirtual.Unity;
using UnityEditor;
using UnityEngine;
using UObject = UnityEngine.Object;

namespace PraxisVirtual.Editor
{
    /// <summary>
    /// Construtor dedicado dos 4 Setores Industriais da Faixa Sul-Leste do Galpão 1 (X: -2.40 .. +35.60, Z: 14.20 .. 20.20),
    /// alinhados à identidade fabril real da Planta PraxisVirtual — Atuador Eletromecânico Industrial 24V (PV-400):
    /// 1) Ferramentaria, Usinagem CNC & Preparação de Moldes PA66 (SMED)  [X: -2.40 .. +7.40]
    /// 2) Central de Preparação de Polímeros, Desumidificação & Moagem     [X: +7.40 .. +15.80]
    /// 3) Laboratório de Ensaios de Materiais & Polímeros (Tração/MFI)     [X: +15.80 .. +23.80]
    /// 4) Retrabalho, Embalagem Final & Expedição Interna -> Galpão 2      [X: +24.20 .. +35.60]
    /// Todas as paredes Sul dos ambientes fechados ficam em Z = 19.60 (100% à frente das pilastras amarelas e vigas do galpão!).
    /// </summary>
    public static class SouthEastIndustrialSectorsBuilder
    {
        private const string WpPref = "Assets/WarehousePack/Prefabs/URP";
        private const string UwBgPref = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Background/Prefabs";
        private const string TexDir = "Assets/_Project/Textures/SouthEastSectors";

        public static void BuildAllSouthEastSectors(Transform parent, SimulationRunner runner,
            RuntimeAnimatorController acIdle, RuntimeAnimatorController acWalk, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var root = new GameObject("Faixa_Sul_Leste_Setores_PV400");
            root.transform.SetParent(parent, false);

            BuildToolingAndMoldSmedRoom(root.transform, runner, acIdle, p);
            BuildPolymerPrepAndGrindingBay(root.transform, acIdle, acWalk, p);
            BuildMaterialsTestingLab(root.transform, runner, acIdle, p);
            BuildCompactReworkAndPackagingBay(root.transform, acIdle, p);
        }

        // =========================================================================
        // SETOR 1: FERRAMENTARIA, USINAGEM CNC & PREPARAÇÃO DE MOLDES SMED (X: -2.40 .. +7.40)
        // =========================================================================
        private static void BuildToolingAndMoldSmedRoom(Transform parent, SimulationRunner runner,
            RuntimeAnimatorController acIdle, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var room = new GameObject("Sala_Ferramentaria_Moldes_SMED");
            room.transform.SetParent(parent, false);

            float minX = -2.40f, maxX = 7.40f;
            float frontZ = 14.20f, backZ = 19.60f;
            float cx = (minX + maxX) * 0.5f; // +2.50
            float cz = (frontZ + backZ) * 0.5f; // 16.90
            float w = maxX - minX; // 9.80
            float d = backZ - frontZ; // 5.40

            // Piso epóxi cinza industrial + forro + 4 luminárias LED + 2 PointLights suaves
            Box("Piso_Ferramentaria", room.transform, new Vector3(cx, 0.015f, cz), new Vector3(w, 0.02f, d), p.OfficeFloor, false);
            Box("Forro_Ferramentaria", room.transform, new Vector3(cx, 3.24f, cz), new Vector3(w + 0.16f, 0.12f, d + 0.16f), p.CeilingWhite, true);
            for (int lx = -1; lx <= 1; lx += 2)
                for (int lz = -1; lz <= 1; lz += 2)
                    Box($"Lum_Ferr_{lx}_{lz}", room.transform, new Vector3(cx + lx * 2.4f, 3.17f, cz + lz * 1.25f), new Vector3(1.9f, 0.03f, 0.40f), p.SkylightEmissive, false);
            AddRoomLight(room.transform, "Luz_Ferr_1", new Vector3(cx - 2.3f, 2.95f, cz), new Color(0.96f, 0.98f, 1.0f), 8.5f, 11f);
            AddRoomLight(room.transform, "Luz_Ferr_2", new Vector3(cx + 2.3f, 2.95f, cz), new Color(0.96f, 0.98f, 1.0f), 8.5f, 11f);

            // Paredes fechadas (Sul em Z = 19.60 -> ZERO pilastra amarela!) + Fachada Norte envidraçada + Porta Automática por Sensor
            Box("Parede_Sul_Ferr",   room.transform, new Vector3(cx, 1.62f, backZ - 0.08f), new Vector3(w, 3.24f, 0.16f), p.OfficeWall, true);
            Box("Parede_Oeste_Ferr", room.transform, new Vector3(minX, 1.62f, cz), new Vector3(0.16f, 3.24f, d), p.OfficeWall, true);
            Box("Parede_Leste_Ferr", room.transform, new Vector3(maxX, 1.62f, cz), new Vector3(0.16f, 3.24f, d), p.OfficeWall, true);
            IndustrialFactoryDetailsBuilder.BuildGlassWallSegment(room.transform, "Fachada_N_Ferr_O", new Vector3(cx - 3.10f, 0f, frontZ), 3.60f, 0f, p);
            IndustrialFactoryDetailsBuilder.BuildGlassWallSegment(room.transform, "Fachada_N_Ferr_L", new Vector3(cx + 3.10f, 0f, frontZ), 3.60f, 0f, p);
            Box("Verga_Porta_Ferr", room.transform, new Vector3(cx, 2.78f, frontZ), new Vector3(2.68f, 0.88f, 0.16f), p.DarkFrame, false);
            IndustrialComplexBuilder.BuildAutomaticSensorDoor(room.transform, "Porta_Sensor_Ferramentaria",
                new Vector3(cx, 0f, frontZ), 0f, 2.60f, p, requireBasicEpi: false, runner: runner);

            // Letreiro ÚNICO limpo na fachada
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(room.transform, "Placa_Fachada_Ferramentaria",
                new Vector3(cx, 2.86f, frontZ - 0.12f), 0f, "FERRAMENTARIA · USINAGEM CNC & MOLDES SMED",
                new Color(0.08f, 0.12f, 0.18f), 5.2f, 0.48f, false, p);

            // --- 1A) CENTRO DE USINAGEM CNC FECHADO NR-12 (Oeste: X = -0.65, Z = 17.85) ---
            var cnc = new GameObject("Centro_Usinagem_CNC_PV400");
            cnc.transform.SetParent(room.transform, false);
            cnc.transform.localPosition = new Vector3(-0.65f, 0f, 17.85f);
            Material brightInox = MakeBrushedInox(p);
            Box("CNC_Base",      cnc.transform, new Vector3(0f, 0.42f, 0f),        new Vector3(2.25f, 0.84f, 1.55f), p.DarkFrame, true);
            Box("CNC_Cab_Esq",   cnc.transform, new Vector3(-0.92f, 1.48f, 0f),    new Vector3(0.42f, 1.32f, 1.48f), p.OfficeWall, false);
            Box("CNC_Cab_Dir",   cnc.transform, new Vector3( 0.92f, 1.48f, 0f),    new Vector3(0.42f, 1.32f, 1.48f), p.OfficeWall, false);
            Box("CNC_Cab_Fundo", cnc.transform, new Vector3( 0.00f, 1.48f, 0.66f), new Vector3(2.24f, 1.32f, 0.16f), p.OfficeWall, false);
            Box("CNC_Teto",      cnc.transform, new Vector3( 0.00f, 2.18f, 0f),    new Vector3(2.28f, 0.14f, 1.54f), p.MachineBlue, false);
            Box("CNC_Porta_Vid", cnc.transform, new Vector3( 0.00f, 1.48f, -0.72f),new Vector3(1.36f, 1.12f, 0.03f), p.AcrylicClear, false);
            Box("CNC_Mold_Inf",  cnc.transform, new Vector3( 0.00f, 0.90f, -0.73f),new Vector3(1.44f, 0.09f, 0.05f), p.MachineBlue, false);
            // Interior visível através da porta acrílica: mesa coordenada + molde PA66 + spindle Lathe inox!
            Box("CNC_Mesa_XY",   cnc.transform, new Vector3(0f, 0.98f, 0.05f),     new Vector3(0.92f, 0.12f, 0.54f), brightInox, false);
            Box("CNC_Bloco_Molde", cnc.transform, new Vector3(0f, 1.16f, 0.05f),   new Vector3(0.44f, 0.24f, 0.34f), p.Steel, false);
            var spindleProf = new Vector2[]
            {
                new Vector2(0.015f, 0.00f), new Vector2(0.015f, 0.14f), new Vector2(0.055f, 0.18f),
                new Vector2(0.095f, 0.24f), new Vector2(0.095f, 0.44f), new Vector2(0.115f, 0.46f)
            };
            IndustrialFactoryDetailsBuilder.AttachSmoothMesh("CNC_Spindle_Inox", cnc.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("CncSpindle", spindleProf, 20),
                new Vector3(0f, 1.38f, 0.05f), Quaternion.identity, brightInox);
            // Console CNC lateral com tela HD exclusiva (Tex_Ferram_CNC_Screen.jpg) + botões + emergência + Andon!
            Box("CNC_Console",   cnc.transform, new Vector3(1.22f, 1.44f, -0.52f), new Vector3(0.64f, 0.72f, 0.18f), p.DarkFrame, false);
            IndustrialFactoryDetailsBuilder.BuildTexturedPanel(cnc.transform, "CNC_Tela_IHM_HD",
                new Vector3(1.22f, 1.56f, -0.625f), 0.56f, 0.315f,
                $"{TexDir}/Tex_Ferram_CNC_Screen.jpg", "Mat_SE_Ferram_CNC", true, p,
                "COMANDO CNC · PV-400", "X +124.50 | Y +88.20 | Z -14.05\n6.500 RPM · MOLDE PA66", 0f);
            Cyl("CNC_Emerg",     cnc.transform, new Vector3(1.42f, 1.24f, -0.62f), new Vector3(0.05f, 0.02f, 0.05f), p.Red, false, Quaternion.Euler(90f, 0f, 0f));
            Cyl("CNC_Andon_V",   cnc.transform, new Vector3(-0.95f, 2.34f, -0.55f),new Vector3(0.075f, 0.045f, 0.075f), p.Green, false);
            Cyl("CNC_Andon_A",   cnc.transform, new Vector3(-0.95f, 2.43f, -0.55f),new Vector3(0.075f, 0.045f, 0.075f), p.Yellow, false);
            Cyl("CNC_Andon_R",   cnc.transform, new Vector3(-0.95f, 2.52f, -0.55f),new Vector3(0.075f, 0.045f, 0.075f), p.Red, false);

            // --- 1B) RACK PESADO DE MOLDES PA66 + PÓRTICO TALHA NR-11 (Centro: X = +2.45, Z = 18.45) ---
            var rack = new GameObject("Rack_Moldes_PA66_SMED");
            rack.transform.SetParent(room.transform, false);
            rack.transform.localPosition = new Vector3(2.45f, 0f, 18.45f);
            float rw = 2.45f, rd = 0.86f;
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                    Box($"RackM_Col_{ix}_{iz}", rack.transform, new Vector3(ix * (rw * 0.48f), 1.08f, iz * (rd * 0.46f)), new Vector3(0.08f, 2.16f, 0.08f), p.Blue, true);
            Material orangeBeam = MakeColoredMat(p.Yellow, new Color(0.92f, 0.44f, 0.06f));
            float[] deckYs = { 0.24f, 0.98f, 1.72f };
            for (int lv = 0; lv < deckYs.Length; lv++)
            {
                Box($"RackM_Viga_F_{lv}", rack.transform, new Vector3(0f, deckYs[lv], -rd * 0.46f), new Vector3(rw, 0.09f, 0.06f), orangeBeam, false);
                Box($"RackM_Viga_T_{lv}", rack.transform, new Vector3(0f, deckYs[lv],  rd * 0.46f), new Vector3(rw, 0.09f, 0.06f), orangeBeam, false);
                Box($"RackM_Base_{lv}",   rack.transform, new Vector3(0f, deckYs[lv] + 0.04f, 0f),    new Vector3(rw - 0.10f, 0.03f, rd - 0.08f), p.Steel, false);
                // 2 Moldes de Injeção PA66 detalhados em cada prateleira (6 moldes ao todo!)
                for (int mIdx = 0; mIdx < 2; mIdx++)
                {
                    float mx = mIdx == 0 ? -0.58f : 0.58f;
                    BuildDetailedInjectionMold(rack.transform, $"Molde_PA66_{lv}_{mIdx}", new Vector3(mx, deckYs[lv] + 0.06f, 0f), brightInox, p);
                }
            }
            // Pórtico Amarelo NR-11 com Talha Elétrica de Corrente acima do Rack de Moldes
            Box("Portico_Col_E", rack.transform, new Vector3(-1.42f, 1.38f, -0.52f), new Vector3(0.09f, 2.76f, 0.09f), p.Yellow, true);
            Box("Portico_Col_D", rack.transform, new Vector3( 1.42f, 1.38f, -0.52f), new Vector3(0.09f, 2.76f, 0.09f), p.Yellow, true);
            Box("Portico_Viga",  rack.transform, new Vector3( 0.00f, 2.72f, -0.52f), new Vector3(2.96f, 0.14f, 0.14f), p.Yellow, false);
            Box("Talha_Motor",   rack.transform, new Vector3( 0.25f, 2.52f, -0.52f), new Vector3(0.32f, 0.22f, 0.24f), p.DarkFrame, false);
            Cyl("Talha_Corrente",rack.transform, new Vector3( 0.25f, 2.18f, -0.52f), new Vector3(0.018f, 0.26f, 0.018f), p.Steel, false);
            Box("Talha_Gancho",  rack.transform, new Vector3( 0.25f, 1.90f, -0.52f), new Vector3(0.09f, 0.12f, 0.05f), p.Yellow, false);

            // --- 1C) BANCADA DE AJUSTAGEM & PRESET SMED + QUADRO HD SMED + CARRINHO DE TROCA RÁPIDA (Leste: X = +5.45) ---
            IndustrialFactoryDetailsBuilder.BuildTexturedPanel(room.transform, "Quadro_Ferramentaria_SMED_HD",
                new Vector3(5.38f, 1.96f, backZ - 0.19f), 2.15f, 1.21f,
                $"{TexDir}/Tex_Ferram_SMED_Board.jpg", "Mat_SE_Ferram_SMED", false, p,
                "FERRAMENTARIA · MOLDES & SETUP RÁPIDO SMED",
                "SETUP EXTERNO (80 °C) | SETUP INTERNO NR-12\nREDUÇÃO SMED: 150 s -> 52 s", 0f);

            var presetBench = IndustrialFactoryDetailsBuilder.SpawnPlainPrefab($"{WpPref}/PackingTable.prefab",
                "Bancada_Preset_SMED_Ferramentaria", room.transform, new Vector3(5.35f, 0f, 18.25f), Quaternion.identity);
            if (presetBench != null)
            {
                // Morsa de bancada azul + gabarito Poka-Yoke + bloco molde em preparação
                Box("Morsa_Base", presetBench.transform, new Vector3(-0.55f, 0.94f, -0.18f), new Vector3(0.24f, 0.10f, 0.28f), p.MachineBlue, false);
                Box("Morsa_Mord", presetBench.transform, new Vector3(-0.55f, 1.02f, -0.26f), new Vector3(0.20f, 0.08f, 0.06f), brightInox, false);
                BuildDetailedInjectionMold(presetBench.transform, "Molde_Em_Preset", new Vector3(0.22f, 0.89f, 0.02f), brightInox, p, 0.82f);

                var smedInt = presetBench.AddComponent<MvpInteractable>();
                smedInt.kind = InteractableKind.B4Smed;
                smedInt.itemId = "Ferramentaria_Preset_SMED";
                smedInt.displayLabel = "Ferramentaria · Preparar Molde PV-400 em Setup Externo SMED (150s → ≤55s)";
                smedInt.interactRadius = 3.2f;
                var mk = presetBench.AddComponent<DiegeticStationMarker>();
                mk.ringRadius = 0.88f;
                mk.localOffset = new Vector3(0f, 0.03f, -1.18f);
            }
            // Termorregulador de Pré-Aquecimento Externo (80 °C) + Gaveteiro Azul 5 Gavetas!
            Box("Termorregulador_Corpo", room.transform, new Vector3(6.72f, 0.56f, 18.45f), new Vector3(0.54f, 1.12f, 0.62f), p.OfficeWall, true);
            Box("Termorregulador_Painel",room.transform, new Vector3(6.72f, 0.96f, 18.13f), new Vector3(0.36f, 0.22f, 0.02f), p.MonitorDark, false);
            Box("Termorregulador_LED",   room.transform, new Vector3(6.72f, 0.98f, 18.11f), new Vector3(0.18f, 0.07f, 0.01f), p.Red, false);
            IndustrialFactoryDetailsBuilder.BuildRollingToolCabinet(room.transform, "Gaveteiro_Ferramentaria",
                new Vector3(6.72f, 0f, 16.55f), p.Blue, p);

            // Carrinho Metálico SMED no centro pronto p/ levar molde pré-aquecido até a Injetora Linha A!
            var smedCart = new GameObject("Carrinho_Troca_Molde_SMED");
            smedCart.transform.SetParent(room.transform, false);
            smedCart.transform.localPosition = new Vector3(3.35f, 0f, 16.05f);
            Box("CartSMED_Plat", smedCart.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.95f, 0.06f, 0.66f), p.Yellow, true);
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                    Box($"CartSMED_Pe_{ix}_{iz}", smedCart.transform, new Vector3(ix * 0.42f, 0.35f, iz * 0.27f), new Vector3(0.05f, 0.70f, 0.05f), p.DarkFrame, false);
            BuildDetailedInjectionMold(smedCart.transform, "Molde_Pronto_SMED", new Vector3(0f, 0.75f, 0f), brightInox, p, 0.85f);

            // Técnico Ferramenteiro operando
            MvpFactorySceneGenerator.SpawnStyledWorker("Ferramenteiro_Fabiano", room.transform,
                new Vector3(5.35f, 0f, 17.05f), Quaternion.Euler(0f, 0f, 0f),
                new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.78f, 0.12f), acIdle, false, true, false);
        }

        // =========================================================================
        // SETOR 2: CENTRAL DE POLÍMEROS, DESUMIDIFICAÇÃO & MOAGEM PA66 (X: +7.40 .. +15.80)
        // =========================================================================
        private static void BuildPolymerPrepAndGrindingBay(Transform parent, RuntimeAnimatorController acIdle,
            RuntimeAnimatorController acWalk, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var bay = new GameObject("Central_Polimeros_Moagem_PA66");
            bay.transform.SetParent(parent, false);

            float minX = 7.40f, maxX = 15.80f;
            float frontZ = 14.20f, backZ = 19.60f;
            float cx = (minX + maxX) * 0.5f; // +11.60
            float cz = (frontZ + backZ) * 0.5f; // 16.90
            float w = maxX - minX; // 8.40
            float d = backZ - frontZ; // 5.40
            Material brightInox = MakeBrushedInox(p);

            // Piso industrial demarcado + Parede Sul limpa em Z = 19.60 (ZERO pilastra!) + Gradil NR-12 com vão largo 3,0m p/ Empilhadeira!
            Box("Piso_Polimeros", bay.transform, new Vector3(cx, 0.014f, cz), new Vector3(w, 0.018f, d), p.OfficeFloor, false);
            Box("Faixa_Poli_N",   bay.transform, new Vector3(cx, 0.026f, frontZ + 0.06f), new Vector3(w, 0.008f, 0.09f), p.Yellow, false);
            Box("Parede_Sul_Poli",bay.transform, new Vector3(cx, 1.62f, backZ - 0.08f), new Vector3(w, 3.24f, 0.16f), p.OfficeWall, true);
            IndustrialFactoryDetailsBuilder.BuildSafetyFencePublic(bay.transform, "Grade_Poli_N_O", new Vector3(minX + 1.35f, 0f, frontZ), 2.70f, 0f, p);
            IndustrialFactoryDetailsBuilder.BuildSafetyFencePublic(bay.transform, "Grade_Poli_N_L", new Vector3(maxX - 1.35f, 0f, frontZ), 2.70f, 0f, p);

            // Letreiro ÚNICO limpo na fachada
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(bay.transform, "Placa_Central_Polimeros",
                new Vector3(cx, 3.25f, frontZ + 0.05f), 0f, "CENTRAL DE POLÍMEROS · DESUMIDIFICAÇÃO & MOAGEM PA66",
                new Color(0.08f, 0.12f, 0.18f), 5.6f, 0.52f, true, p);

            // Quadro Técnico HD do Fluxo PA66 posicionado acima dos Big-Bags (100% legível sem a torre na frente!)
            IndustrialFactoryDetailsBuilder.BuildTexturedPanel(bay.transform, "Quadro_Polimeros_PA66_HD",
                new Vector3(9.35f, 2.15f, backZ - 0.19f), 2.50f, 1.40f,
                $"{TexDir}/Tex_Polimeros_Processo_Board.jpg", "Mat_SE_Polimeros_Board", false, p,
                "CENTRAL DE POLÍMEROS · PREPARAÇÃO PA66",
                "1. BIG-BAG PA66 -> 2. DESUMIDIFICADOR 80 °C\n3. DOSAGEM MASTERBATCH -> 4. MOINHO 5Rs", 0f);

            // --- 2A) BAIA DE BIG-BAGS DE RESINA VIRGEM PA66 (Oeste: X = 8.40 .. 10.10, acessível à Empilhadeira!) ---
            Material bigBagMat = MakeColoredMat(p.CeilingWhite, new Color(0.92f, 0.93f, 0.90f));
            for (int bi = 0; bi < 2; bi++)
            {
                float bx = 8.45f + bi * 1.48f;
                IndustrialFactoryDetailsBuilder.SpawnPlainPrefab($"{WpPref}/EuroPallet.prefab", $"Palete_PA66_{bi + 1}",
                    bay.transform, new Vector3(bx, 0f, 17.85f), Quaternion.identity);
                // Big-Bag flexível esculpido (corpo arredondado + alças amarelas + rótulo azul PA66 sem recorte!)
                var bag = new GameObject($"BigBag_Resina_PA66_{bi + 1}");
                bag.transform.SetParent(bay.transform, false);
                bag.transform.localPosition = new Vector3(bx, 0.15f, 17.85f);
                var bagProf = new Vector2[]
                {
                    new Vector2(0.00f, 0.00f), new Vector2(0.42f, 0.02f), new Vector2(0.47f, 0.18f),
                    new Vector2(0.48f, 0.65f), new Vector2(0.44f, 0.92f), new Vector2(0.28f, 1.04f),
                    new Vector2(0.14f, 1.08f), new Vector2(0.14f, 1.18f), new Vector2(0.00f, 1.18f)
                };
                IndustrialFactoryDetailsBuilder.AttachSmoothMesh("Saco_BigBag_Lathe", bag.transform,
                    SmoothEpiMeshBuilder.BuildLatheMesh($"BigBag_{bi}", bagProf, 16),
                    Vector3.zero, Quaternion.identity, bigBagMat);
                Box("Etiqueta_PA66", bag.transform, new Vector3(0f, 0.56f, -0.495f), new Vector3(0.42f, 0.22f, 0.018f), p.Blue, false);
                for (int al = -1; al <= 1; al += 2)
                    Cyl($"Alca_Bag_{al}", bag.transform, new Vector3(al * 0.34f, 1.12f, 0f), new Vector3(0.032f, 0.14f, 0.032f), p.Yellow, false);
            }

            // --- 2B) TORRE DESUMIDIFICADORA + FUNIL SECADOR INOX PA66 (Centro: X = 11.45, Z = 17.95) ---
            var dryer = new GameObject("Torre_Desumidificador_PA66");
            dryer.transform.SetParent(bay.transform, false);
            dryer.transform.localPosition = new Vector3(11.45f, 0f, 17.95f);
            Box("Dryer_Base",      dryer.transform, new Vector3(0f, 0.54f, 0f),      new Vector3(1.15f, 1.08f, 0.86f), p.MachineBlue, true);
            Box("Dryer_Painel",    dryer.transform, new Vector3(0f, 0.82f, -0.44f),  new Vector3(0.52f, 0.32f, 0.03f), p.MonitorDark, false);
            Box("Dryer_Display",   dryer.transform, new Vector3(0f, 0.86f, -0.46f),  new Vector3(0.28f, 0.12f, 0.01f), p.ScreenGlow, false);
            // 2 Torres Cilíndricas de Peneira Molecular + Funil Secador Cônico Inox Brilhante (Lathe!)
            Cyl("Torre_Peneira_E", dryer.transform, new Vector3(-0.34f, 1.56f, 0.16f), new Vector3(0.30f, 0.48f, 0.30f), brightInox, false);
            Cyl("Torre_Peneira_D", dryer.transform, new Vector3( 0.04f, 1.56f, 0.16f), new Vector3(0.30f, 0.48f, 0.30f), brightInox, false);
            var hopperProf = new Vector2[]
            {
                new Vector2(0.06f, 0.00f), new Vector2(0.08f, 0.12f), new Vector2(0.32f, 0.48f),
                new Vector2(0.32f, 1.05f), new Vector2(0.34f, 1.07f), new Vector2(0.18f, 1.18f), new Vector2(0.05f, 1.24f)
            };
            IndustrialFactoryDetailsBuilder.AttachSmoothMesh("Funil_Secador_Inox", dryer.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("DryerHopperInox", hopperProf, 24),
                new Vector3(0.38f, 1.08f, -0.05f), Quaternion.identity, brightInox);
            // Tubulação vertical limpa subindo até a rede aérea principal em Y = 6.7m (nunca flutua solta no ar!)
            Cyl("Tubo_Vacuo_Subida", dryer.transform, new Vector3(0.38f, 4.46f, -0.05f), new Vector3(0.055f, 2.24f, 0.055f), brightInox, false);

            // --- 2C) MOINHO GRANULADOR ACÚSTICO (5Rs) + CHILLER INDUSTRIAL (Leste: X = 13.55 e 15.00) ---
            var mill = new GameObject("Moinho_Granulador_Acustico_PA66");
            mill.transform.SetParent(bay.transform, false);
            mill.transform.localPosition = new Vector3(13.50f, 0f, 18.00f);
            Box("Moinho_Cabine", mill.transform, new Vector3(0f, 0.62f, 0f),     new Vector3(0.96f, 1.24f, 0.92f), p.Green, true);
            Box("Moinho_Gaveta", mill.transform, new Vector3(0f, 0.28f, -0.47f), new Vector3(0.64f, 0.40f, 0.04f), p.DarkFrame, false);
            // Funil acústico trapezoidal + placa NR-15 amarela de ruído 86 dB
            var millFunnel = new Vector2[]
            {
                new Vector2(0.18f, 0.00f), new Vector2(0.34f, 0.42f), new Vector2(0.38f, 0.56f), new Vector2(0.35f, 0.56f)
            };
            IndustrialFactoryDetailsBuilder.AttachSmoothMesh("Moinho_Funil_Sup", mill.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("MillHopper", millFunnel, 4),
                new Vector3(0f, 1.24f, 0f), Quaternion.Euler(0f, 45f, 0f), p.OfficeWall);
            IndustrialFactoryDetailsBuilder.BuildWallSign(mill.transform, "Placa_NR15_Moinho",
                new Vector3(0f, 0.92f, -0.475f), 0f, "RUÍDO 86 dB · NR-15\nUSE ABAFADOR", new Color(0.86f, 0.62f, 0.04f), 0.72f, 0.30f, p, 56);

            // Chiller de Água Gelada dos Moldes
            var chiller = new GameObject("Chiller_Agua_Moldes_PA66");
            chiller.transform.SetParent(bay.transform, false);
            chiller.transform.localPosition = new Vector3(14.95f, 0f, 18.10f);
            Box("Chiller_Corpo",  chiller.transform, new Vector3(0f, 0.76f, 0f),      new Vector3(0.95f, 1.52f, 0.86f), p.OfficeWall, true);
            Box("Chiller_Grade",  chiller.transform, new Vector3(0f, 0.92f, -0.44f),  new Vector3(0.76f, 0.78f, 0.02f), p.DarkFrame, false);
            Cyl("Chiller_Vent",   chiller.transform, new Vector3(0f, 1.56f, 0f),      new Vector3(0.64f, 0.06f, 0.64f), p.MonitorDark, false);
            Cyl("Chiller_Tubo_1", chiller.transform, new Vector3(-0.22f, 1.95f, 0.25f), new Vector3(0.055f, 0.45f, 0.055f), p.PipeBlue, false);
            Cyl("Chiller_Tubo_2", chiller.transform, new Vector3( 0.22f, 1.95f, 0.25f), new Vector3(0.055f, 0.45f, 0.055f), p.PipeBlue, false);

            // Operador da Central de Polímeros EM MOVIMENTO REAL (entra, analisa Desumidificador & Moinho, caminha pela fábrica até a Injetora PA66 Linha A e volta!)
            var poliWorker = MvpFactorySceneGenerator.SpawnStyledWorker("Operador_Polimeros_Lucas", bay.transform,
                new Vector3(11.45f, 0f, 16.25f), Quaternion.Euler(0f, 0f, 0f),
                new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.78f, 0.12f), acWalk != null ? acWalk : acIdle, false, true, false);
            if (poliWorker != null)
            {
                var patrol = poliWorker.AddComponent<NpcPatrolWalker>();
                patrol.walkSpeed = 1.35f;
                patrol.pauseAtPointSec = 3.4f;
                patrol.waypoints = new[]
                {
                    new Vector3( 11.45f, 0f, 16.25f), // 1. Analisa Torre Desumidificadora PA66
                    new Vector3( 13.40f, 0f, 16.25f), // 2. Inspeciona Moinho Granulador
                    new Vector3( 11.60f, 0f, 12.10f), // 3. Sai pelo vão aberto para o Corredor Amarelo Sul
                    new Vector3(-19.50f, 0f, 12.10f), // 4. Caminha pelo Corredor Sul da fábrica até a Fase 1
                    new Vector3(-19.50f, 0f,  6.50f), // 5. Conferência de abastecimento na Injetora PA66 (Linha A)
                    new Vector3(-19.50f, 0f, 12.10f), // 6. Retorna ao Corredor Amarelo Sul
                    new Vector3( 11.60f, 0f, 12.10f), // 7. Volta para a entrada da Central de Polímeros
                    new Vector3(  9.20f, 0f, 16.25f)  // 8. Conferência dos Big-Bags de Resina Virgem PA66
                };
            }
        }

        // =========================================================================
        // SETOR 3: LABORATÓRIO DE ENSAIOS DE MATERIAIS & POLÍMEROS (X: +15.80 .. +23.80)
        // =========================================================================
        private static void BuildMaterialsTestingLab(Transform parent, SimulationRunner runner,
            RuntimeAnimatorController acIdle, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var lab = new GameObject("Lab_Ensaios_Materiais_Polimeros");
            lab.transform.SetParent(parent, false);

            float minX = 15.80f, maxX = 23.80f;
            float frontZ = 14.20f, backZ = 19.60f;
            float cx = (minX + maxX) * 0.5f; // +19.80
            float cz = (frontZ + backZ) * 0.5f; // 16.90
            float w = maxX - minX; // 8.00
            float d = backZ - frontZ; // 5.40
            Material brightInox = MakeBrushedInox(p);

            // Piso laboratorial claro + Forro branco + 4 luminárias LED + 2 PointLights brancos
            Box("Piso_Lab_Materiais",  lab.transform, new Vector3(cx, 0.015f, cz), new Vector3(w, 0.02f, d), p.CeilingWhite, false);
            Box("Forro_Lab_Materiais", lab.transform, new Vector3(cx, 3.24f, cz),  new Vector3(w + 0.16f, 0.12f, d + 0.16f), p.CeilingWhite, true);
            for (int lx = -1; lx <= 1; lx += 2)
                for (int lz = -1; lz <= 1; lz += 2)
                    Box($"Lum_Mat_{lx}_{lz}", lab.transform, new Vector3(cx + lx * 1.9f, 3.17f, cz + lz * 1.25f), new Vector3(1.8f, 0.03f, 0.40f), p.SkylightEmissive, false);
            AddRoomLight(lab.transform, "Luz_LabMat_1", new Vector3(cx - 1.8f, 2.95f, cz), new Color(0.97f, 0.99f, 1.0f), 8.5f, 11f);
            AddRoomLight(lab.transform, "Luz_LabMat_2", new Vector3(cx + 1.8f, 2.95f, cz), new Color(0.97f, 0.99f, 1.0f), 8.5f, 11f);

            // Paredes fechadas (Sul em Z = 19.60 -> ZERO pilastra amarela!) + Fachada Norte panorâmica + Porta Automática Sensor!
            Box("Parede_Sul_LabMat",   lab.transform, new Vector3(cx, 1.62f, backZ - 0.08f), new Vector3(w, 3.24f, 0.16f), p.OfficeWall, true);
            Box("Parede_Oeste_LabMat", lab.transform, new Vector3(minX, 1.62f, cz), new Vector3(0.16f, 3.24f, d), p.OfficeWall, true);
            Box("Parede_Leste_LabMat", lab.transform, new Vector3(maxX, 1.62f, cz), new Vector3(0.16f, 3.24f, d), p.OfficeWall, true);
            IndustrialFactoryDetailsBuilder.BuildGlassWallSegment(lab.transform, "Fachada_N_LabMat_O", new Vector3(cx - 2.65f, 0f, frontZ), 2.70f, 0f, p);
            IndustrialFactoryDetailsBuilder.BuildGlassWallSegment(lab.transform, "Fachada_N_LabMat_L", new Vector3(cx + 2.65f, 0f, frontZ), 2.70f, 0f, p);
            Box("Verga_Porta_LabMat", lab.transform, new Vector3(cx, 2.78f, frontZ), new Vector3(2.68f, 0.88f, 0.16f), p.DarkFrame, false);
            IndustrialComplexBuilder.BuildAutomaticSensorDoor(lab.transform, "Porta_Sensor_LabMateriais",
                new Vector3(cx, 0f, frontZ), 0f, 2.60f, p, requireBasicEpi: false, runner: runner);

            // Letreiro ÚNICO limpo na fachada
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(lab.transform, "Placa_Fachada_LabMateriais",
                new Vector3(cx, 2.86f, frontZ - 0.12f), 0f, "LAB. DE ENSAIOS DE MATERIAIS & POLÍMEROS",
                new Color(0.08f, 0.12f, 0.18f), 4.9f, 0.48f, false, p);

            // --- 3A) MÁQUINA UNIVERSAL DE ENSAIO DE TRAÇÃO / COMPRESSÃO (Oeste: X = 17.15, Z = 18.25) ---
            var utm = new GameObject("Maquina_Universal_Tracao_100kN");
            utm.transform.SetParent(lab.transform, false);
            utm.transform.localPosition = new Vector3(17.15f, 0f, 18.25f);
            Box("UTM_Base",        utm.transform, new Vector3(0f, 0.40f, 0f),      new Vector3(0.96f, 0.80f, 0.68f), p.DarkFrame, true);
            Box("UTM_Topo",        utm.transform, new Vector3(0f, 2.18f, 0f),      new Vector3(0.92f, 0.14f, 0.44f), p.MachineBlue, false);
            Cyl("UTM_Coluna_E",    utm.transform, new Vector3(-0.34f, 1.46f, 0f),  new Vector3(0.065f, 0.68f, 0.065f), brightInox, false);
            Cyl("UTM_Coluna_D",    utm.transform, new Vector3( 0.34f, 1.46f, 0f),  new Vector3(0.065f, 0.68f, 0.065f), brightInox, false);
            Box("UTM_Travessa",    utm.transform, new Vector3(0f, 1.56f, 0f),      new Vector3(0.84f, 0.12f, 0.32f), p.MachineBlue, false);
            // Garras superior/inferior + Corpo de Prova PA66 tracionado + Proteção Acrílica frontal
            Cyl("UTM_Garra_Sup",   utm.transform, new Vector3(0f, 1.40f, 0f),      new Vector3(0.11f, 0.09f, 0.11f), p.DarkFrame, false);
            Cyl("UTM_Garra_Inf",   utm.transform, new Vector3(0f, 0.94f, 0f),      new Vector3(0.11f, 0.09f, 0.11f), p.DarkFrame, false);
            Box("UTM_Corpo_PA66",  utm.transform, new Vector3(0f, 1.17f, 0f),      new Vector3(0.032f, 0.28f, 0.018f), p.CeilingWhite, false);
            Box("UTM_Acrilico",    utm.transform, new Vector3(0f, 1.42f, -0.26f),  new Vector3(0.66f, 1.04f, 0.02f), p.AcrylicClear, false);

            var matInt = utm.AddComponent<MvpInteractable>();
            matInt.kind = InteractableKind.B2Conferencia;
            matInt.itemId = "LabMateriais_Ensaio_Tracao";
            matInt.displayLabel = "Ensaio Universal de Tração & Classificação de Materiais (PA66 / Aço SAE 1020)";
            matInt.interactRadius = 3.0f;
            var mk = utm.AddComponent<DiegeticStationMarker>();
            mk.ringRadius = 0.85f;
            mk.localOffset = new Vector3(0f, 0.03f, -1.15f);

            // --- 3B) ESTAÇÃO PC DE CURVA TENSÃO × DEFORMAÇÃO + CADEIRA ERGONÔMICA SENTÁVEL [E] (Centro: X = 18.85, Z = 18.10) ---
            var pcDesk = new GameObject("Mesa_PC_Ensaios_Materiais");
            pcDesk.transform.SetParent(lab.transform, false);
            pcDesk.transform.localPosition = new Vector3(18.85f, 0f, 18.10f);
            Box("MatPC_Tampo",   pcDesk.transform, new Vector3(0f, 0.76f, 0f),       new Vector3(1.38f, 0.045f, 0.76f), p.OfficeWall, true);
            Box("MatPC_Pe_E",    pcDesk.transform, new Vector3(-0.64f, 0.37f, 0f),   new Vector3(0.05f, 0.74f, 0.70f), p.DarkFrame, true);
            Box("MatPC_Pe_D",    pcDesk.transform, new Vector3( 0.64f, 0.37f, 0f),   new Vector3(0.05f, 0.74f, 0.70f), p.DarkFrame, true);
            Box("MatPC_CPU",     pcDesk.transform, new Vector3(-0.46f, 0.25f, 0.04f),new Vector3(0.20f, 0.48f, 0.44f), p.MonitorDark, true);
            Box("MatPC_MonBase", pcDesk.transform, new Vector3(0.04f, 0.795f, 0.14f),new Vector3(0.24f, 0.028f, 0.16f), p.DarkFrame, false);
            Box("MatPC_MonHast", pcDesk.transform, new Vector3(0.04f, 0.93f, 0.16f), new Vector3(0.055f, 0.24f, 0.04f), p.DarkFrame, false);
            IndustrialFactoryDetailsBuilder.BuildTexturedPanel(pcDesk.transform, "Monitor_Curva_Tracao_HD",
                new Vector3(0.04f, 1.13f, 0.12f), 0.72f, 0.405f,
                $"{TexDir}/Tex_Materiais_Tracao_PC.jpg", "Mat_SE_Materiais_Tracao", true, p,
                "ENSAIO UNIVERSAL DE TRAÇÃO · PV-400", "PA66 SECA: 82,4 MPa OK\nPA66 ÚMIDA: 49,1 MPa NOK", 0f);
            Box("MatPC_Teclado", pcDesk.transform, new Vector3(0.04f, 0.792f, -0.14f), new Vector3(0.42f, 0.02f, 0.14f), p.MonitorDark, false);
            Box("MatPC_Mouse",   pcDesk.transform, new Vector3(0.32f, 0.792f, -0.14f), new Vector3(0.07f, 0.022f, 0.11f), p.MonitorDark, false);

            IndustrialFactoryDetailsBuilder.BuildSittableLabOfficeChair(lab.transform, "Cadeira_Lab_Materiais",
                new Vector3(18.89f, 0f, 17.16f), 0f, "Estação PC · Ensaios de Materiais (PV-400)", p);

            // --- 3C) BANCADA ANALÍTICA DE POLÍMEROS & METAIS + QUADRO CLASSIFICAÇÃO + CÂMARA DE CORROSÃO (Leste: X = 21.55) ---
            IndustrialFactoryDetailsBuilder.BuildTexturedPanel(lab.transform, "Quadro_Classificacao_Materiais_HD",
                new Vector3(21.48f, 1.98f, backZ - 0.19f), 2.15f, 1.21f,
                $"{TexDir}/Tex_Materiais_Mostruario_Board.jpg", "Mat_SE_Materiais_Mostruario", false, p,
                "CLASSIFICAÇÃO DE MATERIAIS · PV-400",
                "FERROSOS: AÇO SAE 1020 | NÃO-FERROSOS: COBRE/AL\nPOLÍMEROS: PA66 + 25% GF & BORRACHA NBR", 0f);

            var labBench = new GameObject("Bancada_Analitica_Polimeros");
            labBench.transform.SetParent(lab.transform, false);
            labBench.transform.localPosition = new Vector3(21.48f, 0f, 18.35f);
            Box("LabB_Tampo", labBench.transform, new Vector3(0f, 0.86f, 0f),     new Vector3(2.35f, 0.055f, 0.82f), p.DarkFrame, true);
            Box("LabB_Gab_E", labBench.transform, new Vector3(-0.74f, 0.42f, 0f), new Vector3(0.76f, 0.82f, 0.74f), p.OfficeWall, true);
            Box("LabB_Gab_D", labBench.transform, new Vector3( 0.74f, 0.42f, 0f), new Vector3(0.76f, 0.82f, 0.74f), p.OfficeWall, true);
            // 1. Medidor de Índice de Fluidez (MFI) esculpido
            Box("MFI_Base",   labBench.transform, new Vector3(-0.84f, 0.94f, 0.04f), new Vector3(0.28f, 0.12f, 0.28f), p.OfficeWall, false);
            Cyl("MFI_Torre",  labBench.transform, new Vector3(-0.84f, 1.18f, 0.04f), new Vector3(0.11f, 0.18f, 0.11f), brightInox, false);
            Cyl("MFI_Peso",   labBench.transform, new Vector3(-0.84f, 1.40f, 0.04f), new Vector3(0.08f, 0.06f, 0.08f), p.DarkFrame, false);
            // 2. Balança Analítica de Precisão com Capela de Vidro Transparente
            Box("Bal_Base",   labBench.transform, new Vector3(-0.26f, 0.92f, 0.04f), new Vector3(0.26f, 0.07f, 0.30f), p.CeilingWhite, false);
            Box("Bal_Capela", labBench.transform, new Vector3(-0.26f, 1.08f, 0.06f), new Vector3(0.22f, 0.25f, 0.22f), p.AcrylicClear, false);
            Cyl("Bal_Prato",  labBench.transform, new Vector3(-0.26f, 0.965f, 0.06f),new Vector3(0.11f, 0.01f, 0.11f), brightInox, false);
            // 3. Durômetro Shore D / Rockwell + Estufa de Umidade PA66 + Mostruário Físico de Amostras (Aço, Alumínio, Cobre, PA66)!
            Box("Dur_Base",   labBench.transform, new Vector3( 0.30f, 0.91f, 0.05f), new Vector3(0.18f, 0.04f, 0.20f), p.DarkFrame, false);
            Cyl("Dur_Col",    labBench.transform, new Vector3( 0.30f, 1.12f, 0.10f), new Vector3(0.03f, 0.20f, 0.03f), brightInox, false);
            Cyl("Dur_Relog",  labBench.transform, new Vector3( 0.30f, 1.18f, 0.02f), new Vector3(0.09f, 0.02f, 0.09f), p.CeilingWhite, false, Quaternion.Euler(90f, 0f, 0f));
            Box("Estufa_Umid",labBench.transform, new Vector3( 0.84f, 1.07f, 0.06f), new Vector3(0.42f, 0.38f, 0.38f), p.OfficeWall, false);
            Box("Estufa_Vis", labBench.transform, new Vector3( 0.84f, 1.09f,-0.135f),new Vector3(0.24f, 0.18f, 0.01f), p.MonitorDark, false);
            // Mostruário físico de 4 amostras na frente da bancada
            Material copperMat = MakeColoredMat(p.Yellow, new Color(0.76f, 0.38f, 0.18f));
            Box("Amostra_Aco",  labBench.transform, new Vector3(-0.42f, 0.90f, -0.26f), new Vector3(0.14f, 0.03f, 0.08f), p.DarkFrame, false);
            Box("Amostra_Alum", labBench.transform, new Vector3(-0.14f, 0.90f, -0.26f), new Vector3(0.14f, 0.03f, 0.08f), brightInox, false);
            Box("Amostra_Cobr", labBench.transform, new Vector3( 0.14f, 0.90f, -0.26f), new Vector3(0.14f, 0.03f, 0.08f), copperMat, false);
            Box("Amostra_PA66", labBench.transform, new Vector3( 0.42f, 0.90f, -0.26f), new Vector3(0.14f, 0.03f, 0.08f), p.CeilingWhite, false);

            // Câmara Térmica / Névoa Salina na parede Leste do Lab
            Box("Camara_Corrosao", lab.transform, new Vector3(23.18f, 0.56f, 16.05f), new Vector3(0.76f, 1.12f, 1.10f), p.OfficeWall, true);
            Box("Camara_Tampa",    lab.transform, new Vector3(23.18f, 1.14f, 16.05f), new Vector3(0.72f, 0.06f, 1.04f), p.AcrylicClear, false);

            // Técnica de Laboratório de Materiais (jaleco branco!)
            MvpFactorySceneGenerator.SpawnStyledWorker("Tecnica_Materiais_Carla", lab.transform,
                new Vector3(21.48f, 0f, 17.05f), Quaternion.Euler(0f, 0f, 0f),
                new Color(0.95f, 0.97f, 0.99f), new Color(0.95f, 0.97f, 0.99f), acIdle, false, true, true);
        }

        // =========================================================================
        // SETOR 4: RETRABALHO, EMBALAGEM FINAL, ENVOLVEDORA STRETCH & SAÍDA GALPÃO 2 (X: +24.20 .. +38.20 — ZERO ESPAÇO OCIOSO!)
        // =========================================================================
        private static void BuildCompactReworkAndPackagingBay(Transform parent, RuntimeAnimatorController acIdle,
            IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var se = new GameObject("Area_Retrabalho_Embalagem_Final_SE");
            se.transform.SetParent(parent, false);

            float minX = 24.20f, maxX = 38.20f;
            float cx = (minX + maxX) * 0.5f; // +31.20
            float w = maxX - minX; // 14.00
            Material brightInox = MakeBrushedInox(p);

            // Demarcação amarela contínua ocupando 100% do canto Sudeste (após remoção da doca morta!) + Placa aérea única!
            Box("Borda_Emb_N", se.transform, new Vector3(cx, 0.018f, 14.25f), new Vector3(w, 0.008f, 0.09f), p.Yellow, false);
            Box("Borda_Emb_S", se.transform, new Vector3(cx, 0.018f, 20.10f), new Vector3(w, 0.008f, 0.09f), p.Yellow, false);
            Box("Borda_Emb_O", se.transform, new Vector3(minX, 0.018f, 17.18f), new Vector3(0.09f, 0.008f, 5.90f), p.Yellow, false);
            Box("Borda_Emb_L", se.transform, new Vector3(maxX, 0.018f, 17.18f), new Vector3(0.09f, 0.008f, 5.90f), p.Yellow, false);

            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(se.transform, "Placa_Embalagem_SE",
                new Vector3(30.60f, 3.85f, 16.60f), 0f, "RETRABALHO, EMBALAGEM FINAL & SAÍDA G2",
                new Color(0.08f, 0.12f, 0.18f), 5.4f, 0.56f, true, p);

            // Quadro Padrão de Embalagem & Paletização PV-400 elevado em Y = 2.58 (100% ACIMA do pórtico LED das bancadas e livre da pilastra!)
            IndustrialFactoryDetailsBuilder.BuildTexturedPanel(se.transform, "Quadro_Padrao_Embalagem_HD",
                new Vector3(26.85f, 2.58f, 19.35f), 2.25f, 1.27f,
                $"{TexDir}/Tex_Embalagem_Expedicao_Board.jpg", "Mat_SE_Embalagem_Board", false, p,
                "PADRÃO DE EMBALAGEM · PV-400 -> GALPÃO 2",
                "12 UN / CAIXA (8,40 kg) | 24 CAIXAS / PALETE\nLIBERADO P/ EMPILHADEIRA -> GALPÃO 2", 0f);
            Box("Suporte_Emb_E", se.transform, new Vector3(25.85f, 1.55f, 19.38f), new Vector3(0.045f, 3.10f, 0.045f), p.DarkFrame, false);
            Box("Suporte_Emb_D", se.transform, new Vector3(27.85f, 1.55f, 19.38f), new Vector3(0.045f, 3.10f, 0.045f), p.DarkFrame, false);

            // 2 Bancadas Ergonômicas de Retrabalho & Conferência Final (com pórtico LED, balança digital e caixas OK/NOK!)
            float[] embXs = { 25.60f, 27.95f };
            for (int i = 0; i < embXs.Length; i++)
            {
                var tbl = IndustrialFactoryDetailsBuilder.SpawnPlainPrefab($"{WpPref}/PackingTable.prefab",
                    $"Bancada_Retrabalho_Emb_{i + 1}", se.transform, new Vector3(embXs[i], 0f, 17.55f), Quaternion.identity);
                if (tbl != null)
                {
                    Box("Emb_Col_E", tbl.transform, new Vector3(-0.84f, 1.46f, 0.34f), new Vector3(0.05f, 1.18f, 0.05f), p.DarkFrame, false);
                    Box("Emb_Col_D", tbl.transform, new Vector3( 0.84f, 1.46f, 0.34f), new Vector3(0.05f, 1.18f, 0.05f), p.DarkFrame, false);
                    Box("Emb_Capo",  tbl.transform, new Vector3( 0.00f, 2.02f, 0.24f), new Vector3(1.74f, 0.05f, 0.22f), p.DarkFrame, false);
                    Box("Emb_LED",   tbl.transform, new Vector3( 0.00f, 1.99f, 0.22f), new Vector3(1.52f, 0.02f, 0.07f), p.SkylightEmissive, false);
                    // Balança digital de conferência + Caixa PV-400 + Caixa KLT azul
                    Box("Bal_Conf_Base", tbl.transform, new Vector3(-0.46f, 0.91f, 0.00f), new Vector3(0.34f, 0.045f, 0.34f), brightInox, false);
                    Cyl("Bal_Conf_Hast", tbl.transform, new Vector3(-0.46f, 1.08f, 0.14f), new Vector3(0.022f, 0.16f, 0.022f), p.DarkFrame, false);
                    Box("Bal_Conf_Vis",  tbl.transform, new Vector3(-0.46f, 1.24f, 0.12f), new Vector3(0.18f, 0.11f, 0.04f), p.MonitorDark, false);
                    IndustrialComplexBuilder.PlacePropCenteredAt(tbl.transform, $"{WpPref}/AssembledCardboardBox.prefab", $"Caixa_Emb_{i + 1}",
                        new Vector3(0.18f, 0.89f, -0.02f), 0.72f);
                    Box("Caixa_KLT_Ret", tbl.transform, new Vector3(0.62f, 0.97f, 0.02f), new Vector3(0.32f, 0.16f, 0.24f), i == 0 ? p.Red : p.Blue, false);
                }
            }

            // Esteira de Roletes Inox Realista + Arqueadora Automática Industrial Esculpida (arco vazado — ZERO bloco amarelo!)
            var strap = new GameObject("Esteira_e_Arqueadora_Automatica_PV400");
            strap.transform.SetParent(se.transform, false);
            strap.transform.localPosition = new Vector3(30.35f, 0f, 17.55f);
            Box("Est_Long_F", strap.transform, new Vector3(0f, 0.82f, -0.44f), new Vector3(2.55f, 0.10f, 0.05f), p.DarkFrame, true);
            Box("Est_Long_T", strap.transform, new Vector3(0f, 0.82f,  0.44f), new Vector3(2.55f, 0.10f, 0.05f), p.DarkFrame, false);
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                    Box($"Est_Pe_{ix}_{iz}", strap.transform, new Vector3(ix * 1.12f, 0.40f, iz * 0.42f), new Vector3(0.06f, 0.80f, 0.06f), brightInox, false);
            for (int r = 0; r < 11; r++)
                Cyl($"Rolete_{r}", strap.transform, new Vector3(-1.10f + r * 0.22f, 0.84f, 0f), new Vector3(0.055f, 0.41f, 0.055f), brightInox, false, Quaternion.Euler(90f, 0f, 0f));
            // Arco vazado da Arqueadora Automática + Bobina lateral de fita PET verde
            Box("Arq_Base_Inf", strap.transform, new Vector3(0f, 0.40f, 0f),      new Vector3(0.62f, 0.80f, 0.92f), p.Yellow, true);
            Box("Arq_Arco_F",   strap.transform, new Vector3(0f, 1.38f, -0.50f),  new Vector3(0.14f, 1.16f, 0.09f), p.Yellow, false);
            Box("Arq_Arco_T",   strap.transform, new Vector3(0f, 1.38f,  0.50f),  new Vector3(0.14f, 1.16f, 0.09f), p.Yellow, false);
            Box("Arq_Arco_Sup", strap.transform, new Vector3(0f, 1.94f,  0.00f),  new Vector3(0.16f, 0.12f, 1.10f), p.DarkFrame, false);
            Cyl("Arq_Bobina",   strap.transform, new Vector3(0.36f, 0.42f, -0.44f), new Vector3(0.36f, 0.06f, 0.36f), p.Green, false, Quaternion.Euler(90f, 0f, 0f));
            IndustrialComplexBuilder.PlacePropCenteredAt(strap.transform, $"{WpPref}/AssembledCardboardBox.prefab", "Caixa_Arqueando",
                new Vector3(0f, 0.87f, 0f), 0.78f);

            // Baia de 6 Paletes Prontos PV-400 + Paleteira pronta para transferência ao Galpão 2!
            for (int pIdx = 0; pIdx < 6; pIdx++)
            {
                float px = 32.55f + (pIdx % 2) * 1.65f;
                float pz = 15.45f + (pIdx / 2) * 1.95f;
                IndustrialFactoryDetailsBuilder.SpawnPlainPrefab($"{WpPref}/EuroPallet.prefab", $"Palete_SaidaG1_{pIdx + 1}",
                    se.transform, new Vector3(px, 0f, pz), Quaternion.identity);
                IndustrialFactoryDetailsBuilder.SpawnPlainPrefab($"{UwBgPref}/Cardboard_A1.prefab", $"Carga_SaidaG1_{pIdx + 1}_A",
                    se.transform, new Vector3(px, 0.145f, pz), Quaternion.Euler(0f, pIdx * 5f, 0f));
                IndustrialComplexBuilder.PlacePropCenteredAt(se.transform, $"{WpPref}/AssembledCardboardBox.prefab", $"Carga_SaidaG1_{pIdx + 1}_B",
                    new Vector3(px, 0.90f, pz), 0.84f);
            }
            IndustrialFactoryDetailsBuilder.SpawnPlainPrefab($"{WpPref}/HandPalletJack.prefab", "Paleteira_Transferencia_G1",
                se.transform, new Vector3(31.20f, 0f, 15.20f), Quaternion.Euler(0f, 80f, 0f));

            // --- CANTO SUDESTE APROVEITADO (X: 35.40 .. 38.20 — ONDE FICAVA A DOCA MORTA REMOVIDA!): ---
            // 1) Envolvedora Automática de Filme Stretch com plataforma giratória + palete sendo envolvido!
            var wrapper = new GameObject("Envolvedora_Filme_Stretch_G1");
            wrapper.transform.SetParent(se.transform, false);
            wrapper.transform.localPosition = new Vector3(35.85f, 0f, 18.05f);
            Cyl("Stretch_Mesa_Gir", wrapper.transform, new Vector3(0f, 0.045f, 0f),     new Vector3(1.62f, 0.045f, 1.62f), p.DarkFrame, true);
            Cyl("Stretch_Aro_Amar", wrapper.transform, new Vector3(0f, 0.052f, 0f),     new Vector3(1.66f, 0.012f, 1.66f), p.Yellow, false);
            Box("Stretch_Torre",    wrapper.transform, new Vector3(0.00f, 1.25f, 0.96f),new Vector3(0.32f, 2.50f, 0.28f), p.Yellow, true);
            Box("Stretch_Carro",    wrapper.transform, new Vector3(0.00f, 1.15f, 0.78f),new Vector3(0.36f, 0.56f, 0.16f), p.DarkFrame, false);
            Cyl("Stretch_Bobina",   wrapper.transform, new Vector3(0.18f, 1.15f, 0.72f),new Vector3(0.14f, 0.24f, 0.14f), p.CeilingWhite, false);
            Box("Stretch_IHM",      wrapper.transform, new Vector3(-0.22f, 1.32f, 0.86f),new Vector3(0.22f, 0.30f, 0.08f), p.MonitorDark, false);
            IndustrialFactoryDetailsBuilder.SpawnPlainPrefab($"{WpPref}/EuroPallet.prefab", "Palete_Na_Envolvedora", wrapper.transform, new Vector3(0f, 0.09f, 0f), Quaternion.identity);
            IndustrialFactoryDetailsBuilder.SpawnPlainPrefab($"{UwBgPref}/Cardboard_A1.prefab", "Carga_Na_Envolvedora", wrapper.transform, new Vector3(0f, 0.235f, 0f), Quaternion.identity);
            // Camada translúcida de filme stretch envolvendo o palete!
            Box("Filme_Stretch_Wrap", wrapper.transform, new Vector3(0f, 0.62f, 0f), new Vector3(1.12f, 0.74f, 1.12f), p.AcrylicClear, false);

            // 2) 2 Estantes PBR de Insumos de Embalagem encostadas na parede Leste limpa (caixas, fitas PET, stretch e etiquetas!)
            float[] insShelfZs = { 15.65f, 17.55f };
            for (int s = 0; s < insShelfZs.Length; s++)
            {
                var sh = IndustrialFactoryDetailsBuilder.SpawnPlainPrefab($"{WpPref}/BoltlessShelvingUnit.prefab",
                    $"Estante_Insumos_Emb_{s + 1}", se.transform, new Vector3(37.65f, 0f, insShelfZs[s]), Quaternion.Euler(0f, -90f, 0f));
                IndustrialComplexBuilder.PopulateBoltlessShelfClean(sh, s + 70);
            }
            IndustrialFactoryDetailsBuilder.BuildWallSign(se.transform, "Placa_Insumos_Embalagem",
                new Vector3(37.45f, 2.28f, 16.60f), 90f, "INSUMOS DE EMBALAGEM\nCAIXAS · FITA PET · STRETCH",
                new Color(0.10f, 0.34f, 0.62f), 2.45f, 0.36f, p, 64);

            // 2 Operadores de Retrabalho e Embalagem Final
            MvpFactorySceneGenerator.SpawnStyledWorker("Operador_Retrabalho_Felipe", se.transform,
                new Vector3(25.60f, 0f, 16.25f), Quaternion.Euler(0f, 0f, 0f),
                new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.78f, 0.12f), acIdle, false, true, false);
            MvpFactorySceneGenerator.SpawnStyledWorker("Operador_Embalagem_Marcos", se.transform,
                new Vector3(28.95f, 0f, 16.30f), Quaternion.Euler(0f, 22f, 0f),
                new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.78f, 0.12f), acIdle, false, true, false);
        }

        // =========================================================================
        // HELPERS INTERNOS
        // =========================================================================

        private static void BuildDetailedInjectionMold(Transform parent, string name, Vector3 localPos,
            Material brightInox, IndustrialFactoryDetailsBuilder.DetailPalette p, float scale = 1.0f)
        {
            var m = new GameObject(name);
            m.transform.SetParent(parent, false);
            m.transform.localPosition = localPos;
            m.transform.localScale = Vector3.one * scale;
            Box("Placa_Fixa",    m.transform, new Vector3(0f, 0.05f, 0f),       new Vector3(0.54f, 0.10f, 0.44f), p.MachineBlue, false);
            Box("Cavidade_Inox", m.transform, new Vector3(0f, 0.21f, 0f),       new Vector3(0.46f, 0.22f, 0.38f), brightInox, false);
            Box("Placa_Movel",   m.transform, new Vector3(0f, 0.37f, 0f),       new Vector3(0.54f, 0.10f, 0.44f), p.MachineBlue, false);
            Cyl("Olhal_Icamento",m.transform, new Vector3(0f, 0.45f, 0f),       new Vector3(0.06f, 0.04f, 0.06f), p.Yellow, false, Quaternion.Euler(90f, 0f, 0f));
            Cyl("Engate_Quente", m.transform, new Vector3(-0.14f, 0.21f, -0.21f), new Vector3(0.035f, 0.03f, 0.035f), p.Red, false, Quaternion.Euler(90f, 0f, 0f));
            Cyl("Engate_Frio",   m.transform, new Vector3( 0.14f, 0.21f, -0.21f), new Vector3(0.035f, 0.03f, 0.035f), p.Blue, false, Quaternion.Euler(90f, 0f, 0f));
        }

        private static Material MakeBrushedInox(IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            // Baixo Metallic (0.22) evita reflexo escuro em galpão interno sem reflection probe baked — mantém aço inox prata brilhante!
            var mat = new Material(p.OfficeWall);
            mat.SetColor("_BaseColor", new Color(0.82f, 0.85f, 0.89f, 1f));
            mat.SetFloat("_Metallic", 0.22f);
            mat.SetFloat("_Smoothness", 0.48f);
            return mat;
        }

        private static Material MakeColoredMat(Material baseMat, Color col)
        {
            var mat = new Material(baseMat);
            mat.SetColor("_BaseColor", col);
            return mat;
        }

        private static void AddRoomLight(Transform parent, string name, Vector3 pos, Color col, float intensity, float range)
        {
            var lGo = new GameObject(name);
            lGo.transform.SetParent(parent);
            lGo.transform.position = pos;
            var pl = lGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = col;
            pl.intensity = intensity;
            pl.range = range;
            pl.shadows = LightShadows.None;
        }

        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider)
            => IndustrialFactoryDetailsBuilder.Box(name, parent, pos, scale, mat, collider);

        private static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider, Quaternion? rot = null)
            => IndustrialFactoryDetailsBuilder.Cyl(name, parent, pos, scale, mat, collider, rot);
    }
}
