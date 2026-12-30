using System;
using System.IO;
using PraxisVirtual.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UObject = UnityEngine.Object;

namespace PraxisVirtual.Editor
{
    /// <summary>
    /// Construtor arquitetônico e industrial de alta densidade para o PraxisVirtual Pro (Unity 6 URP):
    /// - Encaixa o Building.prefab real do Unity Warehouse (escadas, escritório 2º andar, eletrocalhas, claraboias, docas)
    /// - Constrói sala fechada envidraçada do CCO 4.0 com forro, luzes de escritório, consoles L e SCADA 4K nítido
    /// - Acopla máquinas industriais reais às 3 linhas (Portal Óptico Poka-Yoke, Injetora SMED, Célula Robótica 6-eixos NR-12)
    /// - Monta Subestação 380V gradeada + Compressor + Tubulações NBR 6493 + Guard-Rails + Extintores + 8 Placas Aéreas HD!
    /// </summary>
    public static class IndustrialFactoryDetailsBuilder
    {
        private const string UwBgPref = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Background/Prefabs";
        private const string UfBgPref = "Assets/UnityFactorySceneHDRP/Scene_Factory/Background/Prefabs";
        private const string UfMovPref = "Assets/UnityFactorySceneHDRP/Scene_Factory/Movable/Prefabs";

        public sealed class DetailPalette
        {
            public Material Steel;
            public Material DarkFrame;
            public Material OfficeWall;
            public Material OfficeGlass;
            public Material OfficeFloor;
            public Material CeilingWhite;
            public Material DeskWood;
            public Material MonitorDark;
            public Material ScreenGlow;
            public Material LockerSteel;
            public Material MachineBlue;
            public Material RobotOrange;
            public Material Yellow;
            public Material Red;
            public Material Green;
            public Material Blue;
            public Material Cyan;
            public Material PipeBlue;
            public Material PipeRed;
            public Material AcrylicClear;
            public Material SkylightEmissive;
        }

        // =========================================================================
        // 1. INTEGRAÇÃO DO BUILDING.PREFAB REAL (UNITY WAREHOUSE) ALINHADO 68x44m
        // =========================================================================

        public static bool TryBuildRealWarehouseShell(Transform envParent, SimulationRunner runner,
            JotaRadioClient jota, RuntimeAnimatorController acIdle, RuntimeAnimatorController acTablet,
            DetailPalette p, out Bounds outBuildingBounds)
        {
            outBuildingBounds = new Bounds(new Vector3(0f, 4.5f, 0.5f), new Vector3(77.7f, 9f, 44f));
            var buildingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UwBgPref}/Building.prefab");
            if (buildingPrefab == null) return false;

            var shellRoot = new GameObject("Galpao_Real_UnityWarehouse");
            shellRoot.transform.SetParent(envParent, false);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(buildingPrefab);
            inst.name = "Building_Real_Mesh";
            // Desempacota o prefab do galpão ANTES de rotacionar, alinhar e recortar vãos
            // para que o Unity nunca reverta nem perca as submalhas recortadas!
            if (PrefabUtility.IsPartOfPrefabInstance(inst))
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(shellRoot.transform, false);
            // Rotaciona +90° para alinhar o eixo longo (~77m) em X e o eixo curto (~44m) em Z
            // e posicionar o escritório envidraçado nativo no canto Noroeste!
            inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localScale = Vector3.one;

            // Desativa Skybox dome HDRP interno e evita bloqueio da luz solar nas claraboias/vidros
            Bounds b = new Bounds();
            bool hasBounds = false;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                string low = t.name.ToLowerInvariant();
                if (low.Contains("skybox"))
                {
                    t.gameObject.SetActive(false);
                    continue;
                }
                if (low.Contains("outside"))
                {
                    t.gameObject.SetActive(false);
                    continue;
                }
                // Item #12: Desativa fossos metálicos antigos de niveladora de doca (FloorSteel_*) no piso do Galpão 1
                // (as docas agora ficam no Galpão 2 — Logística!)
                if (low.Contains("floorsteel"))
                {
                    t.gameObject.SetActive(false);
                    continue;
                }

                var rend = t.GetComponent<Renderer>();
                if (rend == null) continue;

                bool isLightOrGlass = low.Contains("glass") || low.Contains("toplight") || low.Contains("light");
                if (rend.sharedMaterials != null)
                {
                    foreach (var mat in rend.sharedMaterials)
                    {
                        if (mat == null) continue;
                        string mn = mat.name.ToLowerInvariant();
                        if (mn.Contains("glass") || mn.Contains("toplight") || mn.Contains("light"))
                            isLightOrGlass = true;
                    }
                }
                if (isLightOrGlass)
                {
                    rend.shadowCastingMode = ShadowCastingMode.Off;
                }

                // Acumula bounds apenas da estrutura principal do galpão (ignora objetos minúsculos ou remotos)
                if (!hasBounds)
                {
                    b = rend.bounds;
                    hasBounds = true;
                }
                else
                {
                    b.Encapsulate(rend.bounds);
                }
            }

            // Ajusta escala suave e centralização exata sobre [-34..+34, 0..9.5, -21.5..+22.5]
            Bounds finalBuildingBounds = new Bounds(new Vector3(0f, 4.5f, 0.5f), new Vector3(68f, 9f, 44f));
            if (hasBounds && b.size.x > 10f && b.size.z > 10f)
            {
                float sx = Mathf.Clamp(69.0f / b.size.x, 0.85f, 1.35f);
                float sz = Mathf.Clamp(45.0f / b.size.z, 0.85f, 1.35f);
                inst.transform.localScale = new Vector3(sx, 1.0f, sz);

                // Recalcula bounds após escala para cravar o TOPO DO PISO REAL (Floor_001) exatamente em Y = 0.000m (zero pés afundados!)
                Bounds b2 = new Bounds();
                bool h2 = false;
                Renderer floorRend = null;
                foreach (var rend in inst.GetComponentsInChildren<Renderer>(false))
                {
                    if (!rend.gameObject.activeInHierarchy) continue;
                    string rn = rend.name.ToLowerInvariant();
                    if (floorRend == null && rn.StartsWith("floor_")) floorRend = rend;
                    if (!h2) { b2 = rend.bounds; h2 = true; }
                    else b2.Encapsulate(rend.bounds);
                }
                if (h2)
                {
                    // Garante que o piso real (Floor_001) fique cravado em Y = 0.000m (nunca usa b2.min.y de fundação abaixo do piso!)
                    float groundRefY = (floorRend != null && floorRend.bounds.size.y < 0.25f) ? floorRend.bounds.max.y : 0f;
                    Vector3 offset = new Vector3(-b2.center.x, -groundRefY, 0.5f - b2.center.z);
                    inst.transform.position += offset;
                    b2.center += offset;
                    finalBuildingBounds = b2;
                    Debug.Log($"[PraxisVirtual] Building.prefab real alinhado com piso exato em Y=0 (groundRefY={groundRefY:0.000})! Limites X:[{b2.min.x:0.0}..{b2.max.x:0.0}] Z:[{b2.min.z:0.0}..{b2.max.z:0.0}]");
                }
            }

            // Cap contínuo sólido sobre TODOS os recortes dos fossos FloorSteel desativados + Laje-Ponte Contínua na Passagem Leste G1↔G2!
            Shader capLit = Shader.Find("Universal Render Pipeline/Lit");
            if (capLit == null) capLit = Shader.Find("Standard");
            Material cleanFloorCap = new Material(capLit);
            cleanFloorCap.SetColor("_BaseColor", new Color(0.52f, 0.54f, 0.57f, 1f));
            cleanFloorCap.SetFloat("_Smoothness", 0.18f);

