using PraxisVirtual.Unity;
using UnityEditor;
using UnityEngine;
using UObject = UnityEngine.Object;

namespace PraxisVirtual.Editor
{
    /// <summary>
    /// EXTENSÃO OESTE DO COMPLEXO INDUSTRIAL + SUBESTAÇÃO EXTERNA NOS FUNDOS:
    /// 1) 2º ANDAR (Y = 3,05m): Extensão do Mezanino Administrativo conectada ao patamar do PCP com 3 salas envidraçadas completas:
    ///    - Financeiro & Contabilidade (Patrícia [E] + Analista)
    ///    - RH & Gestão de Pessoas (Camila [E] + Analista + Mesa de Entrevistas [E])
    ///    - Marketing & Comercial (Lucas [E] + Designer + Vitrine PV-400 + Lounge Sofá [E])
    /// 2) TÉRREO (EMBAIXO DO MEZANINO): Super Departamento de Manutenção Industrial expandido com 3 oficinas especializadas:
    ///    - Elétrica & Eletrônica (Bancada ESD, Osciloscópio, Fonte DC, Solda, Painel CLP/Inversor)
    ///    - Mecânica (Bancada c/ Morsa, Furadeira de Bancada, Prensa Hidráulica 20t, Carrinho [E], Quadro Sombra)
    ///    - Robótica & Automação (Braço Robótico 6-Eixos Arm.prefab em Bancada de Calibração, Teach Pendant, Bancada Pneumática)
    /// 3) ÁREA EXTERNA TRASEIRA (FUNDOS SUL DO GALPÃO 1): Subestação 380V (LOTO [E]) & Casa de Compressores NR-13 [E] com abrigo metálico!
    /// </summary>
    public static class WestWingMezzanineAndMaintenanceBuilder
    {
        private const string WpPref   = "Assets/WarehousePack/Prefabs/URP";
        private const string UwBgPref = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Background/Prefabs";
        private const string UfBgPref = "Assets/UnityFactorySceneHDRP/Scene_Factory/Background/Prefabs";
        private const string UfMovPref = "Assets/UnityFactorySceneHDRP/Scene_Factory/Movable/Prefabs";

