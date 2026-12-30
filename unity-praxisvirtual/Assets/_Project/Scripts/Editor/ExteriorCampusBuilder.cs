using PraxisVirtual.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PraxisVirtual.Editor
{
    /// <summary>
    /// ETAPA C (POLIMENTO FINAL) — ÁREA EXTERNA 360° COMPLETA & REALISTA:
    /// - Revestimento arquitetônico externo sólido nas 3 fachadas do Galpão 1 (Norte/Oeste/Sul) + fechamento 100% da junção G1↔G2!
    /// - Calçada contínua 360° nivelada com meio-fio amarelo alinhado (zero ponta solta) + Anel Viário Asfaltado 360° + Gradil 4 lados!
    /// - Pórtico Metálico Real na Balança Rodoviária (60t) + zero placas flutuando!
    /// - Carros Executivos Sólidos (Sedan & SUV) + Árvores Multi-Copa Realistas
    /// - Carrinho Elétrico Esportivo tipo Golfe (estilo referência: grade V-chevron, para-lamas pretos, faróis LED, retrovisores, teto curvo, bancos brancos com encosto de cabeça) — dirigível SEM EPI [E]!
    /// </summary>
    public static class ExteriorCampusBuilder
    {
        public static void BuildExteriorCampus(Transform root, Bounds hall1Bounds, float g2MaxX,
            JotaRadioClient jota, RuntimeAnimatorController acIdle,
            IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var ext = new GameObject("Area_Externa_Portaria_Patio_EtapaC");
            ext.transform.SetParent(root, false);

            float northWallZ  = hall1Bounds.min.z;        // ~ -19.48m
            float southWallZ  = hall1Bounds.max.z;        // ~ +20.48m
            float westWallX   = hall1Bounds.min.x;        // ~ -38.85m
            float g1EastX     = hall1Bounds.max.x;        // ~ +38.85m
            float westLimitX  = westWallX - 13.0f;        // ~ -51.85m
            float eastLimitX  = g2MaxX + 32.0f;           // ~ +138.85m
            float northLimitZ = northWallZ - 28.0f;       // ~ -47.48m
            float southLimitZ = southWallZ + 18.0f;       // ~ +38.48m (comporta Subestação Externa nos fundos + pista larga 360°!)

            float totalW    = eastLimitX - westLimitX;
            float totalMidX = (westLimitX + eastLimitX) * 0.5f;
            float totalD    = southLimitZ - northLimitZ;
            float totalMidZ = (northLimitZ + southLimitZ) * 0.5f;

            // Materiais externos limpos (URP/Lit)
            Material asphaltMat   = MakeLit(new Color(0.19f, 0.21f, 0.24f, 1f), 0.14f);
            Material sidewalkMat  = MakeLit(new Color(0.74f, 0.76f, 0.78f, 1f), 0.20f);
            Material grassMat     = MakeLit(new Color(0.22f, 0.46f, 0.20f, 1f), 0.12f);
            Material whiteLineMat = MakeLit(new Color(0.95f, 0.96f, 0.97f, 1f), 0.15f);
            Material concreteMat  = MakeLit(new Color(0.84f, 0.86f, 0.89f, 1f), 0.22f);
            Material extBaseWall  = MakeLit(new Color(0.36f, 0.38f, 0.40f, 1f), 0.18f);
            Material extUpperWall = MakeLit(new Color(0.68f, 0.71f, 0.75f, 1f), 0.26f);
            Material senaiBlue    = MakeLit(new Color(0.06f, 0.28f, 0.58f, 1f), 0.35f);
            Material trunkMat     = MakeLit(new Color(0.32f, 0.21f, 0.12f, 1f), 0.10f);
            Material canopyDark   = MakeLit(new Color(0.14f, 0.36f, 0.15f, 1f), 0.14f);
            Material canopyMid    = MakeLit(new Color(0.20f, 0.48f, 0.20f, 1f), 0.16f);
            Material canopyLight  = MakeLit(new Color(0.28f, 0.58f, 0.24f, 1f), 0.18f);
            Material lampGlowMat  = MakeEmissive(new Color(1.0f, 0.96f, 0.86f, 1f), 2.4f);
            Material amberLedMat  = MakeEmissive(new Color(1.0f, 0.62f, 0.05f, 1f), 2.0f);
            Material chromeMat    = MakeLit(new Color(0.86f, 0.89f, 0.93f, 1f), 0.92f);
            Material glassDark    = MakeLit(new Color(0.06f, 0.10f, 0.15f, 1f), 0.92f);
            Material tireMat      = MakeLit(new Color(0.08f, 0.08f, 0.09f, 1f), 0.18f);
            Material blackTrim    = MakeLit(new Color(0.11f, 0.12f, 0.14f, 1f), 0.32f);
            Material pearlWhite   = MakeLit(new Color(0.96f, 0.97f, 0.98f, 1f), 0.70f);
            Material seatWhite    = MakeLit(new Color(0.92f, 0.93f, 0.95f, 1f), 0.28f);

            Material facadeG1Mat = LoadOrCreateExtMat("Mat_Ext_Fachada_G1", "Assets/_Project/Textures/Exterior/Tex_Ext_Fachada_PraxisSenai.jpg");
            Material facadeG2Mat = LoadOrCreateExtMat("Mat_Ext_Fachada_G2", "Assets/_Project/Textures/Exterior/Tex_Ext_Fachada_Galpao2.jpg");

            // =========================================================================
            // 0) REVESTIMENTO EXTERNO ARQUITETÔNICO DO GALPÃO 1 (NORTE, OESTE, SUL + JUNÇÃO G1↔G2!)
            // Corrige 100% as paredes invisíveis (backface culling) de fora pra dentro do Building.prefab e fecha o vão G1↔G2!
            // =========================================================================
            BuildHall1ExteriorCladding(ext.transform, westWallX, g1EastX, northWallZ, southWallZ, extBaseWall, extUpperWall, p);

            // =========================================================================
            // 1) ANEL VIÁRIO ASFALTADO 360° CONTÍNUO + CALÇADA 360° NIVELADA COM MEIO-FIO ALINHADO!
            // =========================================================================
            // 1A. Avenida & Pátio Norte (Y = 0)
            float northDepth = (northWallZ - 0.10f) - northLimitZ;
            Box("Asfalto_Avenida_Norte", ext.transform,
                new Vector3(totalMidX, -0.26f, (northLimitZ + northWallZ - 0.10f) * 0.5f),
                new Vector3(totalW + 2f, 0.50f, northDepth + 0.8f), asphaltMat, true);

            // 1B. Anel Viário Oeste (Y = 0)
            float westRoadW = (westWallX - 0.10f) - westLimitX;
            float westRoadD = southLimitZ - (northWallZ - 0.8f);
            Box("Anel_Viario_Oeste_Asfalto", ext.transform,
                new Vector3((westLimitX + westWallX - 0.10f) * 0.5f, -0.26f, (northWallZ - 0.8f + southLimitZ) * 0.5f),
                new Vector3(westRoadW + 1.0f, 0.50f, westRoadD + 1.0f), asphaltMat, true);

            // 1C. Anel Viário Sul (Y = 0)
            float southRoadW = (g2MaxX + 0.5f) - westLimitX;
            float southRoadD = southLimitZ - (southWallZ + 0.10f);
            Box("Anel_Viario_Sul_Asfalto", ext.transform,
                new Vector3((westLimitX + g2MaxX + 0.5f) * 0.5f, -0.26f, (southWallZ + 0.10f + southLimitZ) * 0.5f),
                new Vector3(southRoadW + 1.2f, 0.50f, southRoadD + 1.0f), asphaltMat, true);

            // 1D. Pátio de Manobra Leste das Carretas / Docas do Galpão 2 (nivelado em Y = -0.38m)
            float eastApronW = eastLimitX - g2MaxX;
            float eastApronD = (southWallZ + 1.2f) - (northWallZ - 0.6f);
            Box("Patio_Manobra_Leste_Asfalto", ext.transform,
                new Vector3(g2MaxX + eastApronW * 0.5f, -0.63f, (northWallZ - 0.6f + southWallZ + 1.2f) * 0.5f),
                new Vector3(eastApronW + 1f, 0.50f, eastApronD + 1f), asphaltMat, true);

            float seRoadD = southLimitZ - (southWallZ + 4.4f);
            Box("Anel_Viario_Sudeste_Asfalto", ext.transform,
                new Vector3(g2MaxX + eastApronW * 0.5f, -0.26f, (southWallZ + 4.4f + southLimitZ) * 0.5f),
                new Vector3(eastApronW + 1.2f, 0.50f, seRoadD + 1.0f), asphaltMat, true);

            // Rampas suaves Norte-Leste e Sul-Leste (Y = 0 <-> Y = -0.38m)
            var rampN = Box("Rampa_Acesso_Patio_Norte", ext.transform,
                new Vector3(g2MaxX + eastApronW * 0.5f, -0.20f, northWallZ - 1.4f),
                new Vector3(eastApronW + 0.4f, 0.10f, 3.8f), asphaltMat, true);
            rampN.transform.localRotation = Quaternion.Euler(6.0f, 0f, 0f);

            var rampS = Box("Rampa_Acesso_Patio_Sul", ext.transform,
                new Vector3(g2MaxX + eastApronW * 0.5f, -0.20f, southWallZ + 2.8f),
                new Vector3(eastApronW + 0.4f, 0.10f, 3.8f), asphaltMat, true);
            rampS.transform.localRotation = Quaternion.Euler(-6.0f, 0f, 0f);

            // Laje invisível de segurança sob TODO o campus externo (impossível cair do cenário!)
            var safetyFloor = new GameObject("Piso_Seguranca_Campus");
            safetyFloor.transform.SetParent(ext.transform, false);
            safetyFloor.transform.position = new Vector3(totalMidX, -1.25f, totalMidZ);
            safetyFloor.AddComponent<BoxCollider>().size = new Vector3(totalW + 8f, 0.40f, totalD + 8f);

            // CALÇADA PERIMETRAL CONTÍNUA (NORTE 4,5m + OESTE 2,6m + SUL 2,6m) COM MEIO-FIO AMARELO ALINHADO NOS CANTOS!
            float northWalkD = 4.50f;
            float sideWalkW  = 2.60f;
            float walkMinX   = westWallX - sideWalkW;
            float walkMaxX   = g2MaxX + 0.20f;
            float walkNorthOuterZ = northWallZ - northWalkD;
            float walkSouthOuterZ = southWallZ + sideWalkW;

            // Calçada Norte (de walkMinX até walkMaxX — encontra exatamente a calçada Oeste!)
            Box("Calcada_Fachada_Norte", ext.transform,
                new Vector3((walkMinX + walkMaxX) * 0.5f, 0.01f, northWallZ - northWalkD * 0.5f),
                new Vector3(walkMaxX - walkMinX, 0.08f, northWalkD), sidewalkMat, true);
            Box("MeioFio_Norte", ext.transform,
                new Vector3((walkMinX + walkMaxX) * 0.5f, 0.03f, walkNorthOuterZ - 0.06f),
                new Vector3(walkMaxX - walkMinX + 0.12f, 0.10f, 0.12f), p.Yellow, false);

            // Calçada Oeste (de northWallZ até walkSouthOuterZ — emenda rente com Norte e Sul!)
            Box("Calcada_Fachada_Oeste", ext.transform,
                new Vector3(westWallX - sideWalkW * 0.5f, 0.01f, (northWallZ + walkSouthOuterZ) * 0.5f),
                new Vector3(sideWalkW, 0.08f, walkSouthOuterZ - northWallZ), sidewalkMat, true);
            Box("MeioFio_Oeste", ext.transform,
                new Vector3(walkMinX - 0.06f, 0.03f, (walkNorthOuterZ + walkSouthOuterZ) * 0.5f),
                new Vector3(0.12f, 0.10f, walkSouthOuterZ - walkNorthOuterZ + 0.12f), p.Yellow, false);

            // Calçada Sul em 2 segmentos deixando espaço limpo para a Subestação Externa 380V nos fundos (X ∈ [-27.2 .. -10.8])!
            float subMinX = -27.20f;
            float subMaxX = -10.80f;
            Box("Calcada_Fachada_Sul_O", ext.transform,
                new Vector3((westWallX + subMinX) * 0.5f, 0.01f, southWallZ + sideWalkW * 0.5f),
                new Vector3(subMinX - westWallX, 0.08f, sideWalkW), sidewalkMat, true);
            Box("Calcada_Fachada_Sul_L", ext.transform,
                new Vector3((subMaxX + walkMaxX) * 0.5f, 0.01f, southWallZ + sideWalkW * 0.5f),
                new Vector3(walkMaxX - subMaxX, 0.08f, sideWalkW), sidewalkMat, true);
            Box("MeioFio_Sul_O", ext.transform,
                new Vector3((walkMinX + subMinX) * 0.5f, 0.03f, walkSouthOuterZ + 0.06f),
                new Vector3(subMinX - walkMinX + 0.12f, 0.10f, 0.12f), p.Yellow, false);
            Box("MeioFio_Sul_L", ext.transform,
                new Vector3((subMaxX + walkMaxX) * 0.5f, 0.03f, walkSouthOuterZ + 0.06f),
                new Vector3(walkMaxX - subMaxX + 0.12f, 0.10f, 0.12f), p.Yellow, false);

            // SUBESTAÇÃO EXTERNA 380V (LOTO) & CASA DE COMPRESSORES NR-13 NOS FUNDOS SUL DO GALPÃO 1!
            WestWingMezzanineAndMaintenanceBuilder.BuildExteriorRearSubstationAndCompressors(ext.transform, southWallZ, p);

            // Meios-fios das pontas Leste das calçadas Norte e Sul
            Box("MeioFio_Leste_N", ext.transform,
                new Vector3(walkMaxX + 0.06f, 0.03f, northWallZ - northWalkD * 0.5f),
                new Vector3(0.12f, 0.10f, northWalkD + 0.12f), p.Yellow, false);
            Box("MeioFio_Leste_S", ext.transform,
                new Vector3(walkMaxX + 0.06f, 0.03f, southWallZ + sideWalkW * 0.5f),
                new Vector3(0.12f, 0.10f, sideWalkW + 0.12f), p.Yellow, false);

            // Faixas brancas tracejadas percorrendo TODO o Anel Viário 360° (centralizadas na pista asfaltada!)
            float roadCenterZ = northWallZ - 9.6f;
            for (float rx = westLimitX + 5.5f; rx <= eastLimitX - 10f; rx += 5.5f)
                Box($"Faixa_Via_N_{rx:0}", ext.transform, new Vector3(rx, -0.004f, roadCenterZ), new Vector3(2.8f, 0.01f, 0.16f), whiteLineMat, false);

            float westRoadCenterX = westWallX - 7.6f;
            for (float rz = northWallZ - 5.5f; rz <= southWallZ + 6.5f; rz += 5.5f)
                Box($"Faixa_Via_O_{rz:0}", ext.transform, new Vector3(westRoadCenterX, -0.004f, rz), new Vector3(0.16f, 0.01f, 2.8f), whiteLineMat, false);

            float southRoadCenterZ = southWallZ + 10.6f;
            for (float rx = westWallX - 5f; rx <= eastLimitX - 10f; rx += 5.5f)
                Box($"Faixa_Via_S_{rx:0}", ext.transform, new Vector3(rx, -0.004f, southRoadCenterZ), new Vector3(2.8f, 0.01f, 0.16f), whiteLineMat, false);

            // =========================================================================
            // 2) MARQUISE CORPORATIVA DA ENTRADA PRINCIPAL + PONTO DE ENCONTRO NR-23
            // =========================================================================
            float entryX = -12.35f;
            var marquee = new GameObject("Marquise_Entrada_Principal_SENAI");
            marquee.transform.SetParent(ext.transform, false);
            marquee.transform.position = new Vector3(entryX, 0f, northWallZ);

            Box("Marquise_Teto",       marquee.transform, new Vector3(0f, 3.65f, -2.05f), new Vector3(6.80f, 0.24f, 4.20f), p.DarkFrame, false);
            Box("Marquise_Faixa_Azul", marquee.transform, new Vector3(0f, 3.65f, -4.16f), new Vector3(6.82f, 0.22f, 0.06f), senaiBlue, false);
            Box("Marquise_LED",        marquee.transform, new Vector3(0f, 3.51f, -2.05f), new Vector3(4.60f, 0.04f, 1.80f), lampGlowMat, false);
            Box("Marquise_Pilar_O",    marquee.transform, new Vector3(-3.05f, 1.82f, -3.75f), new Vector3(0.24f, 3.64f, 0.24f), p.DarkFrame, true);
            Box("Marquise_Pilar_L",    marquee.transform, new Vector3( 3.05f, 1.82f, -3.75f), new Vector3(0.24f, 3.64f, 0.24f), p.DarkFrame, true);
            Box("Vest_Externo_Vidro_O", marquee.transform, new Vector3(-1.35f, 1.55f, 1.35f), new Vector3(0.08f, 3.10f, 2.75f), p.AcrylicClear, true);
            Box("Vest_Externo_Vidro_L", marquee.transform, new Vector3( 1.35f, 1.55f, 1.35f), new Vector3(0.08f, 3.10f, 2.75f), p.AcrylicClear, true);
            Box("Vest_Externo_Teto",    marquee.transform, new Vector3( 0.00f, 3.12f, 1.35f), new Vector3(2.86f, 0.14f, 2.80f), p.DarkFrame, false);

            Box("Marq_Sup_E", marquee.transform, new Vector3(-2.10f, 3.84f, -4.12f), new Vector3(0.10f, 0.28f, 0.10f), p.DarkFrame, false);
            Box("Marq_Sup_D", marquee.transform, new Vector3( 2.10f, 3.84f, -4.12f), new Vector3(0.10f, 0.28f, 0.10f), p.DarkFrame, false);
            IndustrialFactoryDetailsBuilder.BuildWallSign(marquee.transform, "Placa_Marquise_Entrada",
                new Vector3(0f, 4.06f, -4.15f), 0f, "RECEPÇÃO & CENTRO DE TREINAMENTO SENAI",
                new Color(0.06f, 0.24f, 0.50f), 5.60f, 0.60f, p, 96);

            for (int s = -3; s <= 3; s++)
                Box($"Faixa_Ped_Port_{s + 4}", ext.transform, new Vector3(entryX + s * 0.52f, -0.002f, roadCenterZ),
                    new Vector3(0.28f, 0.012f, 5.20f), whiteLineMat, false);

            // Ponto de Encontro NR-23 (em frente à Saída de Emergência X = -28.70)
            var asmPt = new GameObject("Ponto_Encontro_Evacuacao_NR23");
            asmPt.transform.SetParent(ext.transform, false);
            asmPt.transform.position = new Vector3(-28.70f, 0f, northWallZ - 3.60f);
            Box("Ponto_Piso_Verde", asmPt.transform, new Vector3(0f, 0.055f, 0f), new Vector3(3.60f, 0.012f, 2.60f), p.Green, false);
            Cyl("Ponto_Base_Conc",  asmPt.transform, new Vector3(-1.55f, 0.12f, -1.05f), new Vector3(0.36f, 0.12f, 0.36f), concreteMat, true);
            Cyl("Ponto_Poste",      asmPt.transform, new Vector3(-1.55f, 1.38f, -1.05f), new Vector3(0.08f, 1.38f, 0.08f), p.Steel, true);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(asmPt.transform, "Placa_Ponto_Encontro_NR23",
                new Vector3(-1.55f, 2.66f, -1.05f), 0f, "PONTO DE ENCONTRO\nEVACUAÇÃO NR-23",
                new Color(0.06f, 0.54f, 0.24f), 1.85f, 0.58f, false, p);

            // =========================================================================
            // 3) LETREIRO GIGANTE CORPORATIVO PRAXIS / SENAI / FIESC NA FACHADA FRONTAL + 3 BANDEIRAS OFICIAIS!
            // =========================================================================
            // Letreiro Principal GIGANTE (19,0m × 4,15m) destacado à frente do painel escuro da fachada frontal do Galpão 1 (X = +10.2, livre dos mastros!)
            Box("Fachada_G1_Mold", ext.transform, new Vector3(10.2f, 4.75f, northWallZ - 0.58f), new Vector3(19.4f, 4.35f, 0.14f), p.DarkFrame, false);
            BuildQuad(ext.transform, "Fachada_G1_Logo", new Vector3(10.2f, 4.75f, northWallZ - 0.67f), 0f, 19.0f, 4.15f, facadeG1Mat);

            float g2MidX = (g1EastX + g2MaxX) * 0.5f;
            Box("Fachada_G2_Mold", ext.transform, new Vector3(g2MidX, 6.75f, northWallZ - 0.30f), new Vector3(15.2f, 3.20f, 0.14f), p.DarkFrame, false);
            BuildQuad(ext.transform, "Fachada_G2_Logo", new Vector3(g2MidX, 6.75f, northWallZ - 0.39f), 0f, 14.8f, 3.02f, facadeG2Mat);

            // 3 Mastros de Bandeiras Institucionais Oficiais na Praça de Entrada: PRAXIS · SENAI · FIESC (dupla-face legível de ambos os lados!)
            Material[] flagMats =
            {
                LoadOrCreateExtMat("Mat_Ext_Flag_Praxis", "Assets/_Project/Textures/Exterior/Tex_Flag_Praxis.jpg"),
                LoadOrCreateExtMat("Mat_Ext_Flag_Senai",  "Assets/_Project/Textures/Exterior/Tex_Flag_Senai.jpg"),
                LoadOrCreateExtMat("Mat_Ext_Flag_Fiesc",  "Assets/_Project/Textures/Exterior/Tex_Flag_Fiesc.jpg")
            };
            string[] flagNames = { "PRAXIS", "SENAI", "FIESC" };
            for (int fl = 0; fl < 3; fl++)
            {
                float fx = -7.35f + fl * 2.25f; // Praça entre a Marquise (-8.95) e o Letreiro Gigante (+0.5) — zero sobreposição!
                float fz = northWallZ - 3.45f;
                Cyl($"Mastro_Base_{flagNames[fl]}",  ext.transform, new Vector3(fx, 0.18f, fz), new Vector3(0.46f, 0.18f, 0.46f), concreteMat, true);
                Cyl($"Mastro_Haste_{flagNames[fl]}", ext.transform, new Vector3(fx, 3.65f, fz), new Vector3(0.075f, 3.45f, 0.075f), chromeMat, false);
                var finial = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                finial.name = $"Mastro_Ponteira_{flagNames[fl]}";
                finial.transform.SetParent(ext.transform, false);
                finial.transform.localPosition = new Vector3(fx, 7.15f, fz);
                finial.transform.localScale = Vector3.one * 0.16f;
                Object.DestroyImmediate(finial.GetComponent<Collider>());
                finial.GetComponent<Renderer>().sharedMaterial = chromeMat;

                // Bandeira dupla-face (frente e verso legíveis, 1,68m × 1,05m, presa à haste por haste superior e anéis!)
                Box($"Bandeira_Suporte_{flagNames[fl]}", ext.transform, new Vector3(fx + 0.86f, 6.96f, fz), new Vector3(1.70f, 0.03f, 0.03f), chromeMat, false);
                Box($"Bandeira_Alma_{flagNames[fl]}",    ext.transform, new Vector3(fx + 0.86f, 6.42f, fz), new Vector3(1.68f, 1.05f, 0.02f), p.DarkFrame, false);
                BuildQuad(ext.transform, $"Bandeira_Frente_{flagNames[fl]}", new Vector3(fx + 0.86f, 6.42f, fz - 0.015f),   0f, 1.68f, 1.05f, flagMats[fl]);
                BuildQuad(ext.transform, $"Bandeira_Verso_{flagNames[fl]}",  new Vector3(fx + 0.86f, 6.42f, fz + 0.015f), 180f, 1.68f, 1.05f, flagMats[fl]);
            }

            // =========================================================================
            // 4) PORTARIA PRINCIPAL, CANCELAS NR-11 & VIGILANTE MARCOS [E]
            // =========================================================================
            float gateZ = northWallZ - 16.5f;
            var gate = new GameObject("Portaria_Principal_Seguranca");
            gate.transform.SetParent(ext.transform, false);
            gate.transform.position = new Vector3(entryX, 0f, gateZ);

            Box("Portaria_Ilha",      gate.transform, new Vector3(0f, 0.08f, 0f), new Vector3(5.6f, 0.16f, 3.8f), sidewalkMat, true);
            Box("Portaria_Base_Cab",  gate.transform, new Vector3(0f, 0.68f, 0f), new Vector3(4.6f, 1.08f, 2.8f), concreteMat, true);
            Box("Portaria_Vidros",    gate.transform, new Vector3(0f, 1.78f, 0f), new Vector3(4.5f, 1.12f, 2.7f), p.AcrylicClear, true);
            Box("Portaria_Cobertura", gate.transform, new Vector3(3.2f, 3.05f, 0f), new Vector3(12.2f, 0.24f, 4.4f), p.DarkFrame, false);
            Box("Portaria_Faixa_Az",  gate.transform, new Vector3(3.2f, 3.05f, 2.22f), new Vector3(12.2f, 0.20f, 0.05f), senaiBlue, false);
            Box("Portaria_Pilar_L",   gate.transform, new Vector3(8.9f, 1.52f, 0f), new Vector3(0.28f, 3.04f, 0.28f), p.DarkFrame, true);
            Box("Port_Sup_E",         gate.transform, new Vector3(-0.2f, 3.22f, 2.15f), new Vector3(0.10f, 0.26f, 0.10f), p.DarkFrame, false);
            Box("Port_Sup_D",         gate.transform, new Vector3( 6.6f, 3.22f, 2.15f), new Vector3(0.10f, 0.26f, 0.10f), p.DarkFrame, false);
            IndustrialFactoryDetailsBuilder.BuildWallSign(gate.transform, "Placa_Portaria_Principal",
                new Vector3(3.2f, 3.44f, 2.18f), 180f, "PORTARIA PRINCIPAL · CONTROLE DE ACESSO NR-11 · MÁX. 20 KM/H",
                new Color(0.06f, 0.24f, 0.48f), 8.20f, 0.56f, p, 92);

            Box("Cancela_Totem", gate.transform, new Vector3(3.15f, 0.56f, 0f), new Vector3(0.34f, 1.12f, 0.34f), p.Yellow, true);
            for (int seg = 0; seg < 6; seg++)
            {
                Material sm = (seg % 2 == 0) ? p.Red : whiteLineMat;
                Box($"Cancela_Haste_{seg}", gate.transform, new Vector3(3.65f + seg * 0.78f, 0.96f, 0f), new Vector3(0.76f, 0.08f, 0.05f), sm, false);
            }

            var guard = MvpFactorySceneGenerator.SpawnStyledWorker("NPC_Vigilante_Portaria", gate.transform,
                new Vector3(-3.35f, 0f, 1.65f), Quaternion.Euler(0f, 15f, 0f),
                new Color(0.10f, 0.16f, 0.28f), new Color(0.10f, 0.16f, 0.28f), acIdle, false, true, false);
            if (guard != null)
            {
                foreach (var rr in guard.GetComponentsInChildren<Renderer>(true))
                    if (rr.name.ToLowerInvariant().Contains("helmet") || rr.name.ToLowerInvariant().Contains("helnet"))
                        rr.enabled = false;
                var gInt = guard.AddComponent<MvpInteractable>();
                gInt.kind = InteractableKind.ChefiaNpc;
                gInt.itemId = "NPC_Vigilante_Portaria";
                gInt.displayLabel = "Falar com Marcos (Vigilante da Portaria · Controle de Acesso)";
                gInt.interactRadius = 3.6f;
                gInt.npcPersona = "Marcos (Vigilante da Portaria Principal · Controle de Acesso e Segurança Patrimonial)";
                gInt.jotaClient = jota;
            }

            // =========================================================================
            // 5) ESTACIONAMENTO COM 3 CARROS EXECUTIVOS SÓLIDOS E ESCULPIDOS!
            // =========================================================================
            float parkZ = northWallZ - 16.5f;
            for (int v = 0; v < 6; v++)
            {
                float vx = -38.5f + v * 2.95f;
                Box($"Vaga_Linha_{v}", ext.transform, new Vector3(vx - 1.45f, -0.002f, parkZ), new Vector3(0.10f, 0.01f, 5.2f), whiteLineMat, false);
                Box($"Vaga_BateRoda_{v}", ext.transform, new Vector3(vx, 0.07f, parkZ - 2.25f), new Vector3(1.80f, 0.14f, 0.18f), p.Yellow, true);
            }
            Box("Vaga_Linha_Final", ext.transform, new Vector3(-38.5f + 6 * 2.95f - 1.45f, -0.002f, parkZ), new Vector3(0.10f, 0.01f, 5.2f), whiteLineMat, false);

            BuildRealisticParkedCar(ext.transform, "Carro_Executivo_Sedan_Prata", new Vector3(-35.55f, 0f, parkZ + 0.10f), 0f, false,
                MakeLit(new Color(0.78f, 0.81f, 0.85f, 1f), 0.72f), glassDark, chromeMat, tireMat, lampGlowMat, p);
            BuildRealisticParkedCar(ext.transform, "Carro_Executivo_SUV_Azul",    new Vector3(-29.65f, 0f, parkZ + 0.10f), 0f, true,
                MakeLit(new Color(0.11f, 0.23f, 0.44f, 1f), 0.72f), glassDark, chromeMat, tireMat, lampGlowMat, p);
            BuildRealisticParkedCar(ext.transform, "Carro_Executivo_Sedan_Graf",  new Vector3(-23.75f, 0f, parkZ + 0.10f), 0f, false,
                MakeLit(new Color(0.24f, 0.27f, 0.31f, 1f), 0.72f), glassDark, chromeMat, tireMat, lampGlowMat, p);

            // =========================================================================
            // 6) CARRINHO ELÉTRICO ESPORTIVO TIPO GOLFE [E] (SEM EPI — ESTILO FOTO REFERÊNCIA!)
            // =========================================================================
            Vector3 cartPos = new Vector3(-6.40f, 0.01f, northWallZ - 6.60f);
            // Demarcação limpa de vaga do carrinho elétrico no asfalto (em vez de anel gigante debaixo dos pneus!)
            Box("Vaga_Golf_F", ext.transform, new Vector3(cartPos.x + 1.85f, -0.002f, cartPos.z), new Vector3(0.08f, 0.01f, 2.05f), whiteLineMat, false);
            Box("Vaga_Golf_T", ext.transform, new Vector3(cartPos.x - 1.85f, -0.002f, cartPos.z), new Vector3(0.08f, 0.01f, 2.05f), whiteLineMat, false);
            Box("Vaga_Golf_N", ext.transform, new Vector3(cartPos.x, -0.002f, cartPos.z - 1.02f), new Vector3(3.75f, 0.01f, 0.08f), whiteLineMat, false);
            Box("Vaga_Golf_S", ext.transform, new Vector3(cartPos.x, -0.002f, cartPos.z + 1.02f), new Vector3(3.75f, 0.01f, 0.08f), whiteLineMat, false);

            BuildSportElectricGolfCart(ext.transform, cartPos, 90f,
                pearlWhite, seatWhite, blackTrim, chromeMat, tireMat, glassDark, lampGlowMat, amberLedMat, p);

            // =========================================================================
            // 7) PAISAGISMO 360° (GRAMADOS, ÁRVORES MULTI-COPA REALISTAS & POSTES LED!)
            // =========================================================================
            Box("Gramado_Norte_Leste", ext.transform, new Vector3(g2MidX - 4f, -0.005f, northWallZ - 21.5f), new Vector3(68f, 0.04f, 9.5f), grassMat, false);
            Box("Gramado_Sul_Faixa",   ext.transform, new Vector3(totalMidX - 6f, -0.005f, southLimitZ - 2.3f), new Vector3(totalW - 16f, 0.04f, 3.8f), grassMat, false);
            Box("Gramado_Oeste_Faixa", ext.transform, new Vector3(westLimitX + 2.0f, -0.005f, (northWallZ + southWallZ) * 0.5f), new Vector3(3.4f, 0.04f, southWallZ - northWallZ), grassMat, false);

            float[] northTreeXs = { -45.5f, -20.5f, 4.0f, 22.0f, 46.0f, 68.0f, 92.0f, 116.0f };
            for (int t = 0; t < northTreeXs.Length; t++)
            {
                float tz = (t < 2) ? (northWallZ - 23.8f) : (northWallZ - 21.5f);
                BuildRealisticOrnamentalTree(ext.transform, $"Arvore_Norte_{t + 1}", new Vector3(northTreeXs[t], 0f, tz),
                    trunkMat, canopyDark, canopyMid, canopyLight, concreteMat, t);
            }
            for (float sx = -32f; sx <= g2MaxX + 8f; sx += 24f)
            {
                BuildRealisticOrnamentalTree(ext.transform, $"Arvore_Sul_{sx:0}", new Vector3(sx, 0f, southLimitZ - 2.4f),
                    trunkMat, canopyDark, canopyMid, canopyLight, concreteMat, Mathf.Abs((int)sx));
            }
            for (float wz = -10f; wz <= 14f; wz += 12f)
            {
                BuildRealisticOrnamentalTree(ext.transform, $"Arvore_Oeste_{wz:0}", new Vector3(westLimitX + 2.0f, 0f, wz),
                    trunkMat, canopyDark, canopyMid, canopyLight, concreteMat, Mathf.Abs((int)wz) + 3);
            }

            for (float lx = -36f; lx <= eastLimitX - 16f; lx += 22f)
                BuildExteriorLedLampPost(ext.transform, $"Poste_LED_N_{lx:0}", new Vector3(lx, 0f, northWallZ - 14.2f), 0f, lampGlowMat, p);
            for (float lx = -34f; lx <= g2MaxX + 12f; lx += 26f)
                BuildExteriorLedLampPost(ext.transform, $"Poste_LED_S_{lx:0}", new Vector3(lx, 0f, southLimitZ - 3.6f), 180f, lampGlowMat, p);
            for (float lz = -12f; lz <= 16f; lz += 14f)
                BuildExteriorLedLampPost(ext.transform, $"Poste_LED_O_{lz:0}", new Vector3(westLimitX + 3.4f, 0f, lz), 90f, lampGlowMat, p);

            // =========================================================================
            // 8) PÁTIO DE CARRETAS & PÓRTICO REALISTA DA BALANÇA RODOVIÁRIA (60t)
            // =========================================================================
            float[] dockZs = { -13.0f, -6.0f, 2.0f, 9.0f, 15.5f };
            for (int d = 0; d < dockZs.Length; d++)
            {
                Box($"Guia_Carreta_N_{d}", ext.transform, new Vector3(g2MaxX + 9.5f, -0.372f, dockZs[d] - 1.75f), new Vector3(17.5f, 0.01f, 0.14f), p.Yellow, false);
                Box($"Guia_Carreta_S_{d}", ext.transform, new Vector3(g2MaxX + 9.5f, -0.372f, dockZs[d] + 1.75f), new Vector3(17.5f, 0.01f, 0.14f), p.Yellow, false);
            }

            var scale = new GameObject("Balanca_Rodoviaria_Patio");
            scale.transform.SetParent(ext.transform, false);
            scale.transform.position = new Vector3(g2MaxX + 14.5f, 0f, northWallZ - 7.5f);
            Box("Balanca_Plataforma", scale.transform, new Vector3(0f, 0.03f, 0f),     new Vector3(14.0f, 0.06f, 3.4f), sidewalkMat, true);
            Box("Balanca_Borda_N",    scale.transform, new Vector3(0f, 0.06f, -1.72f), new Vector3(14.2f, 0.08f, 0.14f), p.Yellow, false);
            Box("Balanca_Borda_S",    scale.transform, new Vector3(0f, 0.06f,  1.72f), new Vector3(14.2f, 0.08f, 0.14f), p.Yellow, false);

            Box("Portico_Base_O",    scale.transform, new Vector3(-2.65f, 0.20f, -2.12f), new Vector3(0.54f, 0.40f, 0.54f), concreteMat, true);
            Box("Portico_Base_L",    scale.transform, new Vector3( 2.65f, 0.20f, -2.12f), new Vector3(0.54f, 0.40f, 0.54f), concreteMat, true);
            Box("Portico_Pilar_O",   scale.transform, new Vector3(-2.65f, 2.02f, -2.12f), new Vector3(0.22f, 3.76f, 0.22f), p.DarkFrame, true);
            Box("Portico_Pilar_L",   scale.transform, new Vector3( 2.65f, 2.02f, -2.12f), new Vector3(0.22f, 3.76f, 0.22f), p.DarkFrame, true);
            Box("Portico_Faixa_O",   scale.transform, new Vector3(-2.65f, 1.00f, -2.12f), new Vector3(0.25f, 0.36f, 0.25f), p.Yellow, false);
            Box("Portico_Faixa_L",   scale.transform, new Vector3( 2.65f, 1.00f, -2.12f), new Vector3(0.25f, 0.36f, 0.25f), p.Yellow, false);
            Box("Portico_Viga_Sup",  scale.transform, new Vector3( 0.00f, 3.82f, -2.12f), new Vector3(5.65f, 0.24f, 0.24f), p.DarkFrame, false);
            Box("Portico_Display",   scale.transform, new Vector3(-2.65f, 2.45f, -1.96f), new Vector3(0.62f, 0.34f, 0.14f), p.MonitorDark, false);
            Box("Portico_LED_Verde", scale.transform, new Vector3( 2.65f, 2.55f, -1.98f), new Vector3(0.18f, 0.18f, 0.08f), p.Green, false);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(scale.transform, "Placa_Balanca_Rodoviaria",
                new Vector3(0f, 3.82f, -2.12f), 0f, "BALANÇA RODOVIÁRIA · PESAGEM DE CARRETAS (60t)",
                new Color(0.08f, 0.30f, 0.56f), 4.95f, 0.60f, false, p);

            // =========================================================================
            // 9) GRADIL PERIMETRAL 100% FECHADO NOS 4 LADOS
            // =========================================================================
            BuildPerimeterFence(ext.transform, "Gradil_Perim_Norte", new Vector3(totalMidX, 0f, northLimitZ), totalW, 0f, p);
            BuildPerimeterFence(ext.transform, "Gradil_Perim_Sul",   new Vector3(totalMidX, 0f, southLimitZ), totalW, 0f, p);
            BuildPerimeterFence(ext.transform, "Gradil_Perim_Leste", new Vector3(eastLimitX, 0f, totalMidZ),  totalD, 90f, p);
            BuildPerimeterFence(ext.transform, "Gradil_Perim_Oeste", new Vector3(westLimitX, 0f, totalMidZ),  totalD, 90f, p);

            Debug.Log("[PraxisVirtual] Área Externa 360° Polida: Fachada G1 fechada, junção G1↔G2 vedada, calçada 360°, veículos 100% sólidos e Carrinho Esportivo tipo Golfe liberado sem EPI!");
        }

        // =========================================================================
        // FACHADA EXTERNA ARQUITETÔNICA DO GALPÃO 1 + FECHAMENTO DA JUNÇÃO G1 ↔ G2
        // =========================================================================
        private static void BuildHall1ExteriorCladding(Transform parent, float westX, float eastX, float northZ, float southZ,
            Material baseConcrete, Material upperMetal, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var clad = new GameObject("Fachada_Externa_Solida_Galpao1");
            clad.transform.SetParent(parent, false);

            float spanX = eastX - westX;
            float spanZ = southZ - northZ;
            float midX  = (westX + eastX) * 0.5f;
            float midZ  = (northZ + southZ) * 0.5f;

            // 1) Parede Externa SUL completa (de westX até eastX + 0.55 -> fecha 100% do G1 e a fresta G1↔G2!)
            BuildExteriorWallSegment(clad.transform, "Fach_G1_Sul", new Vector3(midX + 0.15f, 0f, southZ + 0.22f), spanX + 0.90f, 0f, 9.35f, baseConcrete, upperMetal, p.Yellow, true);

            // 2) Parede Externa OESTE em 2 segmentos deixando livre a Porta de Serviço Externa (Z ∈ [12.90..14.30]) p/ acesso rápido à Subestação nos fundos!
            float servMinZ = 12.90f, servMaxZ = 14.30f;
            BuildExteriorWallSegment(clad.transform, "Fach_G1_Oeste_N", new Vector3(westX - 0.22f, 0f, (northZ - 0.30f + servMinZ) * 0.5f),
                Mathf.Max(0.5f, servMinZ - (northZ - 0.30f)), 90f, 9.35f, baseConcrete, upperMetal, p.Yellow, true);
            BuildExteriorWallSegment(clad.transform, "Fach_G1_Oeste_S", new Vector3(westX - 0.22f, 0f, (servMaxZ + southZ + 0.30f) * 0.5f),
                Mathf.Max(0.5f, (southZ + 0.30f) - servMaxZ), 90f, 9.35f, baseConcrete, upperMetal, p.Yellow, true);
            Box("Verga_Ext_Servico_Oeste", clad.transform, new Vector3(westX - 0.22f, 5.95f, (servMinZ + servMaxZ) * 0.5f),
                new Vector3(0.32f, 6.80f, servMaxZ - servMinZ + 0.12f), upperMetal, false);

            // Porta de Serviço Metálica Abrível [E] ligando Manutenção diretamente ao lado de fora / Subestação 380V (Fundos)!
            // Batente profundo (0,90m) + requadros internos cobrem 100% os recortes serrilhados da parede corrugada + piso sinalizado!
            var svcDoor = new GameObject("Porta_Servico_Manut_Subestacao_Oeste");
            svcDoor.transform.SetParent(clad.transform, false);
            svcDoor.transform.position = new Vector3(westX - 0.18f, 0f, (servMinZ + servMaxZ) * 0.5f);
            Box("Svc_Bat_N",      svcDoor.transform, new Vector3(0.18f, 1.28f, -0.74f), new Vector3(0.92f, 2.58f, 0.14f), p.DarkFrame, true);
            Box("Svc_Bat_S",      svcDoor.transform, new Vector3(0.18f, 1.28f,  0.74f), new Vector3(0.92f, 2.58f, 0.14f), p.DarkFrame, true);
            Box("Svc_Bat_T",      svcDoor.transform, new Vector3(0.18f, 2.58f,  0.00f), new Vector3(0.92f, 0.16f, 1.62f), p.DarkFrame, false);
            Box("Svc_Requadro_N", svcDoor.transform, new Vector3(0.45f, 1.60f, -1.06f), new Vector3(0.28f, 3.20f, 0.58f), p.OfficeWall, false);
            Box("Svc_Requadro_S", svcDoor.transform, new Vector3(0.45f, 1.60f,  1.06f), new Vector3(0.28f, 3.20f, 0.58f), p.OfficeWall, false);
            Box("Svc_Requadro_T", svcDoor.transform, new Vector3(0.45f, 2.92f,  0.00f), new Vector3(0.28f, 0.58f, 1.64f), p.OfficeWall, false);
            // Passagem técnica demarcada com faixas amarelas NR-10 ligando Manutenção/MRO à Porta da Subestação 380V
            Box("Corredor_Tecnico_Sub_Piso",   svcDoor.transform, new Vector3(3.85f, 0.010f, 0f),     new Vector3(7.10f, 0.010f, 1.26f), p.DarkFrame, false);
            Box("Corredor_Tecnico_Sub_FaixaN", svcDoor.transform, new Vector3(3.85f, 0.014f, -0.60f), new Vector3(7.10f, 0.012f, 0.08f), p.Yellow, false);
            Box("Corredor_Tecnico_Sub_FaixaS", svcDoor.transform, new Vector3(3.85f, 0.014f,  0.60f), new Vector3(7.10f, 0.012f, 0.08f), p.Yellow, false);
            var svcHinge = new GameObject("Pivot_Porta_Servico_Oeste");
            svcHinge.transform.SetParent(svcDoor.transform, false);
            svcHinge.transform.localPosition = new Vector3(-0.10f, 0f, -0.66f);
            var svcLeaf = Box("Folha_Porta_Servico", svcHinge.transform, new Vector3(0f, 1.24f, 0.66f), new Vector3(0.08f, 2.46f, 1.32f), p.DarkFrame, true);
            Box("Svc_Faixa_Am", svcHinge.transform, new Vector3(-0.045f, 1.10f, 0.66f), new Vector3(0.02f, 0.16f, 1.24f), p.Yellow, false);
            Box("Svc_Macaneta", svcHinge.transform, new Vector3( 0.06f, 1.05f, 1.15f), new Vector3(0.08f, 0.16f, 0.06f), p.Steel, false);
            var svcOp = svcDoor.AddComponent<MezzanineDoorOpener>();
            svcOp.hingePivot = svcHinge.transform;
            svcOp.openYawDegrees = 95f;
            svcOp.openToastMessage = "Porta de Serviço ABERTA · Siga pela calçada externa até a Subestação 380V (Fundos Sul)!";
            svcOp.closeToastMessage = "Porta de Serviço FECHADA.";
            svcOp.blockingCollider = svcLeaf.GetComponent<Collider>();
            var svcInt = svcDoor.AddComponent<MvpInteractable>();
            svcInt.kind = InteractableKind.MezzanineDoor;
            svcInt.itemId = "Porta_Servico_Subestacao_Oeste";
            svcInt.displayLabel = "Abrir / Fechar Porta de Serviço · Acesso Subestação 380V (Fundos) [E]";
            svcInt.interactRadius = 2.8f;
            svcInt.mezzanineDoor = svcOp;
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(svcDoor.transform, "Placa_Porta_Servico_Sub",
                new Vector3(0.62f, 2.86f, 0f), 90f, "SAÍDA DE SERVIÇO · SUBESTAÇÃO 380V [E]",
                new Color(0.84f, 0.44f, 0.04f), 2.10f, 0.34f, false, p);

            // 3) Parede Externa NORTE segmentada deixando EXATAMENTE livres as 2 portas reais:
            //    - Saída de Emergência NR-23: X ∈ [-29.60 .. -27.80] (altura 2,70m)
            //    - Entrada Principal SENAI:   X ∈ [-13.70 .. -11.00] (altura 3,15m)
            //    E estende-se até eastX + 0.55m fechando 100% da fresta aberta vista no print 2!
            float emergMinX = -29.60f, emergMaxX = -27.80f;
            float entryMinX = -13.70f, entryMaxX = -11.00f;
            float zN = northZ - 0.22f;

            BuildExteriorWallSegment(clad.transform, "Fach_G1_Norte_O", new Vector3((westX - 0.30f + emergMinX) * 0.5f, 0f, zN),
                Mathf.Max(0.5f, emergMinX - (westX - 0.30f)), 0f, 9.35f, baseConcrete, upperMetal, p.Yellow, true);
            BuildExteriorWallSegment(clad.transform, "Fach_G1_Norte_C", new Vector3((emergMaxX + entryMinX) * 0.5f, 0f, zN),
                Mathf.Max(0.5f, entryMinX - emergMaxX), 0f, 9.35f, baseConcrete, upperMetal, p.Yellow, true);
            BuildExteriorWallSegment(clad.transform, "Fach_G1_Norte_L", new Vector3((entryMaxX + eastX + 0.55f) * 0.5f, 0f, zN),
                Mathf.Max(0.5f, (eastX + 0.55f) - entryMaxX), 0f, 9.35f, baseConcrete, upperMetal, p.Yellow, true);

            // Vergas superiores acima das 2 portas Norte (Y = 2.75..9.35 e Y = 3.15..9.35)
            Box("Verga_Ext_Emerg", clad.transform, new Vector3((emergMinX + emergMaxX) * 0.5f, 6.05f, zN), new Vector3(emergMaxX - emergMinX + 0.12f, 6.60f, 0.32f), upperMetal, false);
            Box("Verga_Ext_Entry", clad.transform, new Vector3((entryMinX + entryMaxX) * 0.5f, 6.25f, zN), new Vector3(entryMaxX - entryMinX + 0.12f, 6.20f, 0.32f), upperMetal, false);

            // Pilastras de acabamento nas esquinas e na junção G1↔G2 (acabamento arquitetônico limpo!)
            Box("Pilastra_Canto_NO",   clad.transform, new Vector3(westX - 0.22f, 4.68f, northZ - 0.22f), new Vector3(0.46f, 9.38f, 0.46f), p.DarkFrame, true);
            Box("Pilastra_Canto_SO",   clad.transform, new Vector3(westX - 0.22f, 4.68f, southZ + 0.22f), new Vector3(0.46f, 9.38f, 0.46f), p.DarkFrame, true);
            Box("Pilastra_Juncao_N",   clad.transform, new Vector3(eastX + 0.10f, 4.68f, northZ - 0.15f), new Vector3(0.65f, 9.38f, 0.58f), p.DarkFrame, true);
            Box("Pilastra_Juncao_S",   clad.transform, new Vector3(eastX + 0.10f, 4.68f, southZ + 0.15f), new Vector3(0.65f, 9.38f, 0.58f), p.DarkFrame, true);
            // Platibanda / Beiral superior contornando todo o Galpão 1 + Cobertura Metálica Contínua Vedada (ZERO céu azul aberto sobre o Lab. Smart 4.0 e junção G1↔G2!)
            Box("Platibanda_G1_N", clad.transform, new Vector3(midX, 9.40f, northZ - 0.28f), new Vector3(spanX + 1.0f, 0.28f, 0.48f), p.DarkFrame, false);
            Box("Platibanda_G1_S", clad.transform, new Vector3(midX, 9.40f, southZ + 0.28f), new Vector3(spanX + 1.0f, 0.28f, 0.48f), p.DarkFrame, false);
            Box("Platibanda_G1_O", clad.transform, new Vector3(westX - 0.28f, 9.40f, midZ),  new Vector3(0.48f, 0.28f, spanZ + 1.0f), p.DarkFrame, false);
            var g1Roof = Box("G1_Telhado_Continuo_Vedado", clad.transform, new Vector3(midX + 0.12f, 9.46f, midZ), new Vector3(spanX + 1.15f, 0.18f, spanZ + 1.15f), p.DarkFrame, false);
            var g1RoofRend = g1Roof.GetComponent<Renderer>();
            if (g1RoofRend != null) g1RoofRend.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void BuildExteriorWallSegment(Transform parent, string name, Vector3 pos, float length, float rotY, float height,
            Material baseConcrete, Material upperMetal, Material yellowMat, bool addCollider)
        {
            var w = new GameObject(name);
            w.transform.SetParent(parent, false);
            w.transform.localPosition = pos;
            w.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Box("Base_Concreto", w.transform, new Vector3(0f, 1.20f, 0f), new Vector3(length, 2.40f, 0.32f), baseConcrete, addCollider);
            Box("Painel_Sup",    w.transform, new Vector3(0f, 2.40f + (height - 2.40f) * 0.5f, 0f), new Vector3(length, height - 2.40f, 0.28f), upperMetal, addCollider);
            Box("Faixa_Seg_Ext", w.transform, new Vector3(0f, 1.05f, -0.17f), new Vector3(length, 0.12f, 0.02f), yellowMat, false);
            Box("Faixa_Seg_Int", w.transform, new Vector3(0f, 1.05f,  0.17f), new Vector3(length, 0.12f, 0.02f), yellowMat, false);
        }

        // =========================================================================
        // CARRO EXECUTIVO REALISTA (SEDAN & SUV — 100% SÓLIDO!)
        // =========================================================================
        private static void BuildRealisticParkedCar(Transform parent, string name, Vector3 pos, float rotY, bool isSuv,
            Material bodyMat, Material glassMat, Material chromeMat, Material tireMat, Material lampMat,
            IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var c = new GameObject(name);
            c.transform.SetParent(parent, false);
            c.transform.position = pos;
            c.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Mesh bodyMesh  = isSuv ? VehicleMeshFactory.GetSuvBodyMesh()  : VehicleMeshFactory.GetSedanBodyMesh();
            Mesh glassMesh = isSuv ? VehicleMeshFactory.GetSuvGlassMesh() : VehicleMeshFactory.GetSedanGlassMesh();
            VehicleMeshFactory.SpawnMeshPart("Carroceria", c.transform, bodyMesh,  Vector3.zero, bodyMat,  true);
            VehicleMeshFactory.SpawnMeshPart("Vidros_Cab", c.transform, glassMesh, Vector3.zero, glassMat, false);

            float bodyW = isSuv ? 1.92f : 1.82f;
            float frontZ = isSuv ? 2.24f : 2.22f;
            float rearZ  = isSuv ? -2.27f : -2.25f;
            float noseY  = isSuv ? 0.68f : 0.56f;
            float tailY  = isSuv ? 0.90f : 0.74f;

            Box("Parachoque_F", c.transform, new Vector3(0f, 0.34f, frontZ - 0.04f), new Vector3(bodyW + 0.03f, 0.24f, 0.16f), p.DarkFrame, false);
            Box("Parachoque_T", c.transform, new Vector3(0f, 0.36f, rearZ + 0.04f),  new Vector3(bodyW + 0.03f, 0.24f, 0.16f), p.DarkFrame, false);
            Box("Grade_Frontal", c.transform, new Vector3(0f, noseY, frontZ),        new Vector3(0.92f, 0.22f, 0.04f), p.MonitorDark, false);
            Box("Grade_Friso_1", c.transform, new Vector3(0f, noseY + 0.05f, frontZ + 0.02f), new Vector3(0.86f, 0.03f, 0.02f), chromeMat, false);
            Box("Grade_Friso_2", c.transform, new Vector3(0f, noseY - 0.05f, frontZ + 0.02f), new Vector3(0.86f, 0.03f, 0.02f), chromeMat, false);
            Box("Placa_Frente",  c.transform, new Vector3(0f, 0.38f, frontZ + 0.05f), new Vector3(0.46f, 0.13f, 0.02f), p.CeilingWhite, false);
            Box("Placa_Traseira",c.transform, new Vector3(0f, 0.52f, rearZ - 0.04f),  new Vector3(0.46f, 0.13f, 0.02f), p.CeilingWhite, false);

            for (int side = -1; side <= 1; side += 2)
            {
                Box($"Farol_{side}",     c.transform, new Vector3(side * (bodyW * 0.36f), noseY + 0.06f, frontZ - 0.02f), new Vector3(0.38f, 0.14f, 0.08f), lampMat, false);
                Box($"Lanterna_{side}",  c.transform, new Vector3(side * (bodyW * 0.36f), tailY,         rearZ + 0.02f),  new Vector3(0.42f, 0.14f, 0.08f), p.Red, false);
                Box($"Retrov_H_{side}",  c.transform, new Vector3(side * (bodyW * 0.50f + 0.05f), isSuv ? 1.12f : 0.96f, 0.72f), new Vector3(0.12f, 0.04f, 0.05f), p.DarkFrame, false);
                Box($"Retrov_C_{side}",  c.transform, new Vector3(side * (bodyW * 0.50f + 0.13f), isSuv ? 1.15f : 0.99f, 0.70f), new Vector3(0.14f, 0.11f, 0.09f), bodyMat, false);
                Box($"Mac_F_{side}",     c.transform, new Vector3(side * (bodyW * 0.505f), isSuv ? 0.98f : 0.80f,  0.22f), new Vector3(0.03f, 0.04f, 0.18f), chromeMat, false);
                Box($"Mac_T_{side}",     c.transform, new Vector3(side * (bodyW * 0.505f), isSuv ? 0.98f : 0.80f, -0.55f), new Vector3(0.03f, 0.04f, 0.18f), chromeMat, false);
                if (isSuv)
                    Box($"Rack_Teto_{side}", c.transform, new Vector3(side * 0.68f, 1.71f, -0.60f), new Vector3(0.05f, 0.07f, 1.90f), chromeMat, false);
            }

            float wheelR = isSuv ? 0.37f : 0.33f;
            float[] wx = { -(bodyW * 0.50f - 0.04f), (bodyW * 0.50f - 0.04f) };
            float[] wz = { -1.34f, 1.36f };
            for (int i = 0; i < 2; i++)
            {
                for (int j = 0; j < 2; j++)
                {
                    float s = i == 0 ? -1f : 1f;
                    Cyl($"Pneu_{i}_{j}", c.transform, new Vector3(wx[i], wheelR, wz[j]),
                        new Vector3(wheelR * 2f, 0.13f, wheelR * 2f), tireMat, false, Quaternion.Euler(0f, 0f, 90f));
                    Cyl($"Aro_{i}_{j}",  c.transform, new Vector3(wx[i] + s * 0.03f, wheelR, wz[j]),
                        new Vector3(wheelR * 1.28f, 0.132f, wheelR * 1.28f), chromeMat, false, Quaternion.Euler(0f, 0f, 90f));
                    Cyl($"Cubo_{i}_{j}", c.transform, new Vector3(wx[i] + s * 0.05f, wheelR, wz[j]),
                        new Vector3(wheelR * 0.42f, 0.135f, wheelR * 0.42f), p.DarkFrame, false, Quaternion.Euler(0f, 0f, 90f));
                }
            }
        }

        // =========================================================================
        // CARRINHO ELÉTRICO ESPORTIVO TIPO GOLFE (MODELADO PELA REFERÊNCIA ENVIADA!)
        // =========================================================================
        private static void BuildSportElectricGolfCart(Transform parent, Vector3 worldPos, float rotY,
            Material bodyWhite, Material seatWhite, Material blackTrim, Material chromeMat, Material tireMat,
            Material glassDark, Material lampGlowMat, Material amberLedMat, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var cart = new GameObject("Carrinho_Eletrico_Golf_PRAXIS");
            cart.transform.SetParent(parent, false);
            cart.transform.position = worldPos;
            cart.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            var drive = cart.AddComponent<GolfCartDrivable>();
            drive.driverSeatOffset = new Vector3(-0.31f, 0.28f, -0.14f);

            // 1) Chassi elevado off-road + Suspensão dianteira A-arm visível + Estribo lateral preto!
            Box("Chassi_Base",      cart.transform, new Vector3(0f, 0.36f,  0.00f), new Vector3(1.12f, 0.10f, 2.52f), blackTrim, true);
            Box("Assoalho_Tapete",  cart.transform, new Vector3(0f, 0.42f,  0.06f), new Vector3(1.14f, 0.04f, 1.38f), tireMat, false);
            Box("Protetor_Carter",  cart.transform, new Vector3(0f, 0.44f,  1.34f), new Vector3(0.68f, 0.24f, 0.14f), blackTrim, false);
            Box("Parachoque_Tras",  cart.transform, new Vector3(0f, 0.40f, -1.36f), new Vector3(1.18f, 0.14f, 0.16f), blackTrim, false);
            // Braços da suspensão dianteira & molas helicoidais visíveis entre as rodas!
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = Box($"Braco_Susp_{side}", cart.transform, new Vector3(side * 0.38f, 0.32f, 0.92f), new Vector3(0.46f, 0.05f, 0.10f), blackTrim, false);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, side * -8f);
                Cyl($"Mola_Susp_{side}", cart.transform, new Vector3(side * 0.44f, 0.50f, 0.92f), new Vector3(0.08f, 0.18f, 0.08f), p.DarkFrame, false);
                // Estribo / soleira esportiva lateral preta
                Box($"Soleira_Lat_{side}", cart.transform, new Vector3(side * 0.62f, 0.38f, 0.06f), new Vector3(0.14f, 0.07f, 1.18f), blackTrim, false);
            }

            // 2) Carenagem esportiva branca esculpida (Capô curvo + Traseira + Teto Capota abaulado!)
            VehicleMeshFactory.SpawnMeshPart("Carenagem_Capo",    cart.transform, VehicleMeshFactory.GetGolfCartNoseMesh(),     Vector3.zero, bodyWhite, true);
            VehicleMeshFactory.SpawnMeshPart("Carenagem_Traseira",cart.transform, VehicleMeshFactory.GetGolfCartRearBodyMesh(), Vector3.zero, bodyWhite, true);
            VehicleMeshFactory.SpawnMeshPart("Teto_Capota_Curva", cart.transform, VehicleMeshFactory.GetGolfCartCanopyMesh(),   Vector3.zero, bodyWhite, false);
            Box("Teto_Forro_Preto", cart.transform, new Vector3(0f, 1.925f, -0.18f), new Vector3(1.18f, 0.03f, 1.90f), blackTrim, false);

            // 3) GRADE ESPORTIVA PRETA V-CHEVRON COM FRISOS PRATA (Idêntica à foto de referência!)
            var grBg = Box("Grade_Esportiva_Fundo", cart.transform, new Vector3(0f, 0.72f, 1.375f), new Vector3(0.66f, 0.42f, 0.05f), blackTrim, false);
            grBg.transform.localRotation = Quaternion.Euler(-11f, 0f, 0f);
            for (int row = 0; row < 4; row++)
            {
                float gy = 0.58f + row * 0.095f;
                float gw = 0.22f + row * 0.09f;
                var slatL = Box($"Chevron_L_{row}", cart.transform, new Vector3(-gw * 0.48f, gy, 1.395f - row * 0.015f), new Vector3(gw, 0.025f, 0.025f), chromeMat, false);
                slatL.transform.localRotation = Quaternion.Euler(-11f, 0f, -16f);
                var slatR = Box($"Chevron_R_{row}", cart.transform, new Vector3( gw * 0.48f, gy, 1.395f - row * 0.015f), new Vector3(gw, 0.025f, 0.025f), chromeMat, false);
                slatR.transform.localRotation = Quaternion.Euler(-11f, 0f,  16f);
            }
            // Molduras diagonais cromadas laterais da grade
            var trimL = Box("Grade_Mold_E", cart.transform, new Vector3(-0.34f, 0.72f, 1.38f), new Vector3(0.035f, 0.42f, 0.03f), chromeMat, false);
            trimL.transform.localRotation = Quaternion.Euler(-11f, 0f, -15f);
            var trimR = Box("Grade_Mold_D", cart.transform, new Vector3( 0.34f, 0.72f, 1.38f), new Vector3(0.035f, 0.42f, 0.03f), chromeMat, false);
            trimR.transform.localRotation = Quaternion.Euler(-11f, 0f,  15f);

            // 4) FARÓIS LED FUMÊ AGRESSIVOS + LUZES SPOT REAIS + PARA-LAMAS ESPORTIVOS PRETOS SOBRE AS 4 RODAS!
            for (int side = -1; side <= 1; side += 2)
            {
                // Farol dianteiro fumê inclinado com filete LED brilhante!
                var hlHousing = Box($"Farol_Mascara_{side}", cart.transform, new Vector3(side * 0.44f, 0.86f, 1.30f), new Vector3(0.32f, 0.13f, 0.10f), glassDark, false);
                hlHousing.transform.localRotation = Quaternion.Euler(-8f, side * 14f, side * 6f);
                var lens = Box($"Farol_LED_{side}", cart.transform, new Vector3(side * 0.44f, 0.85f, 1.35f), new Vector3(0.24f, 0.06f, 0.03f), lampGlowMat, false);
                lens.transform.localRotation = Quaternion.Euler(-8f, side * 14f, side * 6f);
                drive.headlightLensRenderers.Add(lens.GetComponent<Renderer>());

                var spotGo = new GameObject($"Spot_Farol_{side}");
                spotGo.transform.SetParent(cart.transform, false);
                spotGo.transform.localPosition = new Vector3(side * 0.44f, 0.86f, 1.42f);
                spotGo.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
                var sl = spotGo.AddComponent<Light>();
                sl.type = LightType.Spot;
                sl.color = new Color(1.0f, 0.97f, 0.88f);
                sl.intensity = 20f;
                sl.range = 22f;
                sl.spotAngle = 54f;
                sl.shadows = LightShadows.None;
                drive.headlightSpots.Add(sl);

                // Lanternas traseiras LED
                Box($"Lanterna_T_{side}", cart.transform, new Vector3(side * 0.46f, 0.72f, -1.34f), new Vector3(0.22f, 0.10f, 0.04f), p.Red, false);

                // Para-lamas (Fender Flares) esportivos pretos sobre rodas dianteiras e traseiras!
                Box($"Paralama_F_Top_{side}",  cart.transform, new Vector3(side * 0.64f, 0.74f,  0.94f), new Vector3(0.22f, 0.06f, 0.56f), blackTrim, false);
                var pfFront = Box($"Paralama_F_Fr_{side}", cart.transform, new Vector3(side * 0.64f, 0.66f, 1.24f), new Vector3(0.22f, 0.06f, 0.22f), blackTrim, false);
                pfFront.transform.localRotation = Quaternion.Euler(36f, 0f, 0f);
                var pfRear = Box($"Paralama_F_Tr_{side}", cart.transform, new Vector3(side * 0.64f, 0.64f, 0.62f), new Vector3(0.22f, 0.06f, 0.24f), blackTrim, false);
                pfRear.transform.localRotation = Quaternion.Euler(-40f, 0f, 0f);

                Box($"Paralama_T_Top_{side}",  cart.transform, new Vector3(side * 0.64f, 0.74f, -0.84f), new Vector3(0.22f, 0.06f, 0.56f), blackTrim, false);
                var ptFront = Box($"Paralama_T_Fr_{side}", cart.transform, new Vector3(side * 0.64f, 0.64f, -0.52f), new Vector3(0.22f, 0.06f, 0.24f), blackTrim, false);
                ptFront.transform.localRotation = Quaternion.Euler(38f, 0f, 0f);
            }

            // 5) COLUNAS PRETAS INCLINADAS (A-PILLARS), PARA-BRISA BIPARTIDO INCLINADO & RETROVISORES COM SETA ÂMBAR!
            for (int side = -1; side <= 1; side += 2)
            {
                var colF = Box($"Col_A_{side}", cart.transform, new Vector3(side * 0.55f, 1.44f, 0.45f), new Vector3(0.05f, 1.02f, 0.055f), blackTrim, false);
                colF.transform.localRotation = Quaternion.Euler(-13f, 0f, 0f);
                var colT = Box($"Col_C_{side}", cart.transform, new Vector3(side * 0.55f, 1.44f, -0.96f), new Vector3(0.05f, 1.04f, 0.05f), blackTrim, false);
                colT.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);

                // Retrovisor externo esportivo na coluna A com filete de seta LED âmbar (como na referência!)
                Box($"Retrov_Braco_{side}", cart.transform, new Vector3(side * 0.64f, 1.62f, 0.46f), new Vector3(0.16f, 0.045f, 0.045f), blackTrim, false);
                Box($"Retrov_Corpo_{side}", cart.transform, new Vector3(side * 0.73f, 1.65f, 0.45f), new Vector3(0.14f, 0.22f, 0.08f), blackTrim, false);
                Box($"Retrov_Seta_{side}",  cart.transform, new Vector3(side * 0.73f, 1.69f, 0.495f), new Vector3(0.09f, 0.03f, 0.015f), amberLedMat, false);
            }
            // Para-brisa transparente inclinado com linha central dobrável (split windshield) + barra superior!
            var ws = Box("ParaBrisa_Inclinado", cart.transform, new Vector3(0f, 1.45f, 0.45f), new Vector3(1.06f, 0.90f, 0.025f), p.AcrylicClear, false);
            ws.transform.localRotation = Quaternion.Euler(-13f, 0f, 0f);
            var wsSplit = Box("ParaBrisa_Friso_Meio", cart.transform, new Vector3(0f, 1.44f, 0.455f), new Vector3(1.08f, 0.025f, 0.032f), blackTrim, false);
            wsSplit.transform.localRotation = Quaternion.Euler(-13f, 0f, 0f);
            Box("Barra_Topo_Frente", cart.transform, new Vector3(0f, 1.88f, 0.36f), new Vector3(1.12f, 0.05f, 0.05f), blackTrim, false);

            // 6) PAINEL MODERNO + VOLANTE ESPORTIVO 3 RAIOS + BANCOS BRANCOS ACOLCHOADOS COM ENCOSTO DE CABEÇA!
            Box("Painel_Console", cart.transform, new Vector3(0f, 0.96f, 0.44f), new Vector3(1.12f, 0.22f, 0.28f), blackTrim, false);
            Box("Tela_Digital",   cart.transform, new Vector3(-0.31f, 1.00f, 0.30f), new Vector3(0.24f, 0.11f, 0.02f), p.Cyan, false);
            Cyl("Coluna_Dir",     cart.transform, new Vector3(-0.31f, 0.80f, 0.38f), new Vector3(0.055f, 0.34f, 0.055f), blackTrim, false, Quaternion.Euler(-28f, 0f, 0f));

            var wheelPivot = new GameObject("Volante_Pivot");
            wheelPivot.transform.SetParent(cart.transform, false);
            wheelPivot.transform.localPosition = new Vector3(-0.31f, 1.06f, 0.22f);
            wheelPivot.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            Cyl("Volante_Aro",    wheelPivot.transform, Vector3.zero, new Vector3(0.35f, 0.024f, 0.35f), blackTrim, false, Quaternion.Euler(90f, 0f, 0f));
            Box("Volante_RaioH",  wheelPivot.transform, new Vector3(0f, 0f, -0.01f), new Vector3(0.30f, 0.04f, 0.025f), chromeMat, false);
            Box("Volante_RaioV",  wheelPivot.transform, new Vector3(0f, -0.08f, -0.01f), new Vector3(0.045f, 0.14f, 0.025f), chromeMat, false);
            Cyl("Volante_Miolo",  wheelPivot.transform, new Vector3(0f, 0f, -0.018f), new Vector3(0.11f, 0.036f, 0.11f), blackTrim, false, Quaternion.Euler(90f, 0f, 0f));
            drive.steeringWheelTransform = wheelPivot.transform;

            // 2 Bancos individuais dianteiros brancos + encostos de cabeça separados + banco traseiro + apoios de braço!
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * 0.30f;
                Box($"Assento_F_{side}",   cart.transform, new Vector3(sx, 0.82f, -0.14f), new Vector3(0.48f, 0.14f, 0.48f), seatWhite, false);
                var bk = Box($"Encosto_F_{side}", cart.transform, new Vector3(sx, 1.14f, -0.36f), new Vector3(0.46f, 0.48f, 0.12f), seatWhite, false);
                bk.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
                // Encosto de cabeça separado com hastes cromadas (como na foto!)
                Cyl($"Haste_Cab_L_{side}", cart.transform, new Vector3(sx - 0.08f, 1.40f, -0.40f), new Vector3(0.018f, 0.06f, 0.018f), chromeMat, false);
                Cyl($"Haste_Cab_R_{side}", cart.transform, new Vector3(sx + 0.08f, 1.40f, -0.40f), new Vector3(0.018f, 0.06f, 0.018f), chromeMat, false);
                Box($"Encosto_Cab_{side}", cart.transform, new Vector3(sx, 1.49f, -0.40f), new Vector3(0.32f, 0.16f, 0.10f), seatWhite, false);
                // Alça / apoio lateral preto
                Box($"Apoio_Lat_{side}",   cart.transform, new Vector3(side * 0.56f, 0.98f, -0.22f), new Vector3(0.055f, 0.055f, 0.46f), blackTrim, false);
                Box($"Alca_Tras_{side}",   cart.transform, new Vector3(side * 0.56f, 1.08f, -1.04f), new Vector3(0.055f, 0.28f, 0.055f), blackTrim, false);
            }
            Box("Assento_Tras",    cart.transform, new Vector3(0f, 0.94f, -0.90f), new Vector3(1.06f, 0.13f, 0.46f), seatWhite, false);
            Box("Encosto_Tras",    cart.transform, new Vector3(0f, 1.24f, -0.66f), new Vector3(1.02f, 0.42f, 0.10f), seatWhite, false);
            Box("Apoio_Pe_Tras",   cart.transform, new Vector3(0f, 0.42f, -1.42f), new Vector3(1.02f, 0.05f, 0.28f), blackTrim, false);

            // 7) 4 RODAS OFF-ROAD ROBUSTAS COM ARO LIGA LEVE USINADO DE 5 RAIOS (esterçam e giram ao dirigir!)
            float[] wx = { -0.64f, 0.64f };
            float[] wz = {  0.94f, -0.84f };
            for (int f = 0; f < 2; f++)
            {
                bool isFront = (f == 0);
                for (int s = 0; s < 2; s++)
                {
                    float sideSign = s == 0 ? -1f : 1f;
                    var steerPivot = new GameObject($"Roda_Pivot_{(isFront ? "F" : "T")}_{(s == 0 ? "E" : "D")}");
                    steerPivot.transform.SetParent(cart.transform, false);
                    steerPivot.transform.localPosition = new Vector3(wx[s], 0.28f, wz[f]);

                    var rollNode = new GameObject("Roll");
                    rollNode.transform.SetParent(steerPivot.transform, false);
                    // Pneu largo todo-terreno (Ø 0,56m × largura 0,24m)
                    Cyl("Pneu",     rollNode.transform, Vector3.zero, new Vector3(0.56f, 0.125f, 0.56f), tireMat, false, Quaternion.Euler(0f, 0f, 90f));
                    Cyl("Aro_Base", rollNode.transform, new Vector3(sideSign * 0.020f, 0f, 0f), new Vector3(0.34f, 0.122f, 0.34f), blackTrim, false, Quaternion.Euler(0f, 0f, 90f));
                    Cyl("Aro_Borda",rollNode.transform, new Vector3(sideSign * 0.025f, 0f, 0f), new Vector3(0.32f, 0.118f, 0.32f), chromeMat, false, Quaternion.Euler(0f, 0f, 90f));
                    Cyl("Aro_Fundo",rollNode.transform, new Vector3(sideSign * 0.032f, 0f, 0f), new Vector3(0.27f, 0.116f, 0.27f), blackTrim, false, Quaternion.Euler(0f, 0f, 90f));
                    // 5 raios esportivos prateados usinados!
                    for (int sp = 0; sp < 5; sp++)
                    {
                        var spoke = Box($"Raio_{sp}", rollNode.transform, new Vector3(sideSign * 0.128f, 0f, 0f), new Vector3(0.02f, 0.28f, 0.032f), chromeMat, false);
                        spoke.transform.localRotation = Quaternion.Euler(sp * 36f, 0f, 0f);
                    }
                    Cyl("Cubo_Centro", rollNode.transform, new Vector3(sideSign * 0.045f, 0f, 0f), new Vector3(0.09f, 0.11f, 0.09f), chromeMat, false, Quaternion.Euler(0f, 0f, 90f));

                    drive.wheelRollNodes.Add(rollNode.transform);
                    if (isFront && s == 0) drive.frontLeftSteerPivot  = steerPivot.transform;
                    if (isFront && s == 1) drive.frontRightSteerPivot = steerPivot.transform;
                }
            }

            // Interação [E] SEM exigência de EPI!
            var inter = cart.AddComponent<MvpInteractable>();
            inter.kind = InteractableKind.GolfCartDrive;
            inter.itemId = "Carrinho_Eletrico_Golf_PRAXIS";
            inter.displayLabel = "Dirigir Carrinho Elétrico PRAXIS · Passeio Externo 360° [E] (Não requer EPI)";
            inter.interactRadius = 3.2f;
            inter.golfCart = drive;
        }

        // =========================================================================
        // ÁRVORE ORNAMENTAL REALISTA MULTI-COPA EM CANTEIRO DE CONCRETO
        // =========================================================================
        private static void BuildRealisticOrnamentalTree(Transform parent, string name, Vector3 pos,
            Material trunk, Material darkLeaf, Material midLeaf, Material lightLeaf, Material planterMat, int seed)
        {
            var t = new GameObject(name);
            t.transform.SetParent(parent, false);
            t.transform.position = pos;
            t.transform.rotation = Quaternion.Euler(0f, (seed * 47) % 360, 0f);

            Cyl("Canteiro_Borda", t.transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.55f, 0.12f, 1.55f), planterMat, true);
            Cyl("Tronco_Base",    t.transform, new Vector3(0f, 1.35f, 0f), new Vector3(0.32f, 1.35f, 0.32f), trunk, true);
            Cyl("Galho_1",        t.transform, new Vector3(0.38f, 2.30f,  0.18f), new Vector3(0.14f, 0.65f, 0.14f), trunk, false, Quaternion.Euler(14f, 0f, -34f));
            Cyl("Galho_2",        t.transform, new Vector3(-0.34f, 2.38f, -0.22f), new Vector3(0.13f, 0.62f, 0.13f), trunk, false, Quaternion.Euler(-16f, 0f, 32f));

            (Vector3 p3, Vector3 sc, Material m)[] clusters =
            {
                (new Vector3( 0.00f, 3.35f,  0.00f), new Vector3(2.55f, 1.90f, 2.55f), darkLeaf),
                (new Vector3( 0.82f, 3.10f,  0.42f), new Vector3(1.85f, 1.48f, 1.85f), midLeaf),
                (new Vector3(-0.78f, 3.22f, -0.38f), new Vector3(1.90f, 1.52f, 1.90f), midLeaf),
                (new Vector3( 0.22f, 4.10f, -0.24f), new Vector3(1.95f, 1.55f, 1.95f), lightLeaf),
                (new Vector3(-0.35f, 3.72f,  0.76f), new Vector3(1.62f, 1.34f, 1.62f), lightLeaf)
            };
            for (int i = 0; i < clusters.Length; i++)
            {
                var sp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sp.name = $"Copa_{i + 1}";
                sp.transform.SetParent(t.transform, false);
                sp.transform.localPosition = clusters[i].p3;
                sp.transform.localScale = clusters[i].sc;
                Object.DestroyImmediate(sp.GetComponent<Collider>());
                sp.GetComponent<Renderer>().sharedMaterial = clusters[i].m;
            }
        }

        private static void BuildExteriorLedLampPost(Transform parent, string name, Vector3 pos, float rotY,
            Material lampGlowMat, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var lp = new GameObject(name);
            lp.transform.SetParent(parent, false);
            lp.transform.position = pos;
            lp.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            Cyl("Haste", lp.transform, new Vector3(0f, 3.4f, 0f), new Vector3(0.12f, 3.4f, 0.12f), p.DarkFrame, true);
            Box("Braco", lp.transform, new Vector3(0f, 6.7f, 0.65f), new Vector3(0.10f, 0.10f, 1.40f), p.DarkFrame, false);
            Box("Lum",   lp.transform, new Vector3(0f, 6.62f, 1.15f), new Vector3(0.32f, 0.06f, 0.68f), lampGlowMat, false);
        }

        private static void BuildPerimeterFence(Transform parent, string name, Vector3 pos, float len, float rotY,
            IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var f = new GameObject(name);
            f.transform.SetParent(parent, false);
            f.transform.position = pos;
            f.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            Box("Mureta", f.transform, new Vector3(0f, 0.25f, 0f), new Vector3(len, 0.50f, 0.22f), p.DarkFrame, true);
            Box("Gradil", f.transform, new Vector3(0f, 1.45f, 0f), new Vector3(len, 1.90f, 0.08f), p.AcrylicClear, true);
            Box("BarraT", f.transform, new Vector3(0f, 2.40f, 0f), new Vector3(len, 0.08f, 0.12f), p.DarkFrame, false);
            int posts = Mathf.Max(2, Mathf.RoundToInt(len / 8f));
            for (int i = 0; i <= posts; i++)
            {
                float px = Mathf.Lerp(-len * 0.5f, len * 0.5f, i / (float)posts);
                Box($"Poste_{i}", f.transform, new Vector3(px, 1.25f, 0f), new Vector3(0.14f, 2.50f, 0.14f), p.DarkFrame, false);
            }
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

        private static Material LoadOrCreateExtMat(string matName, string texAssetPath)
        {
            AssetDatabase.ImportAsset(texAssetPath, ImportAssetOptions.ForceSynchronousImport);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texAssetPath);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            string dir = "Assets/_Project/Materials/Exterior";
            if (!AssetDatabase.IsValidFolder(dir))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials")) AssetDatabase.CreateFolder("Assets/_Project", "Materials");
                AssetDatabase.CreateFolder("Assets/_Project/Materials", "Exterior");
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
            Object.DestroyImmediate(q.GetComponent<Collider>());
            if (mat != null) q.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