            // Laje contínua nivelada (topo em Y = +0.002m, abaixo das faixas de piso em Y = +0.015m) selando integralmente os fossos antigos de doca na divisa G1↔G2 e todo o canto NE!
            float bridgeMinX = finalBuildingBounds.max.x - 5.4f;
            float bridgeMaxX = finalBuildingBounds.max.x + 1.2f;
            float bridgeMinZ = finalBuildingBounds.min.z;
            float bridgeMaxZ = 14.8f;
            Box("Piso_Ponte_Passagem_G1_G2", shellRoot.transform,
                new Vector3((bridgeMinX + bridgeMaxX) * 0.5f, -0.14f, (bridgeMinZ + bridgeMaxZ) * 0.5f),
                new Vector3(bridgeMaxX - bridgeMinX, 0.284f, bridgeMaxZ - bridgeMinZ), cleanFloorCap, true);

            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.ToLowerInvariant().Contains("floorsteel"))
                {
                    var r = t.GetComponent<Renderer>();
                    if (r != null)
                    {
                        Bounds fb = r.bounds;
                        // Fossos na Passagem Leste já estão cobertos pela laje contínua Piso_Ponte_Passagem_G1_G2!
                        bool insideEastPass = fb.center.x > bridgeMinX && fb.center.x < bridgeMaxX && fb.center.z > bridgeMinZ && fb.center.z < bridgeMaxZ;
                        if (!insideEastPass && fb.size.x > 0.3f && fb.size.z > 0.3f)
                        {
                            Box($"Cap_{t.name}", shellRoot.transform,
                                new Vector3(fb.center.x, -0.14f, fb.center.z),
                                new Vector3(fb.size.x + 0.18f, 0.284f, fb.size.z + 0.18f), cleanFloorCap, true);
                        }
                    }
                }
            }

            // Recorte arquitetônico real da PASSAGEM LARGA na parede Leste do Galpão 1 (Z: -4.8 .. +13.2, altura 5.2m)
            // conectando Galpão 1 (Produção) diretamente ao Galpão 2 (Centro Logístico Integrado)!
            // Exclui explicitamente "prefab_" para nunca tocar no Mezanino PCP do lado Oeste!
            Bounds eastPassageCut = new Bounds(
                new Vector3(finalBuildingBounds.max.x, 2.55f, 4.2f),
                new Vector3(3.4f, 5.4f, 18.0f));
            IndustrialComplexBuilder.CarveOpeningInMeshes(inst, eastPassageCut,
                new[] { "wall", "shutter", "bollard", "steel", "brace" }, "Hall1_EastPassage",
                new[] { "prefab_", "prefa_" });

            // Desativa portas de doca antigas, motores suspensos, caixas elétricas, correntes, trilhos e chapas na Passagem Leste G1↔G2, Parede Norte e canto Sudeste!
            // (Todas as docas operacionais agora ficam exclusivamente no Galpão 2 — Logística!)
            foreach (var r in inst.GetComponentsInChildren<Renderer>(false))
            {
                string rn = r.name.ToLowerInvariant();
                bool isDockPart = rn.Contains("shutter") || rn.Contains("bollard") || rn.Contains("dock") || rn.Contains("stopper") || rn.Contains("cushion");
                bool isStructuralKeep = rn.Contains("pillar") || rn.Contains("column") || rn.Contains("floor") && !rn.Contains("floorsteel")
                    || rn.Contains("roof") || rn.Contains("ceiling") || rn.Contains("truss") || rn.Contains("beam") || rn.Contains("wall");
                bool isEastPassageHardware = !isStructuralKeep &&
                    (isDockPart || rn.Contains("rail") || rn.Contains("track") || rn.Contains("motor") || rn.Contains("chain")
                     || rn.Contains("switch") || rn.Contains("box") || rn.Contains("door") || rn.Contains("floorsteel")
                     || rn.Contains("ramp") || rn.Contains("level") || rn.Contains("cable") || rn.Contains("wire") || rn.Contains("pipe"));

                // Remove também quaisquer 3 bloquinhos/tocos cilíndricos ou acessórios baixos residuais na divisa G1↔G2!
                bool isSmallPassStub = !isStructuralKeep && r.bounds.size.x < 1.6f && r.bounds.size.z < 1.6f && r.bounds.max.y < 2.6f;
                if ((isEastPassageHardware || isSmallPassStub) && r.bounds.center.x > finalBuildingBounds.max.x - 6.2f &&
                    r.bounds.center.z > -6.2f && r.bounds.center.z < 14.5f && r.bounds.center.y < 7.8f)
                {
                    r.gameObject.SetActive(false);
                    continue;
                }
                if (isDockPart && eastPassageCut.Intersects(r.bounds))
                {
                    r.gameObject.SetActive(false);
                    continue;
                }
                if (isDockPart && r.bounds.center.z < -17.5f && r.bounds.center.x > -13.5f && r.bounds.center.x < 21.5f)
                {
                    r.gameObject.SetActive(false);
                    continue;
                }
                // Remove também os trilhos curvos no teto, motor, balizadores e chapa da doca morta na Parede Leste Sudeste (Z > 12.2)!
                bool isSeEastDockExtra = isDockPart || rn.Contains("rail") || rn.Contains("track") || rn.Contains("door") || rn.Contains("floorsteel") || rn.Contains("ramp") || rn.Contains("level");
                if (isSeEastDockExtra && r.bounds.center.x > finalBuildingBounds.max.x - 5.8f && r.bounds.center.z > 12.2f)
                {
                    r.gameObject.SetActive(false);
                }
            }

            // Recorte arquitetônico amplo da ENTRADA EXTERNA NORTE (X = -12.35) conectando o Túnel SENAI/SST à Área Externa & Portaria!
            Bounds northEntryCut = new Bounds(
                new Vector3(-12.35f, 1.55f, finalBuildingBounds.min.z + 1.0f),
                new Vector3(2.80f, 3.20f, 6.40f));
            IndustrialComplexBuilder.CarveOpeningInMeshes(inst, northEntryCut,
                new[] { "wall", "shutter", "bollard", "steel", "brace", "support", "panel", "concrete", "siding", "frame" }, "Hall1_NorthEntryDoor",
                new[] { "prefab_", "prefa_", "floor", "ceiling", "roof" });

            // Recorte arquitetônico AMPLO da SAÍDA DE EMERGÊNCIA NR-23 (X = -28.70) dando acesso físico ao Ponto de Encontro Externo!
            // (nameContainsFilter = null recorta TODA submalha de parede, chapa, c-channel e concreto eliminando 100% dos fragmentos cinzas no túnel!)
            Bounds northEmergCut = new Bounds(
                new Vector3(-28.70f, 1.48f, finalBuildingBounds.min.z + 1.0f),
                new Vector3(2.48f, 3.05f, 6.60f));
            IndustrialComplexBuilder.CarveOpeningInMeshes(inst, northEmergCut,
                null, "Hall1_NorthEmergExit",
                new[] { "prefab_", "prefa_", "floor", "ceiling", "roof" });

            // Recorte arquitetônico AMPLO da PORTA DE SERVIÇO OESTE (Z = +13.60) ligando Manutenção diretamente à Subestação Externa nos fundos!
            // (nameContainsFilter = null recorta TODA sub-malha de parede/friso/chapa impedindo qualquer barra ou triângulo de bloquear a passagem!)
            Bounds westServiceCut = new Bounds(
                new Vector3(finalBuildingBounds.min.x, 1.55f, 13.60f),
                new Vector3(5.80f, 3.20f, 1.98f));
            IndustrialComplexBuilder.CarveOpeningInMeshes(inst, westServiceCut,
                null, "Hall1_WestServiceDoor",
                new[] { "prefab_", "prefa_", "floor", "ceiling", "roof" });

            // Desativa portas/placas "Exit" nativas do Building.prefab que invadiam a Marquise Norte
            // E recorta 100% a divisória interna nativa do canto NE (Bldg_WallPalnel_002, rodapé, 2 portas brancas e placas Exit)
            // que fatiava o Lab. Smart 4.0 ao meio (X ~ 27.76) escondendo o Cobot 6-Eixos, Impressora 3D e Digital Twin!
            Bounds marqueeCeilCleanup = new Bounds(
                new Vector3(-12.35f, 3.45f, finalBuildingBounds.min.z - 0.60f),
                new Vector3(9.50f, 2.60f, 7.60f));
            // Recorte interno completo de X=23.00 até a parede Leste (elimina 100% das sobras serrilhadas de Bldg_WallPalnel_002/Gap/Skirt preservando wallpanel_001 e wallconcrete!)
            float labCutMinX = 23.00f;
            float labCutMaxX = finalBuildingBounds.max.x + 0.25f;
            float labCutMinZ = finalBuildingBounds.min.z + 0.30f;
            float labCutMaxZ = -4.55f;
            Bounds labSmartPartitionCleanup = new Bounds(
                new Vector3((labCutMinX + labCutMaxX) * 0.5f, 4.55f, (labCutMinZ + labCutMaxZ) * 0.5f),
                new Vector3(Mathf.Max(2.0f, labCutMaxX - labCutMinX), 10.10f, Mathf.Max(2.0f, labCutMaxZ - labCutMinZ)));
            Bounds labSmartDoorAndSignCleanup = new Bounds(
                new Vector3((labCutMinX + labCutMaxX) * 0.5f, 3.00f, (finalBuildingBounds.min.z - 0.80f + -4.50f) * 0.5f),
                new Vector3(Mathf.Max(2.0f, labCutMaxX - labCutMinX + 0.60f), 7.00f, Mathf.Max(2.0f, -4.50f - (finalBuildingBounds.min.z - 0.80f))));

            IndustrialComplexBuilder.CarveOpeningInMeshes(inst, marqueeCeilCleanup,
                new[] { "exit", "sign", "emerg" }, "Hall1_MarqueeExitSignCleanup",
                new[] { "prefab_", "prefa_", "floor", "ceiling", "roof", "wall" });
            IndustrialComplexBuilder.CarveOpeningInMeshes(inst, labSmartPartitionCleanup,
                new[] { "palnel", "wallpalnel", "skirt", "door", "exit", "sign", "emerg", "gap", "sus", "handle" }, "Hall1_LabSmartPartitionCleanup",
                new[] { "prefab_", "prefa_", "floor", "ceiling", "roof", "wallpanel_001", "wallconcrete" });
            IndustrialComplexBuilder.CarveOpeningInMeshes(inst, labSmartDoorAndSignCleanup,
                new[] { "door", "exit", "sign", "emerg", "shutter", "handle" }, "Hall1_LabSmartStrayDoorCleanup",
                new[] { "prefab_", "prefa_", "floor", "ceiling", "roof", "wall" });
            foreach (var r in inst.GetComponentsInChildren<Renderer>(false))
            {
                string rn = r.name.ToLowerInvariant();
                if (rn.Contains("floor") || rn.Contains("roof") || rn.Contains("ceiling") || rn.Contains("prefab_")) continue;
                bool isOuterWall = rn.Contains("wallpanel_001") || rn.Contains("wallconcrete");
                if (isOuterWall) continue;
                bool isExitMesh = rn.Contains("exit") || rn.Contains("sign") || rn.Contains("door") || rn.Contains("skirt");
                bool inDoorCut = !rn.Contains("wall") && (northEntryCut.Intersects(r.bounds) || northEmergCut.Intersects(r.bounds) || westServiceCut.Intersects(r.bounds))
                              && r.bounds.size.x < 6.0f && r.bounds.size.z < 6.0f;
                bool inMarqueeStraySign = !rn.Contains("wall") && marqueeCeilCleanup.Intersects(r.bounds)
                              && (isExitMesh || (r.bounds.size.x < 3.2f && r.bounds.size.y < 1.8f && r.bounds.size.z < 3.2f));
                bool inLabSmartStrayDoor = labSmartDoorAndSignCleanup.Intersects(r.bounds) && isExitMesh;
                if (inDoorCut || inMarqueeStraySign || inLabSmartStrayDoor)
                {
                    r.gameObject.SetActive(false);
                }
            }

            // Painel arquitetônico escuro rente à fachada Norte do Galpão 1 (recuado rente a min.z — serve de moldura para o letreiro gigante PRAXIS sem invadir a calçada!)
            Box("Parede_Norte_Limpa_SemDocas_G1", shellRoot.transform,
                new Vector3(7.5f, 3.90f, finalBuildingBounds.min.z - 0.42f), new Vector3(31.2f, 7.80f, 0.14f), p.OfficeWall, false);
            // Fechamento limpo na parede Leste Sudeste onde ficava a antiga porta de doca removida!
            Box("Parede_Leste_Limpa_SE_G1", shellRoot.transform,
                new Vector3(finalBuildingBounds.max.x - 0.14f, 3.20f, 17.40f), new Vector3(0.20f, 6.40f, 8.60f), p.OfficeWall, true);
            // Acabamento liso contínuo na parede Leste Nordeste (acima do Lab. Smart 4.0 e até o pórtico G1↔G2 — ZERO serrilhado ou Z-fighting!)
            float neEastMinZ = finalBuildingBounds.min.z + 0.05f;
            float neEastMaxZ = -4.85f;
            float neEastLenZ = Mathf.Max(1.0f, neEastMaxZ - neEastMinZ);
            float neEastMidZ = (neEastMinZ + neEastMaxZ) * 0.5f;
            Box("Parede_Leste_Limpa_NE_Base_G1", shellRoot.transform,
                new Vector3(finalBuildingBounds.max.x - 0.22f, 1.20f, neEastMidZ), new Vector3(0.16f, 2.40f, neEastLenZ), p.DarkFrame, true);
            Box("Parede_Leste_Limpa_NE_Sup_G1", shellRoot.transform,
                new Vector3(finalBuildingBounds.max.x - 0.22f, 5.88f, neEastMidZ), new Vector3(0.16f, 6.96f, neEastLenZ), p.OfficeWall, false);
            Box("Faixa_Leste_Limpa_NE_G1", shellRoot.transform,
                new Vector3(finalBuildingBounds.max.x - 0.305f, 1.05f, neEastMidZ), new Vector3(0.02f, 0.12f, neEastLenZ), p.Yellow, false);

            // Rampa suave exata na escada + corrimão sólido + porta única PCP + analistas sentados + Helena + Lounge!
            BuildMezzanineStairAndPcpOffice(shellRoot.transform, inst, finalBuildingBounds, runner, jota, acIdle, acTablet, p);

            // Adiciona MeshCollider sólido nos pilares amarelos/aço, paredes e portas já RECORTADAS do Building.prefab
            // (deixando livres escada, corrimãos, porta deslizante e paredes internas da cabine do 2º andar!)
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(false))
            {
                if (mf.sharedMesh == null || !mf.gameObject.activeInHierarchy) continue;
                string mn = mf.name.ToLowerInvariant();
                if (mn.Contains("prefab_") || mn.Contains("stair") || mn.Contains("door") || mn.Contains("ceiling") || mn.Contains("light") || mn.Contains("floor") || mn.Contains("toplight"))
                    continue;
                if (mn.Contains("steel") || mn.Contains("wall") || mn.Contains("shutter") || mn.Contains("bollard") || mn.Contains("support") || mn.Contains("controll") || mn.Contains("brace"))
                {
                    // Não adiciona MeshCollider redundante em sub-malhas pequenas dentro do vão da Porta Oeste (os colisores fatiados Colisor_Oeste_* já vedam a parede!)
                    var mr = mf.GetComponent<Renderer>();
                    if (mr != null && westServiceCut.Intersects(mr.bounds) && mr.bounds.size.z < 6.5f)
                        continue;
                    if (mf.GetComponent<Collider>() == null)
                    {
                        var mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                    }
                }
            }

            // Piso invisível de segurança em Y = 0 e perímetro nos LIMITES REAIS do Building.prefab
            // (Colisor Leste dividido em Norte + Sul deixando a passagem central de 18m 100% aberta para o Galpão 2!)
            float minX = Mathf.Min(-34.2f, finalBuildingBounds.min.x - 0.1f);
            float maxX = Mathf.Max( 34.2f, finalBuildingBounds.max.x + 0.1f);
            float minZ = Mathf.Min(-21.7f, finalBuildingBounds.min.z - 0.1f);
            float maxZ = Mathf.Max( 22.7f, finalBuildingBounds.max.z + 0.1f);
            float spanX = maxX - minX;
            float spanZ = maxZ - minZ;
            float midX = (minX + maxX) * 0.5f;
            float midZ = (minZ + maxZ) * 0.5f;

            CreateInvisibleCollider("Colisor_Piso_Seguranca", shellRoot.transform, new Vector3(midX, -0.25f, midZ), new Vector3(spanX + 4f, 0.5f, spanZ + 4f));
            // Colisor Norte FATIADO em 3 segmentos deixando livres: (1) Saída de Emergência NR-23 em X=-28.70 e (2) Entrada Principal SENAI/SST em X=-12.35!
            float emergMinX = -29.60f;
            float emergMaxX = -27.80f;
            float entryMinX = -13.70f;
            float entryMaxX = -11.00f;
            CreateInvisibleCollider("Colisor_Norte_Oeste",  shellRoot.transform,
                new Vector3((minX + emergMinX) * 0.5f, 4.5f, minZ), new Vector3(Mathf.Max(0.5f, emergMinX - minX), 9f, 0.5f));
            CreateInvisibleCollider("Colisor_Norte_Centro", shellRoot.transform,
                new Vector3((emergMaxX + entryMinX) * 0.5f, 4.5f, minZ), new Vector3(Mathf.Max(0.5f, entryMinX - emergMaxX), 9f, 0.5f));
            CreateInvisibleCollider("Colisor_Norte_Leste",  shellRoot.transform,
                new Vector3((entryMaxX + maxX) * 0.5f, 4.5f, minZ), new Vector3(Mathf.Max(0.5f, maxX - entryMaxX), 9f, 0.5f));
            CreateInvisibleCollider("Colisor_Sul",   shellRoot.transform, new Vector3(midX, 4.5f, maxZ), new Vector3(spanX + 2f, 9f, 0.5f));
            // Colisor Oeste fatiado em torno da Porta de Serviço Externa Z ∈ [12.90 .. 14.30] (acesso direto à Subestação 380V nos fundos!)
            float svcMinZ = 12.90f;
            float svcMaxZ = 14.30f;
            CreateInvisibleCollider("Colisor_Oeste_Norte", shellRoot.transform,
                new Vector3(minX, 4.5f, (minZ + svcMinZ) * 0.5f), new Vector3(0.5f, 9f, Mathf.Max(1f, svcMinZ - minZ)));
            CreateInvisibleCollider("Colisor_Oeste_Sul",   shellRoot.transform,
                new Vector3(minX, 4.5f, (svcMaxZ + maxZ) * 0.5f), new Vector3(0.5f, 9f, Mathf.Max(1f, maxZ - svcMaxZ)));
            // Colisor Leste fatiado em torno da passagem aberta Z ∈ [-4.8 .. +13.2]
            float passMinZ = -4.8f;
            float passMaxZ = 13.2f;
            CreateInvisibleCollider("Colisor_Leste_Norte", shellRoot.transform,
                new Vector3(maxX, 4.5f, (minZ + passMinZ) * 0.5f), new Vector3(0.5f, 9f, Mathf.Max(1f, passMinZ - minZ)));
            CreateInvisibleCollider("Colisor_Leste_Sul",   shellRoot.transform,
                new Vector3(maxX, 4.5f, (passMaxZ + maxZ) * 0.5f), new Vector3(0.5f, 9f, Mathf.Max(1f, maxZ - passMaxZ)));

            outBuildingBounds = finalBuildingBounds;

            // Luzes internas de galpão bem distribuídas (iluminam piso, racks e máquinas sob o teto real do Building!)
            float[] lx = { -22f, -8f, 8f, 22f };
            float[] lz = { -11f, 2f, 14f };
            foreach (float x in lx)
            {
                foreach (float z in lz)
                {
                    var plGo = new GameObject($"IndoorBayLight_{x}_{z}");
                    plGo.transform.SetParent(shellRoot.transform);
                    plGo.transform.position = new Vector3(x, 7.6f, z);
                    var pl = plGo.AddComponent<Light>();
                    pl.type = LightType.Point;
                    pl.color = new Color(0.96f, 0.98f, 1.0f);
                    pl.intensity = 20f;
                    pl.range = 14.5f;
                    pl.shadows = LightShadows.None;
                }
            }

            return true;
        }

        // =========================================================================
        // 1B. ESCADA CAMINHÁVEL + PORTA DESLIZANTE [E] + ESCRITÓRIO PCP NO 2º ANDAR!
        // =========================================================================

        private static void BuildMezzanineStairAndPcpOffice(Transform shellRoot, GameObject buildingInst, Bounds buildingBounds,
            SimulationRunner runner, JotaRadioClient jota, RuntimeAnimatorController acIdle, RuntimeAnimatorController acTablet, DetailPalette p)
        {
            Renderer stairRend = null, wallRend = null;
            foreach (var r in buildingInst.GetComponentsInChildren<Renderer>(false))
            {
                string low = r.name.ToLowerInvariant();
                if (stairRend == null && low.Contains("prefab_stair")) stairRend = r;
                else if (wallRend == null && low.Contains("prefab_wall")) wallRend = r;
            }

            if (stairRend == null || wallRend == null)
            {
                Debug.LogWarning("[PraxisVirtual] Sub-malhas Prefab_Stair/Prefab_Wall não encontradas no Building.prefab.");
                return;
            }

            var mezRoot = new GameObject("Mezanino_2Andar_Escritorio_PCP");
            mezRoot.transform.SetParent(shellRoot, false);

            Bounds sb = stairRend.bounds;
            Bounds wb = wallRend.bounds;
            bool runsAlongX = sb.size.x >= sb.size.z;
            float floorY;

            // =========================================================================
            // 1. SUBSTITUI A ESCADA ESTREITA NATIVA (Prefab_Stair + Prefab_Handrail) POR UMA
            //    ESCADA INDUSTRIAL LARGA (~1,86m) + HALL PATAMAR DUPLO CONECTANDO OS 2 MEZANINOS!
            // =========================================================================
            // Oculta TODAS as sub-malhas estreitas originais da escada antiga (incluindo guarda-corpo branco e chapa inferior inclinada!)
            foreach (var r in buildingInst.GetComponentsInChildren<Renderer>(false))
            {
                string low = r.name.ToLowerInvariant();
                if (low.Contains("prefab_stair") || low.Contains("prefab_handrail") || low.Contains("prefab_bentplate") || low.Contains("prefab_bolt"))
                    r.gameObject.SetActive(false);
            }
            // Recorta eventual resto da longarina inclinada da escada antiga embutida em Prefab_SteelFrame!
            Bounds oldStairUnderCut = new Bounds(new Vector3(-33.60f, 1.45f, -3.55f), new Vector3(6.80f, 2.90f, 2.05f));
            IndustrialComplexBuilder.CarveOpeningInMeshes(buildingInst, oldStairUnderCut,
                new[] { "prefab_steelframe", "prefab_stair", "prefab_bentplate" }, "OldMezStairUndercarriage");

            // Alinhamento geométrico exato com AMBOS os mezaninos (Y_piso = 3,05m!):
            // - Esquerda/Norte (-Z): Escritório PCP (2º Andar), porta deslizante em Z = -4.76, X = -36.81
            // - Direita/Sul (+Z):    Ala Administrativa (Financeiro, RH, Marketing), corredor livre X ∈ [-38.35 .. -36.10], Z = -2.40
            const float hallY      = 3.05f;
            const float stairMinZ  = -4.32f; // Rentíssimo à borda Sul do Mezanino PCP (-4.40)
            const float stairMaxZ  = -2.46f; // Rentíssimo à borda Norte da Ala Adm (-2.40 / coluna em -2.425)
            float stairMidZ        = (stairMinZ + stairMaxZ) * 0.5f;   // -3.39m
            float stairClearW      = stairMaxZ - stairMinZ;            // 1.86m (quase o dobro da escada original!)
            const float xBottom    = -30.80f; // Alinhado à fachada frontal dos 2 mezaninos (X = -30.72)!
            const float xTop       = -36.10f; // Alinhado EXATAMENTE ao corredor administrativo (corrX = -36.10) e porta PCP!
            float horizRun         = Mathf.Abs(xTop - xBottom);        // 5.30m (inclinação ergonômica ~29,9°)

            var stairRoot = new GameObject("Escada_Larga_Mezaninos_2Andar");
            stairRoot.transform.SetParent(mezRoot.transform, false);

            // 1A. Rampa suave invisível contínua (Y=0.00 em xBottom -> Y=hallY em xTop, zero degrau de bloqueio!)
            Vector3 rampStart = new Vector3(xBottom + 0.30f, 0.00f, stairMidZ);
            Vector3 rampTop   = new Vector3(xTop - 0.12f, hallY + 0.01f, stairMidZ);
            Vector3 rampVec   = rampTop - rampStart;
            float rampSlopeLen = rampVec.magnitude;
            float pitchDeg    = Mathf.Atan2(rampVec.y, Mathf.Abs(rampTop.x - rampStart.x)) * Mathf.Rad2Deg;
            Vector3 climbDir  = Vector3.left; // -X (sobe de Leste para Oeste)

            var rampGo = new GameObject("Colisor_Rampa_Escada_Suave");
            rampGo.transform.SetParent(mezRoot.transform, false);
            rampGo.transform.position = (rampStart + rampTop) * 0.5f - Vector3.up * 0.07f;
            rampGo.transform.rotation = Quaternion.LookRotation(climbDir, Vector3.up) * Quaternion.Euler(-pitchDeg, 0f, 0f);
            var rampCol = rampGo.AddComponent<BoxCollider>();
            rampCol.size = new Vector3(stairClearW + 0.08f, 0.14f, rampSlopeLen + 0.16f);

            // Colisores laterais suaves dos corrimãos (terminam EXATAMENTE antes do topo para acesso livre aos 2 mezaninos!)
            float guardLen = Mathf.Max(1.0f, rampSlopeLen - 0.65f);
            CreateInvisibleCollider("GuardRail_Escada_Esq", rampGo.transform,
                new Vector3(-stairClearW * 0.5f - 0.06f, 0.72f, -0.30f), new Vector3(0.08f, 1.25f, guardLen));
            CreateInvisibleCollider("GuardRail_Escada_Dir", rampGo.transform,
                new Vector3( stairClearW * 0.5f + 0.06f, 0.72f, -0.30f), new Vector3(0.08f, 1.25f, guardLen));

            // 1B. Estrutura visual metálica industrial realista: 18 degraus largos com faixa amarela antiderrapante!
            const int stepCount = 18;
            float stepRise = hallY / stepCount;
            float stepRun  = horizRun / stepCount;
            for (int st = 0; st < stepCount; st++)
            {
                float sx = xBottom - (st + 0.5f) * stepRun;
                float sy = (st + 1) * stepRise;
                // Degrau metálico escuro largo
                Box($"Degrau_Largo_{st + 1:00}", stairRoot.transform,
                    new Vector3(sx, sy - 0.024f, stairMidZ),
                    new Vector3(stepRun + 0.03f, 0.048f, stairClearW - 0.06f), p.DarkFrame, false);
                // Borda antiderrapante amarela NR-12/NBR 9050 na frente de cada degrau!
                Box($"Nosing_Am_{st + 1:00}", stairRoot.transform,
                    new Vector3(sx + stepRun * 0.44f, sy + 0.002f, stairMidZ),
                    new Vector3(0.042f, 0.010f, stairClearW - 0.10f), p.Yellow, false);
            }

            // Longarinas laterais estruturais em aço escuro + pilares intermediários de apoio
            Vector3 strStart = new Vector3(xBottom, 0.08f, stairMidZ);
            Vector3 strEnd   = new Vector3(xTop, hallY - 0.08f, stairMidZ);
            float strLen     = Vector3.Distance(strStart, strEnd) + 0.18f;
            Quaternion strRot = Quaternion.LookRotation(climbDir, Vector3.up) * Quaternion.Euler(-pitchDeg, 0f, 0f);
            float[] sideZs = { stairMinZ + 0.03f, stairMaxZ - 0.03f };
            for (int si = 0; si < 2; si++)
            {
                float sz = sideZs[si];
                string tag = si == 0 ? "N" : "S";
                var stringer = Box($"Longarina_Escada_{tag}", stairRoot.transform,
                    new Vector3((strStart.x + strEnd.x) * 0.5f, (strStart.y + strEnd.y) * 0.5f - 0.08f, sz),
                    new Vector3(0.09f, 0.24f, strLen), p.DarkFrame, false);
                stringer.transform.rotation = strRot;

                // Corrimão tubular inox superior (Y + 0.96m) e barra intermediária (Y + 0.52m) acompanhando a rampa!
                var railTop = Box($"Corrimao_Sup_{tag}", stairRoot.transform,
                    new Vector3((strStart.x + strEnd.x) * 0.5f, (strStart.y + strEnd.y) * 0.5f + 0.96f, sz),
                    new Vector3(0.048f, 0.048f, strLen), p.Steel, false);
                railTop.transform.rotation = strRot;

                var railMid = Box($"Corrimao_Mid_{tag}", stairRoot.transform,
                    new Vector3((strStart.x + strEnd.x) * 0.5f, (strStart.y + strEnd.y) * 0.5f + 0.52f, sz),
                    new Vector3(0.028f, 0.028f, strLen), p.Steel, false);
                railMid.transform.rotation = strRot;

                // Balaústres verticais distribuídos ao longo da escada
                for (int bi = 0; bi <= 5; bi++)
                {
                    float t = bi / 5f;
                    float bx = Mathf.Lerp(xBottom + 0.04f, xTop + 0.04f, t);
                    float by = Mathf.Lerp(0.08f, hallY - 0.06f, t);
                    Box($"Balaustre_{tag}_{bi}", stairRoot.transform,
                        new Vector3(bx, by + 0.48f, sz), new Vector3(0.042f, 0.98f, 0.042f), p.Steel, false);
                }

                // Pilar estrutural intermediário de apoio sob a longarina (X = -33.45)
                float midY = hallY * 0.5f;
                Box($"Pilar_Apoio_Escada_{tag}", stairRoot.transform,
                    new Vector3(-33.45f, midY * 0.5f - 0.04f, sz), new Vector3(0.11f, midY - 0.08f, 0.11f), p.DarkFrame, true);
                Box($"Sapata_Am_Escada_{tag}", stairRoot.transform,
                    new Vector3(-33.45f, 0.04f, sz), new Vector3(0.18f, 0.08f, 0.18f), p.Yellow, false);
            }

            // 2. HALL PATAMAR SUPERIOR DUPLO (Y = 3,05m) CONECTANDO DIRETAMENTE OS 2 MEZANINOS (PCP AO NORTE + ALA ADM AO SUL)!
            // Laje contínua X ∈ [-38.35 .. -36.10] (2,25m) × Z ∈ [-4.78 .. -2.36] (2,42m) — ZERO obstáculo no topo!
            const float hallMinX = -38.35f;
            const float hallMaxX = xTop; // -36.10f
            const float hallMinZ = -4.78f;
            const float hallMaxZ = -2.36f;
            float hallCenterX    = (hallMinX + hallMaxX) * 0.5f; // -37.225m
            float hallCenterZ    = (hallMinZ + hallMaxZ) * 0.5f; // -3.57m
            float hallSpanX      = hallMaxX - hallMinX;          // 2.25m
            float hallSpanZ      = hallMaxZ - hallMinZ;          // 2.42m

            Box("Hall_Patamar_Duplo_2Andar", mezRoot.transform,
                new Vector3(hallCenterX, hallY - 0.08f, hallCenterZ),
                new Vector3(hallSpanX + 0.08f, 0.16f, hallSpanZ + 0.08f), p.OfficeFloor, true);
            Box("Viga_Hall_Patamar_L", mezRoot.transform,
                new Vector3(hallMaxX + 0.02f, hallY - 0.12f, hallCenterZ),
                new Vector3(0.12f, 0.24f, hallSpanZ), p.DarkFrame, false);
            // Forro corporativo + luminária LED no teto do Hall Superior unindo o PCP à Ala Administrativa!
            Box("Teto_Hall_Patamar_2Andar", mezRoot.transform,
                new Vector3(hallCenterX, 5.75f, hallCenterZ),
                new Vector3(hallSpanX + 0.12f, 0.12f, hallSpanZ + 0.12f), p.CeilingWhite, false);
            Box("LED_Hall_Patamar_2Andar", mezRoot.transform,
                new Vector3(hallCenterX, 5.66f, hallCenterZ),
                new Vector3(0.60f, 0.03f, 1.75f), p.SkylightEmissive, false);
            // Fechamento limpo na parede Oeste em X = -37.90 (alinhada à Ala Adm e ocultando os perfis verticais da parede externa!)
            const float westWallFlushX = -37.90f;
            Box("GuardaCorpo_Fundo_Hall", mezRoot.transform,
                new Vector3(westWallFlushX, hallY + 1.35f, hallCenterZ),
                new Vector3(0.14f, 2.70f, hallSpanZ + 0.14f), p.CeilingWhite, true);
            BuildWallSign(mezRoot.transform, "Placa_Direcional_Mezaninos_2Andar",
                new Vector3(westWallFlushX + 0.11f, hallY + 2.08f, hallCenterZ), -90f,
                "◀ ESCRITÓRIO PCP (2º ANDAR)   |   ALA ADMINISTRATIVA (FIN · RH · MKT) ▶",
                new Color(0.08f, 0.26f, 0.48f), 2.24f, 0.34f, p, 56);

            // Pequeno vidro lateral (0,44m) fechando apenas o cantinho entre o corrimão Norte da escada (Z=-4.32) e a fachada PCP (Z=-4.76)
            Box("Vidro_Canto_Norte_Patamar", mezRoot.transform,
                new Vector3(hallMaxX, hallY + 0.56f, -4.54f), new Vector3(0.05f, 1.12f, 0.44f), p.OfficeGlass, true);
            Box("Corrimao_Canto_Norte_Patamar", mezRoot.transform,
                new Vector3(hallMaxX, hallY + 1.12f, -4.54f), new Vector3(0.07f, 0.05f, 0.46f), p.Steel, false);

            // Referência para o alinhamento da porta do PCP logo ao Norte do Hall!
            Vector3 landingCenter = new Vector3(hallCenterX, hallY, hallCenterZ);

            // 3. PISO SÓLIDO + EXPANSÃO OESTE DO ESCRITÓRIO PCP ATÉ ENCOSTAR NA PAREDE EXTERNA (X = -37.90 -> ZERO espaço ocioso!)
            floorY = hallY;
            float pcpMinX = westWallFlushX;
            float pcpMaxX = wb.max.x - 0.12f;
            float inW = Mathf.Max(2.6f, pcpMaxX - pcpMinX);
            float inD = Mathf.Max(2.6f, wb.size.z - 0.12f);
            float pcpCenterX = (pcpMinX + pcpMaxX) * 0.5f;
            Box("Piso_Escritorio_PCP_2Andar", mezRoot.transform,
                new Vector3(pcpCenterX, floorY - 0.07f, wb.center.z),
                new Vector3(inW + 0.20f, 0.14f, inD + 0.4f), p.OfficeFloor, true);

            // Vetor perpendicular saindo da cabine para o patamar da escada (direção da fachada da porta!)
            Vector3 rawOut = new Vector3(landingCenter.x - pcpCenterX, 0f, landingCenter.z - wb.center.z);
            Vector3 outward = runsAlongX
                ? new Vector3(0f, 0f, Mathf.Sign(rawOut.z == 0f ? 1f : rawOut.z))
                : new Vector3(Mathf.Sign(rawOut.x == 0f ? 1f : rawOut.x), 0f, 0f);
            Vector3 inwardDir = -outward;
            Vector3 rightDir = Vector3.Cross(Vector3.up, outward).normalized;
            float signYaw = Quaternion.LookRotation(inwardDir, Vector3.up).eulerAngles.y;

            // Posição EXATA do vão da porta deslizante na fachada da cabine (alinhada ao patamar da escada!)
            float halfDepth = (Mathf.Abs(outward.x) > 0.5f ? inW : inD) * 0.5f - 0.36f;
            float halfSpan  = (Mathf.Abs(outward.x) > 0.5f ? inD : inW) * 0.5f;
            float backWallRotY = Quaternion.LookRotation(outward, Vector3.up).eulerAngles.y;
            float sideWallRotY = Quaternion.LookRotation(rightDir, Vector3.up).eulerAngles.y;
            Vector3 roomBase = new Vector3(pcpCenterX, floorY, wb.center.z);

            float rawDoorS = Vector3.Dot(landingCenter - roomBase, rightDir);
            float doorWidth = 1.45f;
            float doorHeight = 2.18f;
            float doorS = Mathf.Clamp(rawDoorS, -halfSpan + doorWidth * 0.5f + 0.12f, halfSpan - doorWidth * 0.5f - 0.12f);
            Vector3 frontWallMid = roomBase + outward * halfDepth;
            Vector3 doorCenter = frontWallMid + rightDir * doorS + Vector3.up * (doorHeight * 0.5f);

            // RECORTE AMPLO NA MALHA METÁLICA FRONTAL NATIVA DO MEZANINO (remove 100% a chapa corrugada na frente do vidro do PCP —
            // a porta deslizante dedicada Folha_Porta_Deslizante_PCP é totalmente independente dela!)
            float fullFrontSpan = halfSpan * 2.18f;
            Vector3 cutBoxSize = Mathf.Abs(outward.x) > 0.5f
                ? new Vector3(1.65f, 2.85f, fullFrontSpan)
                : new Vector3(fullFrontSpan, 2.85f, 1.65f);
            Bounds pcpDoorCut = new Bounds(frontWallMid + outward * 0.25f + Vector3.up * 1.40f, cutBoxSize);
            IndustrialComplexBuilder.CarveOpeningInMeshes(buildingInst, pcpDoorCut,
                new[] { "prefab_wall", "prefab_almi", "prefab_glass" }, "Mez_PCP_Door");

            // 4. FACHADA PANORÂMICA DE VIDRO + FECHAMENTO TOTAL DO FUNDO DA SALA + PORTA DESLIZANTE DEDICADA [E]!
            // (Nunca move Prefab_Glass/Prefab_AlmiFrame do prédio — somente a folha de vidro da porta desliza!)
            float leftSegStart = -halfSpan;
            float leftSegEnd = doorS - doorWidth * 0.5f;
            if (leftSegEnd - leftSegStart > 0.08f)
            {
                float segW = leftSegEnd - leftSegStart;
                float segC = (leftSegStart + leftSegEnd) * 0.5f;
                BuildMezzanineGlassPartition(mezRoot.transform, "Fachada_PCP_Esq", frontWallMid + rightDir * segC, backWallRotY, segW, 2.62f, p);
            }

            float rightSegStart = doorS + doorWidth * 0.5f;
            float rightSegEnd = halfSpan;
            if (rightSegEnd - rightSegStart > 0.08f)
            {
                float segW = rightSegEnd - rightSegStart;
                float segC = (rightSegStart + rightSegEnd) * 0.5f;
                BuildMezzanineGlassPartition(mezRoot.transform, "Fachada_PCP_Dir", frontWallMid + rightDir * segC, backWallRotY, segW, 2.62f, p);
            }

            // Verga superior acima da porta + batentes verticais fixos de alumínio escuro
            var lintel = Box("Verga_Porta_PCP", mezRoot.transform,
                frontWallMid + rightDir * doorS + Vector3.up * (doorHeight + 0.22f),
                new Vector3(doorWidth + 0.16f, 0.44f, 0.12f), p.DarkFrame, true);
            lintel.transform.rotation = Quaternion.Euler(0f, backWallRotY, 0f);

            // Folha deslizante dedicada de vidro temperado com moldura slim + puxador inox!
            var doorLeaf = new GameObject("Folha_Porta_Deslizante_PCP");
            doorLeaf.transform.SetParent(mezRoot.transform, false);
            doorLeaf.transform.position = doorCenter - outward * 0.05f;
            doorLeaf.transform.rotation = Quaternion.Euler(0f, backWallRotY, 0f);
            Box("Porta_Vidro",      doorLeaf.transform, Vector3.zero, new Vector3(doorWidth - 0.10f, doorHeight - 0.08f, 0.03f), p.OfficeGlass, false);
            Box("Porta_Perfil_Top", doorLeaf.transform, new Vector3(0f,  doorHeight * 0.5f - 0.03f, 0f), new Vector3(doorWidth, 0.06f, 0.06f), p.DarkFrame, false);
            Box("Porta_Perfil_Bot", doorLeaf.transform, new Vector3(0f, -doorHeight * 0.5f + 0.03f, 0f), new Vector3(doorWidth, 0.06f, 0.06f), p.DarkFrame, false);
            Box("Porta_Perfil_Esq", doorLeaf.transform, new Vector3(-doorWidth * 0.5f + 0.03f, 0f, 0f), new Vector3(0.06f, doorHeight, 0.06f), p.DarkFrame, false);
            Box("Porta_Perfil_Dir", doorLeaf.transform, new Vector3( doorWidth * 0.5f - 0.03f, 0f, 0f), new Vector3(0.06f, doorHeight, 0.06f), p.DarkFrame, false);
            Box("Porta_Puxador_Ext",doorLeaf.transform, new Vector3( doorWidth * 0.34f, -0.05f,  0.055f), new Vector3(0.035f, 0.55f, 0.035f), p.Steel, false);
            Box("Porta_Puxador_Int",doorLeaf.transform, new Vector3( doorWidth * 0.34f, -0.05f, -0.055f), new Vector3(0.035f, 0.55f, 0.035f), p.Steel, false);

            var doorTrigger = new GameObject("Porta_Escritorio_PCP_2Andar");
            doorTrigger.transform.SetParent(mezRoot.transform, false);
            doorTrigger.transform.position = doorCenter;
            doorTrigger.transform.rotation = Quaternion.Euler(0f, backWallRotY, 0f);

            var doorBlock = doorTrigger.AddComponent<BoxCollider>();
            doorBlock.size = new Vector3(doorWidth, doorHeight, 0.25f);

            var opener = doorTrigger.AddComponent<MezzanineDoorOpener>();
            opener.blockingCollider = doorBlock;
            Vector3 slideDir = doorS < 0f ? rightDir : -rightDir;
            opener.openWorldOffset = slideDir * (doorWidth - 0.06f);
            opener.doorPartsToSlide = new[] { doorLeaf.transform };

            var doorInt = doorTrigger.AddComponent<MvpInteractable>();
            doorInt.kind = InteractableKind.MezzanineDoor;
            doorInt.itemId = "Porta_Mezanino_PCP";
            doorInt.displayLabel = "Abrir / Fechar Porta · Escritório PCP (2º Andar)";
            doorInt.interactRadius = 3.2f;
            doorInt.mezzanineDoor = opener;

            // Placa de identificação visível EXATAMENTE acima da porta no topo da escada!
            BuildOverheadSectorSign(mezRoot.transform, "Placa_Escritorio_PCP_2Andar",
                new Vector3(doorCenter.x, floorY + 2.48f, doorCenter.z) + outward * 0.14f,
                signYaw, "ESCRITÓRIO PCP · 2º ANDAR  [E] PORTA", new Color(0.14f, 0.32f, 0.56f), 2.20f, 0.32f, false, p);

            // 5. AMBIENTAÇÃO EXECUTIVA LIMPA DO ESCRITÓRIO PCP (ZERO BLOCOS PRIMITIVOS AMADORES!)
            // 2 Pontos de luz distribuídos ao longo da sala + 3 luminárias LED no forro branco!
            for (int li = -1; li <= 1; li++)
            {
                Vector3 lPos = roomBase + inwardDir * (li * halfDepth * 0.58f) + Vector3.up * 2.58f;
                Box($"Luminaria_PCP_{li + 2}", mezRoot.transform, lPos, new Vector3(1.8f, 0.03f, 0.55f), p.SkylightEmissive, false);
                if (li != 0)
                {
                    var pcpLightGo = new GameObject($"Luz_Escritorio_PCP_{li + 2}");
                    pcpLightGo.transform.SetParent(mezRoot.transform, false);
                    pcpLightGo.transform.position = lPos - Vector3.up * 0.15f;
                    var pcpLight = pcpLightGo.AddComponent<Light>();
                    pcpLight.type = LightType.Point;
                    pcpLight.color = new Color(0.97f, 0.98f, 1.0f);
                    pcpLight.intensity = 5.5f;
                    pcpLight.range = 12f;
                    pcpLight.shadows = LightShadows.None;
                }
            }

            Box("Forro_Interno_PCP", mezRoot.transform,
                roomBase + Vector3.up * 2.65f,
                new Vector3(inW + 0.10f, 0.08f, inD - 0.3f), p.CeilingWhite, true);

            // Revestimento interno branco claro + rodapé grafite + faixa azul discreta!
            var backWall = Box("Parede_Interna_Fundo_PCP", mezRoot.transform,
                roomBase + Vector3.up * 1.32f + inwardDir * halfDepth,
                new Vector3(halfSpan * 2f, 2.62f, 0.08f), p.CeilingWhite, true);
            backWall.transform.rotation = Quaternion.Euler(0f, backWallRotY, 0f);
            var backBase = Box("Rodape_Fundo_PCP", mezRoot.transform,
                roomBase + Vector3.up * 0.07f + inwardDir * (halfDepth - 0.05f),
                new Vector3(halfSpan * 2f, 0.14f, 0.02f), p.DarkFrame, false);
            backBase.transform.rotation = Quaternion.Euler(0f, backWallRotY, 0f);

            for (int s = -1; s <= 1; s += 2)
            {
                var sideW = Box($"Parede_Interna_Lat_{s}", mezRoot.transform,
                    roomBase + Vector3.up * 1.32f + rightDir * (s * halfSpan),
                    new Vector3(halfDepth * 2f, 2.62f, 0.08f), p.CeilingWhite, true);
                sideW.transform.rotation = Quaternion.Euler(0f, sideWallRotY, 0f);
                var sideBase = Box($"Rodape_Lat_{s}", mezRoot.transform,
                    roomBase + Vector3.up * 0.07f + rightDir * (s * (halfSpan - 0.05f)),
                    new Vector3(halfDepth * 2f, 0.14f, 0.02f), p.DarkFrame, false);
                sideBase.transform.rotation = Quaternion.Euler(0f, sideWallRotY, 0f);
            }

            // Painel Digital 4K de Gestão à Vista — Kanban & OPs em Tempo Real (na parede Leste, 100% livre!)
            Vector3 kbMonitorPos = roomBase + Vector3.up * 1.62f - rightDir * (halfSpan - 0.12f) - inwardDir * (halfDepth * 0.18f);
            float westFaceYaw = Quaternion.LookRotation(-rightDir, Vector3.up).eulerAngles.y;
            BuildCanvasIhmMonitor(mezRoot.transform, "Painel_Kanban_Digital_4K_PCP", kbMonitorPos, westFaceYaw, 3.10f, 1.36f, runner, "PCP_KANBAN", p);

            // LAYOUT DE CIRCULAÇÃO AMPLA NO ESCRITÓRIO PCP (corredor central > 2,20m livre da porta até o SCADA!):
            // 1) 2 Estações de Trabalho Executivas alinhadas na ala Oeste expandida (ocupadas por analistas -> cadeiras sólidas não-sentáveis!)
            float deskYaw = Quaternion.LookRotation(outward, Vector3.up).eulerAngles.y;
            Vector3 pcpDeskPos = roomBase + Vector3.up * 0.04f + inwardDir * (halfDepth * 0.16f) + rightDir * (halfSpan * 0.54f);
            var pcpDesk = BuildExecutiveWorkstation(mezRoot.transform, "Mesa_PCP_Programacao_2Andar", pcpDeskPos, deskYaw, p, chairSittable: false);
            var pcpInt = pcpDesk.AddComponent<MvpInteractable>();
            pcpInt.kind = InteractableKind.B4Kanban;
            pcpInt.itemId = "Terminal_PCP_2Andar";
            pcpInt.displayLabel = "Escritório PCP (2º Andar) · Programação Kanban & Ordens de Produção";
            pcpInt.interactRadius = 3.0f;
            SpawnSeatedAnalystAtDesk("Analista_PCP_Sentado_Bruno", pcpDesk.transform, new Color(0.24f, 0.34f, 0.48f), new Color(0.92f, 0.94f, 0.96f), acIdle, false);

            Vector3 aiDeskPos = roomBase + Vector3.up * 0.04f + inwardDir * (halfDepth * 0.56f) + rightDir * (halfSpan * 0.54f);
            var pcpAiDesk = BuildExecutiveWorkstation(mezRoot.transform, "Mesa_PCP_CopilotoIA_2Andar", aiDeskPos, deskYaw, p, chairSittable: false);
            var aiInt = pcpAiDesk.AddComponent<MvpInteractable>();
            aiInt.kind = InteractableKind.B5Smart40Terminal;
            aiInt.itemId = "Terminal_PCP_IA_2Andar";
            aiInt.displayLabel = "Escritório PCP (2º Andar) · Terminal Copiloto IA (PraxisOS)";
            aiInt.interactRadius = 3.0f;
            SpawnSeatedAnalystAtDesk("Analista_PCP_Sentada_Camila", pcpAiDesk.transform, new Color(0.84f, 0.88f, 0.94f), new Color(0.92f, 0.94f, 0.96f), acIdle, true);

            // 2) Supervisora PCP HELENA posicionada com folga ao lado do Painel Kanban (NUNCA tampa o texto da tela!)
            Vector3 helenaPos = roomBase + Vector3.up * 0.04f - rightDir * (halfSpan * 0.38f) - inwardDir * (halfDepth * 0.54f);
            var helena = MvpFactorySceneGenerator.SpawnStyledWorker("NPC_Helena", mezRoot.transform, helenaPos,
                Quaternion.Euler(0f, backWallRotY + 25f, 0f), new Color(0.94f, 0.88f, 0.99f), new Color(0.95f, 0.96f, 0.98f),
                acTablet != null ? acTablet : acIdle, true, true, true);
            if (helena != null)
            {
                var hInt = helena.AddComponent<MvpInteractable>();
                hInt.kind = InteractableKind.ChefiaNpc;
                hInt.itemId = "NPC_Helena";
                hInt.displayLabel = "Falar com Helena (Supervisora PCP & Qualidade · 2º Andar)";
                hInt.interactRadius = 3.2f;
                hInt.npcPersona = "Helena (Supervisora PCP & Qualidade)";
                hInt.jotaClient = jota;
            }

            // 3) Lounge Corporativo & Estação de Café no canto Sul-Oeste livre (sem atrapalhar o corredor de entrada!)
            Vector3 loungePos = roomBase + Vector3.up * 0.04f - inwardDir * (halfDepth * 0.58f) + rightDir * Mathf.Max(0.4f, halfSpan - 1.30f);
            IndustrialComplexBuilder.BuildPcpLoungeAndCoffeeBar(mezRoot.transform, loungePos, backWallRotY, p);

            // 4) Mesa de Reunião / Daily Stand-Up recuada na ala Leste-Norte (circulação ampla em 360°!)
            Vector3 meetPos = roomBase + Vector3.up * 0.04f + inwardDir * (halfDepth * 0.38f) - rightDir * (halfSpan * 0.44f);
            BuildMeetingTableSet(mezRoot.transform, "Mesa_Reuniao_PCP_6Lugares", meetPos, backWallRotY, p);

            // Estantes industriais reais do WarehousePack nos cantos traseiros (substituem caixas coloridas e blocos!)
            GameObject shelfPref = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/WarehousePack/Prefabs/BoltlessShelvingUnit.prefab");
            GameObject totePref  = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/WarehousePack/Prefabs/StackingTote.prefab");
            if (shelfPref != null)
            {
                for (int corner = -1; corner <= 1; corner += 2)
                {
                    Vector3 sp = roomBase + Vector3.up * 0.04f + inwardDir * (halfDepth - 0.52f) + rightDir * (corner * (halfSpan - 0.95f));
                    var sh = (GameObject)PrefabUtility.InstantiatePrefab(shelfPref);
                    sh.name = $"Estante_Real_PCP_{(corner < 0 ? "Esq" : "Dir")}";
                    sh.transform.SetParent(mezRoot.transform, false);
                    sh.transform.position = sp;
                    sh.transform.rotation = Quaternion.Euler(0f, backWallRotY, 0f);
                    AddBoundsBoxCollider(sh);
                    if (totePref != null)
                    {
                        var tt = (GameObject)PrefabUtility.InstantiatePrefab(totePref);
                        tt.name = "Caixa_Arquivo_PCP";
                        tt.transform.SetParent(sh.transform, false);
                        tt.transform.localPosition = new Vector3(0f, 0.92f, 0f);
                        tt.transform.localScale = Vector3.one * 0.85f;
                    }
                }
            }

            // Painel Master 4K SCADA vivo centralizado na parede de fundo (limpo e profissional!)
            Vector3 scadaWallPos = roomBase + Vector3.up * 1.68f + inwardDir * (halfDepth - 0.14f);
            BuildCanvasIhmMonitor(mezRoot.transform, "Painel_PCP_SCADA_2Andar", scadaWallPos, signYaw, Mathf.Min(3.8f, halfSpan * 1.45f), 1.38f, runner, "SCADA_GLOBAL", p);

            Debug.Log($"[PraxisVirtual] Escada Larga ({stairClearW:0.00}m, X={xBottom:0.00}->{xTop:0.00}) + Hall Duplo (Y={floorY:0.00}m) conectando PCP (porta em {doorCenter}) e Ala Administrativa!");
        }

        private static void SpawnSeatedAnalystAtDesk(string name, Transform deskTransform, Color shirtTint, Color helmTint,
            RuntimeAnimatorController acIdle, bool isFemale)
        {
            // Cadeira fica em local (-0.05, 0.46, 0.68) olhando para os monitores em -Z (rotY = 180°)
            // Desloca raiz Y = -0.20m alinhado com SeatedNpcPose (-80°/+80°) para que pés apoiem no piso sem afundar!
            var npc = MvpFactorySceneGenerator.SpawnStyledWorker(name, deskTransform,
                new Vector3(-0.05f, -0.20f, 0.64f), Quaternion.Euler(0f, 180f, 0f),
                shirtTint, helmTint, acIdle, false, true, isFemale);
            if (npc == null) return;

            var cap = npc.GetComponent<CapsuleCollider>();
            if (cap != null) UObject.DestroyImmediate(cap);

            // Esconde eventual sub-malha de capacete dentro do escritório administrativo (se for mesh separada)
            foreach (var r in npc.GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.name.ToLowerInvariant();
                if (rn.Contains("helmet") || rn.Contains("helnet") || rn.Contains("hardhat"))
                    r.enabled = false;
            }
            var st = npc.GetComponent<NpcAppearanceStyler>();
            if (st != null) st.wearingHelmet = false;
            npc.AddComponent<SeatedNpcPose>();
        }

        private static void BuildMezzanineGlassPartition(Transform parent, string name, Vector3 baseCenter, float rotY, float width, float height, DetailPalette p)
        {
            var seg = new GameObject(name);
            seg.transform.SetParent(parent, false);
            seg.transform.position = baseCenter;
            seg.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Parede inferior drywall (0..0.95m) + Vidro panorâmico (0.95..2.45m) + Moldura superior/lateral em alumínio
            Box("Mureta_Base", seg.transform, new Vector3(0f, 0.475f, 0f), new Vector3(width, 0.95f, 0.10f), p.CeilingWhite, true);
            Box("Peitoril",    seg.transform, new Vector3(0f, 0.97f,  0f), new Vector3(width, 0.05f, 0.12f), p.DarkFrame, false);
            Box("Vidro_Panoramico", seg.transform, new Vector3(0f, 1.72f, 0f), new Vector3(width - 0.06f, 1.46f, 0.03f), p.OfficeGlass, true);
            Box("Perfil_Superior",  seg.transform, new Vector3(0f, height - 0.06f, 0f), new Vector3(width, 0.12f, 0.12f), p.DarkFrame, false);
            Box("Montante_Esq", seg.transform, new Vector3(-width * 0.5f + 0.03f, height * 0.5f, 0f), new Vector3(0.06f, height, 0.11f), p.DarkFrame, false);
            Box("Montante_Dir", seg.transform, new Vector3( width * 0.5f - 0.03f, height * 0.5f, 0f), new Vector3(0.06f, height, 0.11f), p.DarkFrame, false);
        }

        private static void BuildMeetingTableSet(Transform parent, string name, Vector3 pos, float rotY, DetailPalette p)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Tampo grande da mesa de reunião + pés metálicos + folhas de layout A3 + notebook aberto!
            Box("Tampo_Reuniao", g.transform, new Vector3(0f, 0.76f, 0f), new Vector3(1.25f, 0.06f, 2.75f), p.DeskWood, true);
            Box("Pe_Reuniao_1",  g.transform, new Vector3(0f, 0.38f, -1.0f), new Vector3(0.85f, 0.76f, 0.08f), p.DarkFrame, false);
            Box("Pe_Reuniao_2",  g.transform, new Vector3(0f, 0.38f,  1.0f), new Vector3(0.85f, 0.76f, 0.08f), p.DarkFrame, false);
            Box("Folha_Layout_A3", g.transform, new Vector3(0.05f, 0.798f, 0.30f), new Vector3(0.55f, 0.01f, 0.82f), p.CeilingWhite, false);
            Box("Notebook_Base",   g.transform, new Vector3(-0.15f, 0.80f, -0.75f), new Vector3(0.36f, 0.02f, 0.25f), p.MonitorDark, false);
            var lapScr = Box("Notebook_Tela", g.transform, new Vector3(-0.15f, 0.92f, -0.86f), new Vector3(0.36f, 0.24f, 0.02f), p.ScreenGlow, false);
            lapScr.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);

            // 6 Cadeiras SÓLIDAS e 100% SENTÁVEIS [E] ao redor da mesa (avatar nunca mais atravessa as cadeiras!)
            int chIdx = 1;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -1; i <= 1; i++)
                {
                    float cz = i * 0.82f;
                    float cx = side * 0.86f;
                    var ch = new GameObject($"Cadeira_Reuniao_{chIdx++}");
                    ch.transform.SetParent(g.transform, false);
                    ch.transform.localPosition = new Vector3(cx, 0f, cz);
                    ch.transform.localRotation = Quaternion.Euler(0f, side > 0 ? -90f : 90f, 0f);
                    var col = ch.AddComponent<BoxCollider>();
                    col.center = new Vector3(0f, 0.48f, 0f);
                    col.size = new Vector3(0.48f, 0.96f, 0.48f);

                    Box("Cad_Ass", ch.transform, new Vector3(0f, 0.46f, 0f),     new Vector3(0.44f, 0.07f, 0.44f), p.MonitorDark, false);
                    Box("Cad_Enc", ch.transform, new Vector3(0f, 0.78f, -0.20f), new Vector3(0.42f, 0.56f, 0.06f), p.Blue, false);
                    Cyl("Cad_Pe",  ch.transform, new Vector3(0f, 0.23f, 0f),     new Vector3(0.06f, 0.23f, 0.06f), p.Steel, false);
                    Cyl("Cad_Bas", ch.transform, new Vector3(0f, 0.04f, 0f),     new Vector3(0.46f, 0.03f, 0.46f), p.DarkFrame, false);

                    var seat = ch.AddComponent<SittableSeat>();
                    seat.seatLabel = "Cadeira de Reunião";
                    seat.seatLocalOffset = new Vector3(0f, -0.22f, 0.02f);
                    seat.standLocalOffset = new Vector3(0f, 0.06f, -0.68f);
                    seat.seatFacingLocalYaw = 0f;
                    var sInt = ch.AddComponent<MvpInteractable>();
                    sInt.kind = InteractableKind.SitSeat;
                    sInt.itemId = $"Sit_{name}_{chIdx}";
                    sInt.displayLabel = "Sentar na Cadeira de Reunião [E]";
                    sInt.interactRadius = 1.65f;
                    sInt.sittableSeat = seat;
                }
            }
        }

        // =========================================================================
        // 2. SALA FECHADA E ENVIDRAÇADA DO ESCRITÓRIO CCO 4.0 + SCADA 4K NÍTIDO
        // =========================================================================

        public static void BuildEnclosedCcoOffice(Transform parent, SimulationRunner runner,
            RuntimeAnimatorController acIdle, RuntimeAnimatorController acWalk, DetailPalette p,
            out GameObject smart40DeskGo, out GameObject auditDeskGo)
        {
            var cco = new GameObject("Sala_Fechada_CCO_Engenharia");
            cco.transform.SetParent(parent, false);

            // Alinhada na Faixa Norte: X: [+12.0 .. +23.0] (11,0m), Z: [-19.05 .. -6.20] (12,85m), altura 3,35m
            float cx = 17.5f;
            float cz = -12.625f;
            float w = 11.0f;
            float d = 12.85f;
            float backZ = cz - d * 0.5f;   // -19.05
            float frontZ = cz + d * 0.5f;  // -6.20

            // Piso corporativo + Forro acústico branco + 4 luminárias LED embutidas
            Box("Piso_Corporativo_CCO", cco.transform, new Vector3(cx, 0.015f, cz), new Vector3(w, 0.02f, d), p.OfficeFloor, false);
            Box("Forro_Acustico_CCO",   cco.transform, new Vector3(cx, 3.24f, cz),  new Vector3(w + 0.16f, 0.12f, d + 0.16f), p.CeilingWhite, true);
            for (int lx = -1; lx <= 1; lx += 2)
            {
                for (int lz = -1; lz <= 1; lz += 2)
                {
                    Box($"Luminaria_LED_CCO_{lx}_{lz}", cco.transform, new Vector3(cx + lx * 2.6f, 3.17f, cz + lz * 2.8f), new Vector3(2.0f, 0.03f, 0.50f), p.SkylightEmissive, false);
                }
            }

            var officeLightGo = new GameObject("Luz_Interna_CCO");
            officeLightGo.transform.SetParent(cco.transform);
            officeLightGo.transform.position = new Vector3(cx, 2.95f, cz);
            var ol = officeLightGo.AddComponent<Light>();
            ol.type = LightType.Point;
            ol.color = new Color(0.92f, 0.97f, 1.0f);
            ol.intensity = 6.2f;
            ol.range = 14.5f;
            ol.shadows = LightShadows.None;

            // Parede traseira fechada limpa (Z = -19.05) com faixa escura de videowall
            Box("Parede_Traseira_CCO", cco.transform, new Vector3(cx, 1.62f, backZ + 0.08f), new Vector3(w, 3.24f, 0.16f), p.OfficeWall, true);
            Box("Painel_Fundo_Videowall", cco.transform, new Vector3(cx, 1.98f, backZ + 0.19f), new Vector3(w - 0.5f, 2.05f, 0.05f), p.MonitorDark, false);
            Box("Rodape_Traseiro_CCO", cco.transform, new Vector3(cx, 0.08f, backZ + 0.18f), new Vector3(w, 0.16f, 0.04f), p.DarkFrame, false);

            // Paredes laterais envidraçadas (Parede Leste em X=23.0 é compartilhada com o Lab. Smart 4.0 -> ZERO vão entre salas!)
            BuildGlassWallSegment(cco.transform, "Parede_Oeste_CCO", new Vector3(cx - w * 0.5f, 0f, cz), d, 90f, p);
            BuildGlassWallSegment(cco.transform, "Parede_Leste_CCO", new Vector3(cx + w * 0.5f, 0f, cz), d, 90f, p);
            BuildGlassWallSegment(cco.transform, "Fachada_Sul_Esq",  new Vector3(cx - 3.35f, 0f, frontZ), 4.3f, 0f, p);
            BuildGlassWallSegment(cco.transform, "Fachada_Sul_Dir",  new Vector3(cx + 3.35f, 0f, frontZ), 4.3f, 0f, p);
            Box("Verga_Porta_CCO", cco.transform, new Vector3(cx, 2.76f, frontZ), new Vector3(2.4f, 0.92f, 0.14f), p.DarkFrame, false);

            // Letreiro corporativo SINGLE-SIDED (apenas pelo lado de FORA — verso 100% limpo por dentro do CCO!)
            BuildWallSign(cco.transform, "Placa_CCO_Entrada", new Vector3(cx, 2.86f, frontZ + 0.12f), 180f,
                "CCO 4.0 (SCADA) · CENTRO DE CONTROLE OPERACIONAL", new Color(0.08f, 0.12f, 0.18f), 4.8f, 0.48f, p, 84);

            // VIDEOWALL SCADA 4K TRIPLO 100% CENTRALIZADO E SEM CORTES (cabe inteiro dentro dos 11,0m da parede traseira!)
            BuildCanvasIhmMonitor(cco.transform, "Painel_SCADA_4K_CCO", new Vector3(cx, 2.02f, backZ + 0.25f), 180f, 4.10f, 1.62f, runner, "SCADA_GLOBAL", p);
            BuildCanvasIhmMonitor(cco.transform, "Painel_Kanban_CCO_Esq", new Vector3(cx - 3.55f, 2.02f, backZ + 0.25f), 180f, 2.70f, 1.52f, runner, "PCP_KANBAN", p);
            BuildCanvasIhmMonitor(cco.transform, "Painel_Smart_CCO_Dir",  new Vector3(cx + 3.55f, 2.02f, backZ + 0.25f), 180f, 2.70f, 1.52f, runner, "LAB_SMART_PLC", p);

            // 2 Estações de Comando Corporativas em L (Smart 4.0 + Auditoria Final) + 2 Engenheiros SENTADOS
            smart40DeskGo = BuildExecutiveWorkstation(cco.transform, "Estacao_B5_Smart40_IA", new Vector3(cx - 2.85f, 0f, cz - 2.30f), 0f, p, chairSittable: false);
            auditDeskGo   = BuildExecutiveWorkstation(cco.transform, "Estacao_B5_Auditoria",  new Vector3(cx + 2.85f, 0f, cz - 2.30f), 0f, p, chairSittable: false);

            SpawnSeatedAnalystAtDesk("Engenheiro_CCO_Henrique", smart40DeskGo.transform,
                new Color(0.20f, 0.36f, 0.56f), new Color(0.95f, 0.96f, 0.98f), acIdle, false);
            SpawnSeatedAnalystAtDesk("Engenheira_CCO_Marina", auditDeskGo.transform,
                new Color(0.86f, 0.90f, 0.96f), new Color(0.95f, 0.96f, 0.98f), acIdle, true);

            // 2 Consoles Frontais de Supervisão SCADA (cadeiras 100% sólidas e SENTÁVEIS [E]!)
            BuildExecutiveWorkstation(cco.transform, "Console_Supervisao_SCADA_O", new Vector3(cx - 3.15f, 0f, frontZ - 2.45f), 180f, p, chairSittable: true);
            BuildExecutiveWorkstation(cco.transform, "Console_Supervisao_SCADA_L", new Vector3(cx + 3.15f, 0f, frontZ - 2.45f), 180f, p, chairSittable: true);

            // Ilha Tática Central Digital Twin (mesa executiva com tela da planta + 2 cadeiras sentáveis [E] + rack central!)
            var island = new GameObject("Ilha_Tatica_DigitalTwin_CCO");
            island.transform.SetParent(cco.transform, false);
            island.transform.position = new Vector3(cx, 0f, cz + 0.55f);
            Box("Ilha_Base",  island.transform, new Vector3(0f, 0.44f, 0f), new Vector3(2.20f, 0.88f, 1.10f), p.DarkFrame, true);
            Box("Ilha_Tampo", island.transform, new Vector3(0f, 0.90f, 0f), new Vector3(2.36f, 0.05f, 1.24f), p.DeskWood, true);
            Box("Ilha_Tela",  island.transform, new Vector3(0f, 0.935f, 0f), new Vector3(1.65f, 0.02f, 0.82f), p.ScreenGlow, false);
            Box("Ilha_Borda", island.transform, new Vector3(0f, 0.928f, 0f), new Vector3(1.74f, 0.02f, 0.90f), p.MonitorDark, false);

            // Racks de servidor SCADA 42U com LEDs nas laterais da sala + Credenza Café & Plantas (ambiente completo de Controle!)
            for (int side = -1; side <= 1; side += 2)
            {
                float rx = cx + side * 4.92f;
                Box($"Rack_Servidor_SCADA_{side}", cco.transform, new Vector3(rx, 1.08f, backZ + 2.35f), new Vector3(0.72f, 2.16f, 0.86f), p.MonitorDark, true);
                Box($"Rack_Vidro_{side}",          cco.transform, new Vector3(rx - side * 0.37f, 1.08f, backZ + 2.35f), new Vector3(0.02f, 1.92f, 0.70f), p.OfficeGlass, false);
                for (int led = 0; led < 4; led++)
                    Box($"Rack_LED_{side}_{led}", cco.transform, new Vector3(rx - side * 0.38f, 0.65f + led * 0.36f, backZ + 2.35f),
                        new Vector3(0.02f, 0.04f, 0.48f), led % 2 == 0 ? p.Cyan : p.Green, false);
                IndustrialComplexBuilder.BuildOfficePlant(cco.transform, $"Planta_CCO_{side}", new Vector3(cx + side * 4.80f, 0f, frontZ - 0.68f), p);
            }
            // Aparador de café e arquivo técnico lateral
            Box("Credenza_CCO", cco.transform, new Vector3(cx - 4.95f, 0.45f, cz + 1.15f), new Vector3(0.56f, 0.90f, 2.20f), p.DeskWood, true);
            Box("Cafeteira_CCO", cco.transform, new Vector3(cx - 4.95f, 1.06f, cz + 0.70f), new Vector3(0.32f, 0.34f, 0.28f), p.MonitorDark, false);
            Box("Impressora_CCO", cco.transform, new Vector3(cx - 4.95f, 1.04f, cz + 1.55f), new Vector3(0.42f, 0.28f, 0.46f), p.CeilingWhite, false);

            // Engenheiro de Processos patrulhando entre CCO 4.0 e Corredor Norte
            var walker = MvpFactorySceneGenerator.SpawnStyledWorker("Engenheiro_Patrulha_CCO", cco.transform,
                new Vector3(cx + 0.4f, 0f, frontZ - 1.25f), Quaternion.identity,
                new Color(0.26f, 0.46f, 0.68f), new Color(0.96f, 0.96f, 0.98f), acWalk != null ? acWalk : acIdle, true, true, false);
            if (walker != null)
            {
                var patrol = walker.AddComponent<NpcPatrolWalker>();
                patrol.walkSpeed = 1.25f;
                patrol.pauseAtPointSec = 3.2f;
                patrol.waypoints = new[]
                {
                    new Vector3(cx + 0.4f, 0f, frontZ - 1.25f),
                    new Vector3(cx + 0.4f, 0f, frontZ + 1.40f),
                    new Vector3(cx - 3.0f, 0f, frontZ + 1.40f),
                    new Vector3(cx + 0.4f, 0f, frontZ + 1.40f),
                    new Vector3(cx + 0.2f, 0f, cz - 2.40f)
                };
            }
        }

        /// <summary>
        /// Onda 1 (Faixa Norte): Sala Envidraçada de QUALIDADE / METROLOGIA (CMM + Microscópio + B2) +
        /// Gaiola Metálica de QUARENTENA zebrada + 4 Lixeiras Coloridas CONAMA + Balança Industrial!
        /// Ocupa X: [+2.0 .. +11.6], Z: [-19.05 .. -7.60] (recuo frontal Z: -7.6 .. -5.0 para Quarentena & CONAMA).
        /// </summary>
        public static void BuildQualityMetrologyAndQuarantine(Transform parent, SimulationRunner runner,
            RuntimeAnimatorController acIdle, DetailPalette p,
            out GameObject b2ConfGo, out GameObject b2PokaGo)
        {
            var qual = new GameObject("Sala_Qualidade_Metrologia_e_Quarentena");
            qual.transform.SetParent(parent, false);

            float cx = 6.80f;
            float cz = -13.325f;
            float w = 9.60f;
            float d = 11.45f;
            float backZ = cz - d * 0.5f;   // -19.05
            float frontZ = cz + d * 0.5f;  // -7.60

            // Piso técnico claro + Forro branco + 4 LEDs + 1 Point Light suave
            Box("Piso_Metrologia_Qualidade", qual.transform, new Vector3(cx, 0.015f, cz), new Vector3(w, 0.02f, d), p.OfficeFloor, false);
            Box("Forro_Qualidade",           qual.transform, new Vector3(cx, 3.24f, cz),  new Vector3(w + 0.16f, 0.12f, d + 0.16f), p.CeilingWhite, true);
            for (int lx = -1; lx <= 1; lx += 2)
            {
                for (int lz = -1; lz <= 1; lz += 2)
                {
                    Box($"Lum_Qual_{lx}_{lz}", qual.transform, new Vector3(cx + lx * 2.2f, 3.17f, cz + lz * 2.5f), new Vector3(1.8f, 0.03f, 0.48f), p.SkylightEmissive, false);
                }
            }
            var qLightGo = new GameObject("Luz_Interna_Qualidade");
            qLightGo.transform.SetParent(qual.transform);
            qLightGo.transform.position = new Vector3(cx, 2.95f, cz);
            var ql = qLightGo.AddComponent<Light>();
            ql.type = LightType.Point;
            ql.color = new Color(0.97f, 0.99f, 1.0f);
            ql.intensity = 9.5f;
            ql.range = 13.0f;
            ql.shadows = LightShadows.None;

            // Parede Norte fechada + Laterais envidraçadas + Fachada Sul panorâmica com porta em X = +10.2 (vão 1,8m)
            Box("Parede_Norte_Qualidade", qual.transform, new Vector3(cx, 1.62f, backZ + 0.08f), new Vector3(w, 3.24f, 0.16f), p.OfficeWall, true);
            BuildGlassWallSegment(qual.transform, "Parede_Oeste_Qualidade", new Vector3(cx - w * 0.5f, 0f, cz), d, 90f, p);
            BuildGlassWallSegment(qual.transform, "Parede_Leste_Qualidade", new Vector3(cx + w * 0.5f, 0f, cz), d, 90f, p);
            BuildGlassWallSegment(qual.transform, "Fachada_Sul_Qualidade_Oeste", new Vector3(5.65f, 0f, frontZ), 7.30f, 0f, p);
            Box("Pilar_Porta_Qual_Dir", qual.transform, new Vector3(11.35f, 1.62f, frontZ), new Vector3(0.50f, 3.24f, 0.16f), p.OfficeWall, true);
            Box("Verga_Porta_Qualidade", qual.transform, new Vector3(10.20f, 2.76f, frontZ), new Vector3(1.90f, 0.92f, 0.14f), p.DarkFrame, false);

            // Letreiro escuro SINGLE-SIDED (apenas para fora) na fachada da Qualidade
            BuildWallSign(qual.transform, "Placa_Fachada_Qualidade", new Vector3(cx, 2.86f, frontZ + 0.12f), 180f,
                "QUALIDADE / METROLOGIA & QUARENTENA", new Color(0.08f, 0.12f, 0.18f), 4.4f, 0.46f, p, 84);

            // --- INTERIOR 1: MÁQUINA CMM DE MEDIÇÃO POR COORDENADAS (GRANITO + PÓRTICO + SONDA) ---
            var cmm = new GameObject("Maquina_CMM_Metrologia");
            cmm.transform.SetParent(qual.transform, false);
            cmm.transform.position = new Vector3(4.90f, 0f, -15.40f);
            Box("CMM_Base_Esq",      cmm.transform, new Vector3(-0.72f, 0.42f, 0f),    new Vector3(0.26f, 0.84f, 1.25f), p.OfficeWall, true);
            Box("CMM_Base_Dir",      cmm.transform, new Vector3( 0.72f, 0.42f, 0f),    new Vector3(0.26f, 0.84f, 1.25f), p.OfficeWall, true);
            Box("CMM_Mesa_Granito",  cmm.transform, new Vector3( 0.00f, 0.94f, 0f),    new Vector3(1.86f, 0.22f, 1.46f), p.MonitorDark, true);
            Box("CMM_Coluna_Esq",    cmm.transform, new Vector3(-0.78f, 1.62f, -0.15f),new Vector3(0.14f, 1.20f, 0.18f), p.Steel, false);
            Box("CMM_Coluna_Dir",    cmm.transform, new Vector3( 0.78f, 1.62f, -0.15f),new Vector3(0.14f, 1.20f, 0.18f), p.Steel, false);
            Box("CMM_Ponte_Sup",     cmm.transform, new Vector3( 0.00f, 2.18f, -0.15f),new Vector3(1.74f, 0.18f, 0.22f), p.Blue, false);
            Box("CMM_Carro_Z",       cmm.transform, new Vector3( 0.10f, 1.85f, -0.12f),new Vector3(0.18f, 0.62f, 0.18f), p.DarkFrame, false);
            Cyl("CMM_Sonda",         cmm.transform, new Vector3( 0.10f, 1.42f, -0.12f),new Vector3(0.03f, 0.24f, 0.03f), p.Steel, false);
            Box("CMM_Ponta_Rubi",    cmm.transform, new Vector3( 0.10f, 1.28f, -0.12f),new Vector3(0.04f, 0.04f, 0.04f), p.Red, false);
            Box("CMM_Peca_PV400",    cmm.transform, new Vector3( 0.10f, 1.12f, -0.05f),new Vector3(0.32f, 0.16f, 0.24f), p.MachineBlue, false);

            // Painel GD&T / Controle Estatístico CEP na parede Norte da Qualidade
            AttachDesktopDashboardCanvas(qual.transform, new Vector3(cx, 1.98f, backZ + 0.22f), 3.4f, 1.35f,
                "LABORATÓRIO DE METROLOGIA · CEP / ISO 9001",
                "Cpk DIÂMETRO EIXO : 1,68 (CAPAZ)\nTOLERÂNCIA CMM    : ±0,015 mm\nLOTES QUARENTENA  : 02 SOB ANÁLISE\nPOKA-YOKE LINHA B : INSPEÇÃO ATIVA");

            // --- INTERIOR 2: BANCADA DE METROLOGIA COM MICROSCÓPIO & INSTRUMENTOS + INSPETORA BIA ---
            var labBench = new GameObject("Bancada_Metrologia_Optica");
            labBench.transform.SetParent(qual.transform, false);
            labBench.transform.position = new Vector3(9.10f, 0f, -15.30f);
            Box("Tampo_Inox",     labBench.transform, new Vector3(0f, 0.86f, 0f),     new Vector3(2.40f, 0.06f, 0.90f), p.Steel, true);
            Box("Gabinete_Esq",   labBench.transform, new Vector3(-0.78f, 0.42f, 0f), new Vector3(0.68f, 0.82f, 0.80f), p.Blue, true);
            Box("Gabinete_Dir",   labBench.transform, new Vector3( 0.78f, 0.42f, 0f), new Vector3(0.68f, 0.82f, 0.80f), p.Blue, true);
            // Microscópio óptico detalhado sobre a bancada
            Box("Micro_Base",     labBench.transform, new Vector3(-0.35f, 0.92f, 0.05f), new Vector3(0.24f, 0.06f, 0.28f), p.DarkFrame, false);
            Box("Micro_Coluna",   labBench.transform, new Vector3(-0.35f, 1.12f, -0.06f),new Vector3(0.06f, 0.36f, 0.08f), p.OfficeWall, false);
            Cyl("Micro_Ocular",   labBench.transform, new Vector3(-0.35f, 1.26f, 0.08f), new Vector3(0.05f, 0.14f, 0.05f), p.MonitorDark, false);
            Box("Caixa_Paquimetro",labBench.transform,new Vector3( 0.38f, 0.91f, 0.12f), new Vector3(0.36f, 0.04f, 0.14f), p.Blue, false);

            MvpFactorySceneGenerator.SpawnStyledWorker("Inspetora_Qualidade_Bia", qual.transform,
                new Vector3(9.05f, 0f, -13.95f), Quaternion.Euler(0f, 180f, 0f),
                new Color(0.95f, 0.97f, 0.99f), new Color(0.95f, 0.97f, 0.99f), acIdle, true, true, true);

            // --- INTERIOR 3: ESTAÇÕES INTERATIVAS BLOCO 2 (B2_CONF_OP & B2_POKAYOKE) ---
            b2ConfGo = BuildExecutiveWorkstation(qual.transform, "Estacao_B2_Conferencia", new Vector3(4.55f, 0f, -10.50f), 180f, p);
            b2PokaGo = BuildExecutiveWorkstation(qual.transform, "Estacao_B2_PokaYoke",    new Vector3(8.05f, 0f, -10.50f), 180f, p);

            // --- EXTERIOR FRONTAL (Z: -7.3 .. -5.2): GAIOLA METÁLICA DE QUARENTENA + 4 LIXEIRAS CONAMA + BALANÇA ---
            var quar = new GameObject("Area_Quarentena_Gaiola_Metalica");
            quar.transform.SetParent(qual.transform, false);
            quar.transform.position = new Vector3(4.20f, 0f, -6.20f);
            float qw = 3.80f, qd = 2.10f, qh = 2.05f;
            // Faixa zebrada amarelo/preto contornando a gaiola de quarentena
            Box("Quar_Base_Amarela", quar.transform, new Vector3(0f, 0.012f, 0f), new Vector3(qw + 0.35f, 0.014f, qd + 0.35f), p.Yellow, false);
            Box("Quar_Base_Interna", quar.transform, new Vector3(0f, 0.016f, 0f), new Vector3(qw - 0.06f, 0.014f, qd - 0.06f), p.DarkFrame, false);
            // 4 cantoneiras metálicas + telas aramadas translúcidas + portão frontal
            float[] qxs = { -qw * 0.5f, qw * 0.5f };
            float[] qzs = { -qd * 0.5f, qd * 0.5f };
            foreach (float px in qxs)
            {
                foreach (float pz in qzs)
                {
                    Box($"Poste_Quar_{px:0}_{pz:0}", quar.transform, new Vector3(px, qh * 0.5f, pz), new Vector3(0.08f, qh, 0.08f), p.Steel, true);
                }
            }
            Box("Tela_Quar_Oeste",  quar.transform, new Vector3(-qw * 0.5f, qh * 0.5f, 0f), new Vector3(0.04f, qh - 0.1f, qd), p.OfficeGlass, true);
            Box("Tela_Quar_Leste",  quar.transform, new Vector3( qw * 0.5f, qh * 0.5f, 0f), new Vector3(0.04f, qh - 0.1f, qd), p.OfficeGlass, true);
            Box("Tela_Quar_Sul_E",  quar.transform, new Vector3(-qw * 0.28f, qh * 0.5f, qd * 0.5f), new Vector3(qw * 0.44f, qh - 0.1f, 0.04f), p.OfficeGlass, true);
            Box("Tela_Quar_Sul_D",  quar.transform, new Vector3( qw * 0.28f, qh * 0.5f, qd * 0.5f), new Vector3(qw * 0.44f, qh - 0.1f, 0.04f), p.OfficeGlass, true);
            Box("Barra_Topo_Quar",  quar.transform, new Vector3(0f, qh, qd * 0.5f), new Vector3(qw, 0.08f, 0.08f), p.Steel, false);
            // Paletes e caixas de lotes não conformes (Etiqueta Vermelha) organizados DENTRO da Gaiola de Quarentena oficial!
            GameObject qEp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/WarehousePack/Prefabs/EuroPallet.prefab");
            GameObject qPb = AssetDatabase.LoadAssetAtPath<GameObject>($"{UwBgPref}/PlasticBox_A.prefab");
            if (qEp != null)
            {
                var p1 = (GameObject)PrefabUtility.InstantiatePrefab(qEp);
                p1.name = "Palete_Quar_Real_1"; p1.transform.SetParent(quar.transform, false);
                p1.transform.localPosition = new Vector3(-0.82f, 0.02f, 0f);
                p1.transform.localScale = new Vector3(0.86f, 0.86f, 0.86f);
                AddBoundsBoxCollider(p1);
            }
            else
            {
                Box("Palete_Quar_1", quar.transform, new Vector3(-0.82f, 0.08f, 0f), new Vector3(1.10f, 0.14f, 0.90f), p.DeskWood, true);
            }
            if (qPb != null)
            {
                var b1 = (GameObject)PrefabUtility.InstantiatePrefab(qPb);
                b1.name = "Caixa_NOK_Quar_1"; b1.transform.SetParent(quar.transform, false);
                b1.transform.localPosition = new Vector3(-0.82f, 0.16f, 0f);
                b1.transform.localScale = new Vector3(0.86f, 0.86f, 0.86f);
                AddBoundsBoxCollider(b1);
            }
            else
            {
                Box("Caixa_Quar_1", quar.transform, new Vector3(-0.82f, 0.45f, 0f), new Vector3(0.85f, 0.60f, 0.72f), p.DeskWood, false);
            }
            Box("Palete_Quar_2",    quar.transform, new Vector3( 0.82f, 0.08f, 0f), new Vector3(1.10f, 0.14f, 0.90f), p.DeskWood, true);
            Box("Caixa_Quar_2",     quar.transform, new Vector3( 0.82f, 0.40f, 0f), new Vector3(0.80f, 0.50f, 0.68f), p.Red, false);
            BuildWallSign(quar.transform, "Placa_Area_Quarentena", new Vector3(0f, 1.38f, qd * 0.5f + 0.05f), 180f,
                "ÁREA DE QUARENTENA · ETIQUETA VERMELHA\nLOTES NÃO CONFORMES (BLOCO 2)", new Color(0.76f, 0.14f, 0.16f), 2.10f, 0.52f, p, 82);

            // 4 Lixeiras Coloridas de Coleta Seletiva CONAMA (Verde, Amarelo/Metal, Azul, Vermelho) + Balança Industrial
            (string Name, Color Col, string Tag)[] bins =
            {
                ("Lixeira_CONAMA_Vidro",    new Color(0.08f, 0.54f, 0.24f), "VIDRO"),
                ("Lixeira_CONAMA_Metal",    new Color(0.88f, 0.68f, 0.06f), "METAL"),
                ("Lixeira_CONAMA_Papel",    new Color(0.08f, 0.38f, 0.78f), "PAPEL"),
                ("Lixeira_CONAMA_Plastico", new Color(0.82f, 0.14f, 0.14f), "PLÁSTICO")
            };
            for (int i = 0; i < bins.Length; i++)
            {
                var binMat = new Material(p.Blue) { color = bins[i].Col };
                var bg = new GameObject(bins[i].Name);
                bg.transform.SetParent(qual.transform, false);
                bg.transform.position = new Vector3(6.85f + i * 0.68f, 0f, -6.15f);
                Box("Corpo", bg.transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.46f, 0.88f, 0.46f), binMat, true);
                Box("Tampa", bg.transform, new Vector3(0f, 0.94f, -0.02f), new Vector3(0.50f, 0.14f, 0.50f), p.DarkFrame, false);
                Box("Bocal", bg.transform, new Vector3(0f, 0.90f, 0.24f), new Vector3(0.32f, 0.12f, 0.04f), p.MonitorDark, false);
                BuildWallSign(bg.transform, $"Tag_{bins[i].Tag}", new Vector3(0f, 0.50f, 0.245f), 180f, bins[i].Tag, bins[i].Col, 0.36f, 0.18f, p, 72);
            }

            // Balança Industrial de Plataforma ao lado das lixeiras
            var bal = new GameObject("Balanca_Industrial_Qualidade");
            bal.transform.SetParent(qual.transform, false);
            bal.transform.position = new Vector3(9.75f, 0f, -6.20f);
            Box("Base_Balanca",  bal.transform, new Vector3(0f, 0.08f, 0f),     new Vector3(0.75f, 0.14f, 0.75f), p.Steel, true);
            Cyl("Haste_Visor",   bal.transform, new Vector3(0f, 0.65f, -0.32f), new Vector3(0.05f, 0.62f, 0.05f), p.DarkFrame, false);
            Box("Visor_Digital", bal.transform, new Vector3(0f, 1.24f, -0.28f), new Vector3(0.32f, 0.20f, 0.10f), p.MonitorDark, false);
            Box("LED_Peso",      bal.transform, new Vector3(0f, 1.24f, -0.22f), new Vector3(0.24f, 0.10f, 0.02f), p.Green, false);
        }

        /// <summary>
        /// LAB. SMART 4.0 & AUTOMAÇÃO INDUSTRIAL (CLP Siemens S7-1500 · Cobot 6-Eixos c/ Visão · Impressora 3D · Edge IIoT · Digital Twin):
        /// Ocupa X: [+23.00 .. +38.58] (15,58m — COLADA ao CCO 4.0 na Oeste E à parede divisória G1↔G2 na Leste -> ZERO buraco!), Z: [-19.05 .. -6.20]!
        /// </summary>
        public static void BuildEnclosedSmart40Lab(Transform parent, SimulationRunner runner,
            RuntimeAnimatorController acIdle, DetailPalette p)
        {
            var lab = new GameObject("Lab_Smart40_Automacao_NE");
            lab.transform.SetParent(parent, false);

            float westX = 23.00f;
            float eastX = 38.58f; // Encosta rente à parede Leste do Galpão 1 (X=38.63) -> ZERO vão entre Lab Smart e a parede!
            float cx = (westX + eastX) * 0.5f; // 30.79
            float cz = -12.625f;
            float w = eastX - westX;           // 15.58
            float d = 12.85f;
            float backZ = cz - d * 0.5f;       // -19.05
            float frontZ = cz + d * 0.5f;      // -6.20

            // Piso técnico + Forro branco + 4 luminárias LED + Iluminação suave ciano-branca
            Box("Piso_Lab_Smart40",  lab.transform, new Vector3(cx, 0.015f, cz), new Vector3(w + 0.08f, 0.02f, d), p.OfficeFloor, false);
            Box("Forro_Lab_Smart40", lab.transform, new Vector3(cx, 3.24f, cz),  new Vector3(w + 0.18f, 0.12f, d + 0.16f), p.CeilingWhite, true);
            for (int lx = -1; lx <= 1; lx += 2)
            {
                for (int lz = -1; lz <= 1; lz += 2)
                {
                    Box($"Lum_Lab_{lx}_{lz}", lab.transform, new Vector3(cx + lx * 3.8f, 3.17f, cz + lz * 2.8f), new Vector3(2.4f, 0.03f, 0.50f), p.SkylightEmissive, false);
                }
            }
            var labLightGo = new GameObject("Luz_Interna_Lab40");
            labLightGo.transform.SetParent(lab.transform);
            labLightGo.transform.position = new Vector3(cx, 2.95f, cz);
            var ll = labLightGo.AddComponent<Light>();
            ll.type = LightType.Point;
            ll.color = new Color(0.90f, 0.96f, 1.0f);
            ll.intensity = 6.8f;
            ll.range = 17.0f;
            ll.shadows = LightShadows.None;

            // Parede Norte fechada + Parede Leste colada na parede G1↔G2 (parede Oeste é a própria Parede_Leste_CCO em X=23.0!)
            // + Fachada Sul panorâmica contínua de X=23.00 até X=38.58 com PORTA AUTOMÁTICA DE VIDRO POR SENSOR + filete luminoso ciano Indústria 4.0!
            float doorSpan = 2.40f;
            float sideGlassLen = (w - doorSpan) * 0.5f; // 6.59m de cada lado
            Box("Parede_Norte_Lab40", lab.transform, new Vector3(cx, 1.62f, backZ + 0.08f), new Vector3(w, 3.24f, 0.16f), p.OfficeWall, true);
            Box("Fundo_Painel_Lab40", lab.transform, new Vector3(cx, 1.92f, backZ + 0.19f), new Vector3(w - 1.2f, 2.00f, 0.04f), p.MonitorDark, false);
            Box("Parede_Leste_Lab40", lab.transform, new Vector3(eastX - 0.08f, 1.62f, cz), new Vector3(0.16f, 3.24f, d), p.OfficeWall, true);
            BuildGlassWallSegment(lab.transform, "Fachada_Sul_Lab_Esq", new Vector3(westX + sideGlassLen * 0.5f, 0f, frontZ), sideGlassLen, 0f, p);
            BuildGlassWallSegment(lab.transform, "Fachada_Sul_Lab_Dir", new Vector3(eastX - sideGlassLen * 0.5f, 0f, frontZ), sideGlassLen, 0f, p);
            Box("Verga_Porta_Lab40",  lab.transform, new Vector3(cx, 2.76f, frontZ), new Vector3(2.50f, 0.92f, 0.14f), p.DarkFrame, false);
            Box("Faixa_LED_Smart40",  lab.transform, new Vector3(cx, 3.20f, frontZ + 0.09f), new Vector3(w - 0.04f, 0.05f, 0.04f), p.Cyan, false);

            // Porta automática com sensor na entrada do Lab. Smart 4.0 + Letreiro SINGLE-SIDED (sem texto vazando por dentro!)
            IndustrialComplexBuilder.BuildAutomaticSensorDoor(lab.transform, "Porta_Sensor_Lab_Smart40",
                new Vector3(cx, 0f, frontZ), 0f, doorSpan, p, requireBasicEpi: false, runner: runner);
            BuildWallSign(lab.transform, "Placa_Fachada_Lab40", new Vector3(cx, 2.90f, frontZ + 0.14f), 180f,
                "LAB. SMART 4.0 · AUTOMAÇÃO, ROBÓTICA & IIoT", new Color(0.05f, 0.24f, 0.42f), 5.20f, 0.44f, p, 84);
            BuildOverheadSectorSign(lab.transform, "Placa_Aerea_Faixa_Norte", new Vector3(16.0f, 5.35f, -4.4f), 180f,
                "FAIXA NORTE · APOIO, GESTÃO & LABORATÓRIOS", new Color(0.08f, 0.12f, 0.18f), 5.4f, 0.72f, true, p);

            // 1. PAINEL DINÂMICO 4K CENTRAL (CLP S7-1500, SENSORES 4-20mA, PROFINET & DIGITAL TWIN AO VIVO!)
            BuildCanvasIhmMonitor(lab.transform, "Painel_IIoT_DigitalTwin_Lab40",
                new Vector3(cx, 1.98f, backZ + 0.25f), 180f, 4.80f, 1.65f, runner, "LAB_SMART_PLC", p);

            // 2. RACK SERVIDOR IIoT / EDGE COMPUTING 42U COM BLADES LUMINOSOS (canto Noroeste)
            Box("Rack_IIoT_Edge",   lab.transform, new Vector3(24.25f, 1.12f, backZ + 1.05f), new Vector3(0.84f, 2.24f, 0.90f), p.MonitorDark, true);
            Box("Rack_IIoT_Vidro",  lab.transform, new Vector3(24.25f, 1.12f, backZ + 1.52f), new Vector3(0.72f, 2.00f, 0.02f), p.OfficeGlass, false);
            for (int bl = 0; bl < 6; bl++)
                Box($"Edge_Blade_{bl}", lab.transform, new Vector3(24.25f, 0.46f + bl * 0.28f, backZ + 1.48f),
                    new Vector3(0.60f, 0.045f, 0.02f), bl % 2 == 0 ? p.Cyan : p.Green, false);
            SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Painel_CLP_Mestre_Lab40",
                lab.transform, new Vector3(25.65f, 0f, backZ + 0.95f), 0f, 1.72f, true);

            // 3. CÉLULA ROBÓTICA COLABORATIVA REAL (Arm.prefab 6-Eixos animado!) + VISÃO COMPUTACIONAL + CORTINA DE LUZ NR-12!
            var cobot = new GameObject("Celula_Cobot_Visao_Smart40");
            cobot.transform.SetParent(lab.transform, false);
            cobot.transform.position = new Vector3(34.85f, 0f, -10.40f);
            Box("Cobot_Pedestal",    cobot.transform, new Vector3(0f, 0.42f, 0f), new Vector3(1.50f, 0.84f, 1.50f), p.DarkFrame, true);
            Box("Cobot_LED_Borda",   cobot.transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.54f, 0.03f, 1.54f), p.Cyan, false);
            var smartArm = SpawnCenteredFactoryPrefab($"{UfMovPref}/Arm.prefab", "Cobot_6Eixos_Smart40",
                cobot.transform, new Vector3(0f, 0.86f, 0f), -45f, 1.42f, true);
            if (smartArm != null)
            {
                var rm = smartArm.AddComponent<RoboticArmMotion>();
                rm.cycleSpeed = 0.72f;
                rm.ikRadius = new Vector3(0.22f, 0.10f, 0.22f);
                rm.baseTurret = smartArm.transform;
            }
            // Pórtico de Câmera de Visão Computacional + 4 Colunas de Cortina de Luz NR-12
            Box("Visao_Poste_E", cobot.transform, new Vector3(-0.78f, 1.25f, 0f), new Vector3(0.06f, 2.50f, 0.06f), p.Steel, false);
            Box("Visao_Poste_D", cobot.transform, new Vector3( 0.78f, 1.25f, 0f), new Vector3(0.06f, 2.50f, 0.06f), p.Steel, false);
            Box("Visao_Barra",   cobot.transform, new Vector3( 0.00f, 2.48f, 0f), new Vector3(1.62f, 0.07f, 0.08f), p.DarkFrame, false);
            Cyl("Visao_RingLED", cobot.transform, new Vector3( 0.00f, 2.38f, 0f), new Vector3(0.28f, 0.025f, 0.28f), p.SkylightEmissive, false);
            for (int c = 0; c < 4; c++)
            {
                float sx = (c % 2 == 0 ? -1.10f : 1.10f);
                float sz = (c < 2 ? -1.10f : 1.10f);
                Box($"CortinaLuz_NR12_{c}", cobot.transform, new Vector3(sx, 0.72f, sz), new Vector3(0.07f, 1.44f, 0.07f), p.Yellow, true);
            }

            // 4. IMPRESSORA 3D INDUSTRIAL + ESTAÇÃO DIGITAL TWIN & CAD (canto Nordeste, cadeira sentável [E]!)
            var prt3d = new GameObject("Impressora_3D_Industrial_PV400");
            prt3d.transform.SetParent(lab.transform, false);
            prt3d.transform.position = new Vector3(37.20f, 0f, backZ + 1.65f);
            Box("P3D_Base",    prt3d.transform, new Vector3(0f, 0.44f, 0f), new Vector3(1.10f, 0.88f, 0.92f), p.DarkFrame, true);
            Box("P3D_Camara",  prt3d.transform, new Vector3(0f, 1.34f, 0f), new Vector3(1.04f, 0.92f, 0.86f), p.AcrylicClear, false);
            Box("P3D_Topo",    prt3d.transform, new Vector3(0f, 1.84f, 0f), new Vector3(1.10f, 0.12f, 0.92f), p.MonitorDark, false);
            Box("P3D_Mesa",    prt3d.transform, new Vector3(0f, 0.96f, 0f), new Vector3(0.68f, 0.04f, 0.62f), p.Steel, false);
            Box("P3D_PecaPV",  prt3d.transform, new Vector3(0f, 1.08f, 0f), new Vector3(0.28f, 0.18f, 0.22f), p.Cyan, false);
            Box("P3D_Bico",    prt3d.transform, new Vector3(0f, 1.38f, 0f), new Vector3(0.14f, 0.14f, 0.14f), p.Yellow, false);
            BuildWallSign(prt3d.transform, "Placa_Impressora3D", new Vector3(0f, 1.98f, 0.48f), 180f,
                "IMPRESSORA 3D · PROTÓTIPO PV-400", new Color(0.06f, 0.36f, 0.56f), 1.06f, 0.22f, p, 48);

            var twinDesk = BuildExecutiveWorkstation(lab.transform, "Estacao_DigitalTwin_CAD_Lab40",
                new Vector3(34.85f, 0f, -15.30f), 0f, p, chairSittable: true);
            var twinInt = twinDesk.AddComponent<MvpInteractable>();
            twinInt.kind = InteractableKind.B5Smart40Terminal;
            twinInt.itemId = "Terminal_Lab_Smart40_IIoT";
            twinInt.displayLabel = "Lab. Smart 4.0 · Terminal CLP, Sensores IIoT & Digital Twin [E]";
            twinInt.interactRadius = 3.0f;

            // 5. DUAS BANCADAS DIDÁTICAS COMPLETAS DE CLP SIEMENS & PNEUMÁTICA FESTO (com corredor central livre p/ porta em X=30.79!)
            float[] benchXs = { 25.45f, 28.15f };
            for (int i = 0; i < benchXs.Length; i++)
            {
                var wb = new GameObject($"Bancada_Didatica_CLP_{i + 1}");
                wb.transform.SetParent(lab.transform, false);
                wb.transform.position = new Vector3(benchXs[i], 0f, -10.80f);
                Box("Tampo_ESD",      wb.transform, new Vector3(0f, 0.86f, 0f),     new Vector3(2.30f, 0.06f, 0.96f), p.DeskWood, true);
                Box("Base_Armario",   wb.transform, new Vector3(-0.78f, 0.43f, 0f), new Vector3(0.56f, 0.82f, 0.82f), p.DarkFrame, true);
                Box("Pe_Dir",         wb.transform, new Vector3( 1.06f, 0.43f, 0f), new Vector3(0.08f, 0.86f, 0.86f), p.Steel, false);
                Box("Painel_Didatico",wb.transform, new Vector3(0f, 1.44f, -0.36f), new Vector3(2.22f, 1.08f, 0.08f), p.MonitorDark, false);
                // Trilho DIN + Módulos CLP coloridos + LEDs + Manômetro + Cogumelo Emergência + Mini IHM!
                Box("Trilho_DIN",     wb.transform, new Vector3(0f, 1.62f, -0.31f), new Vector3(2.04f, 0.04f, 0.02f), p.Steel, false);
                for (int m = 0; m < 4; m++)
                {
                    Box($"Mod_CLP_{m}", wb.transform, new Vector3(-0.85f + m * 0.22f, 1.62f, -0.27f),
                        new Vector3(0.16f, 0.28f, 0.09f), m == 0 ? p.Blue : (m == 3 ? p.Yellow : p.DarkFrame), false);
                    Box($"LED_CLP_{m}", wb.transform, new Vector3(-0.85f + m * 0.22f, 1.72f, -0.22f),
                        new Vector3(0.10f, 0.03f, 0.015f), m % 2 == 0 ? p.Green : p.Cyan, false);
                }
                Cyl("Manometro_Ar",   wb.transform, new Vector3( 0.72f, 1.65f, -0.27f), new Vector3(0.14f, 0.04f, 0.14f), p.CeilingWhite, false, Quaternion.Euler(90f, 0f, 0f));
                Cyl("Emerg_Botao",    wb.transform, new Vector3( 0.94f, 1.12f, -0.27f), new Vector3(0.09f, 0.05f, 0.09f), p.Red, false, Quaternion.Euler(90f, 0f, 0f));
                Box("Mini_Cilindro",  wb.transform, new Vector3( 0.42f, 0.93f,  0.14f), new Vector3(0.46f, 0.09f, 0.09f), p.Steel, false);
                AttachDesktopDashboardCanvas(wb.transform, new Vector3(0.16f, 1.38f, -0.29f), 0.78f, 0.46f,
                    $"CLP S7-1500 · BANCADA 0{i + 1}", "ENTRADAS I0.0–I0.7 : ON\nREDE PROFINET      : 12 ms\nAR PNEUMÁTICO      : 6,4 BAR");
            }

            // 6. BANCADA DE INSTRUMENTAÇÃO & MINI-ESTEIRA DE SENSORES (Z = -15.4) + ENG. AUTOMAÇÃO ANDRÉ + PLANTAS!
            SpawnCenteredFactoryPrefab($"{UfBgPref}/Line_01.prefab", "Bancada_Esteira_Sensores_40",
                lab.transform, new Vector3(27.50f, 0f, -15.55f), 0f, 3.60f, true);
            MvpFactorySceneGenerator.SpawnStyledWorker("Engenheiro_Automacao_Andre", lab.transform,
                new Vector3(27.50f, 0f, -12.60f), Quaternion.Euler(0f, 15f, 0f),
                new Color(0.88f, 0.92f, 0.96f), new Color(0.96f, 0.96f, 0.98f), acIdle, true, true, false);
            IndustrialComplexBuilder.BuildOfficePlant(lab.transform, "Planta_LabSmart_E", new Vector3(37.80f, 0f, frontZ - 0.70f), p);
            IndustrialComplexBuilder.BuildOfficePlant(lab.transform, "Planta_LabSmart_O", new Vector3(23.75f, 0f, frontZ - 0.70f), p);
        }

        private static GameObject BuildExecutiveWorkstation(Transform parent, string name, Vector3 pos, float rotY, DetailPalette p, bool chairSittable = true)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            // Mesa em L com gaveteiro lateral e puxadores
            Box("Tampo_Principal", g.transform, new Vector3(0f, 0.76f, 0f), new Vector3(1.90f, 0.055f, 0.85f), p.DeskWood, true);
            Box("Tampo_Aux_L",     g.transform, new Vector3(0.75f, 0.76f, 0.65f), new Vector3(0.55f, 0.055f, 0.60f), p.DeskWood, true);
            Box("Gaveteiro_L",     g.transform, new Vector3(0.76f, 0.37f, 0.62f), new Vector3(0.48f, 0.72f, 0.52f), p.DarkFrame, true);
            Box("Pe_Metal_Esq",    g.transform, new Vector3(-0.88f, 0.38f, 0f), new Vector3(0.06f, 0.76f, 0.76f), p.Steel, false);
            Box("Painel_Frontal",  g.transform, new Vector3(0f, 0.45f, -0.36f), new Vector3(1.75f, 0.56f, 0.04f), p.DarkFrame, false);

            // 2 Monitores Widescreen inclinados + teclado + mouse + CPU + luminária
            for (int side = -1; side <= 1; side += 2)
            {
                float mx = side * 0.38f;
                var mPivot = new GameObject($"Monitor_{side}");
                mPivot.transform.SetParent(g.transform, false);
                mPivot.transform.localPosition = new Vector3(mx, 0.79f, -0.20f);
                mPivot.transform.localRotation = Quaternion.Euler(0f, -side * 10f, 0f);
                Box("Base",    mPivot.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.24f, 0.03f, 0.16f), p.DarkFrame, false);
                Box("Haste",   mPivot.transform, new Vector3(0f, 0.16f, -0.04f), new Vector3(0.06f, 0.26f, 0.05f), p.DarkFrame, false);
                Box("Moldura", mPivot.transform, new Vector3(0f, 0.32f, 0f), new Vector3(0.68f, 0.39f, 0.035f), p.MonitorDark, false);
                AttachDesktopDashboardCanvas(mPivot.transform, new Vector3(0f, 0.32f, 0.021f), 0.63f, 0.34f,
                    side < 0 ? "PRAXIS-OS · ERP / PCP" : "SCADA 4.0 · TELEMETRIA",
                    side < 0
                        ? "OP-408  Linha A : ATIVA\nOP-409  Linha B : SETUP\nOP-410  Linha C : ATIVA\nKanban : Fluxo Puxado"
                        : "OEE Meta  : >= 85,0%\nTakt-Time : 22,0 s/pc\nRede NR12 : ONLINE\nTerminal [E] Interativo");
            }
            Box("Teclado", g.transform, new Vector3(-0.08f, 0.80f, 0.16f), new Vector3(0.46f, 0.022f, 0.15f), p.MonitorDark, false);
            Box("Mouse",   g.transform, new Vector3( 0.28f, 0.80f, 0.16f), new Vector3(0.08f, 0.025f, 0.12f), p.MonitorDark, false);
            Box("CPU_Torre", g.transform, new Vector3(-0.70f, 0.28f, -0.05f), new Vector3(0.22f, 0.52f, 0.46f), p.MonitorDark, false);

            // Cadeira giratória SÓLIDA (avatar nunca atravessa!) e SENTÁVEL [E] quando desocupada!
            var chair = new GameObject("Cadeira_Estacao_Trabalho");
            chair.transform.SetParent(g.transform, false);
            chair.transform.localPosition = new Vector3(-0.05f, 0f, 0.68f);
            chair.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var chCol = chair.AddComponent<BoxCollider>();
            chCol.center = new Vector3(0f, 0.50f, 0f);
            chCol.size = new Vector3(0.54f, 1.00f, 0.52f);

            Box("Cadeira_Assento", chair.transform, new Vector3(0f, 0.46f, 0f),     new Vector3(0.50f, 0.08f, 0.46f), p.MonitorDark, false);
            Box("Cadeira_Encosto", chair.transform, new Vector3(0f, 0.82f, -0.21f), new Vector3(0.48f, 0.66f, 0.07f), p.Blue, false);
            Box("Cadeira_Braco_E", chair.transform, new Vector3(-0.25f, 0.64f, 0f), new Vector3(0.05f, 0.05f, 0.34f), p.DarkFrame, false);
            Box("Cadeira_Braco_D", chair.transform, new Vector3( 0.25f, 0.64f, 0f), new Vector3(0.05f, 0.05f, 0.34f), p.DarkFrame, false);
            Cyl("Cadeira_Pistao",  chair.transform, new Vector3(0f, 0.23f, 0f),     new Vector3(0.07f, 0.23f, 0.07f), p.Steel, false);
            Cyl("Cadeira_Base",    chair.transform, new Vector3(0f, 0.04f, 0f),     new Vector3(0.56f, 0.03f, 0.56f), p.DarkFrame, false);

            if (chairSittable)
            {
                var seat = chair.AddComponent<SittableSeat>();
                seat.seatLabel = "Estação de Trabalho";
                seat.seatLocalOffset = new Vector3(0f, -0.22f, 0.02f);
                seat.standLocalOffset = new Vector3(0f, 0.06f, -0.78f);
                seat.seatFacingLocalYaw = 0f;
                var sInt = chair.AddComponent<MvpInteractable>();
                sInt.kind = InteractableKind.SitSeat;
                sInt.itemId = $"Sit_{name}";
                sInt.displayLabel = "Sentar na Estação de Trabalho [E]";
                sInt.interactRadius = 1.75f;
                sInt.sittableSeat = seat;
            }

            return g;
        }

        internal static void AttachDesktopDashboardCanvas(Transform parent, Vector3 localPos, float width, float height, string title, string lines, float rotY = 180f)
        {
            var cGo = new GameObject("Tela_UI_Corporativa");
            cGo.transform.SetParent(parent, false);
            cGo.transform.localPosition = localPos;
            cGo.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            var canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = cGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(420f, 226f);
            rt.localScale = new Vector3(width / 420f, height / 226f, 1f);

            var bg = cGo.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.09f, 0.15f, 1f);
            bg.raycastTarget = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var hdr = new GameObject("Header");
            hdr.transform.SetParent(cGo.transform, false);
            var hImg = hdr.AddComponent<Image>();
            hImg.color = new Color(0.09f, 0.38f, 0.66f, 1f);
            hImg.raycastTarget = false;
            var hRt = hdr.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 0.78f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;

            var hTxtGo = new GameObject("Title");
            hTxtGo.transform.SetParent(hdr.transform, false);
            var hTxt = hTxtGo.AddComponent<Text>();
            hTxt.font = font;
            hTxt.fontStyle = FontStyle.Bold;
            hTxt.fontSize = 20;
            hTxt.color = Color.white;
            hTxt.alignment = TextAnchor.MiddleLeft;
            hTxt.raycastTarget = false;
            hTxt.text = title;
            var htRt = hTxtGo.GetComponent<RectTransform>();
            htRt.anchorMin = Vector2.zero; htRt.anchorMax = Vector2.one;
            htRt.offsetMin = new Vector2(12f, 2f); htRt.offsetMax = new Vector2(-10f, -2f);

            var bGo = new GameObject("Body");
            bGo.transform.SetParent(cGo.transform, false);
            var bTxt = bGo.AddComponent<Text>();
            bTxt.font = font;
            bTxt.fontSize = 18;
            bTxt.lineSpacing = 1.25f;
            bTxt.color = new Color(0.84f, 0.94f, 1f);
            bTxt.alignment = TextAnchor.UpperLeft;
            bTxt.raycastTarget = false;
            bTxt.text = lines;
            var bRt = bGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0f); bRt.anchorMax = new Vector2(1f, 0.78f);
            bRt.offsetMin = new Vector2(14f, 8f); bRt.offsetMax = new Vector2(-10f, -8f);
        }

        internal static void BuildGlassWallSegment(Transform parent, string name, Vector3 pos, float length, float rotY, DetailPalette p)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Box("Rodape_Alum", g.transform, new Vector3(0f, 0.52f, 0f), new Vector3(length, 1.04f, 0.12f), p.OfficeWall, true);
            Box("Vidro_Panoramico", g.transform, new Vector3(0f, 2.08f, 0f), new Vector3(length, 2.08f, 0.04f), p.OfficeGlass, true);
            Box("Trilho_Sup", g.transform, new Vector3(0f, 3.16f, 0f), new Vector3(length, 0.12f, 0.14f), p.DarkFrame, false);

            int mullions = Mathf.Max(2, Mathf.RoundToInt(length / 1.8f));
            for (int i = 0; i <= mullions; i++)
            {
                float x = -length * 0.5f + (length / mullions) * i;
                Box($"Montante_{i}", g.transform, new Vector3(x, 1.6f, 0f), new Vector3(0.07f, 3.2f, 0.14f), p.DarkFrame, false);
            }
        }

        // =========================================================================
        // 3. MÁQUINAS INDUSTRIAIS ACOPLADAS, TUBULAÇÕES NBR 6493, GUARD-RAILS & PLACAS
        // =========================================================================

        public static void BuildIndustrialMachinesAndInfrastructure(Transform root, SimulationRunner runner, DetailPalette p)
        {
            var ind = new GameObject("Maquinas_Industriais_e_Infraestrutura");
            ind.transform.SetParent(root, false);

            // --- A) FASE 1 · LINHA A: MÁQUINA INJETORA PA66 & SETUP SMED (Entrada Oeste X = -20.8, Z = 3.8) ---
            BuildInjectionMoldingMachine(ind.transform, new Vector3(-20.8f, 0f, 3.8f), p);

            // --- B) FASE 2 · LINHA B: PORTAL DE VISÃO ÓPTICA & POKA-YOKE (X = 0.5, Z = 1.1) ---
            BuildOpticalInspectionPortal(ind.transform, new Vector3(0.5f, 0f, 1.1f), p);

            // --- C) FASE 3 · LINHA C: CÉLULA ROBOTIZADA DUPLA NR-12 + TESTE 4.0 (X = 22.8, Z = 3.8) ---
            BuildRoboticCellNr12(ind.transform, new Vector3(22.8f, 0f, 3.8f), runner, p);

            // --- D) ALMOXARIFADO MRO (ITENS DE CONSUMO & PEÇAS) NO CANTO SUDOESTE + LAVA-OLHOS ESTRATÉGICO (X = -31.0, Z = 17.5) ---
            BuildSouthWestMroWarehouse(ind.transform, p);

            // --- D2) SALA ENVIDRAÇADA DE INSTRUMENTAÇÃO INDUSTRIAL & CONTROLE DE PROCESSOS (COM PORTA AUTOMÁTICA & INTERAÇÕES [E]!) ---
            BuildInstrumentationAndProcessControlRoom(ind.transform, runner, p);

            // --- E) TUBULAÇÕES AÉREAS NBR 6493 (Ar Comprimido Azul, Incêndio Vermelho, Eletrocalha) ---
            BuildOverheadPipingNbr6493(ind.transform, p);

            // --- F) DEFENSAS METÁLICAS AMARELAS (GUARD-RAILS NR-11) & EXTINTORES LIVRES DE PASSAGEM ---
            BuildGuardRailsAndSafetyProps(ind.transform, p);

            // --- G) PLACAS AÉREAS DE SETOR DO GALPÃO 1 (FLUXO 3 FASES PV-400, QUALIDADE, SMART 4.0 & PASSAGEM G2) ---
            BuildAllOverheadSectorSigns(ind.transform, p);
        }

        private static void BuildOpticalInspectionPortal(Transform parent, Vector3 pos, DetailPalette p)
        {
            // Usa célula real com proteção acrílica do Unity Factory (Line_04.prefab) ao lado da Linha A!
            var realCell = SpawnCenteredFactoryPrefab($"{UfBgPref}/Line_04.prefab", "Maquina_LinhaA_Portal_Visao_PokaYoke",
                parent, new Vector3(pos.x - 2.65f, 0f, pos.z + 1.2f), 0f, 4.4f, true);

            var g = realCell != null ? realCell : new GameObject("Maquina_LinhaA_Portal_Visao_PokaYoke");
            if (realCell == null)
            {
                g.transform.SetParent(parent, false);
                g.transform.localPosition = pos;
                Box("Coluna_Esq", g.transform, new Vector3(-0.92f, 1.35f, 0f), new Vector3(0.16f, 2.7f, 0.32f), p.DarkFrame, true);
                Box("Coluna_Dir", g.transform, new Vector3( 0.92f, 1.35f, 0f), new Vector3(0.16f, 2.7f, 0.32f), p.DarkFrame, true);
                Box("Cabecote_Visao", g.transform, new Vector3(0f, 2.45f, 0f), new Vector3(2.05f, 0.52f, 0.68f), p.MachineBlue, false);
                Box("Barra_Laser_Scan", g.transform, new Vector3(0f, 2.16f, 0f), new Vector3(1.45f, 0.05f, 0.14f), p.ScreenGlow, false);
                Box("Acrilico_Esq", g.transform, new Vector3(-0.82f, 1.45f, 0f), new Vector3(0.03f, 0.85f, 1.35f), p.AcrylicClear, false);
                Box("Acrilico_Dir", g.transform, new Vector3( 0.82f, 1.45f, 0f), new Vector3(0.03f, 0.85f, 1.35f), p.AcrylicClear, false);
                Cyl("Cilindro_Pneumatico", g.transform, new Vector3(-1.15f, 1.12f, -0.35f), new Vector3(0.14f, 0.42f, 0.14f), p.Steel, false, Quaternion.Euler(0f, 0f, 90f));
            }

            // Interação direta [E] na máquina: abre painel Poka-Yoke!
            var inter = g.AddComponent<MvpInteractable>();
            inter.kind = InteractableKind.B2PokaYoke;
            inter.itemId = "Maquina_Portal_PokaYoke";
            inter.displayLabel = "Fase 2 · Linha B · Célula Óptica Poka-Yoke";
            inter.interactRadius = 3.6f;
        }

        private static void BuildInjectionMoldingMachine(Transform parent, Vector3 pos, DetailPalette p)
        {
            // FASE 1 · INJETORA TERMOPLÁSTICA PA66 TOTALMENTE OPERACIONAL + PORTA DESLIZANTE NR-12 + TALHA MONOVIA DE MOLDES + 3 MOLDES PV-400!
            var g = new GameObject("Maquina_LinhaA_Injetora_PA66_SMED");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;

            // Aço inox prata brilhante (baixo metallic para brilhar limpo em galpão interno sem ficar preto!)
            Material brightInox = new Material(p.OfficeWall);
            brightInox.SetColor("_BaseColor", new Color(0.84f, 0.87f, 0.90f, 1f));
            brightInox.SetFloat("_Metallic", 0.22f);
            brightInox.SetFloat("_Smoothness", 0.48f);

            // Base de ferro fundido + rodapé amarelo de segurança
            Box("Base_Ferro_Fundido",   g.transform, new Vector3(0f, 0.36f, 0f),     new Vector3(4.90f, 0.72f, 1.82f), p.DarkFrame, true);
            Box("Borda_Base_Amarela",   g.transform, new Vector3(0f, 0.06f, 0f),     new Vector3(5.02f, 0.12f, 1.92f), p.Yellow, false);

            // Unidade de Fechamento com VÃO SUPERIOR ABERTO para a Talha Monovia içar e trocar o molde por cima!
            Box("Carenagem_Fech_Esq",   g.transform, new Vector3(-1.82f, 1.38f, 0f), new Vector3(1.16f, 1.36f, 1.68f), p.OfficeWall, true);
            Box("Carenagem_Traseira",   g.transform, new Vector3(-0.35f, 1.38f, -0.78f), new Vector3(1.78f, 1.36f, 0.12f), p.OfficeWall, true);
            Box("Topo_Fech_Esq",        g.transform, new Vector3(-1.82f, 2.02f, 0f), new Vector3(1.18f, 0.14f, 1.66f), p.OfficeWall, false);
            Box("Topo_Fech_Traseiro",   g.transform, new Vector3(-0.35f, 2.02f, -0.64f), new Vector3(1.78f, 0.14f, 0.40f), p.OfficeWall, false);

            // Porta Amarela NR-12 DESLIZANTE (movimentada em 3D pelo InjectionMoldingController ao clicar "Abrir Porta"!)
            var doorPivot = new GameObject("Porta_Seguranca_NR12_Pivot");
            doorPivot.transform.SetParent(g.transform, false);
            doorPivot.transform.localPosition = Vector3.zero;
            Box("Porta_Amarela_Inf",    doorPivot.transform, new Vector3(-0.35f, 0.98f, 0.84f), new Vector3(1.68f, 0.48f, 0.08f), p.Yellow, false);
            Box("Porta_Amarela_Esq",    doorPivot.transform, new Vector3(-1.12f, 1.46f, 0.84f), new Vector3(0.14f, 0.96f, 0.08f), p.Yellow, false);
            Box("Porta_Amarela_Dir",    doorPivot.transform, new Vector3( 0.42f, 1.46f, 0.84f), new Vector3(0.14f, 0.96f, 0.08f), p.Yellow, false);
            Box("Porta_Amarela_Sup",    doorPivot.transform, new Vector3(-0.35f, 1.94f, 0.84f), new Vector3(1.68f, 0.12f, 0.08f), p.Yellow, false);
            Box("Visor_Acrilico_Molde", doorPivot.transform, new Vector3(-0.35f, 1.54f, 0.83f), new Vector3(1.42f, 0.72f, 0.03f), p.AcrylicClear, false);
            Box("Puxador_Porta_NR12",   doorPivot.transform, new Vector3( 0.36f, 1.44f, 0.91f), new Vector3(0.05f, 0.28f, 0.06f), p.MonitorDark, false);

            // Placa Fixa + Placa Móvel Animada + 4 Colunas-Guia Inox Brilhantes
            Box("Placa_Molde_Fixa",     g.transform, new Vector3( 0.12f, 1.38f, 0f), new Vector3(0.22f, 0.88f, 0.92f), brightInox, false);
            var movingPlaten = Box("Placa_Molde_Movel", g.transform, new Vector3(-0.62f, 1.38f, 0f), new Vector3(0.22f, 0.88f, 0.92f), p.MachineBlue, false);
            for (int r = -1; r <= 1; r += 2)
            {
                Cyl($"Coluna_Guia_Sup_{r}", g.transform, new Vector3(-0.35f, 1.72f, r * 0.42f), new Vector3(0.06f, 0.85f, 0.06f), brightInox, false, Quaternion.Euler(0f, 0f, 90f));
                Cyl($"Coluna_Guia_Inf_{r}", g.transform, new Vector3(-0.35f, 1.04f, r * 0.42f), new Vector3(0.06f, 0.85f, 0.06f), brightInox, false, Quaternion.Euler(0f, 0f, 90f));
            }

            // Unidade de Injeção (Leste): canhão inox brilhante + cabeçote azul + Funil Cônico Inox esculpido (Lathe!)
            Box("Suporte_Injecao",      g.transform, new Vector3(1.38f, 1.12f, 0f),  new Vector3(1.88f, 0.82f, 1.24f), p.OfficeWall, true);
            Box("Bloco_Hidraulico_Azul",g.transform, new Vector3(2.12f, 1.32f, 0f),  new Vector3(0.56f, 0.88f, 1.12f), p.MachineBlue, false);
            Cyl("Barril_Canhao_PA66",   g.transform, new Vector3(1.02f, 1.46f, 0f),  new Vector3(0.30f, 0.92f, 0.30f), brightInox, false, Quaternion.Euler(0f, 0f, 90f));
            var funilProf = new Vector2[]
            {
                new Vector2(0.09f, 0.00f), new Vector2(0.14f, 0.18f), new Vector2(0.40f, 0.72f),
                new Vector2(0.40f, 1.02f), new Vector2(0.42f, 1.04f), new Vector2(0.38f, 1.04f)
            };
            AttachSmoothMesh("Funil_Conico_PA66_Inox", g.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("InjHopperInox", funilProf, 24),
                new Vector3(1.18f, 1.88f, 0f), Quaternion.identity, brightInox);
            Cyl("Tampa_Funil",          g.transform, new Vector3(1.18f, 2.94f, 0f),  new Vector3(0.84f, 0.035f, 0.84f), p.DarkFrame, false);

            // Console IHM frontal ao vivo + Torre Andon 3 cores com lentes controladas pelo InjectionMoldingController!
            Box("Console_Pedestal",     g.transform, new Vector3(-1.75f, 1.44f, 0.92f), new Vector3(0.72f, 0.82f, 0.22f), p.MonitorDark, false);
            AttachDesktopDashboardCanvas(g.transform, new Vector3(-1.75f, 1.54f, 1.04f), 0.62f, 0.38f,
                "INJETORA PA66 · IHM OPERACIONAL", "STATUS  : EM PRODUÇÃO\nMOLDE   : PV-400 A | 265 °C\nLOTE    : 0/20 un | [E] IHM");
            Cyl("Andon_Haste_Inj",      g.transform, new Vector3(-2.15f, 2.38f, 0.65f), new Vector3(0.05f, 0.38f, 0.05f), brightInox, false);
            var lV = Cyl("Andon_V_Inj", g.transform, new Vector3(-2.15f, 2.56f, 0.65f), new Vector3(0.11f, 0.08f, 0.11f), p.Green, false);
            var lA = Cyl("Andon_A_Inj", g.transform, new Vector3(-2.15f, 2.72f, 0.65f), new Vector3(0.11f, 0.08f, 0.11f), p.Yellow, false);
            var lR = Cyl("Andon_R_Inj", g.transform, new Vector3(-2.15f, 2.88f, 0.65f), new Vector3(0.11f, 0.08f, 0.11f), p.Red, false);

            // =========================================================================
            // PONTE MONOVIA & TALHA MANUAL DE TROCA DE MOLDES (SMED / NR-11) + MESA DE 3 MOLDES PV-400!
            // =========================================================================
            // 2 Pórticos amarelos suportando o trilho aéreo sobre a Injetora (Z = -1.05) e sobre a Mesa SMED (Z = +2.85)!
            float[] gantryZs = { -1.05f, 2.85f };
            for (int gz = 0; gz < gantryZs.Length; gz++)
            {
                Box($"Talha_Col_O_{gz}", g.transform, new Vector3(-1.45f, 1.82f, gantryZs[gz]), new Vector3(0.11f, 3.64f, 0.11f), p.Yellow, true);
                Box($"Talha_Col_L_{gz}", g.transform, new Vector3( 1.05f, 1.82f, gantryZs[gz]), new Vector3(0.11f, 3.64f, 0.11f), p.Yellow, true);
                Box($"Talha_VigaT_{gz}", g.transform, new Vector3(-0.20f, 3.58f, gantryZs[gz]), new Vector3(2.62f, 0.14f, 0.14f), p.Yellow, false);
            }
            // Trilhos longitudinais de ponte rolante (permitem deslizar em Z e X!)
            Box("Talha_Trilho_O", g.transform, new Vector3(-1.38f, 3.45f, 0.90f), new Vector3(0.09f, 0.12f, 3.98f), p.DarkFrame, false);
            Box("Talha_Trilho_L", g.transform, new Vector3( 0.98f, 3.45f, 0.90f), new Vector3(0.09f, 0.12f, 3.98f), p.DarkFrame, false);

            // Trole móvel + Corrente extensível + Gancho amarelo NR-11 controlados em 3D!
            var trolley = new GameObject("Talha_Trole_Movel");
            trolley.transform.SetParent(g.transform, false);
            trolley.transform.localPosition = new Vector3(-0.22f, 3.31f, 0f);
            Box("Trole_Ponte", trolley.transform, Vector3.zero, new Vector3(0.42f, 0.16f, 0.36f), p.DarkFrame, false);
            Cyl("Trole_Tambor",trolley.transform, new Vector3(0f, -0.04f, 0f), new Vector3(0.18f, 0.16f, 0.18f), p.Yellow, false, Quaternion.Euler(0f, 0f, 90f));

            var chain = Cyl("Talha_Corrente_Movel", g.transform, new Vector3(-0.22f, 2.95f, 0f), new Vector3(0.022f, 0.35f, 0.022f), brightInox, false);

            var hook = new GameObject("Talha_Gancho_Movel");
            hook.transform.SetParent(g.transform, false);
            hook.transform.localPosition = new Vector3(-0.22f, 2.65f, 0f);
            Box("Gancho_Bloco", hook.transform, new Vector3(0f, 0.06f, 0f),  new Vector3(0.16f, 0.14f, 0.10f), p.Yellow, false);
            Box("Gancho_Base",  hook.transform, new Vector3(0f, -0.04f, 0f), new Vector3(0.10f, 0.08f, 0.05f), p.MonitorDark, false);

            // Botoeira Pendente Amarela da Talha (interativa [E] direto para a aba Talha SMED!)
            var pendant = new GameObject("Botoeira_Controle_Talha_SMED");
            pendant.transform.SetParent(g.transform, false);
            pendant.transform.localPosition = new Vector3(-1.38f, 0f, 1.65f);
            Cyl("Botoeira_Cabo",  pendant.transform, new Vector3(0f, 2.38f, 0f), new Vector3(0.014f, 1.06f, 0.014f), p.MonitorDark, false);
            Box("Botoeira_Corpo", pendant.transform, new Vector3(0f, 1.24f, 0f), new Vector3(0.11f, 0.28f, 0.07f), p.Yellow, false);
            Cyl("Botoeira_Emerg", pendant.transform, new Vector3(0f, 1.33f, 0.045f), new Vector3(0.036f, 0.018f, 0.036f), p.Red, false, Quaternion.Euler(90f, 0f, 0f));
            var hoistInter = pendant.AddComponent<MvpInteractable>();
            hoistInter.kind = InteractableKind.InjectionHoistControl;
            hoistInter.itemId = "Talha_SMED_LinhaA";
            hoistInter.displayLabel = "Botoeira da Talha SMED · Controlar Gancho & Trocar Molde PA66";
            hoistInter.interactRadius = 2.6f;

            // Mesa de Troca Rápida SMED com 3 Berços (localZ = +2.25) para os 3 Moldes PA66!
            var smedTable = new GameObject("Mesa_Troca_Moldes_SMED_LinhaA");
            smedTable.transform.SetParent(g.transform, false);
            smedTable.transform.localPosition = new Vector3(-0.22f, 0f, 2.25f);
            Box("MesaSMED_Tampo", smedTable.transform, new Vector3(0f, 0.72f, 0f), new Vector3(2.45f, 0.06f, 0.82f), p.DarkFrame, true);
            Box("MesaSMED_Borda", smedTable.transform, new Vector3(0f, 0.755f, 0f), new Vector3(2.48f, 0.015f, 0.85f), p.Yellow, false);
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                    Box($"MesaSMED_Pe_{ix}_{iz}", smedTable.transform, new Vector3(ix * 1.12f, 0.36f, iz * 0.34f), new Vector3(0.07f, 0.72f, 0.07f), p.Steel, false);
            BuildWallSign(smedTable.transform, "Placa_Mesa_SMED", new Vector3(0f, 0.42f, 0.42f), 180f,
                "MESA DE TROCA RÁPIDA SMED · MOLDES PV-400 (A / B / C)", new Color(0.08f, 0.24f, 0.48f), 2.10f, 0.28f, p, 56);

            // 3 Moldes 3D Esculpidos Distintos (0=Azul Carcaça A, 1=Creme Bucha B, 2=Verde Tampa C)!
            Material[] moldPlateMats =
            {
                p.MachineBlue,
                new Material(p.DeskWood) { color = new Color(0.86f, 0.78f, 0.56f) },
                p.Green
            };
            var moldTfs = new Transform[3];
            for (int mIdx = 0; mIdx < 3; mIdx++)
            {
                var mGo = new GameObject($"Molde_3D_PV400_{(char)('A' + mIdx)}");
                mGo.transform.SetParent(g.transform, false);
                Box("Molde_Placa_E", mGo.transform, new Vector3(-0.15f, 0f, 0f), new Vector3(0.09f, 0.44f, 0.48f), moldPlateMats[mIdx], false);
                Box("Molde_Nucleo",  mGo.transform, new Vector3( 0.00f, 0f, 0f), new Vector3(0.20f, 0.40f, 0.44f), brightInox, false);
                Box("Molde_Placa_D", mGo.transform, new Vector3( 0.15f, 0f, 0f), new Vector3(0.09f, 0.44f, 0.48f), moldPlateMats[mIdx], false);
                Cyl("Molde_Olhal",   mGo.transform, new Vector3( 0.00f, 0.26f, 0f), new Vector3(0.07f, 0.045f, 0.07f), p.Yellow, false, Quaternion.Euler(90f, 0f, 0f));
                Cyl("Molde_Eng_Q",   mGo.transform, new Vector3(-0.08f, 0.06f, 0.25f), new Vector3(0.032f, 0.03f, 0.032f), p.Red, false, Quaternion.Euler(90f, 0f, 0f));
                Cyl("Molde_Eng_F",   mGo.transform, new Vector3( 0.08f, 0.06f, 0.25f), new Vector3(0.032f, 0.03f, 0.032f), p.Blue, false, Quaternion.Euler(90f, 0f, 0f));
                moldTfs[mIdx] = mGo.transform;
            }

            // Conecta o Controlador 3D Operacional completo da Injetora PA66 & Talha SMED!
            var ctrl = g.AddComponent<InjectionMoldingController>();
            ctrl.safetyDoorPivot = doorPivot.transform;
            ctrl.movingPlaten = movingPlaten.transform;
            ctrl.andonGreenLens = lV.GetComponent<Renderer>();
            ctrl.andonAmberLens = lA.GetComponent<Renderer>();
            ctrl.andonRedLens   = lR.GetComponent<Renderer>();
            ctrl.hoistTrolley = trolley.transform;
            ctrl.hoistChain = chain.transform;
            ctrl.hoistHook = hook.transform;
            ctrl.hoistAnchorParent = g.transform;
            ctrl.moldObjects = moldTfs;
            ctrl.collectorNpc = UObject.FindFirstObjectByType<InjectionLineCollectorNpc>();
            var ihmBodyTf = g.transform.Find("Tela_UI_Corporativa/Body");
            if (ihmBodyTf != null) ctrl.ihmBodyText = ihmBodyTf.GetComponent<Text>();

            // Interação direta [E] na Injetora PA66: abre Painel IHM de Operação, Programação, Porta NR-12 & Talha SMED!
            var inter = g.AddComponent<MvpInteractable>();
            inter.kind = InteractableKind.InjectionMachineControl;
            inter.itemId = "Maquina_Injetora_SMED";
            inter.displayLabel = "Fase 1 · Injetora PA66 · Programar Produção, Ligar/Desligar & Trocar Molde SMED";
            inter.interactRadius = 4.2f;
            var injMark = g.AddComponent<DiegeticStationMarker>();
            injMark.ringRadius = 0.95f;
            injMark.localOffset = new Vector3(-1.75f, 0.03f, 1.65f);
        }

        private static void BuildRoboticCellNr12(Transform parent, Vector3 pos, SimulationRunner runner, DetailPalette p)
        {
            var g = new GameObject("Maquina_LinhaC_Celula_Robotica_NR12");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;

            // Material Inox Escovado Brilhante limpo (sem textura escura herdada!) para roletes de saída de paletes
            Shader litSh = Shader.Find("Universal Render Pipeline/Lit");
            if (litSh == null) litSh = Shader.Find("Standard");
            Material brightInox = new Material(litSh);
            brightInox.SetColor("_BaseColor", new Color(0.84f, 0.87f, 0.90f, 1f));
            brightInox.SetFloat("_Metallic", 0.22f);
            brightInox.SetFloat("_Smoothness", 0.50f);

            // Material emissivo vermelho suave para feixes ópticos da Cortina de Luz NR-12
            Material laserRedMat = new Material(litSh);
            laserRedMat.SetColor("_BaseColor", new Color(0.96f, 0.14f, 0.14f, 1f));
            laserRedMat.EnableKeyword("_EMISSION");
            laserRedMat.SetColor("_EmissionColor", new Color(1.6f, 0.15f, 0.15f, 1f));

            // Cercado NR-12 (5,4m × 4,4m) com VÃO OESTE para entrada da Linha C E VÃO LESTE COM CORTINA DE LUZ NR-12 para saída de paletes prontos!
            BuildSafetyFenceSegment(g.transform, "Grade_NR12_Norte",  new Vector3( 0.0f,  0f, -2.20f), 5.4f,  0f,  p);
            BuildSafetyFenceSegment(g.transform, "Grade_NR12_Sul",    new Vector3( 0.0f,  0f,  2.20f), 5.4f,  0f,  p);
            BuildSafetyFenceSegment(g.transform, "Grade_NR12_OesteN", new Vector3(-2.70f, 0f, -1.52f), 1.36f, 90f, p);
            BuildSafetyFenceSegment(g.transform, "Grade_NR12_OesteS", new Vector3(-2.70f, 0f,  1.52f), 1.36f, 90f, p);
            BuildSafetyFenceSegment(g.transform, "Grade_NR12_LesteN", new Vector3( 2.70f, 0f, -1.62f), 1.16f, 90f, p);
            BuildSafetyFenceSegment(g.transform, "Grade_NR12_LesteS", new Vector3( 2.70f, 0f,  1.62f), 1.16f, 90f, p);

            // Portal de Cortina de Luz NR-12 na abertura Leste (túnel exclusivo para paletes + anteparo superior + feixes ópticos + bloqueio físico de pedestres!)
            Box("Cortina_Luz_Pilar_N", g.transform, new Vector3(2.72f, 1.05f, -0.98f), new Vector3(0.11f, 2.10f, 0.11f), p.Yellow, true);
            Box("Cortina_Luz_Pilar_S", g.transform, new Vector3(2.72f, 1.05f,  0.98f), new Vector3(0.11f, 2.10f, 0.11f), p.Yellow, true);
            Box("Cortina_Luz_Viga",    g.transform, new Vector3(2.72f, 2.12f,  0.00f), new Vector3(0.14f, 0.14f, 2.08f), p.DarkFrame, false);
            var curtainLed = Box("Cortina_Luz_LED", g.transform, new Vector3(2.78f, 2.12f, 0.00f), new Vector3(0.04f, 0.07f, 1.80f), p.Green, false);
            // Anteparo superior transparente acima da altura do palete + barra amarela de gabarito + 4 feixes laser vermelhos NR-12!
            Box("Anteparo_Sup_Acrilico", g.transform, new Vector3(2.72f, 1.72f, 0f), new Vector3(0.03f, 0.72f, 1.86f), p.AcrylicClear, false);
            Box("Anteparo_Barra_Inf",    g.transform, new Vector3(2.72f, 1.35f, 0f), new Vector3(0.08f, 0.06f, 1.92f), p.Yellow, false);
            for (int lb = 0; lb < 4; lb++)
            {
                float ly = 0.48f + lb * 0.26f;
                Box($"Feixe_Cortina_NR12_{lb}", g.transform, new Vector3(2.72f, ly, 0f), new Vector3(0.016f, 0.016f, 1.86f), laserRedMat, false);
            }
            // Barreira física invisível de proteção NR-12 (impede o avatar de entrar na célula do robô pela saída de paletes; o palete motorizado atravessa normalmente!)
            var nr12Block = new GameObject("Bloqueio_Pedestre_NR12_Leste");
            nr12Block.transform.SetParent(g.transform, false);
            nr12Block.transform.localPosition = new Vector3(2.72f, 1.05f, 0f);
            var nr12Bc = nr12Block.AddComponent<BoxCollider>();
            nr12Bc.size = new Vector3(0.22f, 2.10f, 2.08f);
            // Guard-rails laterais baixos na saída da esteira de paletes (Norte e Sul do túnel) guiando o palete e afastando pedestres
            BuildGuardRail(g.transform, "Defensa_Saida_Palete_N", new Vector3(3.75f, 0f, -0.92f), 1.90f, 0f, p);
            BuildGuardRail(g.transform, "Defensa_Saida_Palete_S", new Vector3(3.75f, 0f,  0.92f), 1.90f, 0f, p);
            BuildOverheadSectorSign(g.transform, "Placa_Cortina_Saida_Paletes", new Vector3(2.85f, 2.48f, 0f), 90f,
                "SAÍDA DE PALETES · CORTINA DE LUZ NR-12", new Color(0.76f, 0.48f, 0.04f), 2.10f, 0.34f, false, p);

            // Cabine de Teste Funcional 4.0 (canto Noroeste) + Console IHM voltado para FORA do gradil Sul (operação segura NR-12!)
            Box("Cabine_Teste40_Corpo", g.transform, new Vector3(-1.55f, 1.02f, -1.52f), new Vector3(1.18f, 2.04f, 0.78f), p.DarkFrame, true);
            Box("Cabine_Teste40_Borda", g.transform, new Vector3(-1.55f, 2.02f, -1.52f), new Vector3(1.22f, 0.10f, 0.82f), p.MachineBlue, false);
            Box("Pedestal_IHM_Externo", g.transform, new Vector3(-0.20f, 0.72f,  2.38f), new Vector3(0.18f, 1.44f, 0.18f), p.DarkFrame, true);
            Box("Moldura_IHM_Externo",  g.transform, new Vector3(-0.20f, 1.46f,  2.44f), new Vector3(0.88f, 0.56f, 0.08f), p.MonitorDark, false);
            AttachDesktopDashboardCanvas(g.transform, new Vector3(-0.20f, 1.46f, 2.49f), 0.78f, 0.46f,
                "TESTE 4.0 & PALETIZAÇÃO · NR-12", "ROBO 6-EIXOS : PALETIZANDO PV-400\nTESTE 24V    : OK 99,2% | NOK 0,8%\nSAÍDA LESTE  : CORTINA ARMADA [E]", 180f);

            RoboticArmMotion motion = g.AddComponent<RoboticArmMotion>();
            motion.runner = runner;
            motion.lineId = "Linha_C";

            // ÚNICO Braço Robótico Industrial 6-Eixos Realista (Arm.prefab) fazendo coleta na Ponte de Roletes -> Paletização Leste!
            // (Removido o segundo braço amarelo procedural de blocos que prejudicava o realismo!)
            var realArmPref = AssetDatabase.LoadAssetAtPath<GameObject>($"{UfMovPref}/Arm.prefab");
            if (realArmPref != null)
            {
                var armInst = (GameObject)PrefabUtility.InstantiatePrefab(realArmPref);
                armInst.name = "Robo_6Eixos_Paletizador_Real";
                armInst.transform.SetParent(g.transform, false);
                armInst.transform.localPosition = new Vector3(-0.25f, 0.02f, -0.78f);
                armInst.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);
                foreach (var t in armInst.GetComponentsInChildren<Transform>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    if (t.name.Equals("IK Target", StringComparison.OrdinalIgnoreCase))
                        motion.ikTarget = t;
                }
                AddBoundsBoxCollider(armInst);
            }
            else
            {
                Cyl("Pedestal_Robo_A", g.transform, new Vector3(-0.25f, 0.45f, -0.78f), new Vector3(0.75f, 0.45f, 0.75f), p.DarkFrame, true);
                var turret = new GameObject("Robo_Eixo1_Base");
                turret.transform.SetParent(g.transform, false);
                turret.transform.localPosition = new Vector3(-0.25f, 0.90f, -0.78f);
                Cyl("Torre_Giratoria", turret.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.56f, 0.22f, 0.56f), p.Yellow, false);
                motion.baseTurret = turret.transform;
            }

            // Ponte de transferência de roletes de entrada acoplando a saída da Linha C diretamente à estação de Teste 4.0 / Robô!
            Box("Ponte_Roletes_Robo_Base", g.transform, new Vector3(-1.95f, 0.86f, 0.0f), new Vector3(2.25f, 0.14f, 1.15f), p.DarkFrame, true);
            Box("Ponte_Roletes_Robo_Topo", g.transform, new Vector3(-1.95f, 0.94f, 0.0f), new Vector3(2.18f, 0.04f, 1.00f), brightInox, false);
            Box("Ponte_Pe_A", g.transform, new Vector3(-2.85f, 0.42f, -0.45f), new Vector3(0.08f, 0.84f, 0.08f), p.Steel, false);
            Box("Ponte_Pe_B", g.transform, new Vector3(-2.85f, 0.42f,  0.45f), new Vector3(0.08f, 0.84f, 0.08f), p.Steel, false);
            Box("Ponte_Pe_C", g.transform, new Vector3(-0.98f, 0.42f, -0.45f), new Vector3(0.08f, 0.84f, 0.08f), p.Steel, false);
            Box("Ponte_Pe_D", g.transform, new Vector3(-0.98f, 0.42f,  0.45f), new Vector3(0.08f, 0.84f, 0.08f), p.Steel, false);

            // =========================================================================
            // ESTEIRA MOTORIZADA DE SAÍDA DE PALETES (ATRAVESSA CORTINA LESTE -> BAIA DE EMPILHADEIRA!)
            // =========================================================================
            var outfeed = new GameObject("Esteira_Saida_Paletes_Fase3");
            outfeed.transform.SetParent(g.transform, false);
            outfeed.transform.localPosition = new Vector3(2.95f, 0f, 0f); // Estende de localX = +0.55 (dentro) até +5.35 (fora!)
            const float outLen = 4.80f;
            const float outW = 1.36f;
            Box("Paleteira_Long_N", outfeed.transform, new Vector3(0f, 0.16f, -outW * 0.5f), new Vector3(outLen, 0.18f, 0.09f), p.DarkFrame, true);
            Box("Paleteira_Long_S", outfeed.transform, new Vector3(0f, 0.16f,  outW * 0.5f), new Vector3(outLen, 0.18f, 0.09f), p.DarkFrame, true);
            Box("Paleteira_Guia_N", outfeed.transform, new Vector3(0f, 0.25f, -outW * 0.54f), new Vector3(outLen, 0.04f, 0.03f), p.Yellow, false);
            Box("Paleteira_Guia_S", outfeed.transform, new Vector3(0f, 0.25f,  outW * 0.54f), new Vector3(outLen, 0.04f, 0.03f), p.Yellow, false);
            Box("Paleteira_Batente",outfeed.transform, new Vector3(outLen * 0.5f - 0.04f, 0.28f, 0f), new Vector3(0.08f, 0.26f, outW), p.Yellow, true);

            for (int r = 0; r < 16; r++)
            {
                float rx = Mathf.Lerp(-outLen * 0.5f + 0.16f, outLen * 0.5f - 0.16f, r / 15f);
                Cyl($"Rolete_Palete_{r:00}", outfeed.transform, new Vector3(rx, 0.23f, 0f),
                    new Vector3(0.082f, (outW - 0.12f) * 0.5f, 0.082f), brightInox, false, Quaternion.Euler(90f, 0f, 0f));
            }

            // Palete 1 (Em formação pelo Robô dentro da célula NR-12, desliza para fora ao completar 6 caixas!)
            var formingPallet = new GameObject("Palete_Em_Formacao_Robo");
            formingPallet.transform.SetParent(g.transform, false);
            formingPallet.transform.localPosition = new Vector3(1.15f, 0.27f, 0f);
            SpawnPalletWithSixBoxes(formingPallet.transform, p, out var formingBoxes, 2);

            // Palete 2 (Pronto na Baia Externa da Empilhadeira — 100% engatável [G] pela Empilhadeira NR-11 p/ levar ao Stretch ou Galpão 2!)
            var readyPallet = new GameObject("Palete_Pronto_Expedicao_G2");
            readyPallet.transform.SetParent(g.transform, false);
            readyPallet.transform.localPosition = new Vector3(4.45f, 0.27f, 0f);
            SpawnPalletWithSixBoxes(readyPallet.transform, p, out _, 6);
            var readyCol = readyPallet.AddComponent<BoxCollider>();
            readyCol.center = new Vector3(0f, 0.42f, 0f);
            readyCol.size   = new Vector3(1.18f, 0.84f, 0.96f);
            readyPallet.AddComponent<ForkliftCarryablePallet>();

            // Demarcação de piso NR-11 da Baia Externa de Retirada por Empilhadeira (Leste da Célula, acesso direto ao G2 e Stretch!)
            var bayFloor = new GameObject("Baia_Retirada_Empilhadeira_Fase3");
            bayFloor.transform.SetParent(g.transform, false);
            bayFloor.transform.localPosition = new Vector3(4.55f, 0.01f, 0f);
            Box("Baia_Faixa_N", bayFloor.transform, new Vector3(0f, 0f, -1.65f), new Vector3(3.40f, 0.012f, 0.10f), p.Green, false);
            Box("Baia_Faixa_S", bayFloor.transform, new Vector3(0f, 0f,  1.65f), new Vector3(3.40f, 0.012f, 0.10f), p.Green, false);
            Box("Baia_Faixa_L", bayFloor.transform, new Vector3( 1.65f, 0f, 0f), new Vector3(0.10f, 0.012f, 3.40f), p.Green, false);
            Box("Baia_Faixa_O", bayFloor.transform, new Vector3(-1.65f, 0f, 0f), new Vector3(0.10f, 0.012f, 3.40f), p.Green, false);
            BuildOverheadSectorSign(g.transform, "Placa_Baia_Empilhadeira_F3", new Vector3(4.55f, 3.35f, 0f), 0f,
                "BAIA DE EMPILHADEIRA · SAÍDA FASE 3\nPALETES PRONTOS PV-400 → STRETCH / EXPEDIÇÃO G2",
                new Color(0.08f, 0.36f, 0.22f), 3.60f, 0.62f, true, p);

            // Conecta o fluxo contínuo da espinha central à Célula Robótica e Esteira de Saída de Paletes!
            var spine = UObject.FindFirstObjectByType<ProductionSpineFlowController>();
            if (spine != null)
            {
                spine.roboticCellMotion = motion;
                spine.formingPalletRoot = formingPallet.transform;
                spine.formingPalletBoxes = formingBoxes;
                spine.readyPalletOutside = readyPallet;
                spine.lightCurtainStatusLed = curtainLed.GetComponent<Renderer>();
                spine.palletInsideWorldX = pos.x + 1.15f;
                spine.palletOutsideWorldX = pos.x + 4.45f;
            }

            // Interação direta [E] na Célula Robótica: testar Cortina de Luz / Parada NR-12!
            var inter = g.AddComponent<MvpInteractable>();
            inter.kind = InteractableKind.MachineInspectRobot;
            inter.itemId = "Maquina_Robo_NR12";
            inter.displayLabel = "Fase 3 · Célula Robótica NR-12 · Testar Cortina de Luz / Paletização";
            inter.interactRadius = 4.4f;
            inter.roboticArm = motion;
        }

        private static void SpawnPalletWithSixBoxes(Transform parent, DetailPalette p, out GameObject[] boxes, int initialVisible)
        {
            const string wpPref = "Assets/WarehousePack/Prefabs/URP";
            var palPref = AssetDatabase.LoadAssetAtPath<GameObject>($"{wpPref}/EuroPallet.prefab");
            if (palPref != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(palPref);
                inst.name = "EuroPallet_Real";
                inst.transform.SetParent(parent, false);
                inst.transform.localPosition = Vector3.zero;
            }
            else
            {
                Box("Pallet_Base", parent, new Vector3(0f, 0.07f, 0f), new Vector3(1.18f, 0.14f, 0.96f), p.DeskWood, true);
            }

            var boxPref = AssetDatabase.LoadAssetAtPath<GameObject>($"{wpPref}/AssembledCardboardBox.prefab");
            boxes = new GameObject[6];
            Vector3[] offsets =
            {
                new Vector3(-0.24f, 0.145f, -0.22f),
                new Vector3( 0.24f, 0.145f, -0.22f),
                new Vector3(-0.24f, 0.145f,  0.22f),
                new Vector3( 0.24f, 0.145f,  0.22f),
                new Vector3(-0.24f, 0.465f,  0.00f),
                new Vector3( 0.24f, 0.465f,  0.00f)
            };
            for (int i = 0; i < 6; i++)
            {
                GameObject b;
                if (boxPref != null)
                {
                    b = (GameObject)PrefabUtility.InstantiatePrefab(boxPref);
                    b.name = $"Caixa_PV400_Palete_{i + 1}";
                    b.transform.SetParent(parent, false);
                    b.transform.localPosition = offsets[i];
                    b.transform.localScale = Vector3.one * 0.72f;
                }
                else
                {
                    b = Box($"Caixa_PV400_Palete_{i + 1}", parent, offsets[i] + Vector3.up * 0.15f, new Vector3(0.40f, 0.30f, 0.36f), p.DeskWood, false);
                }
                b.SetActive(i < initialVisible);
                boxes[i] = b;
            }
        }

        public static GameObject SpawnCenteredFactoryPrefab(string assetPath, string name, Transform parent,
            Vector3 targetFloorPos, float rotY, float maxHorizontalSpan, bool addCollider)
        {
            var pref = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (pref == null) return null;

            var wrapper = new GameObject(name);
            wrapper.transform.position = Vector3.zero;
            wrapper.transform.rotation = Quaternion.identity;
            wrapper.transform.localScale = Vector3.one;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pref);
            inst.transform.SetParent(wrapper.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            if (PrefabUtility.IsPartOfPrefabInstance(inst))
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            }

            // Calcula bounds com wrapper na origem global (0,0,0) ANTES de parentar em `parent` (evita deslocar pelo offset mundial do pai!)
            var rends = inst.GetComponentsInChildren<Renderer>(false);
            if (rends != null && rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

                float maxHoriz = Mathf.Max(b.size.x, b.size.z);
                float scaleFactor = (maxHorizontalSpan > 0f && maxHoriz > maxHorizontalSpan)
                    ? (maxHorizontalSpan / maxHoriz)
                    : 1.0f;

                inst.transform.localScale = Vector3.one * scaleFactor;
                inst.transform.localPosition = new Vector3(-b.center.x * scaleFactor, -b.min.y * scaleFactor, -b.center.z * scaleFactor);
            }

            wrapper.transform.SetParent(parent, false);
            wrapper.transform.localPosition = targetFloorPos;
            wrapper.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            if (addCollider) AddBoundsBoxCollider(wrapper);
            return wrapper;
        }

        public static void BuildSafetyFencePublic(Transform parent, string name, Vector3 pos, float len, float rotY, DetailPalette p)
        {
            BuildSafetyFenceSegment(parent, name, pos, len, rotY, p);
        }

        private static void BuildSafetyFenceSegment(Transform parent, string name, Vector3 pos, float len, float rotY, DetailPalette p)
        {
            var f = new GameObject(name);
            f.transform.SetParent(parent, false);
            f.transform.localPosition = pos;
            f.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Box("Poste_1", f.transform, new Vector3(-len * 0.5f, 1.0f, 0f), new Vector3(0.09f, 2.0f, 0.09f), p.Yellow, true);
            Box("Poste_2", f.transform, new Vector3( len * 0.5f, 1.0f, 0f), new Vector3(0.09f, 2.0f, 0.09f), p.Yellow, true);
            Box("Barra_Sup", f.transform, new Vector3(0f, 1.95f, 0f), new Vector3(len, 0.07f, 0.07f), p.DarkFrame, false);
            Box("Barra_Inf", f.transform, new Vector3(0f, 0.18f, 0f), new Vector3(len, 0.07f, 0.07f), p.DarkFrame, false);
            Box("Tela_Acrilico", f.transform, new Vector3(0f, 1.06f, 0f), new Vector3(len - 0.12f, 1.68f, 0.02f), p.AcrylicClear, true);
        }

        private static void BuildOverheadPipingNbr6493(Transform parent, DetailPalette p)
        {
            var util = new GameObject("Utilidades_Aereas_NBR6493");
            util.transform.SetParent(parent, false);

            // Linha principal Ar Comprimido (AZUL NBR 6493) a 6.7m de altura + descidas para as 3 linhas!
            Cyl("Rede_Ar_Principal", util.transform, new Vector3(0f, 6.7f, 3.5f), new Vector3(0.14f, 32f, 0.14f), p.PipeBlue, false, Quaternion.Euler(0f, 0f, 90f));
            Cyl("Ramal_Ar_Compressor", util.transform, new Vector3(-31.5f, 6.7f, 7.85f), new Vector3(0.14f, 4.4f, 0.14f), p.PipeBlue, false, Quaternion.Euler(90f, 0f, 0f));

            // Rede Combate a Incêndio / Sprinklers (VERMELHO NBR 6493)
            Cyl("Rede_Incendio_Principal", util.transform, new Vector3(0f, 6.95f, -3.2f), new Vector3(0.14f, 32f, 0.14f), p.PipeRed, false, Quaternion.Euler(0f, 0f, 90f));

            // Eletrocalha Galvanizada principal alimentando os 3 CLPs das Linhas A, B e C
            Box("Eletrocalha_Principal", util.transform, new Vector3(0f, 6.55f, 0.3f), new Vector3(52f, 0.10f, 0.38f), p.Steel, false);

            float[] lineXs = { -14.5f, 0.5f, 15.5f };
            foreach (float lx in lineXs)
            {
                // Descida de Ar Comprimido azul e Eletroduto de energia até o CLP de cada linha do fluxo sequencial
                Cyl($"Descida_Ar_{lx}", util.transform, new Vector3(lx - 1.55f, 3.95f, 3.8f), new Vector3(0.07f, 2.75f, 0.07f), p.PipeBlue, false);
                Cyl($"Eletroduto_CLP_{lx}", util.transform, new Vector3(lx + 1.55f, 4.15f, 0.3f), new Vector3(0.06f, 2.40f, 0.06f), p.Steel, false);
            }
        }

        private static void BuildSouthWestMroWarehouse(Transform parent, DetailPalette p)
        {
            // ALMOXARIFADO MRO · ITENS DE CONSUMO DA FÁBRICA (Canto Sudoeste X: -38.10..-24.30, Z: 14.35..20.80 — ENCOSTADO NA PAREDE OESTE, ZERO CORREDOR OCIOSO & PORTA LONGE DA PILASTRA!)
            var mro = new GameObject("Almoxarifado_MRO_Consumiveis_SW");
            mro.transform.SetParent(parent, false);
            mro.transform.localPosition = new Vector3(-31.0f, 0f, 17.5f);

            const string WpPref = "Assets/WarehousePack/Prefabs/URP";
            // Piso técnico expandido da parede Oeste (-38.10) até a Instrumentação (-24.30) -> ZERO corredor ocioso!
            Box("MRO_Piso_Base", mro.transform, new Vector3(-0.20f, 0.012f, 0f), new Vector3(13.80f, 0.012f, 6.4f), p.OfficeFloor, false);
            // Porta deslocada p/ Leste (local X ∈ [+1.15 .. +4.15] => mundo X ∈ [-29.85 .. -26.85]), 100% LONGE da pilastra em X=-30.78!
            BuildSafetyFenceSegment(mro.transform, "MRO_Grade_N_Oeste", new Vector3(-2.98f, 0f, -3.15f), 8.24f, 0f, p);
            BuildSafetyFenceSegment(mro.transform, "MRO_Grade_N_Leste", new Vector3( 5.42f, 0f, -3.15f), 2.55f, 0f, p);

            // 9 Estantes Industriais PBR reais (BoltlessShelvingUnit): 4 Sul + 2 Oeste encostadas na parede + 3 Leste!
            for (int r = 0; r < 4; r++)
            {
                float sx = -5.10f + r * 2.35f;
                var sh = SpawnPlainPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", $"Estante_MRO_Sul_{r + 1}",
                    mro.transform, new Vector3(sx, 0f, 2.45f), Quaternion.identity);
                IndustrialComplexBuilder.PopulateBoltlessShelfClean(sh, r + 20);
            }
            for (int r = 0; r < 2; r++)
            {
                float sz = -1.55f + r * 2.25f;
                var sh = SpawnPlainPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", $"Estante_MRO_Oeste_{r + 1}",
                    mro.transform, new Vector3(-6.45f, 0f, sz), Quaternion.Euler(0f, 90f, 0f));
                IndustrialComplexBuilder.PopulateBoltlessShelfClean(sh, r + 30);
            }
            float[] eastShelfZs = { -1.95f, -0.05f, 1.85f };
            for (int r = 0; r < eastShelfZs.Length; r++)
            {
                var sh = SpawnPlainPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", $"Estante_MRO_Leste_{r + 1}",
                    mro.transform, new Vector3(6.18f, 0f, eastShelfZs[r]), Quaternion.Euler(0f, -90f, 0f));
                IndustrialComplexBuilder.PopulateBoltlessShelfClean(sh, r + 34);
            }

            // BALCÃO INDUSTRIAL DE ATENDIMENTO MRO EM L (local X ∈ [+1.15 .. +2.98]) + PASSAGEM DE PEDESTRE DEDICADA (local X ∈ [+3.02 .. +4.15]!)
            var counter = new GameObject("Balcao_Atendimento_MRO");
            counter.transform.SetParent(mro.transform, false);
            counter.transform.localPosition = new Vector3(2.08f, 0f, -2.92f);
            Box("Balc_Corpo",      counter.transform, new Vector3(0f, 0.48f, 0f),     new Vector3(1.86f, 0.96f, 0.68f), p.DarkFrame, true);
            Box("Balc_Faixa_Azul", counter.transform, new Vector3(0f, 0.52f, -0.35f), new Vector3(1.82f, 0.58f, 0.02f), p.Blue, false);
            Box("Balc_Tampo",      counter.transform, new Vector3(0f, 0.99f, 0f),     new Vector3(1.94f, 0.06f, 0.80f), p.DeskWood, true);
            Box("Balc_Retorno_L",  counter.transform, new Vector3(-0.72f, 0.48f, 0.72f), new Vector3(0.46f, 0.96f, 0.82f), p.DarkFrame, true);
            Box("Balc_Tampo_L",    counter.transform, new Vector3(-0.72f, 0.99f, 0.72f), new Vector3(0.52f, 0.06f, 0.88f), p.DeskWood, true);
            // Monitor WMS/MRO + Teclado + Leitor de Código de Barras + Bandeja de Requisição no balcão
            Box("MRO_Mon_Base",  counter.transform, new Vector3(-0.34f, 1.04f,  0.04f), new Vector3(0.22f, 0.03f, 0.16f), p.DarkFrame, false);
            Box("MRO_Mon_Haste", counter.transform, new Vector3(-0.34f, 1.17f,  0.06f), new Vector3(0.05f, 0.22f, 0.05f), p.DarkFrame, false);
            Box("MRO_Mon_Mold",  counter.transform, new Vector3(-0.34f, 1.32f,  0.04f), new Vector3(0.64f, 0.36f, 0.035f), p.MonitorDark, false);
            AttachDesktopDashboardCanvas(counter.transform, new Vector3(-0.34f, 1.32f, 0.062f), 0.58f, 0.31f,
                "WMS · ALMOXARIFADO MRO", "ESTOQUE OK : 98,4%\nROLAMENTOS : 48 un\nÓLEO ISO68 : 120 L", 180f);
            Box("MRO_Teclado",   counter.transform, new Vector3(-0.34f, 1.04f, -0.18f), new Vector3(0.42f, 0.02f, 0.14f), p.MonitorDark, false);
            Box("MRO_Scanner",   counter.transform, new Vector3( 0.16f, 1.07f, -0.14f), new Vector3(0.07f, 0.10f, 0.12f), p.Yellow, false);
            IndustrialComplexBuilder.PlacePropCenteredAt(counter.transform, $"{WpPref}/StackingTote.prefab", "MRO_Kit_Balcao",
                new Vector3(0.56f, 1.02f, -0.02f), 0.58f);

            // PASSAGEM DE PEDESTRE AO LADO DO BALCÃO (faixa amarela no piso + portinhola vai-e-vem de acesso livre!)
            Box("MRO_Passagem_Ped_Piso", mro.transform, new Vector3(3.58f, 0.018f, -2.95f), new Vector3(1.12f, 0.008f, 1.40f), p.Green, false);
            Box("MRO_Passagem_FaixaE",   mro.transform, new Vector3(3.04f, 0.020f, -2.95f), new Vector3(0.06f, 0.010f, 1.40f), p.Yellow, false);
            Box("MRO_Passagem_FaixaD",   mro.transform, new Vector3(4.12f, 0.020f, -2.95f), new Vector3(0.06f, 0.010f, 1.40f), p.Yellow, false);
            Box("MRO_Poste_Passagem",    mro.transform, new Vector3(3.05f, 0.55f,  -3.15f), new Vector3(0.07f, 1.10f, 0.07f), p.Yellow, true);

            // ENRIQUECIMENTO REALISTA DO INTERIOR MRO:
            // 1) Bacia de Contenção Amarela com 2 Tambores 200L de Óleo Hidráulico/Lubrificante
            Box("MRO_Bacia_Contencao", mro.transform, new Vector3(-4.20f, 0.10f, -1.55f), new Vector3(1.60f, 0.20f, 0.92f), p.Yellow, true);
            Cyl("MRO_Tambor_Oleo_1",   mro.transform, new Vector3(-4.58f, 0.65f, -1.55f), new Vector3(0.56f, 0.46f, 0.56f), p.Blue, true);
            Cyl("MRO_Tambor_Oleo_2",   mro.transform, new Vector3(-3.82f, 0.65f, -1.55f), new Vector3(0.56f, 0.46f, 0.56f), p.Blue, true);
            // 2) Painel Organizador Colorido de Gaveteiros (Parafusos / Porcas / Conectores) na parede Sul-Oeste
            Box("MRO_Rack_Gaveteiros", mro.transform, new Vector3(-5.80f, 1.15f, 2.95f), new Vector3(1.65f, 1.60f, 0.28f), p.DarkFrame, true);
            Material[] binCols = { p.Blue, p.Yellow, p.Red, p.Green };
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 5; col++)
                    Box($"MRO_Bin_{row}_{col}", mro.transform, new Vector3(-6.40f + col * 0.30f, 0.56f + row * 0.36f, 2.78f),
                        new Vector3(0.24f, 0.22f, 0.22f), binCols[row], false);

            // 2 Paletes de Consumíveis + Carrinho Trolley + Paleteira Manual bem espaçados dentro do MRO expandido!
            for (int pi = 0; pi < 2; pi++)
            {
                float px = -3.40f + pi * 1.55f;
                SpawnPlainPrefab($"{WpPref}/EuroPallet.prefab", $"Palete_MRO_{pi + 1}", mro.transform, new Vector3(px, 0f, 0.85f), Quaternion.identity);
                SpawnPlainPrefab($"{UwBgPref}/Cardboard_A1.prefab", $"Carga_MRO_{pi + 1}", mro.transform, new Vector3(px, 0.145f, 0.85f), Quaternion.Euler(0f, pi * 10f, 0f));
            }
            SpawnPlainPrefab($"{UwBgPref}/Trolley.prefab", "Carrinho_Abastecimento_MRO", mro.transform, new Vector3(-0.35f, 0f, -0.85f), Quaternion.Euler(0f, 20f, 0f));
            SpawnPlainPrefab($"{WpPref}/HandPalletJack.prefab", "Paleteira_MRO_SW", mro.transform, new Vector3(4.55f, 0f, 0.35f), Quaternion.Euler(0f, -85f, 0f));

            // Quadro de Controle de Itens MRO na parede Sul + Placa limpa centralizada sobre o novo balcão (sem pilastra na frente!)
            AttachDesktopDashboardCanvas(mro.transform, new Vector3(0.50f, 2.05f, 3.05f), 2.85f, 1.18f,
                "ALMOXARIFADO MRO · CONTROLE DE CONSUMÍVEIS",
                "ROLAMENTOS 6204-2RS : 48 un (OK)\nCORREIAS V-A42      : 16 un (OK)\nÓLEO HIDRÁULICO 68  : 120 L (MÍN 40L)\nLUVAS / FILTROS / PARAFUSOS : ESTOQUE OK", 0f);
            BuildWallSign(mro.transform, "Placa_Balcao_MRO", new Vector3(2.65f, 2.46f, -3.12f), 0f,
                "ALMOXARIFADO MRO · CONSUMÍVEIS\nPARAFUSOS · ROLAMENTOS · ÓLEOS",
                new Color(0.08f, 0.36f, 0.68f), 2.85f, 0.44f, p, 78);
            BuildOverheadSectorSign(parent, "Placa_Aerea_Faixa_Sul", new Vector3(-4.0f, 5.45f, 14.5f), 0f,
                "FAIXA SUL · UTILIDADES, MRO & OPERAÇÃO", new Color(0.08f, 0.12f, 0.18f), 5.2f, 0.72f, true, p);

            // CHUVEIRO & LAVA-OLHOS DE EMERGÊNCIA NR-26 EM LOCAL ESTRATÉGICO:
            // Encostado na frente do gradil MRO voltado p/ Norte (-Z), 100% desobstruído e com placa alta livre acima do chuveiro!
            IndustrialComplexBuilder.BuildEmergencyShowerAndEyewash(parent, "LavaOlhos_Chuveiro_MRO_Oficina_G1",
                new Vector3(-24.95f, 0f, 13.95f), -90f, p);
        }

        internal static GameObject SpawnPlainPrefab(string assetPath, string name, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            var pref = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (pref == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pref);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = Vector3.one;
            AddBoundsBoxCollider(inst);
            return inst;
        }

        private static void BuildInstrumentationAndProcessControlRoom(Transform parent, SimulationRunner runner, DetailPalette p)
        {
            // SALA FECHADA ENVIDRAÇADA COM PORTA AUTOMÁTICA POR SENSOR: INSTRUMENTAÇÃO INDUSTRIAL & CONTROLE DE PROCESSOS
            // Ocupa X: [-24.2 .. -11.0] (13,2 m), Z: [+14.2 .. +20.6] (6,4 m), altura 3,30 m — colada ao Almoxarifado MRO & Lava-Olhos!
            var room = new GameObject("Sala_Instrumentacao_Controle_Processos");
            room.transform.SetParent(parent, false);

            const string WpPref = "Assets/WarehousePack/Prefabs/URP";
            float cx = -17.60f;
            float cz =  17.40f;
            float w  =  13.20f;
            float d  =   6.40f;
            float frontZ = cz - d * 0.5f; // +14.20 (voltado p/ Corredor Amarelo Sul!)
            float backZ  = cz + d * 0.5f; // +20.60 (parede Sul do Galpão 1)

            // Piso técnico corporativo + Forro acústico branco + 4 Luminárias LED lineares + 2 Point Lights suaves
            Box("Piso_Instrumentacao",  room.transform, new Vector3(cx, 0.015f, cz), new Vector3(w, 0.02f, d), p.OfficeFloor, false);
            Box("Forro_Instrumentacao", room.transform, new Vector3(cx, 3.24f, cz),  new Vector3(w + 0.16f, 0.12f, d + 0.16f), p.CeilingWhite, true);
            for (int lx = -1; lx <= 1; lx += 2)
            {
                for (int lz = -1; lz <= 1; lz += 2)
                    Box($"Lum_Inst_{lx}_{lz}", room.transform, new Vector3(cx + lx * 3.1f, 3.17f, cz + lz * 1.4f), new Vector3(2.2f, 0.03f, 0.42f), p.SkylightEmissive, false);
            }
            for (int li = 0; li < 2; li++)
            {
                var lGo = new GameObject($"Luz_Instrumentacao_{li + 1}");
                lGo.transform.SetParent(room.transform);
                lGo.transform.position = new Vector3(cx - 3.0f + li * 6.0f, 2.95f, cz);
                var pl = lGo.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.color = new Color(0.94f, 0.98f, 1.0f);
                pl.intensity = 9.0f;
                pl.range = 12.0f;
                pl.shadows = LightShadows.None;
            }

            // Paredes fechadas (Sul sólida, Oeste e Leste com rodapé grafite) + Fachada Norte panorâmica de vidro + PORTA AUTOMÁTICA POR SENSOR!
            Box("Parede_Sul_Inst",   room.transform, new Vector3(cx, 1.62f, backZ - 0.08f), new Vector3(w, 3.24f, 0.16f), p.OfficeWall, true);
            Box("Rodape_Sul_Inst",   room.transform, new Vector3(cx, 0.10f, backZ - 0.18f), new Vector3(w - 0.2f, 0.20f, 0.04f), p.DarkFrame, false);
            Box("Parede_Oeste_Inst", room.transform, new Vector3(cx - w * 0.5f, 1.62f, cz), new Vector3(0.16f, 3.24f, d), p.OfficeWall, true);
            Box("Parede_Leste_Inst", room.transform, new Vector3(cx + w * 0.5f, 1.62f, cz), new Vector3(0.16f, 3.24f, d), p.OfficeWall, true);

            // Fachada Norte envidraçada dividida ao meio deixando vão de 2,60 m para a Porta Automática Dupla com Sensor!
            BuildGlassWallSegment(room.transform, "Fachada_Norte_Inst_Oeste", new Vector3(cx - 3.95f, 0f, frontZ), 5.30f, 0f, p);
            BuildGlassWallSegment(room.transform, "Fachada_Norte_Inst_Leste", new Vector3(cx + 3.95f, 0f, frontZ), 5.30f, 0f, p);
            Box("Verga_Porta_Inst", room.transform, new Vector3(cx, 2.78f, frontZ), new Vector3(2.68f, 0.88f, 0.16f), p.DarkFrame, false);
            IndustrialComplexBuilder.BuildAutomaticSensorDoor(room.transform, "Porta_Sensor_Instrumentacao",
                new Vector3(cx, 0f, frontZ), 0f, 2.60f, p, requireBasicEpi: false, runner: runner);

            // Letreiro corporativo ÚNICO e nítido na fachada (removida placa aérea duplicada!)
            BuildOverheadSectorSign(room.transform, "Placa_Fachada_Instrumentacao", new Vector3(cx, 2.86f, frontZ - 0.12f), 0f,
                "INSTRUMENTAÇÃO INDUSTRIAL & CONTROLE DE PROCESSOS", new Color(0.08f, 0.12f, 0.18f), 5.4f, 0.48f, false, p);

            // Demarcação amarela de segurança interna no piso (NR-26) + 2 placas internas compactas de sub-setor
            Box("Inst_Faixa_N", room.transform, new Vector3(cx, 0.028f, frontZ + 0.65f), new Vector3(w - 0.8f, 0.008f, 0.08f), p.Yellow, false);
            Box("Inst_Faixa_S", room.transform, new Vector3(cx, 0.028f, backZ - 0.45f),  new Vector3(w - 0.8f, 0.008f, 0.08f), p.Yellow, false);
            Box("Inst_Faixa_O", room.transform, new Vector3(cx - w * 0.5f + 0.45f, 0.028f, cz + 0.1f), new Vector3(0.08f, 0.008f, d - 1.1f), p.Yellow, false);
            Box("Inst_Faixa_L", room.transform, new Vector3(cx + w * 0.5f - 0.45f, 0.028f, cz + 0.1f), new Vector3(0.08f, 0.008f, d - 1.1f), p.Yellow, false);

            // 2 placas internas suspensas pelo forro (Z = 18.88 -> 100% À FRENTE da pilastra amarela, ZERO corte!)
            BuildWallSign(room.transform, "SubPlaca_Planta_Processos", new Vector3(-22.25f, 2.66f, 18.88f), 0f,
                "PLANTA DIDÁTICA DE PROCESSOS", new Color(0.08f, 0.12f, 0.18f), 2.15f, 0.34f, p, 72);
            Cyl("Haste_SubPlanta_E", room.transform, new Vector3(-23.10f, 3.00f, 18.90f), new Vector3(0.018f, 0.24f, 0.018f), p.Steel, false);
            Cyl("Haste_SubPlanta_D", room.transform, new Vector3(-21.40f, 3.00f, 18.90f), new Vector3(0.018f, 0.24f, 0.018f), p.Steel, false);

            BuildWallSign(room.transform, "SubPlaca_Bancadas_Calibracao", new Vector3(-17.08f, 2.66f, 18.88f), 0f,
                "BANCADAS DE CALIBRAÇÃO · ENCONTRO 15 (SMART 4.0)", new Color(0.08f, 0.12f, 0.18f), 3.30f, 0.34f, p, 70);
            Cyl("Haste_SubBanc_E", room.transform, new Vector3(-18.45f, 3.00f, 18.90f), new Vector3(0.018f, 0.24f, 0.018f), p.Steel, false);
            Cyl("Haste_SubBanc_D", room.transform, new Vector3(-15.70f, 3.00f, 18.90f), new Vector3(0.018f, 0.24f, 0.018f), p.Steel, false);

            // =========================================================================
            // 1) PLANTA DIDÁTICA DE PROCESSOS (OESTE INTERNO: X = -22.25, Z = 18.25) — SKID INOX REALISTA + BOMBA + VÁLVULA + ÁGUA 3D AO VIVO!
            // =========================================================================
            var plant = new GameObject("Planta_Didatica_Processos_PID");
            plant.transform.SetParent(room.transform, false);
            plant.transform.position = new Vector3(-22.25f, 0f, 18.25f);

            // Skid tubular esbelto em aço inox sobre 4 rodízios (ZERO bloco preto pesado!)
            float skidW = 2.24f, skidD = 1.04f, skidH = 2.14f;
            float[] skXs = { -skidW * 0.5f, skidW * 0.5f };
            float[] skZs = { -skidD * 0.5f, skidD * 0.5f };
            for (int ix = 0; ix < 2; ix++)
            {
                for (int iz = 0; iz < 2; iz++)
                {
                    Cyl($"Rodizio_{ix}_{iz}", plant.transform, new Vector3(skXs[ix], 0.055f, skZs[iz]), new Vector3(0.08f, 0.055f, 0.08f), p.MonitorDark, false, Quaternion.Euler(90f, 0f, 0f));
                    Box($"Poste_Inox_{ix}_{iz}", plant.transform, new Vector3(skXs[ix], 0.12f + skidH * 0.5f, skZs[iz]), new Vector3(0.045f, skidH, 0.045f), p.Steel, iz == 1);
                }
            }
            Box("Skid_Bandeja_Inf",   plant.transform, new Vector3(0f, 0.135f, 0f), new Vector3(skidW, 0.035f, skidD), p.Steel, true);
            Box("Skid_Trv_Sup_Frt",   plant.transform, new Vector3(0f, 0.12f + skidH, -skidD * 0.5f), new Vector3(skidW, 0.045f, 0.045f), p.Steel, false);
            Box("Skid_Trv_Sup_Trs",   plant.transform, new Vector3(0f, 0.12f + skidH,  skidD * 0.5f), new Vector3(skidW, 0.045f, 0.045f), p.Steel, false);
            Box("Skid_Trv_Lat_E",     plant.transform, new Vector3(-skidW * 0.5f, 0.12f + skidH, 0f), new Vector3(0.045f, 0.045f, skidD), p.Steel, false);
            Box("Skid_Trv_Lat_D",     plant.transform, new Vector3( skidW * 0.5f, 0.12f + skidH, 0f), new Vector3(0.045f, 0.045f, skidD), p.Steel, false);
            Box("Skid_Grade_Fundo",   plant.transform, new Vector3(-0.18f, 1.30f,  0.46f), new Vector3(1.55f, 1.25f, 0.025f), p.DarkFrame, false);
            Box("Skid_Apoio_Tanque",  plant.transform, new Vector3(-0.62f, 0.64f,  0.00f), new Vector3(0.82f, 0.045f, 0.82f), p.Steel, false);

            // Tanque Cilíndrico Transparente Esculpido (domos Lathe inox + 4 tirantes + escala graduada + água 3D ao vivo!)
            var tankDomeBot = new Vector2[]
            {
                new Vector2(0.04f, 0.00f), new Vector2(0.14f, 0.05f), new Vector2(0.28f, 0.11f),
                new Vector2(0.36f, 0.16f), new Vector2(0.39f, 0.18f), new Vector2(0.39f, 0.21f), new Vector2(0.35f, 0.21f)
            };
            AttachSmoothMesh("Tanque_Domo_Inf", plant.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("PidTankBot", tankDomeBot, 28),
                new Vector3(-0.62f, 0.51f, 0f), Quaternion.identity, p.Steel);
            var tankDomeTop = new Vector2[]
            {
                new Vector2(0.35f, 0.00f), new Vector2(0.39f, 0.00f), new Vector2(0.39f, 0.03f),
                new Vector2(0.34f, 0.08f), new Vector2(0.20f, 0.14f), new Vector2(0.08f, 0.17f), new Vector2(0.06f, 0.22f)
            };
            AttachSmoothMesh("Tanque_Domo_Sup", plant.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("PidTankTop", tankDomeTop, 28),
                new Vector3(-0.62f, 1.84f, 0f), Quaternion.identity, p.Steel);
            // Parede acrílica transparente alinhada a InstrumentationLabModal (Y: 0.72 .. 1.84 => altura 1.12 m)
            Cyl("Tanque_Vidro_Ext", plant.transform, new Vector3(-0.62f, 1.28f, 0f), new Vector3(0.70f, 0.56f, 0.70f), p.AcrylicClear, false);
            for (int tr = 0; tr < 4; tr++)
            {
                float ang = (tr * 90f + 45f) * Mathf.Deg2Rad;
                Cyl($"Tanque_Tirante_{tr}", plant.transform,
                    new Vector3(-0.62f + Mathf.Cos(ang) * 0.37f, 1.28f, Mathf.Sin(ang) * 0.37f),
                    new Vector3(0.014f, 0.60f, 0.014f), p.Steel, false);
            }
            for (int tick = 0; tick <= 4; tick++)
            {
                float ty = 0.78f + tick * 0.25f;
                Box($"Escala_Nivel_{tick}", plant.transform, new Vector3(-0.62f, ty, -0.355f), new Vector3(0.09f, 0.008f, 0.008f), p.DarkFrame, false);
            }
            var waterCol = Cyl("Coluna_Agua_Tanque_PID", plant.transform, new Vector3(-0.62f, 1.08f, 0f), new Vector3(0.62f, 0.35f, 0.62f), p.Cyan, false);
            if (runner != null)
            {
                var labModal = runner.GetComponent<InstrumentationLabModal>();
                if (labModal != null)
                {
                    labModal.tankWaterColumn = waterCol.transform;
                    labModal.tankWaterMaxHeight = 1.08f;
                }
            }

            // Bomba Centrífuga Esculpida (motor TEFC azul aletado por Lathe + voluta + base + tubulação curva inox + Válvula FV-101!)
            var pumpMotorProf = new Vector2[]
            {
                new Vector2(0.00f, 0.00f), new Vector2(0.11f, 0.02f), new Vector2(0.135f, 0.06f),
                new Vector2(0.135f, 0.26f), new Vector2(0.148f, 0.27f), new Vector2(0.125f, 0.29f),
                new Vector2(0.125f, 0.34f), new Vector2(0.065f, 0.36f), new Vector2(0.065f, 0.42f),
                new Vector2(0.145f, 0.44f), new Vector2(0.145f, 0.52f), new Vector2(0.055f, 0.54f)
            };
            AttachSmoothMesh("Bomba_Centrifuga_P01", plant.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("CentrifugalPump", pumpMotorProf, 24),
                new Vector3(0.38f, 0.31f, -0.04f), Quaternion.Euler(0f, 0f, 90f), p.MachineBlue);
            Box("Bomba_Base_Suporte", plant.transform, new Vector3(0.14f, 0.18f, -0.04f), new Vector3(0.46f, 0.06f, 0.24f), p.DarkFrame, false);

            // Tubulação curva contínua em aço inox (saída inferior do tanque -> bomba -> subida -> válvula FV-101 -> topo do tanque!)
            Vector3[] suctionSpine =
            {
                new Vector3(-0.62f, 0.52f, 0.00f), new Vector3(-0.62f, 0.31f, 0.00f),
                new Vector3(-0.48f, 0.31f, -0.04f), new Vector3(-0.16f, 0.31f, -0.04f)
            };
            AttachSmoothMesh("Tubo_Succao_Inox", plant.transform,
                SmoothEpiMeshBuilder.BuildCurvedTubeMesh("PipeSuction", suctionSpine, 0.026f, 0.026f, 12),
                Vector3.zero, Quaternion.identity, p.Steel);
            Vector3[] dischargeSpine =
            {
                new Vector3(-0.12f, 0.44f, -0.04f), new Vector3(-0.12f, 0.96f, -0.04f),
                new Vector3( 0.26f, 0.96f,  0.14f), new Vector3( 0.26f, 2.02f,  0.14f),
                new Vector3(-0.62f, 2.02f,  0.00f), new Vector3(-0.62f, 1.98f,  0.00f)
            };
            AttachSmoothMesh("Tubo_Recalque_Inox", plant.transform,
                SmoothEpiMeshBuilder.BuildCurvedTubeMesh("PipeDischarge", dischargeSpine, 0.024f, 0.024f, 12),
                Vector3.zero, Quaternion.identity, p.Steel);
            // Válvula de Controle Proporcional FV-101 com atuador pneumático diafragma esculpido + volante vermelho!
            var valveGo = new GameObject("Valvula_Controle_FV101");
            valveGo.transform.SetParent(plant.transform, false);
            valveGo.transform.localPosition = new Vector3(0.26f, 1.38f, 0.14f);
            Cyl("Valv_Flange_Inf", valveGo.transform, new Vector3(0f, -0.09f, 0f), new Vector3(0.11f, 0.018f, 0.11f), p.Steel, false);
            Cyl("Valv_Flange_Sup", valveGo.transform, new Vector3(0f,  0.09f, 0f), new Vector3(0.11f, 0.018f, 0.11f), p.Steel, false);
            Cyl("Valv_Corpo",      valveGo.transform, Vector3.zero,                new Vector3(0.08f, 0.08f,  0.08f), p.DarkFrame, false);
            Cyl("Valv_Haste_Atu",  valveGo.transform, new Vector3(0f, 0f, -0.11f), new Vector3(0.026f, 0.11f, 0.026f), p.Steel, false, Quaternion.Euler(90f, 0f, 0f));
            var actProf = new Vector2[]
            {
                new Vector2(0.02f, 0.00f), new Vector2(0.095f, 0.02f), new Vector2(0.115f, 0.045f),
                new Vector2(0.115f, 0.075f), new Vector2(0.085f, 0.11f), new Vector2(0.02f, 0.12f)
            };
            AttachSmoothMesh("Atuador_Diafragma_FV101", valveGo.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("ValveActuator", actProf, 20),
                new Vector3(0f, 0f, -0.22f), Quaternion.Euler(-90f, 0f, 0f), p.Green);
            Cyl("Volante_Manual_FV101", valveGo.transform, new Vector3(0f, 0f, -0.35f), new Vector3(0.11f, 0.014f, 0.11f), p.Red, false, Quaternion.Euler(90f, 0f, 0f));

            // 2 Transmissores Industriais Rosemount esculpidos no topo (LT-101 Nível & PT-102 Pressão 4–20 mA!)
            BuildSculptedTransmitter(plant.transform, "Transmissor_LT101_Nivel",   new Vector3(-0.42f, 2.04f, 0.02f), 0.78f, p);
            BuildSculptedTransmitter(plant.transform, "Transmissor_PT102_Pressao", new Vector3( 0.26f, 2.04f, 0.14f), 0.78f, p);

            // Painel CLP/IHM Industrial Compacto Cinza Claro + Botões Físicos + Inversor VFD + Torre Andon + Tela IHM NÃO-ESPELHADA (rotY = 0f)!
            Box("Painel_CLP_Planta",    plant.transform, new Vector3(0.96f, 1.44f, 0.06f),  new Vector3(0.56f, 0.96f, 0.34f), p.OfficeWall, true);
            Box("Painel_CLP_Borda",     plant.transform, new Vector3(0.96f, 1.44f, -0.115f),new Vector3(0.52f, 0.90f, 0.02f), p.DarkFrame, false);
            AttachDesktopDashboardCanvas(plant.transform, new Vector3(0.96f, 1.62f, -0.132f), 0.46f, 0.34f,
                "IHM CLP · MALHA PID LIC-101",
                "ENCONTRO 15 · SMART 4.0\nPV NÍVEL (LT-101): 62% AO VIVO\nPRESSÃO (PT-102) : 6,4 bar\nVÁLVULA (FV-101) : 4–20 mA\n[E] OPERAR MALHA PID", 0f);
            // Botões físicos luminosos (Verde, Amarelo, Vermelho, Azul) + Botão de Emergência cogumelo + Inversor VFD abaixo!
            Material[] btnMats = { p.Green, p.Yellow, p.Red, p.Blue };
            for (int b = 0; b < 4; b++)
            {
                Cyl($"Botao_CLP_{b}", plant.transform, new Vector3(0.79f + b * 0.085f, 1.24f, -0.132f), new Vector3(0.036f, 0.015f, 0.036f), btnMats[b], false, Quaternion.Euler(90f, 0f, 0f));
            }
            Cyl("Emerg_Colar_Amarelo", plant.transform, new Vector3(1.13f, 1.12f, -0.128f), new Vector3(0.07f, 0.012f, 0.07f), p.Yellow, false, Quaternion.Euler(90f, 0f, 0f));
            Cyl("Emerg_Cogumelo_Verm", plant.transform, new Vector3(1.13f, 1.12f, -0.148f), new Vector3(0.048f, 0.022f, 0.048f), p.Red, false, Quaternion.Euler(90f, 0f, 0f));
            Box("Inversor_VFD_Bomba",  plant.transform, new Vector3(0.96f, 0.64f, 0.12f), new Vector3(0.28f, 0.36f, 0.20f), p.DarkFrame, false);
            Box("Inversor_VFD_Disp",   plant.transform, new Vector3(0.96f, 0.72f, 0.015f),new Vector3(0.14f, 0.08f, 0.01f), p.ScreenGlow, false);
            Cyl("Andon_Haste_Planta",  plant.transform, new Vector3(0.96f, 2.00f, 0.06f), new Vector3(0.028f, 0.14f, 0.028f), p.Steel, false);
            Cyl("Andon_Planta_V",      plant.transform, new Vector3(0.96f, 2.13f, 0.06f), new Vector3(0.072f, 0.045f, 0.072f), p.Green, false);
            Cyl("Andon_Planta_A",      plant.transform, new Vector3(0.96f, 2.22f, 0.06f), new Vector3(0.072f, 0.045f, 0.072f), p.Yellow, false);
            Cyl("Andon_Planta_R",      plant.transform, new Vector3(0.96f, 2.31f, 0.06f), new Vector3(0.072f, 0.045f, 0.072f), p.Red, false);

            var pidInt = plant.AddComponent<MvpInteractable>();
            pidInt.kind = InteractableKind.InstrumentationProcessPid;
            pidInt.itemId = "Planta_Didatica_PID_S6";
            pidInt.displayLabel = "Planta Didática de Processos · Operar Controlador PID (Nível & Válvula)";
            pidInt.interactRadius = 3.4f;
            var pidMark = plant.AddComponent<DiegeticStationMarker>();
            pidMark.ringRadius = 0.90f;
            pidMark.localOffset = new Vector3(0f, 0.03f, -1.25f);

            // Quadro Técnico Branco de DIAGRAMA P&ID em Z = 19.86 (à frente da viga horizontal do galpão -> ZERO corte!) + Gaveteiro Azul Rolante abaixo!
            BuildTexturedPanel(room.transform, "Quadro_PID_Tecnico_HD",
                new Vector3(-20.28f, 1.84f, 19.86f), 1.48f, 0.833f,
                "Assets/_Project/Textures/Instrumentation/Tex_PID_Schematic.jpg", "Mat_Inst_PID_Schematic",
                false, p,
                "DIAGRAMA P&ID · MALHA LIC-101 (ENCONTRO 15)",
                "TK-01 -> BOMBA P-01 -> VÁLVULA FV-101\nLT-101 (NÍVEL)    : 4–20 mA -> CLP PID\nPT-102 (PRESSÃO)  : 0–10 bar -> SCADA");
            Box("Suporte_PID_E", room.transform, new Vector3(-20.88f, 1.15f, 19.89f), new Vector3(0.04f, 2.30f, 0.04f), p.DarkFrame, false);
            Box("Suporte_PID_D", room.transform, new Vector3(-19.68f, 1.15f, 19.89f), new Vector3(0.04f, 2.30f, 0.04f), p.DarkFrame, false);
            BuildRollingToolCabinet(room.transform, "Gaveteiro_Azul_Lab", new Vector3(-20.28f, 0f, 19.50f), p.Blue, p);

            // =========================================================================
            // 2) 2 BANCADAS DE CALIBRAÇÃO DE INSTRUMENTOS (X = -18.70 e -15.45, Z = 18.45 — LIVRES DO PILAR AMARELO!)
            //    CADA BANCADA COM PAINEL TÉCNICO EXCLUSIVO (16:9 HD), LUPA ARTICULADA, GAVETEIRO E INSTRUMENTOS 3D!
            // =========================================================================
            float[] calXs = { -18.70f, -15.45f };
            for (int c = 0; c < calXs.Length; c++)
            {
                var bench = SpawnPlainPrefab($"{WpPref}/PackingTable.prefab", $"Bancada_Calibracao_Inst_{c + 1}",
                    room.transform, new Vector3(calXs[c], 0f, 18.45f), Quaternion.identity);
                if (bench != null)
                {
                    // Pórtico metálico superior com calha de iluminação LED branca + painel frontal HD exclusivo (16:9)
                    Box("Portal_Col_E", bench.transform, new Vector3(-0.85f, 1.48f, 0.34f), new Vector3(0.055f, 1.24f, 0.055f), p.DarkFrame, false);
                    Box("Portal_Col_D", bench.transform, new Vector3( 0.85f, 1.48f, 0.34f), new Vector3(0.055f, 1.24f, 0.055f), p.DarkFrame, false);
                    Box("Portal_Capo",  bench.transform, new Vector3( 0.00f, 2.08f, 0.24f), new Vector3(1.78f, 0.06f, 0.28f), p.DarkFrame, false);
                    Box("Portal_LED",   bench.transform, new Vector3( 0.00f, 2.04f, 0.20f), new Vector3(1.56f, 0.025f, 0.08f), p.SkylightEmissive, false);

                    string benchTex = c == 0
                        ? "Assets/_Project/Textures/Instrumentation/Tex_Bench1_Pressure_Calibrator.jpg"
                        : "Assets/_Project/Textures/Instrumentation/Tex_Bench2_Sensors_PT100.jpg";
                    string benchMat = c == 0 ? "Mat_Inst_Bench1_Pressure" : "Mat_Inst_Bench2_Sensors";
                    BuildTexturedPanel(bench.transform, $"Painel_Instrumentos_HD_{c + 1}",
                        new Vector3(0f, 1.44f, 0.31f), 1.66f, 0.93f, benchTex, benchMat, true, p,
                        c == 0 ? "BANCADA 01 · PRESSÃO 4–20 mA & HART" : "BANCADA 02 · SENSORES M18, CLP & PT-100",
                        c == 0
                            ? "ENCONTRO 15 · CALIBRAÇÃO ZERO & SPAN\nMULTÍMETROS + OSCILOSCÓPIO + FONTE 24V\n[E] CALIBRAR TRANSMISSOR 0–10 bar"
                            : "ENCONTRO 15 · SMART 4.0 & PT-100\nINDUTIVO (METAL) | ÓPTICO (KLT) | CAPACITIVO\n[E] CALIBRAR SENSOR PT-100");

                    // Manta antiestática ESD verde no tampo + Gaveteiro cinza 3 gavetas sob a direita da bancada + Lupa Articulada na esquerda!
                    Box("Manta_ESD_Bancada", bench.transform, new Vector3(0.05f, 0.892f, -0.05f), new Vector3(0.95f, 0.008f, 0.48f), p.Green, false);
                    Box("Gaveteiro_Sob_Mesa", bench.transform, new Vector3(0.58f, 0.42f, -0.02f), new Vector3(0.42f, 0.62f, 0.56f), p.LockerSteel, true);
                    for (int g = 0; g < 3; g++)
                    {
                        Box($"Gav_Frente_{g}", bench.transform, new Vector3(0.58f, 0.22f + g * 0.19f, -0.305f), new Vector3(0.36f, 0.15f, 0.015f), p.OfficeWall, false);
                        Box($"Gav_Pux_{g}",    bench.transform, new Vector3(0.58f, 0.25f + g * 0.19f, -0.322f), new Vector3(0.14f, 0.018f, 0.02f), p.DarkFrame, false);
                    }
                    BuildArticulatedMagnifierLamp(bench.transform, $"Lupa_Articulada_B{c + 1}", new Vector3(-0.66f, 0.89f, 0.06f), p);

                    // Hardware 3D exclusivo sobre cada bancada!
                    if (c == 0)
                    {
                        // Bancada 01: Calibrador portátil HART/Fluke inclinado + Bomba Pneumática Manual com Manômetro Padrão!
                        var fluke = new GameObject("Calibrador_Portatil_HART");
                        fluke.transform.SetParent(bench.transform, false);
                        fluke.transform.localPosition = new Vector3(-0.34f, 0.99f, -0.04f);
                        fluke.transform.localRotation = Quaternion.Euler(-22f, 12f, 0f);
                        Box("Corpo_Amarelo", fluke.transform, Vector3.zero, new Vector3(0.13f, 0.22f, 0.05f), p.Yellow, false);
                        Box("Frente_Escura", fluke.transform, new Vector3(0f, 0.01f, -0.024f), new Vector3(0.105f, 0.18f, 0.012f), p.MonitorDark, false);
                        Box("Tela_LCD",      fluke.transform, new Vector3(0f, 0.055f, -0.032f), new Vector3(0.088f, 0.072f, 0.006f), p.ScreenGlow, false);

                        // Bomba Manual de Pressão + Manômetro Padrão
                        Box("Manifold_Bomba_Base", bench.transform, new Vector3(0.24f, 0.92f, -0.04f), new Vector3(0.24f, 0.05f, 0.14f), p.Steel, false);
                        Cyl("Manometro_Padrao",    bench.transform, new Vector3(0.24f, 1.01f, -0.04f), new Vector3(0.11f, 0.022f, 0.11f), p.CeilingWhite, false, Quaternion.Euler(90f, 0f, 0f));
                        Cyl("Manometro_Aro",       bench.transform, new Vector3(0.24f, 1.01f, -0.035f),new Vector3(0.125f, 0.018f, 0.125f), p.DarkFrame, false, Quaternion.Euler(90f, 0f, 0f));
                        Cyl("Cabo_Pressao_B1",     bench.transform, new Vector3(0.06f, 0.905f, -0.08f), new Vector3(0.016f, 0.18f, 0.016f), p.Red, false, Quaternion.Euler(0f, 0f, 90f));
                    }
                    else
                    {
                        // Bancada 02: Forno Seco Calibrador PT-100 + Trilho Didático de Sensores M18 (Peça Metálica + Caixa KLT Azul!)
                        Box("Forno_Seco_Corpo", bench.transform, new Vector3(-0.28f, 1.03f, -0.02f), new Vector3(0.22f, 0.28f, 0.24f), p.DarkFrame, false);
                        Box("Forno_Seco_Disp",  bench.transform, new Vector3(-0.28f, 1.06f, -0.145f),new Vector3(0.14f, 0.07f, 0.01f), p.Green, false);
                        Cyl("Forno_Poco_Inox",  bench.transform, new Vector3(-0.28f, 1.18f, -0.02f), new Vector3(0.06f, 0.025f, 0.06f), p.Steel, false);
                        Cyl("Sonda_PT100_Haste",bench.transform, new Vector3(-0.28f, 1.28f, -0.02f), new Vector3(0.012f, 0.10f, 0.012f), p.Steel, false);
                        // Trilho de teste M18 (Indutivo -> Metal; Óptico -> Caixa KLT azul; Capacitivo -> Frasco)
                        Box("Trilho_M18_Base",  bench.transform, new Vector3(0.24f, 0.91f, -0.02f), new Vector3(0.46f, 0.035f, 0.22f), p.Steel, false);
                        Box("Alvo_Metal_M18",   bench.transform, new Vector3(0.08f, 0.96f, -0.05f), new Vector3(0.08f, 0.07f, 0.08f), p.Steel, false);
                        Box("Alvo_KLT_Azul",    bench.transform, new Vector3(0.24f, 0.96f, -0.05f), new Vector3(0.09f, 0.07f, 0.09f), p.Blue, false);
                        Cyl("Alvo_Frasco_Cap",  bench.transform, new Vector3(0.39f, 0.965f,-0.05f), new Vector3(0.06f, 0.045f, 0.06f), p.Cyan, false);
                        for (int s = 0; s < 3; s++)
                        {
                            float sx = 0.08f + s * 0.155f;
                            Cyl($"Sensor_M18_{s}", bench.transform, new Vector3(sx, 0.98f, 0.04f), new Vector3(0.026f, 0.045f, 0.026f), p.Steel, false, Quaternion.Euler(90f, 0f, 0f));
                            Cyl($"Sensor_LED_{s}", bench.transform, new Vector3(sx, 0.98f, 0.085f),new Vector3(0.022f, 0.008f, 0.022f), p.Yellow, false, Quaternion.Euler(90f, 0f, 0f));
                        }
                    }

                    var calInt = bench.AddComponent<MvpInteractable>();
                    calInt.kind = InteractableKind.InstrumentationCalibrate;
                    calInt.itemId = $"Bancada_Calibracao_0{c + 1}";
                    calInt.displayLabel = c == 0
                        ? "Bancada 01 · Calibrar Transmissor de Pressão (4–20 mA) · Zero & Span"
                        : "Bancada 02 · Calibrar Sensor PT-100 & Sensores M18 (Encontro 15)";
                    calInt.interactRadius = 3.1f;
                    var calMark = bench.AddComponent<DiegeticStationMarker>();
                    calMark.ringRadius = 0.82f;
                    calMark.localOffset = new Vector3(0f, 0.03f, -1.12f);
                }
            }

            // =========================================================================
            // 2B) CARRINHO MÓVEL INOX 2 PRATELEIRAS COM TRANSMISSOR ROSEMOUNT + CABOS CURVOS (SUBSTITUI PALETEIRA LARANJA!)
            // =========================================================================
            var calCart = new GameObject("Carrinho_Calibracao_Transmissor");
            calCart.transform.SetParent(room.transform, false);
            calCart.transform.localPosition = new Vector3(-16.95f, 0f, 15.85f);
            float cw = 0.78f, cd = 0.54f;
            for (int ix = -1; ix <= 1; ix += 2)
            {
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    Cyl($"Cart_Roda_{ix}_{iz}", calCart.transform, new Vector3(ix * (cw * 0.44f), 0.05f, iz * (cd * 0.42f)), new Vector3(0.085f, 0.038f, 0.085f), p.MonitorDark, false, Quaternion.Euler(0f, 0f, 90f));
                    Cyl($"Cart_Pe_{ix}_{iz}",   calCart.transform, new Vector3(ix * (cw * 0.44f), 0.46f, iz * (cd * 0.42f)), new Vector3(0.032f, 0.40f, 0.032f), p.Blue, false);
                }
            }
            Box("Cart_Band_Inf",  calCart.transform, new Vector3(0f, 0.24f, 0f), new Vector3(cw, 0.035f, cd), p.Steel, false);
            Box("Cart_Band_Sup",  calCart.transform, new Vector3(0f, 0.84f, 0f), new Vector3(cw, 0.038f, cd), p.Steel, true);
            Box("Cart_Borda_N",   calCart.transform, new Vector3(0f, 0.875f, -cd * 0.48f), new Vector3(cw, 0.032f, 0.02f), p.Blue, false);
            Box("Cart_Borda_S",   calCart.transform, new Vector3(0f, 0.875f,  cd * 0.48f), new Vector3(cw, 0.032f, 0.02f), p.Blue, false);
            Cyl("Cart_Alca_E",    calCart.transform, new Vector3(cw * 0.50f, 0.95f, 0f), new Vector3(0.026f, cd * 0.46f, 0.026f), p.DarkFrame, false, Quaternion.Euler(90f, 0f, 0f));
            // Transmissor Diferencial de Pressão Rosemount esculpido em destaque + Calibrador de campo + Cabos vermelho e preto!
            BuildSculptedTransmitter(calCart.transform, "Transmissor_Diferencial_Destaque", new Vector3(-0.10f, 0.86f, 0f), 1.32f, p);
            Box("Calibrador_Mao_Cart", calCart.transform, new Vector3(0.22f, 0.885f, -0.04f), new Vector3(0.14f, 0.045f, 0.20f), p.DarkFrame, false);
            Box("Calibrador_Tela_Cart",calCart.transform, new Vector3(0.22f, 0.910f, -0.06f), new Vector3(0.10f, 0.008f, 0.09f), p.ScreenGlow, false);
            Vector3[] redLead =
            {
                new Vector3(0.18f, 0.90f, 0.04f), new Vector3(0.10f, 0.98f, 0.08f),
                new Vector3(0.02f, 1.08f, 0.06f), new Vector3(-0.04f, 1.16f, 0.02f)
            };
            Vector3[] blkLead =
            {
                new Vector3(0.24f, 0.90f, 0.04f), new Vector3(0.16f, 0.95f, 0.12f),
                new Vector3(0.04f, 1.03f, 0.10f), new Vector3(-0.04f, 1.14f, 0.05f)
            };
            AttachSmoothMesh("Cabo_Teste_Vermelho", calCart.transform, SmoothEpiMeshBuilder.BuildCurvedTubeMesh("RedLead", redLead, 0.007f, 0.007f, 8), Vector3.zero, Quaternion.identity, p.Red);
            AttachSmoothMesh("Cabo_Teste_Preto",    calCart.transform, SmoothEpiMeshBuilder.BuildCurvedTubeMesh("BlkLead", blkLead, 0.007f, 0.007f, 8), Vector3.zero, Quaternion.identity, p.MonitorDark);

            var cartInt = calCart.AddComponent<MvpInteractable>();
            cartInt.kind = InteractableKind.InstrumentationCalibrate;
            cartInt.itemId = "Carrinho_Transmissor_4_20mA";
            cartInt.displayLabel = "Calibrar Transmissor de Pressão (4–20 mA)";
            cartInt.interactRadius = 2.6f;

            // =========================================================================
            // 3) QUADRO 5S HD (À FRENTE DA VIGA!) + GAVETEIRO CINZA + MESA PC ERGONÔMICA COM CADEIRA SENTÁVEL [E] + 2 ESTANTES JUNTAS NO CANTO!
            // =========================================================================
            BuildTexturedPanel(room.transform, "Quadro_5S_Ferramentas_HD",
                new Vector3(-13.48f, 1.88f, 19.86f), 1.76f, 0.99f,
                "Assets/_Project/Textures/Instrumentation/Tex_5S_Calibration_Board.jpg", "Mat_Inst_5S_Board",
                false, p,
                "CALIBRAÇÃO & CONTROLE · 5S INSTRUMENTAÇÃO",
                "CHAVES ISOLADAS · TORQUÍMETRO · ALICATES\nPAQUÍMETRO DIGITAL · CABOS 4 mm · SONDAS");
            Box("Suporte_5S_E", room.transform, new Vector3(-14.22f, 1.18f, 19.89f), new Vector3(0.04f, 2.36f, 0.04f), p.DarkFrame, false);
            Box("Suporte_5S_D", room.transform, new Vector3(-12.74f, 1.18f, 19.89f), new Vector3(0.04f, 2.36f, 0.04f), p.DarkFrame, false);
            BuildRollingToolCabinet(room.transform, "Gaveteiro_Cinza_5S", new Vector3(-14.02f, 0f, 19.50f), p.LockerSteel, p);

            // Mesa Ergonômica Aberta para Computador (NR-17, livre para encaixe da cadeira e pernas!) + Balança de Peso Morto + Monitor RBC!
            var pcBench = new GameObject("Bancada_Certificacao_Instrumentacao");
            pcBench.transform.SetParent(room.transform, false);
            pcBench.transform.localPosition = new Vector3(-13.32f, 0f, 17.85f);
            Box("PC_Tampo_Madeira", pcBench.transform, new Vector3(0f, 0.76f, 0f),        new Vector3(1.56f, 0.045f, 0.78f), p.DeskWood, true);
            Box("PC_Pe_Esq_V",      pcBench.transform, new Vector3(-0.74f, 0.37f, 0f),    new Vector3(0.05f, 0.74f, 0.72f), p.DarkFrame, true);
            Box("PC_Pe_Dir_V",      pcBench.transform, new Vector3( 0.74f, 0.37f, 0f),    new Vector3(0.05f, 0.74f, 0.72f), p.DarkFrame, true);
            Box("PC_Saia_Traseira", pcBench.transform, new Vector3(0f, 0.56f, 0.34f),     new Vector3(1.44f, 0.34f, 0.03f), p.DarkFrame, false);
            // Gaveteiro lateral 3 gavetas detalhado (puxadores + frentes claras) sob a direita, mantendo o centro 100% aberto para a cadeira!
            Box("PC_Gaveteiro_Base", pcBench.transform, new Vector3(0.51f, 0.34f, 0.02f), new Vector3(0.40f, 0.68f, 0.56f), p.LockerSteel, true);
            for (int gv = 0; gv < 3; gv++)
            {
                Box($"PC_Gav_Frente_{gv}", pcBench.transform, new Vector3(0.51f, 0.14f + gv * 0.20f, -0.265f), new Vector3(0.35f, 0.16f, 0.015f), p.OfficeWall, false);
                Box($"PC_Gav_Pux_{gv}",    pcBench.transform, new Vector3(0.51f, 0.17f + gv * 0.20f, -0.282f), new Vector3(0.14f, 0.018f, 0.02f), p.DarkFrame, false);
            }
            // CPU Torre detalhada no piso à esquerda com LED ciano + Monitor 16:9 HD + Teclado + Mouse!
            Box("PC_CPU_Torre",     pcBench.transform, new Vector3(-0.56f, 0.25f, 0.04f), new Vector3(0.22f, 0.50f, 0.46f), p.MonitorDark, true);
            Box("PC_CPU_LED",       pcBench.transform, new Vector3(-0.56f, 0.43f, -0.195f),new Vector3(0.06f, 0.014f, 0.01f), p.Cyan, false);
            Box("Cert_Mon_Base",    pcBench.transform, new Vector3( 0.12f, 0.795f, 0.15f),new Vector3(0.24f, 0.028f, 0.17f), p.DarkFrame, false);
            Box("Cert_Mon_Haste",   pcBench.transform, new Vector3( 0.12f, 0.93f,  0.17f),new Vector3(0.055f, 0.24f, 0.04f), p.DarkFrame, false);
            BuildTexturedPanel(pcBench.transform, "Monitor_Curva_RBC_HD",
                new Vector3(0.12f, 1.13f, 0.13f), 0.72f, 0.405f,
                "Assets/_Project/Textures/Instrumentation/Tex_PC_Calibration_Curve.jpg", "Mat_Inst_PC_CalibrationCurve",
                true, p,
                "CERTIFICADOS RBC · ISO 17025 (ENC. 15/17)",
                "CURVA 4–20 mA : LINEAR (±0,05 mA)\nSTATUS LAB    : APROVADO · ID LGPD");
            Box("Cert_Teclado",     pcBench.transform, new Vector3( 0.10f, 0.792f, -0.14f),new Vector3(0.42f, 0.02f, 0.14f), p.MonitorDark, false);
            Box("Cert_Mouse",       pcBench.transform, new Vector3( 0.39f, 0.792f, -0.14f),new Vector3(0.07f, 0.022f, 0.11f), p.MonitorDark, false);

            // Balança de Peso Morto (Deadweight Pressure Tester) em inox brilhante ao lado esquerdo do monitor!
            BuildDeadweightTester(pcBench.transform, "Balanca_Peso_Morto_RBC", new Vector3(-0.46f, 0.785f, 0.02f), p);

            // Cadeira Ergonômica Giratória SENTÁVEL [E] na frente do Computador de Certificação RBC!
            BuildSittableLabOfficeChair(room.transform, "Cadeira_PC_Instrumentacao",
                new Vector3(-13.20f, 0f, 16.92f), 0f, "Estação PC · Certificados RBC (Instrumentação)", p);

            // 2 Estantes PBR juntas no canto Sudeste (acessíveis, sem atrapalhar o PC/cadeira e com placas 100% centralizadas!)
            float[] shelfZs = { 18.92f, 17.44f };
            for (int s = 0; s < shelfZs.Length; s++)
            {
                var sh = SpawnPlainPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", $"Estante_Sensores_Inst_{s + 1}",
                    room.transform, new Vector3(-11.42f, 0f, shelfZs[s]), Quaternion.Euler(0f, -90f, 0f));
                IndustrialComplexBuilder.PopulateBoltlessShelfClean(sh, s + 55);
                if (sh != null)
                {
                    var rends = sh.GetComponentsInChildren<Renderer>(false);
                    Vector3 signPos = new Vector3(-11.42f, 2.08f, shelfZs[s]);
                    if (rends != null && rends.Length > 0)
                    {
                        Bounds sb = rends[0].bounds;
                        for (int ri = 1; ri < rends.Length; ri++) sb.Encapsulate(rends[ri].bounds);
                        signPos = new Vector3(sb.min.x + 0.04f, sb.max.y + 0.18f, sb.center.z);
                    }
                    BuildWallSign(room.transform, $"Etiqueta_Estante_Inst_{s + 1}", signPos, 90f,
                        s == 0 ? "SENSORES PT-100 · M18 & CABOS" : "TRANSMISSORES DE PRESSÃO & VÁLVULAS",
                        new Color(0.10f, 0.34f, 0.62f), 1.32f, 0.24f, p, 54);
                }
            }
        }

        private static void BuildGuardRailsAndSafetyProps(Transform parent, DetailPalette p)
        {
            var safe = new GameObject("GuardRails_Extintores_Seguranca");
            safe.transform.SetParent(parent, false);

            // Guard-Rails amarelos (defensas metálicas NR-11) protegendo o Miolo Central (Fases 1, 2 e 3) contra tráfego dos corredores!
            float[] railXs = { -14.5f, 0.5f, 15.5f };
            foreach (float rx in railXs)
            {
                BuildGuardRail(safe.transform, $"GuardRail_N_{rx}", new Vector3(rx, 0f, -1.75f), 4.2f, 0f, p);
                BuildGuardRail(safe.transform, $"GuardRail_S_{rx}", new Vector3(rx, 0f,  9.85f), 4.2f, 0f, p);
            }

            // Extintores de incêndio ESCULPIDOS REALISTAS (Lathe + válvula + manômetro + mangueira) em locais abertos (ZERO bloco primitivo ou vão apertado!)
            (Vector3 Pos, float Yaw)[] extSpecs =
            {
                (new Vector3(-13.10f, 0.62f, -5.35f), 180f),
                (new Vector3( 11.75f, 0.62f, -5.95f), 180f),
                (new Vector3(-26.55f, 0.62f, 14.12f),   0f),
                (new Vector3(-10.88f, 0.62f, 14.18f),   0f),
                (new Vector3( 24.00f, 0.62f, 14.18f),   0f)
            };
            for (int i = 0; i < extSpecs.Length; i++)
            {
                IndustrialComplexBuilder.BuildRealisticFireExtinguisher(safe.transform, $"Extintor_NR23_{i + 1}",
                    extSpecs[i].Pos, extSpecs[i].Yaw, p);
            }
        }

        public static void AddBoundsBoxCollider(GameObject go)
        {
            if (go == null || go.GetComponentInChildren<Collider>() != null) return;
            var rends = go.GetComponentsInChildren<Renderer>(false);
            if (rends == null || rends.Length == 0) return;

            Quaternion origRot = go.transform.rotation;
            go.transform.rotation = Quaternion.identity;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

            if (b.size.y >= 0.15f)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = go.transform.InverseTransformPoint(b.center);
                Vector3 lossy = go.transform.lossyScale;
                bc.size = new Vector3(
                    lossy.x > 0.001f ? b.size.x / lossy.x : b.size.x,
                    lossy.y > 0.001f ? b.size.y / lossy.y : b.size.y,
                    lossy.z > 0.001f ? b.size.z / lossy.z : b.size.z
                );
            }
            go.transform.rotation = origRot;
        }

        private static void BuildGuardRail(Transform parent, string name, Vector3 pos, float len, float rotY, DetailPalette p)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Box("Poste_A", g.transform, new Vector3(-len * 0.45f, 0.52f, 0f), new Vector3(0.12f, 1.04f, 0.12f), p.Yellow, true);
            Box("Poste_B", g.transform, new Vector3( len * 0.45f, 0.52f, 0f), new Vector3(0.12f, 1.04f, 0.12f), p.Yellow, true);
            Box("Tril_Sup", g.transform, new Vector3(0f, 0.92f, 0f), new Vector3(len, 0.14f, 0.08f), p.Yellow, true);
            Box("Tril_Mid", g.transform, new Vector3(0f, 0.48f, 0f), new Vector3(len, 0.14f, 0.08f), p.Yellow, true);
            // Colisor contínuo na extensão inteira da guarnição/defensa NR-11 (impede o avatar de atravessar entre os postes!)
            var bc = g.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.56f, 0f);
            bc.size   = new Vector3(len + 0.06f, 1.12f, 0.20f);
        }

        // =========================================================================
        // 4. MONITORES IHM/SCADA 4K (WORLD-SPACE CANVAS) & PLACAS AÉREAS DE SETOR
        // =========================================================================

        public static void BuildCanvasIhmMonitor(Transform parent, string name, Vector3 localPos, float rotY,
            float width, float height, SimulationRunner runner, string lineId, DetailPalette p)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            // Moldura industrial chanfrada
            Box("Moldura_IHM", g.transform, Vector3.zero, new Vector3(width + 0.08f, height + 0.08f, 0.06f), p.MonitorDark, false);

            // Canvas World-Space HD (1000 px por 2.5m => fonte super nítida sem pixelização!)
            var canvasGo = new GameObject("Canvas_IHM_HD");
            canvasGo.transform.SetParent(g.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, -0.038f);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var rt = canvasGo.GetComponent<RectTransform>();
            float pxW = width > 2.2f ? 1100f : 640f;
            float pxH = pxW * (height / width);
            rt.sizeDelta = new Vector2(pxW, pxH);
            rt.localScale = new Vector3(width / pxW, height / pxH, 1f);

            // Fundo escuro SCADA
            var bgImg = canvasGo.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.08f, 0.13f, 0.98f);
            bgImg.raycastTarget = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Faixa de Cabeçalho Colorida (Verde / Amarelo / Vermelho)
            var hdrGo = new GameObject("Header_Bar");
            hdrGo.transform.SetParent(canvasGo.transform, false);
            var hdrImg = hdrGo.AddComponent<Image>();
            hdrImg.color = new Color(0.09f, 0.66f, 0.36f, 1f);
            hdrImg.raycastTarget = false;
            var hdrRt = hdrGo.GetComponent<RectTransform>();
            hdrRt.anchorMin = new Vector2(0f, 0.78f);
            hdrRt.anchorMax = new Vector2(1f, 1f);
            hdrRt.offsetMin = Vector2.zero;
            hdrRt.offsetMax = Vector2.zero;

            var hdrTxtGo = new GameObject("Header_Text");
            hdrTxtGo.transform.SetParent(hdrGo.transform, false);
            var hdrTxt = hdrTxtGo.AddComponent<Text>();
            hdrTxt.font = font;
            hdrTxt.fontStyle = FontStyle.Bold;
            hdrTxt.fontSize = width > 2.2f ? 32 : 28;
            hdrTxt.alignment = TextAnchor.MiddleLeft;
            hdrTxt.color = Color.white;
            hdrTxt.raycastTarget = false;
            hdrTxt.text = $"{lineId} · INICIALIZANDO...";
            StretchRect(hdrTxtGo.GetComponent<RectTransform>(), 18f, 18f, 4f, 4f);

            // Corpo de KPIs em fonte grande e nítida
            var bodyGo = new GameObject("Body_Text");
            bodyGo.transform.SetParent(canvasGo.transform, false);
            var bodyTxt = bodyGo.AddComponent<Text>();
            bodyTxt.font = font;
            bodyTxt.fontSize = width > 2.2f ? 30 : 28;
            bodyTxt.lineSpacing = 1.25f;
            bodyTxt.alignment = TextAnchor.UpperLeft;
            bodyTxt.color = new Color(0.92f, 0.97f, 1.0f);
            bodyTxt.raycastTarget = false;
            bodyTxt.text = "Conectando telemetria DES...";
            var bodyRt = bodyGo.GetComponent<RectTransform>();
            bodyRt.anchorMin = new Vector2(0f, 0f);
            bodyRt.anchorMax = new Vector2(1f, 0.76f);
            bodyRt.offsetMin = new Vector2(20f, 12f);
            bodyRt.offsetMax = new Vector2(-20f, -14f);

            var ihm = g.AddComponent<IndustrialIhmScreen3D>();
            ihm.runner = runner;
            ihm.lineId = lineId;
            ihm.headerBackground = hdrImg;
            ihm.headerText = hdrTxt;
            ihm.bodyText = bodyTxt;
        }

        private static void BuildAllOverheadSectorSigns(Transform parent, DetailPalette p)
        {
            var grp = new GameObject("Placas_Aereas_Setores");
            grp.transform.SetParent(parent, false);

            (string id, Vector3 pos, float rotY, string title, Color col)[] signs =
            {
                ("Placa_LinhaA", new Vector3(-14.5f, 5.1f,  3.8f), 0f,    "FASE 1 · LINHA A (INJEÇÃO PA66 & SMED)",       new Color(0.84f, 0.42f, 0.06f)),
                ("Placa_LinhaB", new Vector3(  0.5f, 5.1f,  3.8f), 0f,    "FASE 2 · LINHA B (SUBMONTAGEM & POKA-YOKE)",   new Color(0.10f, 0.36f, 0.72f)),
                ("Placa_LinhaC", new Vector3( 15.5f, 5.1f,  3.8f), 0f,    "FASE 3 · LINHA C (TESTE 4.0 & ROBÔ NR-12)",    new Color(0.06f, 0.52f, 0.68f)),
                ("Placa_S1",     new Vector3(-18.25f, 3.55f, -5.3f), 180f,"S1 · RECEPÇÃO SST & VESTIÁRIO NR-06",         new Color(0.08f, 0.52f, 0.66f)),
                ("Placa_S2",     new Vector3(  7.7f, 4.8f, -6.5f), 180f,  "S2 · CONTROLE DE QUALIDADE & METROLOGIA",      new Color(0.42f, 0.22f, 0.68f)),
                ("Placa_S5",     new Vector3(-28.0f, 5.1f,  3.5f), -90f,  "S5 · MANUTENÇÃO (ELÉTRICA · MECÂNICA · ROBÓTICA)", new Color(0.76f, 0.14f, 0.14f)),
                ("Placa_PassG2", new Vector3( 29.0f, 5.1f,  3.8f),  90f,  "SAÍDA PV-400 → GALPÃO 2 · LOGÍSTICA",         new Color(0.08f, 0.54f, 0.30f))
            };

            foreach (var s in signs)
            {
                BuildOverheadSectorSign(grp.transform, s.id, s.pos, s.rotY, s.title, s.col, 3.8f, 0.68f, true, p);
            }

            // Onda C: Placas Normativas NR-26 / NBR 7195, Endereçamento de Porta-Paletes, Faixas de Pedestre e Baia Quarentena B2!
            BuildIndustrialSignageAndCrosswalks(grp.transform, p);
        }

        private static void BuildIndustrialSignageAndCrosswalks(Transform parent, DetailPalette p)
        {
            var sig = new GameObject("Sinalizacao_NR26_Enderecamento_Quarentena");
            sig.transform.SetParent(parent, false);

            // 1. Placas Normativas NR-26 / NBR 7195 do Galpão 1 (Produção, Qualidade e Segurança)
            // (A Área de Quarentena oficial fica na Gaiola Metálica em X=4.2, Z=-6.2 fora do escritório — removida baia/placa legada que invadia a mesa B2_Conferencia!)
            (string id, Vector3 pos, float rotY, string txt, Color bg, float w, float h)[] nrSigns =
            {
                ("NR06_EPI_Obrig",   new Vector3(-15.5f, 2.05f, -5.35f), 180f, "OBRIGATÓRIO USO DE EPI (NR-06)\nCALÇADO · ÓCULOS · PROTETOR AURICULAR", new Color(0.08f, 0.36f, 0.78f), 1.85f, 0.52f),
                ("NR12_AGV_Aisle",   new Vector3(  5.5f, 2.25f, -5.35f), 180f, "ROTA AUTÔNOMA AGV MILK RUN\nGALPÃO 2 ↔ LINHAS A / B / C",              new Color(0.06f, 0.48f, 0.62f), 2.05f, 0.50f)
            };
            foreach (var n in nrSigns)
            {
                bool suspendFromCeiling = n.id == "NR12_AGV_Aisle";
                BuildOverheadSectorSign(sig.transform, n.id, n.pos, n.rotY, n.txt, n.bg, n.w, n.h, suspendFromCeiling, p);
                if (n.id == "NR06_EPI_Obrig")
                {
                    Cyl($"Poste_{n.id}", sig.transform, new Vector3(n.pos.x, n.pos.y * 0.5f, n.pos.z), new Vector3(0.07f, n.pos.y * 0.5f, 0.07f), p.Steel, false);
                }
            }

            // 2. Três Faixas de Pedestre Zebradas REAIS (alinhadas ao Portão B1 em X = -20.2 e linhas!)
            Vector3[] crossPos =
            {
                new Vector3(-20.20f, 0.015f, -3.25f),
                new Vector3( -1.00f, 0.015f, -3.25f),
                new Vector3(  0.00f, 0.015f, 11.75f)
            };
            for (int c = 0; c < crossPos.Length; c++)
            {
                var cw = new GameObject($"Faixa_Pedestre_{c + 1}");
                cw.transform.SetParent(sig.transform, false);
                cw.transform.position = crossPos[c];
                for (int s = -2; s <= 2; s++)
                {
                    Box($"Listra_{s + 3}", cw.transform, new Vector3(0f, 0f, s * 0.44f), new Vector3(1.95f, 0.008f, 0.24f), p.CeilingWhite, false);
                }
            }
        }

        private static Font _cachedSignFont;
        private static bool _cachedSignFontIsBold;

        private static Font GetSignFont()
        {
            if (_cachedSignFont != null) return _cachedSignFont;
            // Usa LegacyRuntime.ttf embutida no Unity Engine para garantir 100% de compatibilidade e nitidez tanto em Windows quanto em WebGL (Vercel)!
            _cachedSignFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _cachedSignFontIsBold = false;
            return _cachedSignFont;
        }

        /// <summary>
        /// Placa de parede SINGLE-SIDED de alta legibilidade (ZERO duplicação/fantasma de texto no verso!).
        /// Face legível aponta para -Z local (rotY=180° olha p/ Sul +Z; rotY=0° olha p/ Norte -Z; rotY=90° olha p/ Oeste -X; rotY=-90° olha p/ Leste +X).
        /// </summary>
        public static void BuildWallSign(Transform parent, string name, Vector3 pos, float rotY,
            string title, Color bgCol, float width, float height, DetailPalette p, int maxFontSize = 104)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            // Moldura metálica escura sólida atrás da placa (impede qualquer transparência por trás!)
            Box("Placa_Moldura", g.transform, new Vector3(0f, 0f, 0.020f), new Vector3(width + 0.04f, height + 0.04f, 0.04f), p.DarkFrame, false);

            // Face única nítida voltada para -Z local
            CreateSignFace(g.transform, "Face_Frente", new Vector3(0f, 0f, -0.006f), Quaternion.identity, width, height, title, bgCol, maxFontSize, withWhiteFrame: true);
        }

        public static void BuildOverheadSectorSign(Transform parent, string name, Vector3 pos, float rotY,
            string title, Color bgCol, float width, float height, bool withCables, DetailPalette p)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            Box("Placa_Corpo", g.transform, Vector3.zero, new Vector3(width, height, 0.07f), p.DarkFrame, false);
            if (withCables)
            {
                // Estende os cabos de aço exatamente até as treliças do teto (Y = 9.65m), evitando qualquer cabo solto no ar!
                float signWorldY = g.transform.position.y;
                float cableLen = Mathf.Clamp(9.65f - (signWorldY + height * 0.45f), 1.4f, 7.6f);
                float halfLen = cableLen * 0.5f;
                float startY = height * 0.45f;
                Cyl("Cabo_Esq", g.transform, new Vector3(-width * 0.42f, startY + halfLen, 0f), new Vector3(0.025f, halfLen, 0.025f), p.Steel, false);
                Cyl("Cabo_Dir", g.transform, new Vector3( width * 0.42f, startY + halfLen, 0f), new Vector3(0.025f, halfLen, 0.025f), p.Steel, false);
            }

            // Frente e verso legíveis de ambos os lados do corredor!
            CreateSignFace(g.transform, "Face_Frente", new Vector3(0f, 0f, -0.042f), Quaternion.identity, width, height, title, bgCol, 72, withWhiteFrame: false);
            CreateSignFace(g.transform, "Face_Verso",  new Vector3(0f, 0f,  0.042f), Quaternion.Euler(0f, 180f, 0f), width, height, title, bgCol, 72, withWhiteFrame: false);
        }

        private static void CreateSignFace(Transform parent, string name, Vector3 localPos, Quaternion rot,
            float width, float height, string title, Color bgCol, int maxFontSize = 68, bool withWhiteFrame = false)
        {
            var cGo = new GameObject(name);
            cGo.transform.SetParent(parent, false);
            cGo.transform.localPosition = localPos;
            cGo.transform.localRotation = rot;
            var canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            // Proporção 1:1 rigorosa (width/pxW == height/pxH) -> ZERO distorção de fonte e ZERO corte lateral em qualquer placa do complexo!
            float aspect = Mathf.Max(0.15f, width) / Mathf.Max(0.10f, height);
            float pxH = Mathf.Clamp(1280f / aspect, 220f, 640f);
            float pxW = pxH * aspect;
            var rt = cGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(pxW, pxH);
            rt.localScale = new Vector3(width / pxW, height / pxH, 1f);

            var img = cGo.AddComponent<Image>();
            img.color = withWhiteFrame ? new Color(0.94f, 0.96f, 0.99f, 1f) : bgCol;
            img.raycastTarget = false;

            Transform txtParent = cGo.transform;
            if (withWhiteFrame)
            {
                var innerGo = new GameObject("InnerBg");
                innerGo.transform.SetParent(cGo.transform, false);
                var innerImg = innerGo.AddComponent<Image>();
                innerImg.color = bgCol;
                innerImg.raycastTarget = false;
                StretchRect(innerGo.GetComponent<RectTransform>(), 14f, 14f, 14f, 14f);
                txtParent = innerGo.transform;
            }

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(txtParent, false);
            var txt = txtGo.AddComponent<Text>();
            txt.font = GetSignFont();
            txt.fontStyle = _cachedSignFontIsBold ? FontStyle.Normal : FontStyle.Bold;
            int scaledMax = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(maxFontSize * 1.25f, pxH * 0.44f)), 24, 128);
            txt.fontSize = scaledMax;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 10;
            txt.resizeTextMaxSize = scaledMax;
            txt.lineSpacing = 1.06f;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.color = Color.white;
            txt.raycastTarget = false;
            txt.text = title;
            float padX = Mathf.Clamp(pxW * 0.035f, 22f, 56f);
            float padY = Mathf.Clamp(pxH * 0.08f, 16f, 34f);
            StretchRect(txtGo.GetComponent<RectTransform>(), padX, padX, padY, padY);
        }

        private static void StretchRect(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void CreateInvisibleCollider(string name, Transform parent, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        internal static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) UObject.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        internal static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) UObject.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        // =========================================================================
        // 5. HELPERS ESCULPIDOS & PAINÉIS TEXTURIZADOS HD (LABORATÓRIO DE INSTRUMENTAÇÃO)
        // =========================================================================

        internal static GameObject AttachSmoothMesh(string name, Transform parent, Mesh mesh, Vector3 localPos, Quaternion localRot, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        /// <summary>
        /// Monta painel 3D com moldura fina e textura HD 16:9 voltada para -Z local (Norte, 100% não-espelhada!).
        /// Se a textura ainda não estiver importada, força importação limpa e persiste o Material URP em disco.
        /// </summary>
        internal static void BuildTexturedPanel(Transform parent, string name, Vector3 localPos, float width, float height,
            string textureAssetPath, string matName, bool isBacklitScreen, DetailPalette p,
            string fallbackTitle, string fallbackLines, float rotY = 0f)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            // Moldura fina metálica escura atrás da tela/quadro
            Box("Moldura_HD", root.transform, new Vector3(0f, 0f, 0.014f), new Vector3(width + 0.05f, height + 0.05f, 0.028f), p.DarkFrame, false);

            Material texMat = LoadOrCreateTexturedPanelMaterial(textureAssetPath, matName, isBacklitScreen);
            if (texMat != null)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "Face_HD";
                q.transform.SetParent(root.transform, false);
                q.transform.localPosition = new Vector3(0f, 0f, -0.004f);
                q.transform.localRotation = Quaternion.identity; // Quad aponta p/ -Z local (Norte, sem espelhamento!)
                q.transform.localScale = new Vector3(width, height, 1f);
                UObject.DestroyImmediate(q.GetComponent<Collider>());
                q.GetComponent<Renderer>().sharedMaterial = texMat;
            }
            else
            {
                AttachDesktopDashboardCanvas(root.transform, new Vector3(0f, 0f, -0.006f), width, height, fallbackTitle, fallbackLines, 0f);
            }
        }

        private static Material LoadOrCreateTexturedPanelMaterial(string textureAssetPath, string matName, bool isBacklitScreen)
        {
            string fullPath = Path.Combine(Application.dataPath, "..", textureAssetPath);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(textureAssetPath);
            if (tex == null && File.Exists(fullPath))
            {
                AssetDatabase.ImportAsset(textureAssetPath, ImportAssetOptions.ForceSynchronousImport);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(textureAssetPath);
            }
            if (tex == null) return null;

            var importer = AssetImporter.GetAtPath(textureAssetPath) as TextureImporter;
            if (importer != null && (importer.maxTextureSize < 2048 || importer.anisoLevel < 8 || importer.wrapMode != TextureWrapMode.Clamp))
            {
                importer.textureType = TextureImporterType.Default;
                importer.maxTextureSize = 2048;
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(textureAssetPath);
            }

            const string matDir = "Assets/_Project/Materials/Instrumentation";
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials"))
                AssetDatabase.CreateFolder("Assets/_Project", "Materials");
            if (!AssetDatabase.IsValidFolder(matDir))
                AssetDatabase.CreateFolder("Assets/_Project/Materials", "Instrumentation");

            string matPath = $"{matDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (urpLit != null && mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0.0f);
            mat.SetFloat("_Smoothness", isBacklitScreen ? 0.28f : 0.12f);
            if (isBacklitScreen)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", tex);
                mat.SetColor("_EmissionColor", new Color(0.32f, 0.32f, 0.32f, 1f));
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", null);
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Transmissor Industrial estilo Rosemount (flange coplanar + manifold 3 válvulas + pescoço + carcaça azul Lathe + visor circular LCD!).
        /// </summary>
        private static void BuildSculptedTransmitter(Transform parent, string name, Vector3 localPos, float scale, DetailPalette p)
        {
            var tx = new GameObject(name);
            tx.transform.SetParent(parent, false);
            tx.transform.localPosition = localPos;
            tx.transform.localScale = Vector3.one * scale;

            // Base de suporte + flange coplanar inox + manifold com 2 volantes azuis
            Box("Tx_Base_Inox",   tx.transform, new Vector3(0f, 0.015f, 0f), new Vector3(0.18f, 0.03f, 0.15f), p.Steel, false);
            Box("Tx_Flange_Corp", tx.transform, new Vector3(0f, 0.085f, 0f), new Vector3(0.14f, 0.11f, 0.11f), p.Steel, false);
            Cyl("Tx_Volante_E",   tx.transform, new Vector3(-0.095f, 0.085f, 0f), new Vector3(0.042f, 0.025f, 0.042f), p.DarkFrame, false, Quaternion.Euler(0f, 0f, 90f));
            Cyl("Tx_Volante_D",   tx.transform, new Vector3( 0.095f, 0.085f, 0f), new Vector3(0.042f, 0.025f, 0.042f), p.DarkFrame, false, Quaternion.Euler(0f, 0f, 90f));
            Cyl("Tx_Pescoco",     tx.transform, new Vector3(0f, 0.185f, 0f), new Vector3(0.036f, 0.055f, 0.036f), p.Steel, false);

            // Carcaça cilíndrica eletrônica azul Rosemount esculpida por Lathe + visor frontal de vidro/LCD voltado p/ Norte (-Z)
            var headProf = new Vector2[]
            {
                new Vector2(0.00f, 0.00f), new Vector2(0.068f, 0.01f), new Vector2(0.078f, 0.03f),
                new Vector2(0.078f, 0.11f), new Vector2(0.070f, 0.135f), new Vector2(0.056f, 0.14f)
            };
            AttachSmoothMesh("Tx_Cabecote_Azul", tx.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("RosemountHead", headProf, 22),
                new Vector3(0f, 0.275f, 0.065f), Quaternion.Euler(-90f, 0f, 0f), p.Blue);
            Cyl("Tx_Visor_LCD",   tx.transform, new Vector3(0f, 0.275f, -0.072f), new Vector3(0.105f, 0.008f, 0.105f), p.CeilingWhite, false, Quaternion.Euler(90f, 0f, 0f));
            Box("Tx_Display_Dig", tx.transform, new Vector3(0f, 0.278f, -0.078f), new Vector3(0.062f, 0.032f, 0.005f), p.MonitorDark, false);
            Cyl("Tx_Prensa_Cabo", tx.transform, new Vector3(0.085f, 0.275f, 0f),  new Vector3(0.026f, 0.025f, 0.026f), p.Steel, false, Quaternion.Euler(0f, 0f, 90f));
        }

        /// <summary>
        /// Luminária Lupa Articulada de Bancada (braço pantográfico duplo + cabeçote circular branco com lente e anel LED).
        /// </summary>
        private static void BuildArticulatedMagnifierLamp(Transform parent, string name, Vector3 localPos, DetailPalette p)
        {
            var lamp = new GameObject(name);
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = localPos;

            Box("Lupa_Grampo", lamp.transform, new Vector3(0f, 0.025f, 0f), new Vector3(0.08f, 0.05f, 0.08f), p.DarkFrame, false);
            Cyl("Lupa_Braco_Inf", lamp.transform, new Vector3(0.06f, 0.19f, -0.03f), new Vector3(0.018f, 0.19f, 0.018f), p.OfficeWall, false, Quaternion.Euler(-8f, 0f, -18f));
            Cyl("Lupa_Braco_Sup", lamp.transform, new Vector3(0.20f, 0.36f, -0.11f), new Vector3(0.016f, 0.17f, 0.016f), p.OfficeWall, false, Quaternion.Euler(22f, 0f, -68f));
            var headProf = new Vector2[]
            {
                new Vector2(0.075f, 0.00f), new Vector2(0.115f, 0.008f), new Vector2(0.118f, 0.030f),
                new Vector2(0.092f, 0.042f), new Vector2(0.072f, 0.038f)
            };
            AttachSmoothMesh("Lupa_Cabecote_Anel", lamp.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("MagnifierRing", headProf, 22),
                new Vector3(0.32f, 0.35f, -0.18f), Quaternion.Euler(14f, 0f, -8f), p.CeilingWhite);
            Cyl("Lupa_Lente_Vidro", lamp.transform, new Vector3(0.32f, 0.365f, -0.18f), new Vector3(0.135f, 0.006f, 0.135f), p.AcrylicClear, false, Quaternion.Euler(14f, 0f, -8f));
            Cyl("Lupa_LED_Halo",    lamp.transform, new Vector3(0.32f, 0.348f, -0.18f), new Vector3(0.185f, 0.004f, 0.185f), p.SkylightEmissive, false, Quaternion.Euler(14f, 0f, -8f));
        }

        /// <summary>
        /// Gaveteiro Mecânico Rolante de 5 Gavetas (azul ou cinza industrial) com puxadores em alumínio e rodízios.
        /// </summary>
        internal static void BuildRollingToolCabinet(Transform parent, string name, Vector3 localPos, Material bodyMat, DetailPalette p)
        {
            var cab = new GameObject(name);
            cab.transform.SetParent(parent, false);
            cab.transform.localPosition = localPos;

            Box("Gav_Corpo", cab.transform, new Vector3(0f, 0.49f, 0f), new Vector3(0.76f, 0.82f, 0.50f), bodyMat, true);
            Box("Gav_Tampo", cab.transform, new Vector3(0f, 0.91f, 0f), new Vector3(0.78f, 0.03f, 0.52f), p.MonitorDark, false);
            for (int g = 0; g < 5; g++)
            {
                float gy = 0.18f + g * 0.15f;
                Box($"Gaveta_{g}",  cab.transform, new Vector3(0f, gy, -0.255f), new Vector3(0.68f, 0.12f, 0.015f), bodyMat, false);
                Box($"Puxador_{g}", cab.transform, new Vector3(0f, gy + 0.025f, -0.268f), new Vector3(0.56f, 0.018f, 0.018f), p.Steel, false);
            }
            for (int ix = -1; ix <= 1; ix += 2)
            {
                for (int iz = -1; iz <= 1; iz += 2)
                    Cyl($"Roda_{ix}_{iz}", cab.transform, new Vector3(ix * 0.30f, 0.045f, iz * 0.18f), new Vector3(0.08f, 0.035f, 0.08f), p.MonitorDark, false, Quaternion.Euler(0f, 0f, 90f));
            }
        }

        /// <summary>
        /// Balança de Peso Morto (Deadweight Pressure Tester) de alta precisão sobre bancada de certificação RBC.
        /// </summary>
        private static void BuildDeadweightTester(Transform parent, string name, Vector3 localPos, DetailPalette p)
        {
            var dwt = new GameObject(name);
            dwt.transform.SetParent(parent, false);
            dwt.transform.localPosition = localPos;

            // Material aço inox brilhante para os discos calibrados se destacarem com realismo!
            Material brightInox = new Material(p.Steel);
            brightInox.SetColor("_BaseColor", new Color(0.84f, 0.87f, 0.91f, 1f));
            brightInox.SetFloat("_Metallic", 0.72f);
            brightInox.SetFloat("_Smoothness", 0.62f);

            Box("DWT_Base",        dwt.transform, new Vector3(0f, 0.025f, 0f),     new Vector3(0.42f, 0.05f, 0.28f), p.DarkFrame, false);
            Box("DWT_Bloco_Inox",  dwt.transform, new Vector3(0f, 0.080f, 0f),     new Vector3(0.32f, 0.06f, 0.14f), brightInox, false);
            // Coluna de pistão + pilha de discos calibrados de peso morto (Lathe inox brilhante!)
            var weightProf = new Vector2[]
            {
                new Vector2(0.022f, 0.00f), new Vector2(0.022f, 0.08f), new Vector2(0.095f, 0.085f),
                new Vector2(0.095f, 0.125f), new Vector2(0.088f, 0.130f), new Vector2(0.088f, 0.165f),
                new Vector2(0.075f, 0.170f), new Vector2(0.075f, 0.200f), new Vector2(0.028f, 0.215f)
            };
            AttachSmoothMesh("DWT_Pesos_Calibrados", dwt.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("DeadweightStack", weightProf, 24),
                new Vector3(-0.08f, 0.11f, 0f), Quaternion.identity, brightInox);
            // Manômetro de referência + volante da bomba de fuso
            Cyl("DWT_Coluna_Man",  dwt.transform, new Vector3( 0.10f, 0.15f, 0f), new Vector3(0.026f, 0.06f, 0.026f), brightInox, false);
            Cyl("DWT_Manometro",   dwt.transform, new Vector3( 0.10f, 0.24f, 0f), new Vector3(0.115f, 0.022f, 0.115f), p.CeilingWhite, false, Quaternion.Euler(90f, 0f, 0f));
            Cyl("DWT_Man_Aro",     dwt.transform, new Vector3( 0.10f, 0.24f, 0.004f), new Vector3(0.130f, 0.018f, 0.130f), p.DarkFrame, false, Quaternion.Euler(90f, 0f, 0f));
            Cyl("DWT_Volante",     dwt.transform, new Vector3( 0.22f, 0.08f, 0f), new Vector3(0.11f, 0.014f, 0.11f), p.DarkFrame, false, Quaternion.Euler(0f, 0f, 90f));
        }

        /// <summary>
        /// Cadeira Ergonômica Giratória NR-17 com malhas curvas suaves (5 rodízios + assento anatômico + encosto lombar + braços em T)
        /// e interação [E] (SittableSeat) para o aluno sentar em frente ao computador de calibração!
        /// </summary>
        internal static void BuildSittableLabOfficeChair(Transform parent, string name, Vector3 localPos, float rotY, string seatLabel, DetailPalette p)
        {
            var ch = new GameObject(name);
            ch.transform.SetParent(parent, false);
            ch.transform.localPosition = localPos;
            ch.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            Mesh seatMesh = SmoothEpiMeshBuilder.BuildErgonomicSeatMesh();
            Mesh backMesh = SmoothEpiMeshBuilder.BuildErgonomicBackrestMesh(highBack: false);
            Mesh starMesh = SmoothEpiMeshBuilder.BuildChairFiveStarBaseMesh();

            AttachSmoothMesh("Base_5Hastes", ch.transform, starMesh, new Vector3(0f, 0.048f, 0f), Quaternion.identity, p.DarkFrame);
            for (int w = 0; w < 5; w++)
            {
                float ang = (w / 5f) * Mathf.PI * 2f;
                Vector3 wp = new Vector3(Mathf.Cos(ang) * 0.275f, 0.025f, Mathf.Sin(ang) * 0.275f);
                Cyl($"Rodizio_{w}", ch.transform, wp, new Vector3(0.050f, 0.022f, 0.050f), p.MonitorDark, false, Quaternion.Euler(90f, ang * Mathf.Rad2Deg, 0f));
            }
            Cyl("Pistao_Cromado", ch.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.046f, 0.18f, 0.046f), p.Steel, false);
            Cyl("Capa_Pistao",    ch.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.068f, 0.09f, 0.068f), p.MonitorDark, false);
            Box("Mecanismo_Base", ch.transform, new Vector3(0f, 0.42f, 0.01f), new Vector3(0.22f, 0.055f, 0.24f), p.MonitorDark, false);

            AttachSmoothMesh("Assento_Ergonomico", ch.transform, seatMesh, new Vector3(0f, 0.455f, 0f), Quaternion.identity, p.MonitorDark);
            Box("Haste_Lombar_Bot", ch.transform, new Vector3(0f, 0.43f, -0.22f),  new Vector3(0.085f, 0.032f, 0.18f), p.DarkFrame, false);
            Box("Haste_Lombar_Up",  ch.transform, new Vector3(0f, 0.62f, -0.275f), new Vector3(0.085f, 0.36f, 0.032f), p.DarkFrame, false);
            AttachSmoothMesh("Encosto_Ergonomico", ch.transform, backMesh, new Vector3(0f, 0.50f, -0.235f), Quaternion.identity, p.MonitorDark);
            Box("Suporte_Lombar_Azul", ch.transform, new Vector3(0f, 0.64f, -0.255f), new Vector3(0.38f, 0.065f, 0.025f), p.Blue, false);

            for (int side = -1; side <= 1; side += 2)
            {
                float ax = side * 0.275f;
                Box($"Braco_Haste_{side}", ch.transform, new Vector3(ax, 0.56f, -0.02f), new Vector3(0.032f, 0.21f, 0.042f), p.DarkFrame, false);
                Box($"Braco_Apoio_{side}", ch.transform, new Vector3(ax, 0.675f, 0.01f), new Vector3(0.072f, 0.032f, 0.28f), p.MonitorDark, false);
            }

            var cCol = ch.AddComponent<BoxCollider>();
            cCol.center = new Vector3(0f, 0.50f, -0.03f);
            cCol.size = new Vector3(0.56f, 1.00f, 0.54f);

            var seat = ch.AddComponent<SittableSeat>();
            seat.seatLabel = seatLabel;
            seat.seatLocalOffset = new Vector3(0f, -0.22f, 0.02f);
            seat.standLocalOffset = new Vector3(0f, 0.06f, -0.78f);
            seat.seatFacingLocalYaw = 0f;
            seat.openSenaiTabletOnSit = false;

            var sInt = ch.AddComponent<MvpInteractable>();
            sInt.kind = InteractableKind.SitSeat;
            sInt.itemId = name;
            sInt.displayLabel = $"Sentar na {seatLabel}";
            sInt.interactRadius = 1.85f;
            sInt.sittableSeat = seat;
        }

        // =========================================================================
        // 6. SALA / LOUNGE ACONCHEGANTE DE DDS & KAIZEN (COMPACTA 8,2m × 5,45m — LIBERA +4,8m P/ NOVOS SETORES!)
        //    Painel Ripado de Madeira + Piso Amadeirado + Pendentes Quentes + Café & Hidratação +
        //    Quadro DDS HD + Púlpito Roberto + Quadro Kaizen HD + Smart TV + Caixa de Ideias + Jardineira + Bancos Sentáveis [E]!
        // =========================================================================

        public static void BuildCozyDdsKaizenLounge(Transform parent, RuntimeAnimatorController acIdle, DetailPalette p)
        {
            var dds = new GameObject("Area_DDS_Kaizen_GestaoVista_G1");
            dds.transform.SetParent(parent, false);

            // Compacta: X [-10.80 .. -2.60] (8,20 m), Z [14.20 .. 19.65] (5,45 m -> 100% À FRENTE da pilastra amarela!)
            // Libera 5,40 m de área nobre em X [-2.60 .. +2.80] para futuros novos setores!
            float minX = -10.80f, maxX = -2.60f;
            float minZ =  14.20f, maxZ = 19.65f;
            float cx = (minX + maxX) * 0.5f; // -6.70
            float cz = (minZ + maxZ) * 0.5f; // 16.925
            float w  = maxX - minX;          //  8.20
            float d  = maxZ - minZ;          //  5.45
            float wallH = 2.95f;

            // Materiais aconchegantes exclusivos (madeira carvalho quente, fundo ripado nogueira, folhagem verde natural)
            Material warmOak = new Material(p.DeskWood);
            warmOak.SetColor("_BaseColor", new Color(0.68f, 0.49f, 0.30f, 1f));
            warmOak.SetFloat("_Smoothness", 0.28f);

            Material floorOak = new Material(p.DeskWood);
            floorOak.SetColor("_BaseColor", new Color(0.56f, 0.40f, 0.25f, 1f));
            floorOak.SetFloat("_Smoothness", 0.32f);

            Material walnutBack = new Material(p.DarkFrame);
            walnutBack.SetColor("_BaseColor", new Color(0.24f, 0.17f, 0.12f, 1f));
            walnutBack.SetFloat("_Smoothness", 0.14f);

            Material leafGreen = new Material(p.Green);
            leafGreen.SetColor("_BaseColor", new Color(0.16f, 0.44f, 0.18f, 1f));
            leafGreen.SetFloat("_Smoothness", 0.22f);

            Material warmBulb = new Material(p.SkylightEmissive);
            warmBulb.SetColor("_BaseColor", new Color(1.0f, 0.92f, 0.76f, 1f));
            warmBulb.EnableKeyword("_EMISSION");
            warmBulb.SetColor("_EmissionColor", new Color(1.8f, 1.45f, 0.95f, 1f));

            Material waterJugMat = new Material(p.AcrylicClear);
            waterJugMat.SetColor("_BaseColor", new Color(0.56f, 0.84f, 0.98f, 0.55f));

            // 1. Piso amadeirado aconchegante + faixa amarela NR-26 na entrada Norte + letreiro limpo no topo
            Box("Piso_Madeira_DDS", dds.transform, new Vector3(cx, 0.015f, cz), new Vector3(w, 0.022f, d), floorOak, false);
            Box("Faixa_Entrada_DDS_N", dds.transform, new Vector3(cx, 0.029f, minZ + 0.05f), new Vector3(w, 0.008f, 0.09f), p.Yellow, false);
            Box("Faixa_Entrada_DDS_L", dds.transform, new Vector3(maxX - 0.04f, 0.029f, 15.38f), new Vector3(0.08f, 0.008f, 2.36f), p.Yellow, false);
            BuildOverheadSectorSign(dds.transform, "Placa_Area_DDS",
                new Vector3(cx, 3.48f, minZ + 0.28f), 0f, "SALA DDS & KAIZEN · GESTÃO À VISTA",
                new Color(0.08f, 0.12f, 0.18f), 4.2f, 0.52f, true, p);

            // 2. Paredes em Painel Ripado de Madeira (Oeste completa, Sul completa em Z=19.65 à frente da pilastra, e Leste parcial!)
            BuildWoodSlatWall(dds.transform, "Parede_Ripada_Sul",   new Vector3(cx, 0f, maxZ),   w,    wallH,  0f, walnutBack, warmOak);
            BuildWoodSlatWall(dds.transform, "Parede_Ripada_Oeste", new Vector3(minX, 0f, cz),   d,    wallH, -90f, walnutBack, warmOak);
            BuildWoodSlatWall(dds.transform, "Parede_Ripada_Leste", new Vector3(maxX, 0f, 18.10f), 3.10f, wallH, 90f, walnutBack, warmOak);

            // 3. Trilho Industrial Preto + 3 Luminárias Pendentes Metálicas Esculpidas (Lathe) + Luz Quente Aconchegante!
            Box("Trilho_Luz_DDS", dds.transform, new Vector3(cx, 3.20f, 16.85f), new Vector3(7.20f, 0.055f, 0.07f), p.MonitorDark, false);
            float[] pendXs = { -9.15f, -6.70f, -4.25f };
            var shadeProf = new Vector2[]
            {
                new Vector2(0.03f, 0.18f), new Vector2(0.06f, 0.14f), new Vector2(0.14f, 0.06f),
                new Vector2(0.22f, 0.01f), new Vector2(0.20f, 0.00f), new Vector2(0.12f, 0.05f)
            };
            for (int li = 0; li < pendXs.Length; li++)
            {
                Cyl($"Cabo_Pend_{li}",  dds.transform, new Vector3(pendXs[li], 2.98f, 16.85f), new Vector3(0.012f, 0.22f, 0.012f), p.MonitorDark, false);
                AttachSmoothMesh($"Cupula_Pend_{li}", dds.transform,
                    SmoothEpiMeshBuilder.BuildLatheMesh($"DdsPendant_{li}", shadeProf, 20),
                    new Vector3(pendXs[li], 2.66f, 16.85f), Quaternion.identity, p.Steel);
                Cyl($"Lampada_Quente_{li}", dds.transform, new Vector3(pendXs[li], 2.68f, 16.85f), new Vector3(0.075f, 0.035f, 0.075f), warmBulb, false);
            }
            var warmLightGo = new GameObject("Luz_Aconchegante_DDS");
            warmLightGo.transform.SetParent(dds.transform);
            warmLightGo.transform.position = new Vector3(cx, 2.75f, 17.00f);
            var wl = warmLightGo.AddComponent<Light>();
            wl.type = LightType.Point;
            wl.color = new Color(1.0f, 0.90f, 0.74f);
            wl.intensity = 10.5f;
            wl.range = 10.5f;
            wl.shadows = LightShadows.None;

            // 4. CANTINHO DO CAFÉ & HIDRATAÇÃO (Parede Oeste frontal: X = -10.42, Z = 15.55)
            var cafe = new GameObject("Cantinho_Cafe_Hidratacao_DDS");
            cafe.transform.SetParent(dds.transform, false);
            cafe.transform.localPosition = new Vector3(-10.42f, 0f, 15.55f);
            Box("Balcao_Corpo", cafe.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.54f, 0.80f, 1.56f), warmOak, true);
            Box("Balcao_Tampo", cafe.transform, new Vector3(0.01f, 0.84f, 0f), new Vector3(0.58f, 0.045f, 1.60f), p.OfficeWall, false);
            for (int dr = -1; dr <= 1; dr++)
            {
                Box($"Balcao_Porta_{dr}", cafe.transform, new Vector3(0.28f, 0.42f, dr * 0.50f), new Vector3(0.018f, 0.72f, 0.46f), floorOak, false);
                Box($"Balcao_Pux_{dr}",   cafe.transform, new Vector3(0.30f, 0.52f, dr * 0.50f + 0.14f), new Vector3(0.018f, 0.14f, 0.016f), p.DarkFrame, false);
            }
            // Cafeteira + Jarra de Café + Organizador de Copos + Bebedouro com Garrafão 20L Lathe!
            Box("Cafeteira_Base",  cafe.transform, new Vector3(0.02f, 0.89f, -0.50f), new Vector3(0.20f, 0.04f, 0.22f), p.MonitorDark, false);
            Box("Cafeteira_Torre", cafe.transform, new Vector3(-0.04f, 1.04f,-0.50f), new Vector3(0.11f, 0.26f, 0.18f), p.MonitorDark, false);
            Box("Cafeteira_Topo",  cafe.transform, new Vector3(0.02f, 1.15f, -0.50f), new Vector3(0.20f, 0.06f, 0.20f), p.MonitorDark, false);
            Cyl("Jarra_Cafe",      cafe.transform, new Vector3(0.05f, 0.98f, -0.50f), new Vector3(0.12f, 0.08f, 0.12f), walnutBack, false);
            Box("Organiz_Cafe",    cafe.transform, new Vector3(0.02f, 0.90f, -0.14f), new Vector3(0.18f, 0.07f, 0.24f), warmOak, false);
            Box("Bebedouro_Corp",  cafe.transform, new Vector3(-0.02f, 1.07f, 0.36f), new Vector3(0.30f, 0.42f, 0.30f), p.CeilingWhite, false);
            Box("Bebedouro_Rec",   cafe.transform, new Vector3(0.13f, 1.04f,  0.36f), new Vector3(0.03f, 0.18f, 0.20f), p.DarkFrame, false);
            Cyl("Torn_Azul",       cafe.transform, new Vector3(0.15f, 1.11f,  0.31f), new Vector3(0.022f, 0.02f, 0.022f), p.Blue, false, Quaternion.Euler(0f, 0f, 90f));
            Cyl("Torn_Verm",       cafe.transform, new Vector3(0.15f, 1.11f,  0.41f), new Vector3(0.022f, 0.02f, 0.022f), p.Red, false, Quaternion.Euler(0f, 0f, 90f));
            var jugProf = new Vector2[]
            {
                new Vector2(0.045f, 0.00f), new Vector2(0.055f, 0.06f), new Vector2(0.135f, 0.13f),
                new Vector2(0.135f, 0.34f), new Vector2(0.120f, 0.40f), new Vector2(0.02f, 0.42f)
            };
            AttachSmoothMesh("Garrafao_20L_DDS", cafe.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("DdsWaterJug20L", jugProf, 22),
                new Vector3(-0.02f, 1.27f, 0.36f), Quaternion.identity, waterJugMat);
            // Prateleira de canecas + Dispenser papel toalha + Placa "CAFÉ & HIDRATAÇÃO - DDS"
            for (int r = 0; r < 2; r++)
            {
                for (int mIdx = 0; mIdx < 3; mIdx++)
                    Cyl($"Caneca_{r}_{mIdx}", cafe.transform, new Vector3(-0.22f, 1.44f + r * 0.16f, -0.62f + mIdx * 0.14f), new Vector3(0.065f, 0.045f, 0.065f), p.CeilingWhite, false);
            }
            Box("Dispenser_Papel", cafe.transform, new Vector3(-0.22f, 1.54f, -0.02f), new Vector3(0.12f, 0.28f, 0.24f), p.CeilingWhite, false);
            BuildWallSign(dds.transform, "Placa_Cafe_DDS", new Vector3(-10.69f, 2.18f, 15.55f), -90f,
                "CAFÉ & HIDRATAÇÃO · DDS", new Color(0.14f, 0.20f, 0.28f), 1.48f, 0.26f, p, 58);
            // Lixeira cilíndrica cônica ao lado do balcão do café
            var binProf = new Vector2[] { new Vector2(0.13f, 0f), new Vector2(0.165f, 0.56f), new Vector2(0.175f, 0.58f), new Vector2(0.15f, 0.58f) };
            AttachSmoothMesh("Lixeira_Cafe_DDS", dds.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("DdsCafeBin", binProf, 20),
                new Vector3(-10.42f, 0f, 14.52f), Quaternion.identity, p.LockerSteel);

            // 5. QUADRO DDS · DIÁLOGO DIÁRIO DE SEGURANÇA (Parede Oeste: X = -10.68, Z = 17.65, rotY = -90° olhando Leste!)
            BuildTexturedPanel(dds.transform, "Quadro_DDS_Seguranca_HD",
                new Vector3(-10.68f, 1.72f, 17.65f), 1.88f, 1.06f,
                "Assets/_Project/Textures/DdsKaizen/Tex_DDS_Board.jpg", "Mat_DDS_Board",
                false, p,
                "DDS · DIÁLOGO DIÁRIO DE SEGURANÇA",
                "TEMAS DO DIA: APR · NR-06 · LOTO\n142 DIAS SEM ACIDENTES", -90f);
            // Relógio analógico de parede + Caixa de Primeiros Socorros vermelha com cruz branca ao lado do quadro DDS!
            Cyl("Relogio_Aro_DDS",  dds.transform, new Vector3(-10.69f, 2.34f, 18.92f), new Vector3(0.32f, 0.028f, 0.32f), p.MonitorDark, false, Quaternion.Euler(0f, 0f, 90f));
            Cyl("Relogio_Face_DDS", dds.transform, new Vector3(-10.67f, 2.34f, 18.92f), new Vector3(0.28f, 0.012f, 0.28f), p.CeilingWhite, false, Quaternion.Euler(0f, 0f, 90f));
            Box("Relogio_Pont_H",   dds.transform, new Vector3(-10.66f, 2.38f, 18.92f), new Vector3(0.01f, 0.08f, 0.014f), p.MonitorDark, false);
            Box("Relogio_Pont_M",   dds.transform, new Vector3(-10.66f, 2.34f, 18.97f), new Vector3(0.01f, 0.012f, 0.10f), p.MonitorDark, false);
            Box("Kit_Socorros_Box", dds.transform, new Vector3(-10.64f, 1.56f, 18.92f), new Vector3(0.14f, 0.32f, 0.36f), p.Red, false);
            Box("Kit_Cruz_V",       dds.transform, new Vector3(-10.565f, 1.56f, 18.92f), new Vector3(0.01f, 0.16f, 0.045f), p.CeilingWhite, false);
            Box("Kit_Cruz_H",       dds.transform, new Vector3(-10.565f, 1.56f, 18.92f), new Vector3(0.01f, 0.045f, 0.16f), p.CeilingWhite, false);

            // 6. PÚLPITO DE MADEIRA DO LÍDER ROBERTO + MICROFONE + PALMEIRA DECORATIVA NO CANTO SUDOESTE!
            BuildPottedPlant(dds.transform, "Planta_Canto_SW_DDS", new Vector3(-10.22f, 0f, 19.08f), 1.15f, warmOak, leafGreen);
            var lect = new GameObject("Pulpito_Lider_DDS");
            lect.transform.SetParent(dds.transform, false);
            lect.transform.localPosition = new Vector3(-9.25f, 0f, 18.40f);
            lect.transform.localRotation = Quaternion.Euler(0f, -52f, 0f);
            Box("Pulpito_Base",   lect.transform, new Vector3(0f, 0.04f, 0f),      new Vector3(0.58f, 0.08f, 0.46f), floorOak, true);
            Box("Pulpito_Corpo",  lect.transform, new Vector3(0f, 0.58f, 0.02f),   new Vector3(0.46f, 1.02f, 0.34f), warmOak, true);
            var lTop = Box("Pulpito_Tampo", lect.transform, new Vector3(0f, 1.12f, 0f), new Vector3(0.62f, 0.045f, 0.44f), warmOak, false);
            lTop.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            Box("Pulpito_Folha",  lect.transform, new Vector3(0f, 1.155f, 0.02f),  new Vector3(0.28f, 0.008f, 0.22f), p.CeilingWhite, false);
            Cyl("Mic_Haste",      lect.transform, new Vector3(0.16f, 1.24f, -0.06f), new Vector3(0.012f, 0.13f, 0.012f), p.MonitorDark, false, Quaternion.Euler(24f, 0f, -14f));
            Cyl("Mic_Capsula",    lect.transform, new Vector3(0.13f, 1.35f, -0.01f), new Vector3(0.032f, 0.022f, 0.032f), p.DarkFrame, false);

            // 7. PAREDE SUL RIPADA (Z = 19.53, rotY = 0°): QUADRO KAIZEN HD + SMART TV 65" GESTÃO À VISTA!
            BuildTexturedPanel(dds.transform, "Quadro_Kaizen_Melhoria_HD",
                new Vector3(-7.32f, 1.72f, maxZ - 0.11f), 2.56f, 1.44f,
                "Assets/_Project/Textures/DdsKaizen/Tex_Kaizen_Board.jpg", "Mat_DDS_KaizenBoard",
                false, p,
                "QUADRO KAIZEN · MELHORIA CONTÍNUA",
                "IDEIAS | EM ANÁLISE | EM EXECUÇÃO | VALIDADO\nANTES × DEPOIS: -34% PARADAS", 0f);
            Box("Calha_Canetas_Kaizen", dds.transform, new Vector3(-7.32f, 0.98f, maxZ - 0.16f), new Vector3(2.48f, 0.035f, 0.08f), p.Steel, false);

            BuildTexturedPanel(dds.transform, "SmartTV_GestaoVista_DDS_HD",
                new Vector3(-4.52f, 1.74f, maxZ - 0.11f), 1.88f, 1.06f,
                "Assets/_Project/Textures/DdsKaizen/Tex_DDS_TV_Briefing.jpg", "Mat_DDS_TvBriefing",
                true, p,
                "PRAXIS · GESTÃO À VISTA & KAIZEN",
                "OEE TURNO: 85,3% | PARETO 80/20\nMETAS 5S & ZERO ACIDENTES (142 DIAS)", 0f);

            // 8. PAREDE LESTE RIPADA (X = -2.72, rotY = 90° olhando Oeste!): RECONHECIMENTO KAIZEN + CAIXA DE IDEIAS + JARDINEIRA!
            BuildTexturedPanel(dds.transform, "Quadro_Reconhecimento_Kaizen_HD",
                new Vector3(maxX - 0.11f, 1.82f, 18.58f), 1.42f, 0.80f,
                "Assets/_Project/Textures/DdsKaizen/Tex_Kaizen_Recognition.jpg", "Mat_DDS_Recognition",
                false, p,
                "RECONHECIMENTO · KAIZEN DO MÊS",
                "DESTAQUE: SETUP RÁPIDO SMED (-42%)", 90f);
            // Caixa de Ideias Kaizen em madeira com rasgo de depósito + prancheta + post-its
            Box("Caixa_Ideias_Corpo", dds.transform, new Vector3(maxX - 0.22f, 1.38f, 17.28f), new Vector3(0.22f, 0.34f, 0.30f), warmOak, false);
            Box("Caixa_Ideias_Rasgo", dds.transform, new Vector3(maxX - 0.22f, 1.555f, 17.28f), new Vector3(0.03f, 0.01f, 0.16f), p.MonitorDark, false);
            BuildWallSign(dds.transform, "Placa_Caixa_Ideias", new Vector3(maxX - 0.14f, 2.02f, 17.28f), 90f,
                "CAIXA DE IDEIAS\nKAIZEN", new Color(0.14f, 0.20f, 0.28f), 0.96f, 0.34f, p, 64);
            // Jardineira retangular de madeira com 4 plantas verdes sob a parede Leste!
            Box("Jardineira_DDS_Caixa", dds.transform, new Vector3(maxX - 0.34f, 0.26f, 18.10f), new Vector3(0.46f, 0.52f, 2.45f), warmOak, true);
            Box("Jardineira_DDS_Terra", dds.transform, new Vector3(maxX - 0.34f, 0.51f, 18.10f), new Vector3(0.38f, 0.03f, 2.35f), walnutBack, false);
            for (int pl = 0; pl < 4; pl++)
            {
                BuildFoliageCluster(dds.transform, $"Folhagem_Jard_{pl}", new Vector3(maxX - 0.34f, 0.52f, 17.18f + pl * 0.62f), 0.78f, leafGreen);
            }

            // 9. MOBILIÁRIO CENTRAL ACONCHEGANTE: MESA KAIZEN + 4 BANCOS COM ENCOSTO SENTÁVEIS [E] + 2 OPERADORES SENTADOS!
            var kTable = new GameObject("Mesa_Trabalho_Kaizen");
            kTable.transform.SetParent(dds.transform, false);
            kTable.transform.localPosition = new Vector3(-8.52f, 0f, 16.05f);
            Box("MesaK_Tampo", kTable.transform, new Vector3(0f, 0.74f, 0f),       new Vector3(1.26f, 0.045f, 0.68f), warmOak, true);
            Box("MesaK_Pe_E",  kTable.transform, new Vector3(-0.56f, 0.36f, 0f),   new Vector3(0.05f, 0.72f, 0.60f), p.MonitorDark, false);
            Box("MesaK_Pe_D",  kTable.transform, new Vector3( 0.56f, 0.36f, 0f),   new Vector3(0.05f, 0.72f, 0.60f), p.MonitorDark, false);
            Box("MesaK_Folha1",kTable.transform, new Vector3(-0.30f, 0.77f, 0.02f),new Vector3(0.26f, 0.008f, 0.32f), p.CeilingWhite, false);
            Box("MesaK_Folha2",kTable.transform, new Vector3( 0.28f, 0.77f,-0.02f),new Vector3(0.26f, 0.008f, 0.32f), p.CeilingWhite, false);
            Cyl("MesaK_Copo",  kTable.transform, new Vector3( 0.00f, 0.81f, 0.14f),new Vector3(0.06f, 0.055f, 0.06f), p.DarkFrame, false);
            BuildSittableDdsWoodBench(dds.transform, "Banco_Mesa_Kaizen", new Vector3(-8.52f, 0f, 15.22f), 1.18f, false, "Mesa Kaizen (Sala DDS)", warmOak, p);

            // 4 Bancos de Madeira com Encosto (2 colunas × 2 filas — TODOS sentáveis [E]!)
            // Nos bancos traseiros (#3 e #4), os NPCs João e Larissa ocupam a metade esquerda (-0.44m) e o aprendiz senta livre na metade direita (+0.46m)!
            float[] benchXs = { -6.68f, -4.52f };
            float[] benchZs = { 15.88f, 17.28f };
            int bNum = 1;
            for (int r = 0; r < benchZs.Length; r++)
            {
                for (int c = 0; c < benchXs.Length; c++)
                {
                    float seatOffsetX = (r == 1) ? 0.46f : 0f;
                    BuildSittableDdsWoodBench(dds.transform, $"Banco_DDS_{bNum}",
                        new Vector3(benchXs[c], 0f, benchZs[r]), 1.72f, true, $"Banco DDS #{bNum} (Reunião Kaizen)", warmOak, p, seatOffsetX);
                    bNum++;
                }
            }

            // 2 Operadores SENTADOS naturalmente na metade esquerda dos bancos traseiros (folga > 0,90m do assento do jogador!)
            var joao = MvpFactorySceneGenerator.SpawnStyledWorker("Operador_DDS_Joao", dds.transform,
                new Vector3(-7.14f, -0.20f, 17.30f), Quaternion.Euler(0f, -10f, 0f),
                new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.78f, 0.10f), acIdle, false, true, false);
            if (joao != null)
            {
                var cap = joao.GetComponent<CapsuleCollider>();
                if (cap != null) UObject.DestroyImmediate(cap);
                var sp = joao.AddComponent<SeatedNpcPose>();
                sp.headPitchDeg = -2f;
                sp.typingAmplitudeDeg = 0.6f;
            }
            var larissa = MvpFactorySceneGenerator.SpawnStyledWorker("Operadora_DDS_Larissa", dds.transform,
                new Vector3(-4.98f, -0.20f, 17.30f), Quaternion.Euler(0f, -16f, 0f),
                new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.78f, 0.10f), acIdle, false, true, true);
            if (larissa != null)
            {
                var cap = larissa.GetComponent<CapsuleCollider>();
                if (cap != null) UObject.DestroyImmediate(cap);
                var sp = larissa.AddComponent<SeatedNpcPose>();
                sp.headPitchDeg = -2f;
                sp.typingAmplitudeDeg = 0.6f;
            }
        }

        private static void BuildWoodSlatWall(Transform parent, string name, Vector3 centerFloorPos, float length, float height, float rotY,
            Material backMat, Material slatMat)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = centerFloorPos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            Box("Fundo_Ripado", g.transform, new Vector3(0f, height * 0.5f, 0.03f), new Vector3(length, height, 0.06f), backMat, true);
            Box("Rodape_Ripado", g.transform, new Vector3(0f, 0.05f, -0.015f), new Vector3(length, 0.10f, 0.04f), backMat, false);
            Box("Topo_Ripado", g.transform, new Vector3(0f, height - 0.03f, -0.015f), new Vector3(length, 0.06f, 0.04f), slatMat, false);

            int count = Mathf.Max(6, Mathf.FloorToInt(length / 0.16f));
            float step = length / count;
            for (int i = 0; i < count; i++)
            {
                float sx = -length * 0.5f + (i + 0.5f) * step;
                Box($"Ripa_{i}", g.transform, new Vector3(sx, height * 0.5f, -0.012f), new Vector3(step * 0.58f, height - 0.12f, 0.026f), slatMat, false);
            }
        }

        private static void BuildSittableDdsWoodBench(Transform parent, string name, Vector3 localPos, float length, bool withBackrest,
            string seatLabel, Material woodMat, DetailPalette p, float seatOffsetX = 0f)
        {
            var bn = new GameObject(name);
            bn.transform.SetParent(parent, false);
            bn.transform.localPosition = localPos;
            bn.transform.localRotation = Quaternion.identity; // Assento voltado p/ +Z (Sul, direto p/ Quadro Kaizen & Smart TV!)

            // Assento de madeira em 2 tábuas + estrutura metálica preta fosca
            Box("Assento_Tabua_A", bn.transform, new Vector3(0f, 0.44f,  0.10f), new Vector3(length, 0.045f, 0.19f), woodMat, true);
            Box("Assento_Tabua_B", bn.transform, new Vector3(0f, 0.44f, -0.11f), new Vector3(length, 0.045f, 0.19f), woodMat, false);
            float legX = length * 0.41f;
            Box("Pe_Metal_E", bn.transform, new Vector3(-legX, 0.21f, 0f), new Vector3(0.05f, 0.42f, 0.40f), p.MonitorDark, false);
            Box("Pe_Metal_D", bn.transform, new Vector3( legX, 0.21f, 0f), new Vector3(0.05f, 0.42f, 0.40f), p.MonitorDark, false);
            Box("Travessa_Inf", bn.transform, new Vector3(0f, 0.14f, 0f), new Vector3(legX * 2f, 0.035f, 0.035f), p.MonitorDark, false);

            if (withBackrest)
            {
                // Encosto ergonômico inclinado em madeira (em -Z, para sentar olhando p/ +Z!)
                var bSupL = Box("Montante_Enc_E", bn.transform, new Vector3(-legX, 0.65f, -0.22f), new Vector3(0.04f, 0.44f, 0.04f), p.MonitorDark, false);
                var bSupR = Box("Montante_Enc_D", bn.transform, new Vector3( legX, 0.65f, -0.22f), new Vector3(0.04f, 0.44f, 0.04f), p.MonitorDark, false);
                bSupL.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                bSupR.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                var back1 = Box("Encosto_Tabua_1", bn.transform, new Vector3(0f, 0.68f, -0.225f), new Vector3(length, 0.12f, 0.032f), woodMat, false);
                var back2 = Box("Encosto_Tabua_2", bn.transform, new Vector3(0f, 0.83f, -0.255f), new Vector3(length, 0.12f, 0.032f), woodMat, false);
                back1.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                back2.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            }

            var seat = bn.AddComponent<SittableSeat>();
            seat.seatLabel = seatLabel;
            seat.seatLocalOffset = new Vector3(seatOffsetX, -0.22f, 0.02f);
            seat.standLocalOffset = new Vector3(seatOffsetX, 0.06f, 0.68f);
            seat.seatFacingLocalYaw = 0f;
            seat.openSenaiTabletOnSit = false;

            var sInt = bn.AddComponent<MvpInteractable>();
            sInt.kind = InteractableKind.SitSeat;
            sInt.itemId = name;
            sInt.displayLabel = $"Sentar no {seatLabel}";
            sInt.interactRadius = 2.0f;
            sInt.sittableSeat = seat;
        }

        private static void BuildPottedPlant(Transform parent, string name, Vector3 localPos, float scale, Material potMat, Material leafMat)
        {
            var pt = new GameObject(name);
            pt.transform.SetParent(parent, false);
            pt.transform.localPosition = localPos;
            pt.transform.localScale = Vector3.one * scale;
            var potProf = new Vector2[] { new Vector2(0.14f, 0f), new Vector2(0.20f, 0.42f), new Vector2(0.21f, 0.45f), new Vector2(0.18f, 0.45f) };
            AttachSmoothMesh("Vaso_Planta", pt.transform, SmoothEpiMeshBuilder.BuildLatheMesh($"{name}_Pot", potProf, 18), Vector3.zero, Quaternion.identity, potMat);
            BuildFoliageCluster(pt.transform, "Copa_Palmeira", new Vector3(0f, 0.44f, 0f), 1.35f, leafMat);
        }

        private static void BuildFoliageCluster(Transform parent, string name, Vector3 localPos, float scale, Material leafMat)
        {
            var cl = new GameObject(name);
            cl.transform.SetParent(parent, false);
            cl.transform.localPosition = localPos;
            cl.transform.localScale = Vector3.one * scale;
            for (int f = 0; f < 9; f++)
            {
                float yaw = f * 40f;
                float tilt = (f % 2 == 0) ? 28f : 48f;
                float len = (f % 3 == 0) ? 0.56f : 0.44f;
                var frond = new GameObject($"Folha_{f}");
                frond.transform.SetParent(cl.transform, false);
                frond.transform.localRotation = Quaternion.Euler(tilt, yaw, 0f);
                var leaf = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                leaf.name = "Lamina";
                leaf.transform.SetParent(frond.transform, false);
                leaf.transform.localPosition = new Vector3(0f, len * 0.5f, 0f);
                leaf.transform.localScale = new Vector3(0.11f, len * 0.5f, 0.018f);
                leaf.GetComponent<Renderer>().sharedMaterial = leafMat;
                UObject.DestroyImmediate(leaf.GetComponent<Collider>());
            }
        }
    }
}