        // =========================================================================
        // 1. EXTENSÃO DO MEZANINO ADMINISTRATIVO (2º ANDAR) + MANUTENÇÃO ESPECIALIZADA (TÉRREO)
        // =========================================================================
        public static void BuildWestWingExtension(Transform parent, JotaRadioClient jota,
            RuntimeAnimatorController acIdle, RuntimeAnimatorController acStand,
            IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var wing = new GameObject("Ala_Oeste_Mezanino_Adm_e_Manutencao_Especializada");
            wing.transform.SetParent(parent, false);

            // Alinhamento geométrico exato com o Mezanino PCP existente (Y_piso = 3,05m, X ∈ [-38,35 .. -30,70], Z ∈ [-2,40 .. +13,20])
            const float floorY = 3.05f;
            const float ceilY  = 5.75f;
            const float minX   = -38.35f;
            const float maxX   = -30.72f;
            const float corrX  = -36.10f; // Corredor Administrativo Oeste [-38.35 .. -36.10] | Salas Panorâmicas [-36.10 .. -30.72]
            const float minZ   = -2.40f;
            const float maxZ   = 13.20f;
            float spanX = maxX - minX;
            float spanZ = maxZ - minZ;
            float midX  = (minX + maxX) * 0.5f;
            float midZ  = (minZ + maxZ) * 0.5f;

            Material maintTex = LoadOrCreateAdmMat("Mat_Maint_Specs", "Assets/_Project/Textures/MezaninoAdm/Tex_Maint_Specs.jpg");
            Material aerialTex = LoadOrCreateAdmMat("Mat_Mez_FotoAerea", "Assets/_Project/Textures/MezaninoAdm/Tex_Mez_FotoAerea_Fabrica.jpg");
            Material[] valorTexs = new Material[5];
            for (int vi = 0; vi < 5; vi++)
                valorTexs[vi] = LoadOrCreateAdmMat($"Mat_Valor_SENAI_0{vi + 1}", $"Assets/_Project/Textures/MezaninoAdm/Tex_Valor_SENAI_0{vi + 1}.jpg");
            Material esdMat   = MakeLit(new Color(0.14f, 0.36f, 0.62f, 1f), 0.25f);
            Material sofaMat  = MakeLit(new Color(0.12f, 0.20f, 0.34f, 1f), 0.22f);
            Material whiteGypsum = MakeLit(new Color(0.92f, 0.94f, 0.96f, 1f), 0.20f);
            Material scopeGreen  = MakeEmissive(new Color(0.15f, 0.92f, 0.45f, 1f), 1.8f);

            // =========================================================================
            // A) ESTRUTURA METÁLICA DO MEZANINO ESTENDIDO + PONTE LIGADA AO PATAMAR DA ESCADA PCP!
            // =========================================================================
            // Laje estrutural principal do 2º andar (topo caminhável exato em Y = 3,05m!)
            Box("Laje_Mezanino_Adm_2Andar", wing.transform, new Vector3(midX, floorY - 0.08f, midZ), new Vector3(spanX + 0.12f, 0.16f, spanZ + 0.12f), p.OfficeFloor, true);
            Box("Viga_Face_Leste_Mez",      wing.transform, new Vector3(maxX + 0.04f, floorY - 0.12f, midZ), new Vector3(0.16f, 0.28f, spanZ + 0.20f), p.DarkFrame, false);
            Box("Teto_Mezanino_Adm",        wing.transform, new Vector3(midX, ceilY, midZ), new Vector3(spanX + 0.16f, 0.14f, spanZ + 0.16f), p.CeilingWhite, true);
            Box("Platibanda_Mez_Leste",     wing.transform, new Vector3(maxX + 0.04f, ceilY + 0.08f, midZ), new Vector3(0.16f, 0.22f, spanZ + 0.20f), p.DarkFrame, false);

            // Conexão superior entre os dois mezaninos (PCP + Ala Administrativa) agora é feita pelo
            // Hall_Patamar_Duplo_2Andar + Escada Larga (1,86m) em IndustrialFactoryDetailsBuilder.cs —
            // 100% livre de guarda-corpos bloqueando a passagem entre os dois mezaninos!

            // 4 Colunas metálicas H de sustentação na borda Leste (alinhadas às divisórias para não atrapalhar nenhuma oficina abaixo!)
            float[] colZs = { -2.30f, 2.80f, 8.00f, 13.10f };
            for (int c = 0; c < colZs.Length; c++)
            {
                Box($"Coluna_Mez_L_{c}", wing.transform, new Vector3(maxX - 0.06f, floorY * 0.5f, colZs[c]), new Vector3(0.22f, floorY, 0.22f), p.DarkFrame, true);
                Box($"Base_Am_Col_{c}",  wing.transform, new Vector3(maxX - 0.06f, 0.45f, colZs[c]), new Vector3(0.25f, 0.90f, 0.25f), p.Yellow, false);
            }

            // Fechamento Norte (encostado no vão da escada) e Sul (final do mezanino) do 2º Andar + Parede Oeste interna limpa em X=-37.90 (oculta 100% os perfis metálicos da estrutura!)
            const float westWallX = -37.90f;
            Box("Parede_Adm_Oeste", wing.transform, new Vector3(westWallX, floorY + 1.35f, midZ), new Vector3(0.14f, 2.70f, spanZ), whiteGypsum, true);
            Box("Parede_Adm_Sul",   wing.transform, new Vector3(midX, floorY + 1.35f, maxZ - 0.06f), new Vector3(spanX, 2.70f, 0.12f), whiteGypsum, true);
            // Parede Norte das salas (deixando o corredor Oeste [-37.83..-36.10] 100% ABERTO para entrar da escada!)
            Box("Parede_Adm_Norte_Sala1", wing.transform, new Vector3((corrX + maxX) * 0.5f, floorY + 1.35f, minZ + 0.06f), new Vector3(maxX - corrX, 2.70f, 0.12f), whiteGypsum, true);

            // GALERIA INSTITUCIONAL NA PAREDE OESTE DO MEZANINO 2º ANDAR (bem distribuída ao longo dos 15,6m!):
            // 5 Quadros emoldurados dos Valores Oficiais do SENAI + 1 Grande Quadro Central com Foto Aérea da Fábrica PRAXIS!
            float galleryX = westWallX + 0.10f;
            float[] valorZs = { -0.75f, 1.45f, 3.65f, 9.45f, 11.65f };
            for (int vi = 0; vi < valorZs.Length; vi++)
            {
                Box($"Quadro_Valor_Mold_0{vi + 1}", wing.transform, new Vector3(galleryX, floorY + 1.54f, valorZs[vi]), new Vector3(0.045f, 0.94f, 1.24f), p.DarkFrame, false);
                BuildQuad(wing.transform, $"Quadro_Valor_Arte_0{vi + 1}", new Vector3(galleryX + 0.026f, floorY + 1.54f, valorZs[vi]), -90f, 1.16f, 0.86f, valorTexs[vi]);
            }
            // Quadro Hero Central: Foto Aérea da Planta Industrial PRAXIS · SENAI (2,70m x 1,52m!)
            Box("Quadro_FotoAerea_Mold", wing.transform, new Vector3(galleryX, floorY + 1.54f, 6.55f), new Vector3(0.055f, 1.62f, 2.80f), p.DarkFrame, false);
            BuildQuad(wing.transform, "Quadro_FotoAerea_Fabrica", new Vector3(galleryX + 0.032f, floorY + 1.54f, 6.55f), -90f, 2.68f, 1.50f, aerialTex);

            // Fachada Panorâmica de Vidro Leste (X = maxX, olhando para todo o chão de fábrica!)
            Box("Mureta_Panoramica_L", wing.transform, new Vector3(maxX, floorY + 0.46f, midZ), new Vector3(0.12f, 0.92f, spanZ), whiteGypsum, true);
            Box("Vidro_Panoramico_L",  wing.transform, new Vector3(maxX, floorY + 1.78f, midZ), new Vector3(0.05f, 1.72f, spanZ - 0.10f), p.OfficeGlass, true);
            Box("Perfil_Pan_Sup_L",    wing.transform, new Vector3(maxX, floorY + 2.65f, midZ), new Vector3(0.10f, 0.08f, spanZ), p.DarkFrame, false);

            // Letreiros de Fachada do Mezanino (visíveis do chão de fábrica!)
            IndustrialFactoryDetailsBuilder.BuildWallSign(wing.transform, "Placa_Fachada_Ala_Adm_2Andar",
                new Vector3(maxX + 0.12f, ceilY + 0.25f, midZ), -90f,
                "ALA ADMINISTRATIVA 2º ANDAR  ·  FINANCEIRO & CONTABILIDADE   |   RH & PESSOAS   |   MARKETING",
                new Color(0.08f, 0.24f, 0.46f), 13.6f, 0.62f, p, 84);
            IndustrialFactoryDetailsBuilder.BuildWallSign(wing.transform, "Placa_Fachada_Manutencao_Terreo",
                new Vector3(maxX + 0.12f, floorY - 0.14f, midZ), -90f,
                "MANUTENÇÃO INDUSTRIAL  ·  ELÉTRICA & ELETRÔNICA   |   MECÂNICA   |   ROBÓTICA & AUTOMAÇÃO",
                new Color(0.76f, 0.24f, 0.06f), 13.6f, 0.54f, p, 82);

            // Iluminação LED interna suave (2º andar + térreo)
            float[] roomMidZs = { 0.20f, 5.40f, 10.60f };
            for (int r = 0; r < 3; r++)
            {
                // Luminárias LED no forro do 2º andar + corredor
                Box($"LED_Adm_Sala_{r + 1}", wing.transform, new Vector3(-33.4f, ceilY - 0.08f, roomMidZs[r]), new Vector3(2.4f, 0.03f, 0.55f), p.SkylightEmissive, false);
                Box($"LED_Adm_Corr_{r + 1}", wing.transform, new Vector3(-37.2f, ceilY - 0.08f, roomMidZs[r]), new Vector3(0.55f, 0.03f, 2.2f), p.SkylightEmissive, false);
                // Luminárias LED sob o mezanino iluminando as oficinas de Manutenção (na oficina 3 deslocada p/ Leste com folga total acima do robô!)
                float maintLedX = r == 2 ? -32.85f : -34.50f;
                float maintLedW = r == 2 ? 2.10f : 3.20f;
                Box($"LED_Maint_Bay_{r + 1}", wing.transform, new Vector3(maintLedX, floorY - 0.14f, roomMidZs[r]), new Vector3(maintLedW, 0.04f, 0.55f), p.SkylightEmissive, false);

                if (r != 1)
                {
                    var plTop = new GameObject($"Luz_Adm_2Andar_{r + 1}");
                    plTop.transform.SetParent(wing.transform, false);
                    plTop.transform.position = new Vector3(-34.5f, ceilY - 0.35f, roomMidZs[r]);
                    var lTop = plTop.AddComponent<Light>();
                    lTop.type = LightType.Point; lTop.color = new Color(0.98f, 0.98f, 1f); lTop.intensity = 10f; lTop.range = 13f; lTop.shadows = LightShadows.None;

                    var plBot = new GameObject($"Luz_Manut_Terreo_{r + 1}");
                    plBot.transform.SetParent(wing.transform, false);
                    plBot.transform.position = new Vector3(-34.5f, floorY - 0.35f, roomMidZs[r]);
                    var lBot = plBot.AddComponent<Light>();
                    lBot.type = LightType.Point; lBot.color = new Color(0.96f, 0.98f, 1f); lBot.intensity = 11f; lBot.range = 13f; lBot.shadows = LightShadows.None;
                }
            }

            // Divisórias de vidro entre as 3 salas (Z = 2.80 e Z = 8.00) + Parede de corredor com portais abertos amplos (1,45m)!
            BuildGlassRoomDivider(wing.transform, "Div_Fin_RH", new Vector3((corrX + maxX) * 0.5f, floorY, 2.80f), maxX - corrX, 0f, whiteGypsum, p);
            BuildGlassRoomDivider(wing.transform, "Div_RH_Mkt", new Vector3((corrX + maxX) * 0.5f, floorY, 8.00f), maxX - corrX, 0f, whiteGypsum, p);

            string[] roomTitles = { "FINANCEIRO &\nCONTABILIDADE", "RH & GESTÃO\nDE PESSOAS", "MARKETING &\nCOMERCIAL" };
            Color[] roomCols = { new Color(0.06f, 0.48f, 0.34f), new Color(0.08f, 0.42f, 0.68f), new Color(0.78f, 0.44f, 0.06f) };
            for (int r = 0; r < 3; r++)
            {
                float rMinZ = minZ + r * 5.20f;
                float rMaxZ = rMinZ + 5.20f;
                float doorZ = rMinZ + 2.60f;
                // Divisória do corredor em 2 trechos deixando portal central de 1,50m livre!
                BuildGlassRoomDivider(wing.transform, $"Corr_Div_{r}_N", new Vector3(corrX, floorY, (rMinZ + (doorZ - 0.75f)) * 0.5f), 1.85f, 90f, whiteGypsum, p);
                BuildGlassRoomDivider(wing.transform, $"Corr_Div_{r}_S", new Vector3(corrX, floorY, ((doorZ + 0.75f) + rMaxZ) * 0.5f), 1.85f, 90f, whiteGypsum, p);
                Box($"Portal_Topo_{r}", wing.transform, new Vector3(corrX, floorY + 2.40f, doorZ), new Vector3(0.14f, 0.56f, 1.56f), p.DarkFrame, false);
                IndustrialFactoryDetailsBuilder.BuildWallSign(wing.transform, $"Placa_Sala_Adm_{r + 1}",
                    new Vector3(corrX - 0.09f, floorY + 2.38f, doorZ), 90f, roomTitles[r], roomCols[r], 1.48f, 0.44f, p, 72);
            }

            // =========================================================================
            // B) MOBÍLIA & EQUIPE DAS 3 SALAS ADMINISTRATIVAS (2º ANDAR!)
            // =========================================================================
            // --- SALA 1: FINANCEIRO & CONTABILIDADE (Z = -2.40 .. +2.80) ---
            BuildOfficeDeskUnit(wing.transform, "Mesa_Fin_01", new Vector3(-32.80f, floorY, -0.95f), 180f, p, acIdle, true, new Color(0.16f, 0.24f, 0.36f), true);
            BuildOfficeDeskUnit(wing.transform, "Mesa_Fin_02", new Vector3(-32.80f, floorY,  1.25f),   0f, p, acIdle, false, new Color(0.20f, 0.32f, 0.44f), false, reserveChairForManager: true);
            // Armários reposicionados na divisória Sul da sala (Z = +2.44) para deixar o Painel ERP Financeiro 100% livre!
            Box("Armario_Contabil_1", wing.transform, new Vector3(-35.25f, floorY + 0.90f,  2.42f), new Vector3(0.95f, 1.80f, 0.46f), p.LockerSteel, true);
            Box("Armario_Contabil_2", wing.transform, new Vector3(-34.18f, floorY + 0.90f,  2.42f), new Vector3(0.95f, 1.80f, 0.46f), p.LockerSteel, true);
            Box("Impressora_Mesa",    wing.transform, new Vector3(-35.45f, floorY + 0.42f, -1.82f), new Vector3(0.68f, 0.84f, 0.56f), p.DarkFrame, true);
            Box("Impressora_Corpo",   wing.transform, new Vector3(-35.45f, floorY + 1.04f, -1.82f), new Vector3(0.54f, 0.42f, 0.46f), whiteGypsum, false);
            // Painel Dinâmico 4K Financeiro (atualiza ao vivo conforme OEE, refugo, SMED e paradas de máquina!)
            IndustrialFactoryDetailsBuilder.BuildCanvasIhmMonitor(wing.transform, "TV_Dinamica_Financeiro_ERP",
                new Vector3(-33.15f, floorY + 1.66f, -2.22f), 180f, 2.75f, 1.38f, null, "FINANCEIRO_ERP", p);

            var patricia = MvpFactorySceneGenerator.SpawnStyledWorker("NPC_Financeiro", wing.transform,
                new Vector3(-32.80f, floorY - 0.22f, 0.65f), Quaternion.Euler(0f, 0f, 0f),
                new Color(0.10f, 0.36f, 0.30f), new Color(0.92f, 0.94f, 0.96f), acIdle, false, false, true);
            ConfigureOfficeManagerNpc(patricia, "NPC_Financeiro", "Falar com Patrícia (Gerente Financeiro & Contabilidade)",
                "Patrícia (Gerente Financeiro e Contabilidade · Custos Industriais PV-400, Margem EBITDA e Orçamento)", jota,
                new Vector3(-32.80f, floorY - 0.22f, 0.65f), 0f,
                new Vector3(-33.90f, floorY, 0.50f), -85f);

            // --- SALA 2: RH & GESTÃO DE PESSOAS (Z = +2.80 .. +8.00) ---
            BuildOfficeDeskUnit(wing.transform, "Mesa_RH_01", new Vector3(-32.50f, floorY, 4.10f), 180f, p, acIdle, false, new Color(0.14f, 0.34f, 0.52f), true, reserveChairForManager: true);
            // Mesa de Entrevistas & Integração de Pessoas com 4 cadeiras sentáveis [E]!
            var rhTable = new GameObject("Mesa_Entrevistas_RH");
            rhTable.transform.SetParent(wing.transform, false);
            rhTable.transform.position = new Vector3(-33.40f, floorY, 6.45f);
            Box("Tampo", rhTable.transform, new Vector3(0f, 0.75f, 0f), new Vector3(1.85f, 0.05f, 1.05f), p.DeskWood, true);
            Box("Pe_E",  rhTable.transform, new Vector3(-0.78f, 0.37f, 0f), new Vector3(0.06f, 0.74f, 0.85f), p.DarkFrame, false);
            Box("Pe_D",  rhTable.transform, new Vector3( 0.78f, 0.37f, 0f), new Vector3(0.06f, 0.74f, 0.85f), p.DarkFrame, false);
            BuildSittableOfficeChair(rhTable.transform, "Cad_RH_1", new Vector3(-0.45f, 0f, -0.78f),   0f, p, "Cadeira Sala de RH");
            BuildSittableOfficeChair(rhTable.transform, "Cad_RH_2", new Vector3( 0.45f, 0f, -0.78f),   0f, p, "Cadeira Sala de RH");
            BuildSittableOfficeChair(rhTable.transform, "Cad_RH_3", new Vector3(-0.45f, 0f,  0.78f), 180f, p, "Cadeira Sala de RH");
            BuildSittableOfficeChair(rhTable.transform, "Cad_RH_4", new Vector3( 0.45f, 0f,  0.78f), 180f, p, "Cadeira Sala de RH");
            // Painel Dinâmico 4K RH & Competências (atualiza ao vivo com EPIs, Centro SENAI, 5S e Critérios MSEP!)
            IndustrialFactoryDetailsBuilder.BuildCanvasIhmMonitor(wing.transform, "TV_Dinamica_RH_Competencias",
                new Vector3(-33.40f, floorY + 1.66f, 2.98f), 180f, 2.65f, 1.32f, null, "RH_COMPETENCIAS", p);

            var camila = MvpFactorySceneGenerator.SpawnStyledWorker("NPC_RH", wing.transform,
                new Vector3(-32.50f, floorY - 0.22f, 4.70f), Quaternion.Euler(0f, 180f, 0f),
                new Color(0.16f, 0.42f, 0.68f), new Color(0.92f, 0.94f, 0.96f), acIdle, false, false, true);
            ConfigureOfficeManagerNpc(camila, "NPC_RH", "Falar com Camila (Coordenadora de RH & Gestão de Pessoas)",
                "Camila (Coordenadora de Recursos Humanos · Treinamento SENAI, Matriz de Competências, NR-01 e Clima)", jota,
                new Vector3(-32.50f, floorY - 0.22f, 4.70f), 180f,
                new Vector3(-33.75f, floorY, 4.75f), -80f);

            // --- SALA 3: MARKETING & COMERCIAL (Z = +8.00 .. +13.20) ---
            BuildOfficeDeskUnit(wing.transform, "Mesa_Mkt_Estudio", new Vector3(-32.45f, floorY, 9.45f), 180f, p, acIdle, false, new Color(0.42f, 0.24f, 0.14f), false, reserveChairForManager: true);
            // Painel Dinâmico 4K Marketing & Comercial PV-400 (OTIF, Lotes produzidos, Lead Time e Status Comercial ao vivo!)
            IndustrialFactoryDetailsBuilder.BuildCanvasIhmMonitor(wing.transform, "TV_Dinamica_Marketing_PV400",
                new Vector3(-33.40f, floorY + 1.66f, maxZ - 0.18f), 0f, 2.80f, 1.42f, null, "MARKETING_PV400", p);

            // Pedestal Vitrine iluminada exibindo o Atuador PV-400!
            Box("Vitrine_PV400_Base",   wing.transform, new Vector3(-31.65f, floorY + 0.50f, 11.75f), new Vector3(0.75f, 1.00f, 0.75f), p.DarkFrame, true);
            Box("Vitrine_PV400_Cupula", wing.transform, new Vector3(-31.65f, floorY + 1.32f, 11.75f), new Vector3(0.70f, 0.64f, 0.70f), p.AcrylicClear, false);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfMovPref}/Product.prefab", "Prototipo_PV400_Marketing",
                wing.transform, new Vector3(-31.65f, floorY + 1.02f, 11.75f), 35f, 0.45f, false);

            // Sofá moderno sentável [E] na Sala de Marketing
            var sofa = new GameObject("Sofa_Lounge_Marketing");
            sofa.transform.SetParent(wing.transform, false);
            sofa.transform.position = new Vector3(-34.45f, floorY, 11.65f);
            Box("Assento", sofa.transform, new Vector3(0f, 0.42f, 0f),     new Vector3(1.80f, 0.18f, 0.72f), sofaMat, true);
            Box("Encosto", sofa.transform, new Vector3(0f, 0.78f, 0.30f),  new Vector3(1.80f, 0.56f, 0.14f), sofaMat, false);
            Box("Braco_E", sofa.transform, new Vector3(-0.84f, 0.60f, 0f), new Vector3(0.14f, 0.36f, 0.72f), sofaMat, false);
            Box("Braco_D", sofa.transform, new Vector3( 0.84f, 0.60f, 0f), new Vector3(0.14f, 0.36f, 0.72f), sofaMat, false);
            var sfSeat = sofa.AddComponent<SittableSeat>();
            sfSeat.seatLabel = "Sentar no Lounge Marketing";
            sfSeat.seatLocalOffset = new Vector3(0f, -0.22f, -0.05f);
            sfSeat.standLocalOffset = new Vector3(0f, 0.08f, -0.92f);
            sfSeat.seatFacingLocalYaw = 180f;
            var sfInt = sofa.AddComponent<MvpInteractable>();
            sfInt.kind = InteractableKind.SitSeat;
            sfInt.itemId = "Sofa_Marketing_2Andar";
            sfInt.displayLabel = "Sentar no Sofá · Sala de Marketing [E]";
            sfInt.interactRadius = 2.2f;
            sfInt.sittableSeat = sfSeat;

            var lucas = MvpFactorySceneGenerator.SpawnStyledWorker("NPC_Marketing", wing.transform,
                new Vector3(-32.45f, floorY - 0.22f, 10.05f), Quaternion.Euler(0f, 180f, 0f),
                new Color(0.66f, 0.36f, 0.10f), new Color(0.92f, 0.94f, 0.96f), acIdle, false, false, false);
            ConfigureOfficeManagerNpc(lucas, "NPC_Marketing", "Falar com Lucas (Gerente de Marketing & Comercial)",
                "Lucas (Gerente de Marketing e Comercial · Posicionamento PV-400, NPS Clientes, OTIF e Marca PRAXIS)", jota,
                new Vector3(-32.45f, floorY - 0.22f, 10.05f), 180f,
                new Vector3(-33.75f, floorY, 10.10f), -65f);

            // =========================================================================
            // C) TÉRREO (EMBAIXO DO MEZANINO): SUPER MANUTENÇÃO INDUSTRIAL (ELÉTRICA/ELETRÔNICA · MECÂNICA · ROBÓTICA)!
            // =========================================================================
            Box("Piso_Manut_Especializada", wing.transform, new Vector3(midX, 0.012f, midZ), new Vector3(spanX - 0.15f, 0.014f, spanZ - 0.15f), p.OfficeFloor, false);
            Box("Faixa_Manut_Leste",        wing.transform, new Vector3(maxX - 0.05f, 0.018f, midZ), new Vector3(0.10f, 0.01f, spanZ), p.Yellow, false);
            Box("Faixa_Manut_Div1",         wing.transform, new Vector3(midX, 0.018f, 2.80f), new Vector3(spanX - 0.2f, 0.01f, 0.10f), p.Yellow, false);
            Box("Faixa_Manut_Div2",         wing.transform, new Vector3(midX, 0.018f, 8.00f), new Vector3(spanX - 0.2f, 0.01f, 0.10f), p.Yellow, false);

            // --- OFICINA 1: MANUTENÇÃO ELÉTRICA & ELETRÔNICA (Z = -2.20 .. +2.80) ---
            var elec = new GameObject("Oficina_Manutencao_Eletrica_Eletronica");
            elec.transform.SetParent(wing.transform, false);
            elec.transform.position = new Vector3(-35.20f, 0f, 0.30f);

            // Bancada Anti-Estática ESD azul + Osciloscópio Digital + Fonte DC 24V + Estação de Solda + Multímetro!
            Box("Bancada_ESD_Tampo", elec.transform, new Vector3(-1.40f, 0.86f, 0f), new Vector3(0.95f, 0.06f, 2.80f), esdMat, true);
            Box("Bancada_ESD_Pe_N",  elec.transform, new Vector3(-1.40f, 0.43f, -1.28f), new Vector3(0.85f, 0.84f, 0.08f), p.DarkFrame, false);
            Box("Bancada_ESD_Pe_S",  elec.transform, new Vector3(-1.40f, 0.43f,  1.28f), new Vector3(0.85f, 0.84f, 0.08f), p.DarkFrame, false);
            Box("Prat_ESD_Sup",      elec.transform, new Vector3(-1.68f, 1.38f, 0f), new Vector3(0.36f, 0.04f, 2.74f), p.DarkFrame, false);
            // Osciloscópio com tela verde brilhante!
            Box("Osciloscopio_Cx",   elec.transform, new Vector3(-1.56f, 1.06f, -0.75f), new Vector3(0.32f, 0.34f, 0.48f), p.MonitorDark, false);
            Box("Osciloscopio_Tela", elec.transform, new Vector3(-1.39f, 1.08f, -0.75f), new Vector3(0.02f, 0.22f, 0.32f), scopeGreen, false);
            // Fonte DC 0-30V + Estação de Solda SMD + Multímetro Amarelo!
            Box("Fonte_DC_24V",      elec.transform, new Vector3(-1.56f, 1.02f,  0.00f), new Vector3(0.30f, 0.24f, 0.36f), p.Steel, false);
            Box("Fonte_DC_LED",      elec.transform, new Vector3(-1.40f, 1.06f,  0.00f), new Vector3(0.02f, 0.08f, 0.20f), p.Red, false);
            Box("Estacao_Solda",     elec.transform, new Vector3(-1.52f, 0.98f,  0.72f), new Vector3(0.24f, 0.16f, 0.26f), p.Blue, false);
            Box("Multimetro_Am",     elec.transform, new Vector3(-1.22f, 0.91f,  0.35f), new Vector3(0.14f, 0.04f, 0.22f), p.Yellow, false);

            // Painel Didático de Testes CLP & Inversor de Frequência (Controller_1 real!) + Quadro Esquemático
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Painel_Teste_CLP_Inversor",
                elec.transform, new Vector3(-2.15f, 0f, -1.95f), 90f, 1.50f, true);

            // ELETROCALHA AÉREA NR-10 REALISTA (Ponto 5S Seiketsu + NR-10 — cabos separados por cor + descidas em eletroduto!)
            BuildOverheadCableTrayNr10(elec.transform, p);

            Box("Quadro_Elet_Mold", elec.transform, new Vector3(-2.60f, 1.85f, 0.30f), new Vector3(0.06f, 1.25f, 2.20f), p.MonitorDark, false);
            BuildQuad(elec.transform, "Quadro_Elet_Tela", new Vector3(-2.55f, 1.85f, 0.30f), -90f, 2.08f, 1.15f, maintTex);
            IndustrialFactoryDetailsBuilder.BuildWallSign(elec.transform, "Placa_Manut_Eletrica",
                new Vector3(-2.60f, 2.66f, 0.30f), -90f, "MANUTENÇÃO ELÉTRICA & ELETRÔNICA · ESD · CLP · INVERSORES",
                new Color(0.08f, 0.36f, 0.68f), 3.30f, 0.36f, p, 72);

            MvpFactorySceneGenerator.SpawnStyledWorker("Tecnico_Eletrica_Diego", elec.transform,
                new Vector3(-0.35f, 0f, 0.25f), Quaternion.Euler(0f, -90f, 0f),
                new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.78f, 0.12f), acIdle, false, true, false);

            // --- OFICINA 2: MANUTENÇÃO MECÂNICA (Z = +2.80 .. +8.00) ---
            var mech = new GameObject("Oficina_Manutencao_Mecanica");
            mech.transform.SetParent(wing.transform, false);
            mech.transform.position = new Vector3(-35.20f, 0f, 5.40f);

            // Bancada Pesada de Mecânica + Morsa Vermelha + Furadeira de Bancada + Prensa Hidráulica 20t!
            Box("Bancada_Mec_Tampo", mech.transform, new Vector3(-1.45f, 0.88f, -0.35f), new Vector3(1.00f, 0.08f, 2.70f), p.DeskWood, true);
            Box("Bancada_Mec_Base",  mech.transform, new Vector3(-1.45f, 0.43f, -0.35f), new Vector3(0.90f, 0.84f, 2.55f), p.DarkFrame, true);
            // Morsa de bancada vermelha realista
            Box("Morsa_Base", mech.transform, new Vector3(-1.08f, 0.98f, -1.15f), new Vector3(0.28f, 0.14f, 0.22f), p.Red, false);
            Box("Morsa_Mord", mech.transform, new Vector3(-1.02f, 1.08f, -1.15f), new Vector3(0.18f, 0.12f, 0.20f), p.Steel, false);
            // Furadeira de Coluna na bancada
            Box("Furad_Base",   mech.transform, new Vector3(-1.48f, 0.96f,  0.55f), new Vector3(0.32f, 0.08f, 0.42f), p.DarkFrame, false);
            Cyl("Furad_Coluna", mech.transform, new Vector3(-1.58f, 1.38f,  0.55f), new Vector3(0.08f, 0.44f, 0.08f), p.Steel, false);
            Box("Furad_Cabec",  mech.transform, new Vector3(-1.42f, 1.72f,  0.55f), new Vector3(0.46f, 0.24f, 0.26f), p.Blue, false);
            Cyl("Furad_Mandr",  mech.transform, new Vector3(-1.26f, 1.48f,  0.55f), new Vector3(0.05f, 0.14f, 0.05f), p.Steel, false);

            // Prensa Hidráulica Vermelha 20 Toneladas ao lado da bancada!
            Box("Prensa_Col_N",  mech.transform, new Vector3(-1.85f, 1.05f, 1.55f), new Vector3(0.14f, 2.10f, 0.14f), p.Red, true);
            Box("Prensa_Col_S",  mech.transform, new Vector3(-1.85f, 1.05f, 2.35f), new Vector3(0.14f, 2.10f, 0.14f), p.Red, true);
            Box("Prensa_Topo",   mech.transform, new Vector3(-1.85f, 2.08f, 1.95f), new Vector3(0.22f, 0.18f, 0.96f), p.Red, false);
            Box("Prensa_Mesa",   mech.transform, new Vector3(-1.85f, 0.92f, 1.95f), new Vector3(0.28f, 0.12f, 0.88f), p.DarkFrame, false);
            Cyl("Prensa_Pistao", mech.transform, new Vector3(-1.85f, 1.62f, 1.95f), new Vector3(0.14f, 0.36f, 0.14f), p.Steel, false);

            // Estante de Rolamentos/Engrenagens + Carrinho Plataforma de Ferramentas (Interativo [E]!)
            var shMec = SpawnCleanPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", "Estante_Pecas_Mecanica",
                mech.transform, new Vector3(1.65f, 0f, 1.85f), Quaternion.Euler(0f, 180f, 0f));
            IndustrialComplexBuilder.PopulateBoltlessShelfClean(shMec, 44);
            SpawnCleanPrefab($"{UwBgPref}/Trolley.prefab", "Carrinho_Ferramentas_Mecanica",
                mech.transform, new Vector3(1.45f, 0f, -1.25f), Quaternion.Euler(0f, 90f, 0f));

            IndustrialFactoryDetailsBuilder.BuildWallSign(mech.transform, "Placa_Manut_Mecanica",
                new Vector3(-2.60f, 2.66f, 0f), -90f, "MANUTENÇÃO MECÂNICA · PRENSA 20t · USINAGEM & LUBRIFICAÇÃO",
                new Color(0.76f, 0.24f, 0.06f), 3.60f, 0.38f, p, 72);

            // QUADRO SOMBRA 5S REALISTA DE FERRAMENTAS (Ponto 5S Seiton — silhuetas escuras + 10 ferramentas 3D organizadas!)
            BuildShadowToolBoard5S(mech.transform, new Vector3(-2.57f, 1.72f, -0.35f), p);

            MvpFactorySceneGenerator.SpawnStyledWorker("Tecnico_Mecanica_Paulo", mech.transform,
                new Vector3(-0.30f, 0f, -0.35f), Quaternion.Euler(0f, -90f, 0f),
                new Color(0.30f, 0.34f, 0.40f), new Color(0.92f, 0.20f, 0.16f), acIdle, false, true, false);

            // --- OFICINA 3: MANUTENÇÃO DE ROBÓTICA & AUTOMAÇÃO (Z = +8.00 .. +13.00) ---
            var rob = new GameObject("Oficina_Manutencao_Robotica_Automacao");
            rob.transform.SetParent(wing.transform, false);
            rob.transform.position = new Vector3(-35.20f, 0f, 10.50f);

            // Pedestal baixo de Calibração + Braço Robótico 6-Eixos REAL (Arm.prefab) dimensionado com > 0,90m de folga até o teto e LED do mezanino!
            Box("Pedestal_Calib_Robo", rob.transform, new Vector3(-0.65f, 0.16f, 0.40f), new Vector3(1.15f, 0.32f, 1.15f), p.DarkFrame, true);
            Box("Faixa_Ped_Robo",      rob.transform, new Vector3(-0.65f, 0.325f, 0.40f), new Vector3(1.18f, 0.04f, 1.18f), p.Yellow, false);
            var maintArm = IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfMovPref}/Arm.prefab", "Robo_Calibracao_Manutencao",
                rob.transform, new Vector3(-0.65f, 0.34f, 0.40f), 90f, 1.38f, true);
            if (maintArm != null)
            {
                var rm = maintArm.AddComponent<RoboticArmMotion>();
                rm.cycleSpeed = 0.65f;
                rm.ikRadius = new Vector3(0.24f, 0.10f, 0.24f);
                rm.baseTurret = maintArm.transform;
            }
            // Bancada Teach Pendant + Servo-Drives + Bancada Pneumática FRL!
            Box("Mesa_TeachPendant",  rob.transform, new Vector3(-1.80f, 0.46f, -1.65f), new Vector3(1.10f, 0.92f, 1.45f), p.DarkFrame, true);
            Box("Mon_Servo_Mold",     rob.transform, new Vector3(-2.00f, 1.24f, -1.65f), new Vector3(0.05f, 0.56f, 0.96f), p.MonitorDark, false);
            BuildQuad(rob.transform, "Mon_Servo_Tela", new Vector3(-1.96f, 1.24f, -1.65f), -90f, 0.88f, 0.48f, maintTex);
            Box("Teach_Pendant_Box",  rob.transform, new Vector3(-1.55f, 0.98f, -1.55f), new Vector3(0.28f, 0.06f, 0.20f), p.Yellow, false);
            IndustrialFactoryDetailsBuilder.BuildSafetyFencePublic(rob.transform, "Grade_Robo_Manut_S", new Vector3(-0.65f, 0f, 2.25f), 2.80f, 0f, p);

            IndustrialFactoryDetailsBuilder.BuildWallSign(rob.transform, "Placa_Manut_Robotica",
                new Vector3(-2.60f, 2.66f, 0f), -90f, "MANUTENÇÃO DE ROBÓTICA · CALIBRAÇÃO TCP · SERVO-DRIVES (J1–J6)",
                new Color(0.06f, 0.46f, 0.58f), 3.70f, 0.38f, p, 72);
            MvpFactorySceneGenerator.SpawnStyledWorker("Engenheira_Robotica_Beatriz", rob.transform,
                new Vector3(0.95f, 0f, -1.35f), Quaternion.Euler(0f, -130f, 0f),
                new Color(0.14f, 0.36f, 0.68f), new Color(0.92f, 0.20f, 0.16f), acIdle, false, true, true);
        }

        // =========================================================================
        // 2. SUBESTAÇÃO EXTERNA 380V (LOTO) & CASA DE COMPRESSORES NR-13 (FUNDOS SUL DO GALPÃO 1!)
        // =========================================================================
        public static void BuildExteriorRearSubstationAndCompressors(Transform parent, float southWallZ,
            IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var sub = new GameObject("Subestacao_Externa_380V_LOTO_e_Compressores_Fundos");
            sub.transform.SetParent(parent, false);
            // Localizada nos fundos Sul do Galpão 1 (X ∈ [-27.0 .. -11.0], Z ∈ [southWallZ + 0.55 .. southWallZ + 5.65])!
            float cx = -19.0f;
            float cz = southWallZ + 3.10f;
            sub.transform.position = new Vector3(cx, 0f, cz);

            Material concPad = MakeLit(new Color(0.70f, 0.72f, 0.75f, 1f), 0.18f);
            Material roofMat = MakeLit(new Color(0.32f, 0.35f, 0.39f, 1f), 0.28f);

            // Base elevada de concreto técnico + bordas amarelas NR-10/NR-13
            Box("Base_Concreto_Subestacao", sub.transform, new Vector3(0f, 0.04f, 0f), new Vector3(16.2f, 0.08f, 5.10f), concPad, true);
            Box("Borda_Sub_S", sub.transform, new Vector3(0f, 0.085f,  2.52f), new Vector3(16.2f, 0.02f, 0.12f), p.Yellow, false);
            Box("Borda_Sub_O", sub.transform, new Vector3(-8.04f, 0.085f, 0f), new Vector3(0.12f, 0.02f, 5.10f), p.Yellow, false);
            Box("Borda_Sub_L", sub.transform, new Vector3( 8.04f, 0.085f, 0f), new Vector3(0.12f, 0.02f, 5.10f), p.Yellow, false);

            // Abrigo metálico coberto (pórtico 4 colunas + cobertura inclinada contra chuva protegendo painéis 380V e compressores!)
            float[] px = { -7.6f, -2.5f, 2.5f, 7.6f };
            for (int i = 0; i < px.Length; i++)
            {
                Box($"Pilar_Sub_N_{i}", sub.transform, new Vector3(px[i], 1.85f, -2.15f), new Vector3(0.18f, 3.65f, 0.18f), p.DarkFrame, true);
                Box($"Pilar_Sub_S_{i}", sub.transform, new Vector3(px[i], 1.75f,  2.15f), new Vector3(0.18f, 3.45f, 0.18f), p.DarkFrame, true);
            }
            var roof = Box("Cobertura_Abrigo_Sub", sub.transform, new Vector3(0f, 3.62f, 0f), new Vector3(16.4f, 0.16f, 5.40f), roofMat, false);
            roof.transform.localRotation = Quaternion.Euler(2.5f, 0f, 0f);

            // Letreiro Principal chumbado na cobertura do abrigo (ZERO flutuação!)
            IndustrialFactoryDetailsBuilder.BuildWallSign(sub.transform, "Placa_Subestacao_Externa_Fundos",
                new Vector3(0f, 3.92f, 2.66f), 180f,
                "SUBESTAÇÃO EXTERNA 380V (LOTO NR-10)  &  CASA DE COMPRESSORES NR-13",
                new Color(0.08f, 0.14f, 0.22f), 10.6f, 0.62f, p, 86);

            // --- LADO OESTE (X local -7.2 .. +0.2): PAINÉIS 380V (LOTO [E]) + TRANSFORMADOR ALETADO! ---
            Box("Tapete_Isolante_NR10_Ext", sub.transform, new Vector3(-4.5f, 0.09f, 0.55f), new Vector3(5.6f, 0.02f, 1.8f), p.DarkFrame, false);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Quadro_Geral_380V_A",
                sub.transform, new Vector3(-6.2f, 0.08f, -1.25f), 0f, 1.65f, true);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Quadro_Geral_380V_B",
                sub.transform, new Vector3(-4.5f, 0.08f, -1.25f), 0f, 1.65f, true);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Quadro_Automacao_NR12",
                sub.transform, new Vector3(-2.8f, 0.08f, -1.25f), 0f, 1.65f, true);
            SpawnCleanPrefab($"{WpPref}/BlankAFrameSign.prefab", "Cavalete_NR10_LOTO_Ext",
                sub.transform, new Vector3(-6.9f, 0.08f, 1.15f), Quaternion.identity);

            // Transformador 13,8kV / 380V Aletado
            var tr = new GameObject("Transformador_380V_Aletado_Ext");
            tr.transform.SetParent(sub.transform, false);
            tr.transform.localPosition = new Vector3(-0.6f, 0.08f, -0.75f);
            Box("Trafo_Tanque", tr.transform, new Vector3(0f, 0.92f, 0f), new Vector3(1.65f, 1.76f, 1.45f), p.MachineBlue, true);
            for (int f = -3; f <= 3; f++)
                Box($"Trafo_Aleta_{f}", tr.transform, new Vector3(f * 0.21f, 0.94f, 0.78f), new Vector3(0.06f, 1.40f, 0.16f), p.Blue, false);
            for (int iso = -1; iso <= 1; iso++)
                Cyl($"Trafo_Isolador_{iso}", tr.transform, new Vector3(iso * 0.42f, 2.02f, 0f), new Vector3(0.13f, 0.24f, 0.13f), p.OfficeWall, false);

            IndustrialFactoryDetailsBuilder.BuildWallSign(sub.transform, "Placa_NR10_Subestacao_Ext",
                new Vector3(-4.5f, 2.75f, -2.02f), 180f,
                "PERIGO · ALTA TENSÃO 380V · LOTO (NR-10)\nEPI OBRIGATÓRIO: LUVAS ISOLANTES CLASSE 0 (CA 28910)",
                new Color(0.86f, 0.50f, 0.04f), 3.60f, 0.70f, p, 84);

            // Estação Interativa Oficial B5_LOTO (preserva 100% os 4 passos NR-10/NR-12 e .simlab v3!)
            var stB5Loto = new GameObject("Estacao_B5_LOTO_380V");
            stB5Loto.transform.SetParent(sub.transform, false);
            stB5Loto.transform.localPosition = new Vector3(-4.5f, 0.08f, 0.55f);
            var lotoAlert = Box("Sinalizador_Energizado_380V", stB5Loto.transform, new Vector3(0f, 2.45f, -1.25f), new Vector3(0.32f, 0.32f, 0.32f), p.Red, false);
            var lotoSafe  = Box("Sinalizador_LOTO_EnergiaZero", stB5Loto.transform, new Vector3(0f, 2.45f, -1.25f), new Vector3(0.32f, 0.32f, 0.32f), p.Green, false);
            lotoSafe.SetActive(false);

            var intLoto = stB5Loto.AddComponent<MvpInteractable>();
            intLoto.kind = InteractableKind.B5Loto;
            intLoto.itemId = "B5_LOTO";
            intLoto.displayLabel = "Subestação Externa 380V · Bloqueio LOTO (4 Passos NR-10/12) [E]";
            intLoto.interactRadius = 3.6f;
            intLoto.problemVisual = lotoAlert;
            intLoto.fixedVisual = lotoSafe;
            stB5Loto.AddComponent<DiegeticStationMarker>().ringRadius = 1.15f;

            // --- LADO LESTE (X local +1.5 .. +7.2): CASA DE COMPRESSORES NR-13 + 2 VASOS DE PRESSÃO! ---
            var compUnit = IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Line_09.prefab", "Unidade_Ar_Comprimido_NR13_Real",
                sub.transform, new Vector3(2.8f, 0.08f, -0.55f), 0f, 2.4f, true);
            if (compUnit == null)
                compUnit = IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Unidade_Ar_Comprimido_NR13_Real",
                    sub.transform, new Vector3(2.8f, 0.08f, -0.55f), 0f, 1.8f, true);
            if (compUnit != null)
            {
                var compInt = compUnit.AddComponent<MvpInteractable>();
                compInt.kind = InteractableKind.MachineInspectCompressor;
                compInt.itemId = "Maquina_Compressor_NR13";
                compInt.displayLabel = "Casa de Compressores (NR-13) · Inspecionar Pressão / Temp [E]";
                compInt.interactRadius = 3.5f;
            }
            Vector2[] tankNr13Prof =
            {
                new Vector2(0.32f, 0.20f), new Vector2(0.42f, 0.34f), new Vector2(0.44f, 0.48f),
                new Vector2(0.44f, 1.88f), new Vector2(0.40f, 2.04f), new Vector2(0.24f, 2.16f), new Vector2(0.001f, 2.20f)
            };
            for (int v = 0; v < 2; v++)
            {
                float vx = 5.25f + v * 1.25f;
                var tankGo = new GameObject($"Vaso_Pressao_NR13_Ext_{v + 1}");
                tankGo.transform.SetParent(sub.transform, false);
                tankGo.transform.localPosition = new Vector3(vx, 0.08f, -0.65f);
                tankGo.AddComponent<MeshFilter>().sharedMesh = SmoothEpiMeshBuilder.BuildLatheMesh($"Nr13ExtTank_{v}", tankNr13Prof, 24);
                tankGo.AddComponent<MeshRenderer>().sharedMaterial = p.MachineBlue;
                Cyl($"Vaso_Pe_Ext_{v + 1}",   sub.transform, new Vector3(vx, 0.20f, -0.65f), new Vector3(0.54f, 0.12f, 0.54f), p.DarkFrame, true);
                Cyl($"Vaso_Tubo_Ext_{v + 1}", sub.transform, new Vector3(vx, 2.55f, -0.65f), new Vector3(0.07f, 0.34f, 0.07f), p.PipeBlue, false);
            }
            Cyl("Coletor_Ar_NR13_Ext", sub.transform, new Vector3(5.88f, 2.86f, -0.65f), new Vector3(0.08f, 0.85f, 0.08f), p.PipeBlue, false, Quaternion.Euler(0f, 0f, 90f));
            // Tubulação azul principal entrando na parede Sul do Galpão 1!
            Cyl("Duto_Ar_Entrada_Fabrica", sub.transform, new Vector3(5.88f, 2.86f, -1.85f), new Vector3(0.08f, 1.25f, 0.08f), p.PipeBlue, false, Quaternion.Euler(90f, 0f, 0f));

            // Gradil amarelo de proteção nos lados Oeste, Leste e Sul-Leste (deixando acesso amplo aberto na frente dos painéis LOTO e Compressores!)
            IndustrialFactoryDetailsBuilder.BuildSafetyFencePublic(sub.transform, "Grade_SubExt_O",  new Vector3(-7.95f, 0.08f, 0f), 4.9f, 90f, p);
            IndustrialFactoryDetailsBuilder.BuildSafetyFencePublic(sub.transform, "Grade_SubExt_L",  new Vector3( 7.95f, 0.08f, 0f), 4.9f, 90f, p);
            IndustrialFactoryDetailsBuilder.BuildSafetyFencePublic(sub.transform, "Grade_SubExt_SL", new Vector3( 4.60f, 0.08f, 2.45f), 6.6f, 0f, p);
        }

        // =========================================================================
        // HELPERS PRIVADOS
        // =========================================================================
        private static void BuildGlassRoomDivider(Transform parent, string name, Vector3 pos, float width, float rotY,
            Material wallMat, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Box("Base",  g.transform, new Vector3(0f, 0.48f, 0f), new Vector3(width, 0.96f, 0.09f), wallMat, true);
            Box("Vidro", g.transform, new Vector3(0f, 1.80f, 0f), new Vector3(width, 1.68f, 0.04f), p.OfficeGlass, true);
            Box("Topo",  g.transform, new Vector3(0f, 2.66f, 0f), new Vector3(width, 0.07f, 0.10f), p.DarkFrame, false);
        }

        private static void BuildOfficeDeskUnit(Transform parent, string name, Vector3 pos, float rotY,
            IndustrialFactoryDetailsBuilder.DetailPalette p, RuntimeAnimatorController acIdle,
            bool withSeatedAnalyst, Color shirtCol, bool isFemale, bool reserveChairForManager = false)
        {
            var d = new GameObject(name);
            d.transform.SetParent(parent, false);
            d.transform.localPosition = pos;
            d.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            Box("Tampo",   d.transform, new Vector3(0f, 0.75f, 0f),    new Vector3(1.65f, 0.05f, 0.78f), p.DeskWood, true);
            Box("Pe_E",    d.transform, new Vector3(-0.76f, 0.37f, 0f),new Vector3(0.06f, 0.74f, 0.72f), p.DarkFrame, false);
            Box("Pe_D",    d.transform, new Vector3( 0.76f, 0.37f, 0f),new Vector3(0.06f, 0.74f, 0.72f), p.DarkFrame, false);
            // Monitores duplos executivos
            for (int m = -1; m <= 1; m += 2)
            {
                float mx = m * 0.30f;
                Box($"Mon_Base_{m}", d.transform, new Vector3(mx, 0.79f, 0.16f), new Vector3(0.16f, 0.025f, 0.14f), p.DarkFrame, false);
                Box($"Mon_Tela_{m}", d.transform, new Vector3(mx, 1.04f, 0.16f), new Vector3(0.54f, 0.32f, 0.03f), p.MonitorDark, false);
                Box($"Mon_Glow_{m}", d.transform, new Vector3(mx, 1.04f, 0.14f), new Vector3(0.48f, 0.26f, 0.01f), p.ScreenGlow, false);
            }
            Box("Teclado", d.transform, new Vector3(0f, 0.79f, -0.14f), new Vector3(0.42f, 0.02f, 0.14f), p.MonitorDark, false);

            // Cadeira giratória sólida (com Analista sentado, reservada para o Gerente que se levanta ao aproximar, ou sentável [E] se vaga!)
            if (withSeatedAnalyst || reserveChairForManager)
            {
                Box("Cad_Assento", d.transform, new Vector3(0f, 0.44f, -0.62f), new Vector3(0.48f, 0.07f, 0.46f), p.MonitorDark, true);
                Box("Cad_Encosto", d.transform, new Vector3(0f, 0.80f, -0.84f), new Vector3(0.46f, 0.60f, 0.06f), p.Blue, false);
                Cyl("Cad_Pistao",  d.transform, new Vector3(0f, 0.22f, -0.62f), new Vector3(0.06f, 0.22f, 0.06f), p.Steel, false);
                if (withSeatedAnalyst)
                {
                    var worker = MvpFactorySceneGenerator.SpawnStyledWorker($"Analista_{name}", d.transform,
                        new Vector3(0f, -0.22f, -0.60f), Quaternion.identity, shirtCol, new Color(0.92f, 0.94f, 0.96f), acIdle, false, false, isFemale);
                    if (worker != null)
                    {
                        foreach (var rr in worker.GetComponentsInChildren<Renderer>(true))
                            if (rr.name.ToLowerInvariant().Contains("helmet") || rr.name.ToLowerInvariant().Contains("helnet"))
                                rr.enabled = false;
                        worker.AddComponent<SeatedNpcPose>();
                    }
                }
            }
            else
            {
                BuildSittableOfficeChair(d.transform, $"Cad_{name}", new Vector3(0f, 0f, -0.62f), 0f, p, "Cadeira Estação Administrativa");
            }
        }

        private static void BuildSittableOfficeChair(Transform parent, string name, Vector3 pos, float rotY,
            IndustrialFactoryDetailsBuilder.DetailPalette p, string label)
        {
            var ch = new GameObject(name);
            ch.transform.SetParent(parent, false);
            ch.transform.localPosition = pos;
            ch.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Box("Assento", ch.transform, new Vector3(0f, 0.44f, 0f),     new Vector3(0.46f, 0.07f, 0.46f), p.MonitorDark, true);
            Box("Encosto", ch.transform, new Vector3(0f, 0.78f, -0.22f), new Vector3(0.44f, 0.56f, 0.06f), p.Blue, false);
            Cyl("Pistao",  ch.transform, new Vector3(0f, 0.22f, 0f),     new Vector3(0.06f, 0.22f, 0.06f), p.Steel, false);
            Cyl("Base",    ch.transform, new Vector3(0f, 0.04f, 0f),     new Vector3(0.50f, 0.03f, 0.50f), p.DarkFrame, false);
            var seat = ch.AddComponent<SittableSeat>();
            seat.seatLabel = label;
            seat.seatLocalOffset = new Vector3(0f, -0.22f, 0f);
            seat.standLocalOffset = new Vector3(0f, 0.08f, -0.68f);
            seat.seatFacingLocalYaw = 0f;
            var inter = ch.AddComponent<MvpInteractable>();
            inter.kind = InteractableKind.SitSeat;
            inter.itemId = $"Sit_{name}";
            inter.displayLabel = $"Sentar na {label} [E]";
            inter.interactRadius = 1.9f;
            inter.sittableSeat = seat;
        }

        private static void ConfigureOfficeManagerNpc(GameObject npc, string id, string label, string persona, JotaRadioClient jota,
            Vector3 seatedPos, float seatedYaw, Vector3 standPos, float standYaw)
        {
            if (npc == null) return;
            foreach (var rr in npc.GetComponentsInChildren<Renderer>(true))
                if (rr.name.ToLowerInvariant().Contains("helmet") || rr.name.ToLowerInvariant().Contains("helnet"))
                    rr.enabled = false;
            npc.AddComponent<SeatedNpcPose>();
            var seatBeh = npc.AddComponent<OfficeManagerSeatBehavior>();
            seatBeh.seatedLocalPos = seatedPos;
            seatBeh.seatedLocalRot = Quaternion.Euler(0f, seatedYaw, 0f);
            seatBeh.standLocalPos = standPos;
            seatBeh.standLocalRot = Quaternion.Euler(0f, standYaw, 0f);
            seatBeh.greetRadius = 3.8f;
            seatBeh.sitBackRadius = 5.1f;

            var inter = npc.AddComponent<MvpInteractable>();
            inter.kind = InteractableKind.ChefiaNpc;
            inter.itemId = id;
            inter.displayLabel = label;
            inter.interactRadius = 3.8f;
            inter.npcPersona = persona;
            inter.jotaClient = jota;
        }

        private static GameObject SpawnCleanPrefab(string assetPath, string name, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            var pref = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (pref == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pref);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            IndustrialFactoryDetailsBuilder.AddBoundsBoxCollider(inst);
            return inst;
        }

        private static Material MakeLit(Color c, float smooth)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            return m;
        }

        private static Material MakeEmissive(Color c, float mult)
        {
            var m = MakeLit(c, 0.3f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * mult);
            return m;
        }

        private static Material LoadOrCreateAdmMat(string matName, string texAssetPath)
        {
            AssetDatabase.ImportAsset(texAssetPath, ImportAssetOptions.ForceSynchronousImport);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texAssetPath);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            string dir = "Assets/_Project/Materials/MezaninoAdm";
            if (!AssetDatabase.IsValidFolder(dir))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials")) AssetDatabase.CreateFolder("Assets/_Project", "Materials");
                AssetDatabase.CreateFolder("Assets/_Project/Materials", "MezaninoAdm");
            }
            string matPath = $"{dir}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = sh;
            if (tex != null) { mat.SetTexture("_BaseMap", tex); mat.mainTexture = tex; }
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildQuad(Transform parent, string name, Vector3 pos, float rotY, float w, float h, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name; q.transform.SetParent(parent, false);
            q.transform.localPosition = pos; q.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            q.transform.localScale = new Vector3(w, h, 1f);
            UObject.DestroyImmediate(q.GetComponent<Collider>());
            if (mat != null) q.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            if (!collider) UObject.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void BuildOverheadCableTrayNr10(Transform elecRoot, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var tray = new GameObject("Eletrocalha_NR10_Auditoria");
            tray.transform.SetParent(elecRoot, false);

            Material galvMat = MakeLit(new Color(0.74f, 0.77f, 0.80f, 1f), 0.52f);
            Material darkCable = MakeLit(new Color(0.11f, 0.12f, 0.14f, 1f), 0.30f);

            // Bandeja metálica galvanizada aérea suspensa por tirantes do teto do mezanino (X=-2.08, Y=2.62, Z=-2.25..+1.75)
            float tx = -2.08f, ty = 2.60f, tzMid = -0.25f, tLen = 4.00f;
            Box("Calha_Fundo",   tray.transform, new Vector3(tx, ty, tzMid),          new Vector3(0.34f, 0.024f, tLen), galvMat, false);
            Box("Calha_Aba_O",   tray.transform, new Vector3(tx - 0.16f, ty + 0.045f, tzMid), new Vector3(0.022f, 0.095f, tLen), galvMat, false);
            Box("Calha_Aba_L",   tray.transform, new Vector3(tx + 0.16f, ty + 0.045f, tzMid), new Vector3(0.022f, 0.095f, tLen), galvMat, false);

            // 4 Tirantes de sustentação + travessas metálicas até a laje (Y=2.98)
            for (int i = 0; i < 4; i++)
            {
                float sz = Mathf.Lerp(-2.05f, 1.55f, i / 3f);
                Box($"Suporte_Trav_{i}", tray.transform, new Vector3(tx, ty - 0.022f, sz), new Vector3(0.42f, 0.026f, 0.05f), p.DarkFrame, false);
                Cyl($"Tirante_O_{i}",    tray.transform, new Vector3(tx - 0.18f, ty + 0.18f, sz), new Vector3(0.014f, 0.20f, 0.014f), galvMat, false);
                Cyl($"Tirante_L_{i}",    tray.transform, new Vector3(tx + 0.18f, ty + 0.18f, sz), new Vector3(0.014f, 0.20f, 0.014f), galvMat, false);
            }

            // 4 Feixes de cabos NR-10 / NBR 5410 organizados dentro da calha (Preto 380V, Azul Neutro, Verde Terra, Ciano Dados 24V)
            Box("Cabo_380V_Fase",  tray.transform, new Vector3(tx - 0.10f, ty + 0.032f, tzMid), new Vector3(0.036f, 0.032f, tLen - 0.08f), darkCable, false);
            Box("Cabo_Azul_Neutro",tray.transform, new Vector3(tx - 0.03f, ty + 0.032f, tzMid), new Vector3(0.032f, 0.030f, tLen - 0.08f), p.Blue, false);
            Box("Cabo_Verde_Terra",tray.transform, new Vector3(tx + 0.04f, ty + 0.032f, tzMid), new Vector3(0.030f, 0.028f, tLen - 0.08f), p.Green, false);
            Box("Cabo_Ciano_24V",  tray.transform, new Vector3(tx + 0.10f, ty + 0.032f, tzMid), new Vector3(0.028f, 0.026f, tLen - 0.08f), p.Cyan, false);

            // Descida vertical em eletroduto rígido galvanizado entrando direto no Painel CLP (local X=-2.15, Z=-1.95)
            Cyl("Eletroduto_CLP_A", tray.transform, new Vector3(-2.12f, 2.04f, -1.90f), new Vector3(0.050f, 0.56f, 0.050f), galvMat, false);
            Cyl("Eletroduto_CLP_B", tray.transform, new Vector3(-2.02f, 2.04f, -1.90f), new Vector3(0.042f, 0.56f, 0.042f), galvMat, false);
            Box("Caixa_Passagem_CLP", tray.transform, new Vector3(-2.08f, 2.58f, -1.90f), new Vector3(0.22f, 0.14f, 0.22f), p.Yellow, false);
            Box("Abracadeira_CLP_1",  tray.transform, new Vector3(-2.07f, 2.25f, -1.90f), new Vector3(0.20f, 0.035f, 0.06f), p.DarkFrame, false);
            Box("Abracadeira_CLP_2",  tray.transform, new Vector3(-2.07f, 1.78f, -1.90f), new Vector3(0.20f, 0.035f, 0.06f), p.DarkFrame, false);

            // Descida secundária protegida para alimentação da Bancada ESD (local Z=+1.35)
            Cyl("Eletroduto_ESD", tray.transform, new Vector3(-2.05f, 1.98f, 1.35f), new Vector3(0.042f, 0.62f, 0.042f), galvMat, false);
            Box("Tomada_Ind_ESD", tray.transform, new Vector3(-2.05f, 1.44f, 1.35f), new Vector3(0.14f, 0.18f, 0.12f), p.Blue, false);

            // Placa amarela/azul nítida NR-10 acima do Painel CLP (100% visível ao ficar no ponto Obs_FioExposto_01!)
            IndustrialFactoryDetailsBuilder.BuildWallSign(tray.transform, "Placa_Eletrocalha_NR10",
                new Vector3(-2.58f, 2.04f, -1.78f), -90f,
                "ELETROCALHA AÉREA NR-10\nCABOS 380V / 24V PROTEGIDOS · 5S SEIKETSU",
                new Color(0.84f, 0.56f, 0.04f), 1.48f, 0.44f, p, 64);
        }

        private static void BuildShadowToolBoard5S(Transform mechRoot, Vector3 localPos, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var sb = new GameObject("Quadro_Sombra_Ferramentas_5S");
            sb.transform.SetParent(mechRoot, false);
            sb.transform.localPosition = localPos;

            Material boardBg = MakeLit(new Color(0.13f, 0.22f, 0.34f, 1f), 0.25f);
            Material shadowMat = MakeLit(new Color(0.04f, 0.06f, 0.09f, 1f), 0.10f);
            Material chromeMat = MakeLit(new Color(0.84f, 0.87f, 0.90f, 1f), 0.72f);
            Material orangeGrip = MakeLit(new Color(0.92f, 0.42f, 0.08f, 1f), 0.35f);

            // Moldura amarela NR-26 + chapa perfurada azul-aço
            Box("SB_Moldura", sb.transform, new Vector3(0f, 0f, 0f),       new Vector3(0.04f, 1.18f, 2.26f), p.Yellow, false);
            Box("SB_Chapa",   sb.transform, new Vector3(0.022f, 0f, 0f),   new Vector3(0.03f, 1.10f, 2.18f), boardBg, false);

            // Cabeçalho legível no topo do Quadro Sombra
            IndustrialFactoryDetailsBuilder.BuildWallSign(sb.transform, "SB_Header",
                new Vector3(0.045f, 0.42f, 0f), -90f,
                "QUADRO SOMBRA 5S · SEITON — CADA FERRAMENTA NO SEU LUGAR",
                new Color(0.07f, 0.16f, 0.28f), 2.12f, 0.24f, p, 62);

            // 4 Chaves Combinadas escalonadas (com silhueta escura ligeiramente maior logo atrás!)
            float[] wrenchLens = { 0.44f, 0.38f, 0.32f, 0.26f };
            for (int i = 0; i < wrenchLens.Length; i++)
            {
                float wz = -0.84f + i * 0.22f;
                float wy = 0.02f - (0.44f - wrenchLens[i]) * 0.35f;
                // Sombra desenhada na chapa
                Box($"Sombra_Chave_{i}", sb.transform, new Vector3(0.039f, wy, wz), new Vector3(0.004f, wrenchLens[i] + 0.05f, 0.065f), shadowMat, false);
                // Chave metálica 3D pendurada na frente da sombra
                Box($"Chave_Haste_{i}", sb.transform, new Vector3(0.060f, wy, wz), new Vector3(0.014f, wrenchLens[i], 0.032f), chromeMat, false);
                Box($"Chave_BocaT_{i}", sb.transform, new Vector3(0.060f, wy + wrenchLens[i] * 0.48f, wz), new Vector3(0.016f, 0.055f, 0.058f), chromeMat, false);
                Box($"Chave_BocaB_{i}", sb.transform, new Vector3(0.060f, wy - wrenchLens[i] * 0.48f, wz), new Vector3(0.016f, 0.052f, 0.052f), chromeMat, false);
            }

            // 2 Chaves de Fenda / Phillips (cabo vermelho e azul + haste cromada + sombra atrás)
            Material[] sdMats = { p.Red, p.Blue };
            for (int i = 0; i < 2; i++)
            {
                float sz = 0.08f + i * 0.22f;
                Box($"Sombra_Fenda_{i}", sb.transform, new Vector3(0.039f, -0.02f, sz), new Vector3(0.004f, 0.42f, 0.068f), shadowMat, false);
                Cyl($"Fenda_Cabo_{i}",   sb.transform, new Vector3(0.062f,  0.10f, sz), new Vector3(0.038f, 0.09f, 0.038f), sdMats[i], false);
                Cyl($"Fenda_Haste_{i}",  sb.transform, new Vector3(0.062f, -0.09f, sz), new Vector3(0.012f, 0.11f, 0.012f), chromeMat, false);
            }

            // 2 Alicates com cabo isolado laranja NR-10 + sombra atrás
            for (int i = 0; i < 2; i++)
            {
                float az = 0.52f + i * 0.24f;
                Box($"Sombra_Alic_{i}", sb.transform, new Vector3(0.039f, -0.03f, az), new Vector3(0.004f, 0.34f, 0.11f), shadowMat, false);
                Box($"Alic_CaboE_{i}",  sb.transform, new Vector3(0.062f, -0.10f, az - 0.024f), new Vector3(0.018f, 0.18f, 0.024f), orangeGrip, false);
                Box($"Alic_CaboD_{i}",  sb.transform, new Vector3(0.062f, -0.10f, az + 0.024f), new Vector3(0.018f, 0.18f, 0.024f), orangeGrip, false);
                Box($"Alic_Bico_{i}",   sb.transform, new Vector3(0.062f,  0.04f, az),          new Vector3(0.020f, 0.11f, 0.054f), chromeMat, false);
            }

            // Martelo de Mecânico (cabo madeira + cabeça aço + sombra em T na chapa!)
            Box("Sombra_Mart_Cabo", sb.transform, new Vector3(0.039f, -0.05f, 0.94f), new Vector3(0.004f, 0.44f, 0.060f), shadowMat, false);
            Box("Sombra_Mart_Cab",  sb.transform, new Vector3(0.039f,  0.14f, 0.94f), new Vector3(0.004f, 0.090f, 0.22f), shadowMat, false);
            Box("Mart_Cabo",        sb.transform, new Vector3(0.062f, -0.05f, 0.94f), new Vector3(0.024f, 0.38f, 0.036f), p.DeskWood, false);
            Box("Mart_Cabeca",      sb.transform, new Vector3(0.065f,  0.14f, 0.94f), new Vector3(0.040f, 0.060f, 0.18f), p.DarkFrame, false);

            // Etiqueta inferior explicando controle visual 5S
            Box("SB_Faixa_Rodape", sb.transform, new Vector3(0.040f, -0.44f, 0f), new Vector3(0.01f, 0.10f, 2.08f), p.Green, false);
        }

        private static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            if (!collider) UObject.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
