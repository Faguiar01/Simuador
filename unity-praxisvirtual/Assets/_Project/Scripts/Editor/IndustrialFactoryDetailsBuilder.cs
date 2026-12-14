using System;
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

            // Cap contínuo ultra-fino sobre eventuais recortes dos fossos FloorSteel desativados (garante piso 100% plano sem buracos!)
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.ToLowerInvariant().Contains("floorsteel"))
                {
                    var r = t.GetComponent<Renderer>();
                    if (r != null)
                    {
                        Bounds fb = r.bounds;
                        if (fb.size.x > 0.3f && fb.size.z > 0.3f)
                        {
                            Box($"Cap_{t.name}", shellRoot.transform,
                                new Vector3(fb.center.x, 0.004f, fb.center.z),
                                new Vector3(fb.size.x + 0.16f, 0.012f, fb.size.z + 0.16f), p.OfficeFloor, false);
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

            // Desativa portas de doca antigas (Shutter/Bollard/Dock/Stopper/Cushion) na Passagem Leste E em toda a Parede Norte do Galpão 1
            // (deixando a Parede Norte limpa atrás do Centro de Treinamento SENAI e do CCO 4.0 — todas as docas agora ficam no Galpão 2!)
            foreach (var r in inst.GetComponentsInChildren<Renderer>(false))
            {
                string rn = r.name.ToLowerInvariant();
                bool isDockPart = rn.Contains("shutter") || rn.Contains("bollard") || rn.Contains("dock") || rn.Contains("stopper") || rn.Contains("cushion");
                if (isDockPart && eastPassageCut.Intersects(r.bounds))
                {
                    r.gameObject.SetActive(false);
                    continue;
                }
                if (isDockPart && r.bounds.center.z < -17.5f && r.bounds.center.x > -13.5f && r.bounds.center.x < 21.5f)
                {
                    r.gameObject.SetActive(false);
                }
            }

            // Fechamento contínuo limpo da parede estrutural Norte atrás do Centro de Treinamento SENAI e CCO 4.0 (ZERO portas de doca!)
            Box("Parede_Norte_Limpa_SemDocas_G1", shellRoot.transform,
                new Vector3(4.0f, 3.60f, -21.72f), new Vector3(34.0f, 7.20f, 0.24f), p.OfficeWall, true);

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
            CreateInvisibleCollider("Colisor_Norte", shellRoot.transform, new Vector3(midX, 4.5f, minZ), new Vector3(spanX + 2f, 9f, 0.5f));
            CreateInvisibleCollider("Colisor_Sul",   shellRoot.transform, new Vector3(midX, 4.5f, maxZ), new Vector3(spanX + 2f, 9f, 0.5f));
            CreateInvisibleCollider("Colisor_Oeste", shellRoot.transform, new Vector3(minX, 4.5f, midZ), new Vector3(0.5f, 9f, spanZ + 2f));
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

            // Altura real do piso do 2º andar (base das paredes da cabine superior ≈ 3.12m)
            float floorY = wb.min.y;
            if (floorY < 1.5f) floorY = sb.max.y - 0.1f;

            // DIREÇÃO EXATA DA ESCADA: o pé inferior fica voltado para o CENTRO do galpão (mais perto de 0,0)
            // e o patamar superior fica encostado na PAREDE EXTERNA do galpão (mais longe de 0,0)!
            bool runsAlongX = sb.size.x >= sb.size.z;
            Vector3 endA, endB;
            if (runsAlongX)
            {
                endA = new Vector3(sb.min.x, 0f, sb.center.z);
                endB = new Vector3(sb.max.x, 0f, sb.center.z);
            }
            else
            {
                endA = new Vector3(sb.center.x, 0f, sb.min.z);
                endB = new Vector3(sb.center.x, 0f, sb.max.z);
            }

            // A extremidade MAIS DISTANTE do centro do galpão é o patamar superior junto à parede externa!
            Vector3 bCenterFlat = new Vector3(buildingBounds.center.x, 0f, buildingBounds.center.z);
            bool topIsB = Vector3.Distance(endB, bCenterFlat) > Vector3.Distance(endA, bCenterFlat);
            Vector3 bottomFoot = topIsB ? endA : endB;
            Vector3 topEnd = topIsB ? endB : endA;
            Vector3 runDir = (topEnd - bottomFoot).normalized;
            float totalRun = Vector3.Distance(bottomFoot, topEnd);
            float stairWidth = Mathf.Clamp((runsAlongX ? sb.size.z : sb.size.x), 1.25f, 2.2f);

            // Patamar superior (~2.4m) + Rampa inclinada contínua do chão (Y=0) até o patamar (Y=floorY)!
            float landingLen = Mathf.Min(2.45f, totalRun * 0.36f);
            float rampHorizLen = Mathf.Max(2.6f, totalRun - landingLen);
            Vector3 rampStart = bottomFoot - runDir * 0.25f;
            Vector3 rampTop = bottomFoot + runDir * rampHorizLen + Vector3.up * floorY;

            // 1. RAMPA SUAVE INVISÍVEL (alinhada 100% na direção ascendente real da escada!)
            Vector3 rampVec = rampTop - rampStart;
            float rampSlopeLen = rampVec.magnitude;
            float pitchDeg = Mathf.Atan2(rampVec.y, Vector3.Distance(new Vector3(rampStart.x, 0, rampStart.z), new Vector3(rampTop.x, 0, rampTop.z))) * Mathf.Rad2Deg;

            var rampGo = new GameObject("Colisor_Rampa_Escada_Suave");
            rampGo.transform.SetParent(mezRoot.transform, false);
            rampGo.transform.position = (rampStart + rampTop) * 0.5f - Vector3.up * 0.08f;
            rampGo.transform.rotation = Quaternion.LookRotation(runDir, Vector3.up) * Quaternion.Euler(-pitchDeg, 0f, 0f);
            var rampCol = rampGo.AddComponent<BoxCollider>();
            rampCol.size = new Vector3(stairWidth + 0.25f, 0.16f, rampSlopeLen + 0.35f);

            // Guarda-corpos sólidos invisíveis nas duas laterais da escada (impossível cair ou atravessar o corrimão!)
            CreateInvisibleCollider("GuardRail_Escada_Esq", rampGo.transform,
                new Vector3(-stairWidth * 0.5f - 0.06f, 0.78f, 0f), new Vector3(0.14f, 1.50f, rampSlopeLen + 0.40f));
            CreateInvisibleCollider("GuardRail_Escada_Dir", rampGo.transform,
                new Vector3( stairWidth * 0.5f + 0.06f, 0.78f, 0f), new Vector3(0.14f, 1.50f, rampSlopeLen + 0.40f));

            // 2. PATAMAR SUPERIOR SÓLIDO (diante da porta deslizante do 2º andar!) + Guarda-corpos periféricos
            Vector3 landingCenter = bottomFoot + runDir * (rampHorizLen + landingLen * 0.5f);
            var landGo = new GameObject("Colisor_Patamar_Superior");
            landGo.transform.SetParent(mezRoot.transform, false);
            landGo.transform.position = new Vector3(landingCenter.x, floorY - 0.08f, landingCenter.z);
            landGo.transform.rotation = Quaternion.LookRotation(runDir, Vector3.up);
            var landCol = landGo.AddComponent<BoxCollider>();
            landCol.size = new Vector3(stairWidth + 1.2f, 0.18f, landingLen + 0.8f);

            // 3. PISO SÓLIDO + PISO CORPORATIVO VISÍVEL DENTRO DA CABINE DO 2º ANDAR!
            float inW = Mathf.Max(2.6f, wb.size.x - 0.12f);
            float inD = Mathf.Max(2.6f, wb.size.z - 0.12f);
            Box("Piso_Escritorio_PCP_2Andar", mezRoot.transform,
                new Vector3(wb.center.x, floorY - 0.04f, wb.center.z),
                new Vector3(inW + 0.4f, 0.14f, inD + 0.4f), p.OfficeFloor, true);

            // Vetor perpendicular saindo da cabine para o patamar da escada (direção da fachada da porta!)
            Vector3 rawOut = new Vector3(landingCenter.x - wb.center.x, 0f, landingCenter.z - wb.center.z);
            Vector3 outward = runsAlongX
                ? new Vector3(0f, 0f, Mathf.Sign(rawOut.z == 0f ? 1f : rawOut.z))
                : new Vector3(Mathf.Sign(rawOut.x == 0f ? 1f : rawOut.x), 0f, 0f);
            Vector3 inwardDir = -outward;
            Vector3 rightDir = Vector3.Cross(Vector3.up, outward).normalized;
            float signYaw = Quaternion.LookRotation(inwardDir, Vector3.up).eulerAngles.y;

            // Posição EXATA do vão da porta deslizante na fachada da cabine (alinhada ao patamar da escada!)
            float halfDepth = (Mathf.Abs(outward.x) > 0.5f ? inW : inD) * 0.5f - 0.36f;
            float halfSpan  = (Mathf.Abs(outward.x) > 0.5f ? inD : inW) * 0.5f - 0.36f;
            float backWallRotY = Quaternion.LookRotation(outward, Vector3.up).eulerAngles.y;
            float sideWallRotY = Quaternion.LookRotation(rightDir, Vector3.up).eulerAngles.y;
            Vector3 roomBase = new Vector3(wb.center.x, floorY, wb.center.z);

            float rawDoorS = Vector3.Dot(landingCenter - roomBase, rightDir);
            float doorWidth = 1.45f;
            float doorHeight = 2.18f;
            float doorS = Mathf.Clamp(rawDoorS, -halfSpan + doorWidth * 0.5f + 0.12f, halfSpan - doorWidth * 0.5f - 0.12f);
            Vector3 frontWallMid = roomBase + outward * halfDepth;
            Vector3 doorCenter = frontWallMid + rightDir * doorS + Vector3.up * (doorHeight * 0.5f);

            // Guarda-corpos sólidos no patamar superior (borda externa da fábrica e topo fundo — deixa só escada e porta abertas!)
            float outSideSign = Vector3.Dot(landGo.transform.right, outward) >= 0f ? 1f : -1f;
            CreateInvisibleCollider("GuardRail_Patamar_Externo", landGo.transform,
                new Vector3(outSideSign * (stairWidth * 0.5f + 0.10f), 0.82f, 0f), new Vector3(0.14f, 1.56f, landingLen + 0.65f));
            CreateInvisibleCollider("GuardRail_Patamar_Fundo", landGo.transform,
                new Vector3(0f, 0.82f, landingLen * 0.5f + 0.22f), new Vector3(stairWidth + 0.85f, 1.56f, 0.14f));

            // RECORTE EXATO NA MALHA NATIVA DA CABINE (remove porta dupla fixa externa + esquadria solta de alumínio,
            // preservando 100% as 4 janelas laterais da cabine!)
            Vector3 cutBoxSize = Mathf.Abs(outward.x) > 0.5f
                ? new Vector3(1.55f, doorHeight + 0.36f, doorWidth + 0.65f)
                : new Vector3(doorWidth + 0.65f, doorHeight + 0.36f, 1.55f);
            Bounds pcpDoorCut = new Bounds(doorCenter + outward * 0.28f, cutBoxSize);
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
                    pcpLightGo.transform.position = lPos - Vector3.up * 0.25f;
                    var pcpLight = pcpLightGo.AddComponent<Light>();
                    pcpLight.type = LightType.Point;
                    pcpLight.color = new Color(0.97f, 0.98f, 1.0f);
                    pcpLight.intensity = 10f;
                    pcpLight.range = 13f;
                    pcpLight.shadows = LightShadows.None;
                }
            }

            Box("Forro_Interno_PCP", mezRoot.transform,
                roomBase + Vector3.up * 2.65f,
                new Vector3(inW - 0.3f, 0.08f, inD - 0.3f), p.CeilingWhite, true);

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

            // Painel Digital 4K de Gestão à Vista — Kanban & OPs em Tempo Real (substitui os tijolos coloridos!)
            Vector3 kbMonitorPos = roomBase + Vector3.up * 1.56f - rightDir * (halfSpan - 0.12f) - inwardDir * (halfDepth * 0.08f);
            float westFaceYaw = Quaternion.LookRotation(-rightDir, Vector3.up).eulerAngles.y;
            BuildCanvasIhmMonitor(mezRoot.transform, "Painel_Kanban_Digital_4K_PCP", kbMonitorPos, westFaceYaw, 2.85f, 1.25f, runner, "PCP_KANBAN", p);

            // Estações de Trabalho Executivas do PCP (lado direito da sala, viradas para a entrada!) + 2 Analistas Sentados trabalhando!
            float deskYaw = Quaternion.LookRotation(outward, Vector3.up).eulerAngles.y;
            Vector3 pcpDeskPos = roomBase + Vector3.up * 0.04f + inwardDir * (halfDepth * 0.15f) + rightDir * (halfSpan * 0.38f);
            var pcpDesk = BuildExecutiveWorkstation(mezRoot.transform, "Mesa_PCP_Programacao_2Andar", pcpDeskPos, deskYaw, p);
            var pcpInt = pcpDesk.AddComponent<MvpInteractable>();
            pcpInt.kind = InteractableKind.B4Kanban;
            pcpInt.itemId = "Terminal_PCP_2Andar";
            pcpInt.displayLabel = "Escritório PCP (2º Andar) · Programação Kanban & Ordens de Produção";
            pcpInt.interactRadius = 3.0f;
            SpawnSeatedAnalystAtDesk("Analista_PCP_Sentado_Bruno", pcpDesk.transform, new Color(0.24f, 0.34f, 0.48f), new Color(0.92f, 0.94f, 0.96f), acIdle, false);

            Vector3 aiDeskPos = roomBase + Vector3.up * 0.04f + inwardDir * (halfDepth * 0.56f) + rightDir * (halfSpan * 0.38f);
            var pcpAiDesk = BuildExecutiveWorkstation(mezRoot.transform, "Mesa_PCP_CopilotoIA_2Andar", aiDeskPos, deskYaw, p);
            var aiInt = pcpAiDesk.AddComponent<MvpInteractable>();
            aiInt.kind = InteractableKind.B5Smart40Terminal;
            aiInt.itemId = "Terminal_PCP_IA_2Andar";
            aiInt.displayLabel = "Escritório PCP (2º Andar) · Terminal Copiloto IA (PraxisOS)";
            aiInt.interactRadius = 3.0f;
            SpawnSeatedAnalystAtDesk("Analista_PCP_Sentada_Camila", pcpAiDesk.transform, new Color(0.84f, 0.88f, 0.94f), new Color(0.92f, 0.94f, 0.96f), acIdle, true);

            // Supervisora PCP HELENA no 2º Andar (ao lado do Painel Kanban 4K, dando instruções amarradas ao Plano de Ensino!)
            Vector3 helenaPos = roomBase + Vector3.up * 0.04f - rightDir * (halfSpan * 0.34f) - inwardDir * (halfDepth * 0.36f);
            var helena = MvpFactorySceneGenerator.SpawnStyledWorker("NPC_Helena", mezRoot.transform, helenaPos,
                Quaternion.Euler(0f, backWallRotY, 0f), new Color(0.94f, 0.88f, 0.99f), new Color(0.95f, 0.96f, 0.98f),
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

            // Lounge Corporativo & Estação de Café encostados na parede Leste (canto Sudeste livre do Escritório PCP!)
            Vector3 loungePos = roomBase + Vector3.up * 0.04f - inwardDir * (halfDepth * 0.46f) + rightDir * Mathf.Max(0.4f, halfSpan - 1.25f);
            IndustrialComplexBuilder.BuildPcpLoungeAndCoffeeBar(mezRoot.transform, loungePos, backWallRotY, p);

            // Mesa Grande de Reunião / Daily Stand-Up (6 Cadeiras + Notebook + Plantas de Layout sobre a mesa!)
            Vector3 meetPos = roomBase + Vector3.up * 0.04f + inwardDir * (halfDepth * 0.25f) - rightDir * (halfSpan * 0.34f);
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

            Debug.Log($"[PraxisVirtual] Escada (pé {bottomFoot} -> topo {topEnd}) e Escritório PCP 2º andar (Y={floorY:0.00}m) fechados com porta dedicada em {doorCenter}!");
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

            // 6 Cadeiras organizadas ao redor da mesa (3 de cada lado)
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -1; i <= 1; i++)
                {
                    float cz = i * 0.82f;
                    float cx = side * 0.82f;
                    Box($"Cad_Ass_{side}_{i}", g.transform, new Vector3(cx, 0.46f, cz), new Vector3(0.44f, 0.07f, 0.44f), p.MonitorDark, false);
                    Box($"Cad_Enc_{side}_{i}", g.transform, new Vector3(cx + side * 0.20f, 0.78f, cz), new Vector3(0.06f, 0.56f, 0.42f), p.Blue, false);
                    Cyl($"Cad_Pe_{side}_{i}",  g.transform, new Vector3(cx, 0.23f, cz), new Vector3(0.06f, 0.23f, 0.06f), p.Steel, false);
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

            // Área fechada realocada p/ Norte-Leste X: [+10.2 .. +18.8], Z: [-19.05 .. -12.65], altura 3.2m (deixando o lado Oeste livre p/ Centro SENAI colado à Recepção SST!)
            float cx = 14.5f;
            float cz = -15.85f;
            float w = 8.6f;
            float d = 6.4f;
            float backZ = cz - d * 0.5f;   // -19.2
            float frontZ = cz + d * 0.5f;  // -12.8

            // Piso corporativo elevado sutilmente + Forro acústico branco + 2 luminárias LED embutidas
            Box("Piso_Corporativo_CCO", cco.transform, new Vector3(cx, 0.015f, cz), new Vector3(w, 0.02f, d), p.OfficeFloor, false);
            Box("Forro_Acustico_CCO",   cco.transform, new Vector3(cx, 3.22f, cz),  new Vector3(w + 0.15f, 0.12f, d + 0.15f), p.CeilingWhite, true);
            Box("Luminaria_LED_CCO_1",  cco.transform, new Vector3(cx - 2.1f, 3.15f, cz), new Vector3(1.6f, 0.03f, 0.55f), p.SkylightEmissive, false);
            Box("Luminaria_LED_CCO_2",  cco.transform, new Vector3(cx + 2.1f, 3.15f, cz), new Vector3(1.6f, 0.03f, 0.55f), p.SkylightEmissive, false);

            var officeLightGo = new GameObject("Luz_Interna_CCO");
            officeLightGo.transform.SetParent(cco.transform);
            officeLightGo.transform.position = new Vector3(cx, 2.9f, cz);
            var ol = officeLightGo.AddComponent<Light>();
            ol.type = LightType.Point;
            ol.color = new Color(0.95f, 0.98f, 1.0f);
            ol.intensity = 8.0f;
            ol.range = 11.5f;
            ol.shadows = LightShadows.None;

            // Parede traseira fechada limpa (Z = -19.2, zero coluna amarela ou portão aparecendo dentro da sala!)
            Box("Parede_Traseira_CCO", cco.transform, new Vector3(cx, 1.6f, backZ + 0.05f), new Vector3(w, 3.2f, 0.16f), p.OfficeWall, true);
            Box("Rodape_Traseiro_CCO", cco.transform, new Vector3(cx, 0.08f, backZ + 0.14f), new Vector3(w, 0.16f, 0.04f), p.DarkFrame, false);

            // Paredes laterais envidraçadas (Oeste e Leste) + Fachada Sul panorâmica com abertura de porta (2.4m)
            BuildGlassWallSegment(cco.transform, "Parede_Oeste_CCO", new Vector3(cx - w * 0.5f, 0f, cz), d, 90f, p);
            BuildGlassWallSegment(cco.transform, "Parede_Leste_CCO", new Vector3(cx + w * 0.5f, 0f, cz), d, 90f, p);
            BuildGlassWallSegment(cco.transform, "Fachada_Sul_Esq",  new Vector3(cx - 2.75f, 0f, frontZ), 3.1f, 0f, p);
            BuildGlassWallSegment(cco.transform, "Fachada_Sul_Dir",  new Vector3(cx + 2.75f, 0f, frontZ), 3.1f, 0f, p);
            Box("Verga_Porta_CCO", cco.transform, new Vector3(cx, 2.75f, frontZ), new Vector3(2.4f, 0.9f, 0.14f), p.DarkFrame, false);

            // Placa luminosa acima da porta do CCO
            BuildOverheadSectorSign(cco.transform, "Placa_CCO_Entrada", new Vector3(cx, 2.82f, frontZ + 0.12f), 180f,
                "CCO · ENGENHARIA & INDÚSTRIA 4.0", new Color(0.08f, 0.36f, 0.72f), 2.5f, 0.44f, false, p);

            // Painel Master SCADA 4K em Canvas World-Space limpo na parede traseira!
            BuildCanvasIhmMonitor(cco.transform, "Painel_SCADA_4K_CCO", new Vector3(cx, 2.02f, backZ + 0.22f), 180f, 3.8f, 1.50f, runner, "SCADA_GLOBAL", p);

            // 2 Estações de Comando Corporativas em L detalhadas (Smart 4.0 + Auditoria Final) + 2 Engenheiros SENTADOS trabalhando!
            smart40DeskGo = BuildExecutiveWorkstation(cco.transform, "Estacao_B5_Smart40_IA", new Vector3(cx - 2.15f, 0f, cz - 0.65f), 0f, p);
            auditDeskGo = BuildExecutiveWorkstation(cco.transform, "Estacao_B5_Auditoria", new Vector3(cx + 2.15f, 0f, cz - 0.65f), 0f, p);

            SpawnSeatedAnalystAtDesk("Engenheiro_CCO_Henrique", smart40DeskGo.transform,
                new Color(0.20f, 0.36f, 0.56f), new Color(0.95f, 0.96f, 0.98f), acIdle, false);
            SpawnSeatedAnalystAtDesk("Engenheira_CCO_Marina", auditDeskGo.transform,
                new Color(0.86f, 0.90f, 0.96f), new Color(0.95f, 0.96f, 0.98f), acIdle, true);

            // Engenheiro de Processos caminhando ao vivo entre o CCO 4.0 e o Painel SCADA / Qualidade!
            var walker = MvpFactorySceneGenerator.SpawnStyledWorker("Engenheiro_Patrulha_CCO", cco.transform,
                new Vector3(cx, 0f, frontZ - 1.15f), Quaternion.identity,
                new Color(0.26f, 0.46f, 0.68f), new Color(0.96f, 0.96f, 0.98f), acWalk != null ? acWalk : acIdle, true, true, false);
            if (walker != null)
            {
                var patrol = walker.AddComponent<NpcPatrolWalker>();
                patrol.walkSpeed = 1.25f;
                patrol.pauseAtPointSec = 3.2f;
                patrol.waypoints = new[]
                {
                    new Vector3(cx, 0f, frontZ - 1.15f),
                    new Vector3(cx, 0f, frontZ + 1.60f),
                    new Vector3(cx - 2.8f, 0f, frontZ + 1.60f),
                    new Vector3(cx, 0f, frontZ + 1.60f),
                    new Vector3(cx - 0.3f, 0f, cz - 1.80f)
                };
            }

            // Mobília de ambientação limpa do CCO: 2 arquivos altos de aço nas laterais traseiras
            Box("Arquivo_Aco_1", cco.transform, new Vector3(cx - 3.85f, 0.95f, backZ + 0.72f), new Vector3(0.55f, 1.9f, 0.75f), p.LockerSteel, true);
            Box("Arquivo_Aco_2", cco.transform, new Vector3(cx + 3.85f, 0.95f, backZ + 0.72f), new Vector3(0.55f, 1.9f, 0.75f), p.LockerSteel, true);
        }

        private static GameObject BuildExecutiveWorkstation(Transform parent, string name, Vector3 pos, float rotY, DetailPalette p)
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

            // Cadeira giratória com braços e encosto anatômico
            Box("Cadeira_Assento", g.transform, new Vector3(-0.05f, 0.46f, 0.68f), new Vector3(0.50f, 0.08f, 0.46f), p.MonitorDark, false);
            Box("Cadeira_Encosto", g.transform, new Vector3(-0.05f, 0.82f, 0.89f), new Vector3(0.48f, 0.66f, 0.07f), p.Blue, false);
            Box("Cadeira_Braco_E", g.transform, new Vector3(-0.30f, 0.64f, 0.68f), new Vector3(0.05f, 0.05f, 0.34f), p.DarkFrame, false);
            Box("Cadeira_Braco_D", g.transform, new Vector3( 0.20f, 0.64f, 0.68f), new Vector3(0.05f, 0.05f, 0.34f), p.DarkFrame, false);
            Cyl("Cadeira_Pistao",  g.transform, new Vector3(-0.05f, 0.23f, 0.68f), new Vector3(0.07f, 0.23f, 0.07f), p.Steel, false);
            Cyl("Cadeira_Base",    g.transform, new Vector3(-0.05f, 0.04f, 0.68f), new Vector3(0.56f, 0.03f, 0.56f), p.DarkFrame, false);

            return g;
        }

        private static void AttachDesktopDashboardCanvas(Transform parent, Vector3 localPos, float width, float height, string title, string lines)
        {
            var cGo = new GameObject("Tela_UI_Corporativa");
            cGo.transform.SetParent(parent, false);
            cGo.transform.localPosition = localPos;
            cGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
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

        private static void BuildGlassWallSegment(Transform parent, string name, Vector3 pos, float length, float rotY, DetailPalette p)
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

            // --- A) FASE 1 · LINHA A: MÁQUINA INJETORA PA66 & SETUP SMED (Entrada Oeste X = -19.8, Z = 3.8) ---
            BuildInjectionMoldingMachine(ind.transform, new Vector3(-19.8f, 0f, 3.8f), p);

            // --- B) FASE 2 · LINHA B: PORTAL DE VISÃO ÓPTICA & POKA-YOKE (X = 0.5, Z = 1.6) ---
            BuildOpticalInspectionPortal(ind.transform, new Vector3(0.5f, 0f, 1.6f), p);

            // --- C) FASE 3 · LINHA C: CÉLULA ROBOTIZADA 6-EIXOS ACOPLADA À SAÍDA + GRADE NR-12 (X = 21.8, Z = 3.8) ---
            BuildRoboticCellNr12(ind.transform, new Vector3(21.8f, 0f, 3.8f), runner, p);

            // --- D) SUBESTAÇÃO 380V (LOTO) & CASA DE COMPRESSORES NR-13 GRADEADA (Sudoeste X = -32.2, Z = 17.2) ---
            BuildSouthWestSubstationFence(ind.transform, p);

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
            inter.displayLabel = "Máquina Linha A · Célula Óptica Poka-Yoke";
            inter.interactRadius = 3.6f;
        }

        private static void BuildInjectionMoldingMachine(Transform parent, Vector3 pos, DetailPalette p)
        {
            // Usa máquina automatizada real com console, botões, lâmpada e acrílico do Unity Factory (Line_07.prefab)!
            var realMach = SpawnCenteredFactoryPrefab($"{UfBgPref}/Line_07.prefab", "Maquina_LinhaB_Injetora_SMED",
                parent, new Vector3(pos.x - 0.55f, 0f, pos.z), 90f, 4.8f, true);

            var g = realMach != null ? realMach : new GameObject("Maquina_LinhaB_Injetora_SMED");
            if (realMach == null)
            {
                g.transform.SetParent(parent, false);
                g.transform.localPosition = pos;
                Box("Base_Ferro_Fundido", g.transform, new Vector3(0f, 0.38f, 0f), new Vector3(1.75f, 0.76f, 4.4f), p.DarkFrame, true);
                Box("Modulo_Injecao",     g.transform, new Vector3(0f, 1.35f, -1.35f), new Vector3(1.55f, 1.25f, 1.55f), p.MachineBlue, true);
                Box("Modulo_Fechamento",  g.transform, new Vector3(0f, 1.35f,  1.45f), new Vector3(1.55f, 1.25f, 1.35f), p.MachineBlue, true);
                Box("Placa_Molde_Fixa",  g.transform, new Vector3(0f, 1.35f, -0.22f), new Vector3(0.82f, 0.86f, 0.24f), p.Steel, false);
                Box("Placa_Molde_Movel", g.transform, new Vector3(0f, 1.35f,  0.34f), new Vector3(0.82f, 0.86f, 0.24f), p.Yellow, false);
                Box("Porta_Acrilica_NR12", g.transform, new Vector3(0.76f, 1.42f, 0.06f), new Vector3(0.04f, 1.15f, 1.35f), p.AcrylicClear, false);
                Cyl("Funil_Polimero_Corpo", g.transform, new Vector3(0f, 2.48f, -1.35f), new Vector3(0.72f, 0.45f, 0.72f), p.Steel, false);
                Box("Console_Injetora", g.transform, new Vector3(0.82f, 1.48f, -1.35f), new Vector3(0.18f, 0.56f, 0.64f), p.MonitorDark, false);
                Box("Tela_Injetora",    g.transform, new Vector3(0.92f, 1.52f, -1.35f), new Vector3(0.02f, 0.36f, 0.46f), p.ScreenGlow, false);
            }

            // Carrinho de ferramentas industrial real (Cart.prefab) ao lado da Linha B para o SMED!
            SpawnCenteredFactoryPrefab($"{UfBgPref}/Cart.prefab", "Carrinho_Ferramentas_SMED_Real",
                parent, new Vector3(pos.x + 5.2f, 0f, pos.z - 2.6f), 0f, 1.6f, true);

            // Interação direta [E] na Máquina Linha B: abre Setup Rápido SMED (Lab. Plásticos)!
            var inter = g.AddComponent<MvpInteractable>();
            inter.kind = InteractableKind.B4Smed;
            inter.itemId = "Maquina_Injetora_SMED";
            inter.displayLabel = "Máquina Linha B · Executar Setup Rápido SMED";
            inter.interactRadius = 3.8f;
        }

        private static void BuildRoboticCellNr12(Transform parent, Vector3 pos, SimulationRunner runner, DetailPalette p)
        {
            var g = new GameObject("Maquina_LinhaC_Celula_Robotica_NR12");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;

            // Tenta usar a Cabine de Vidro/Alumínio NR-12 real (Line_06.prefab) + Braço Robótico 6-Eixos REAL (Arm.prefab com ArmIK!)
            var realArmPref = AssetDatabase.LoadAssetAtPath<GameObject>($"{UfMovPref}/Arm.prefab");
            var realCell = SpawnCenteredFactoryPrefab($"{UfBgPref}/Line_06.prefab", "Cabine_NR12_Vidro_Real",
                g.transform, Vector3.zero, 0f, 4.2f, true);

            RoboticArmMotion motion = g.AddComponent<RoboticArmMotion>();
            motion.runner = runner;
            motion.lineId = "Linha_C";

            if (realArmPref != null)
            {
                var armInst = (GameObject)PrefabUtility.InstantiatePrefab(realArmPref);
                armInst.name = "Robo_6Eixos_Real_UnityFactory";
                armInst.transform.SetParent(g.transform, false);
                armInst.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                armInst.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                foreach (var t in armInst.GetComponentsInChildren<Transform>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    if (t.name.Equals("IK Target", StringComparison.OrdinalIgnoreCase))
                        motion.ikTarget = t;
                }
                if (realCell == null) AddBoundsBoxCollider(armInst);
            }
            else
            {
                // Fallback articulado se o Unity Factory não estiver instalado
                Cyl("Pedestal_Robo", g.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.75f, 0.45f, 0.75f), p.DarkFrame, true);
                var turret = new GameObject("Robo_Eixo1_Base");
                turret.transform.SetParent(g.transform, false);
                turret.transform.localPosition = new Vector3(0f, 0.90f, 0f);
                Cyl("Torre_Giratoria", turret.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.56f, 0.22f, 0.56f), p.RobotOrange, false);
                var lowerArm = new GameObject("Robo_Eixo2_Ombro");
                lowerArm.transform.SetParent(turret.transform, false);
                lowerArm.transform.localPosition = new Vector3(0f, 0.40f, 0.10f);
                Box("Braco_Inferior", lowerArm.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.24f, 1.15f, 0.28f), p.RobotOrange, false);
                var upperArm = new GameObject("Robo_Eixo3_Cotovelo");
                upperArm.transform.SetParent(lowerArm.transform, false);
                upperArm.transform.localPosition = new Vector3(0f, 1.08f, 0f);
                Box("Antebraco", upperArm.transform, new Vector3(0f, 0.08f, 0.52f), new Vector3(0.18f, 0.20f, 1.05f), p.RobotOrange, false);
                var wrist = new GameObject("Robo_Eixo6_Garra");
                wrist.transform.SetParent(upperArm.transform, false);
                wrist.transform.localPosition = new Vector3(0f, 0.08f, 1.08f);
                Cyl("Punho", wrist.transform, Vector3.zero, new Vector3(0.16f, 0.14f, 0.16f), p.DarkFrame, false, Quaternion.Euler(90f, 0f, 0f));
                motion.baseTurret = turret.transform;
                motion.lowerArm = lowerArm.transform;
                motion.upperArm = upperArm.transform;
                motion.wristHead = wrist.transform;
                BuildSafetyFenceSegment(g.transform, "Grade_NR12_Leste", new Vector3( 1.65f, 0f,  0.0f), 3.3f, 90f, p);
                BuildSafetyFenceSegment(g.transform, "Grade_NR12_Sul",   new Vector3( 0.0f,  0f,  1.65f), 3.3f, 0f,  p);
                BuildSafetyFenceSegment(g.transform, "Grade_NR12_Norte", new Vector3( 0.0f,  0f, -1.65f), 3.3f, 0f,  p);
            }

            // Ponte de transferência de roletes acoplando a saída da Linha C (X=11.5) diretamente à garra do Robô 6-Eixos!
            Box("Ponte_Roletes_Robo_Base", g.transform, new Vector3(-1.35f, 0.86f, 0.25f), new Vector3(1.55f, 0.14f, 1.10f), p.DarkFrame, true);
            Box("Ponte_Roletes_Robo_Topo", g.transform, new Vector3(-1.35f, 0.94f, 0.25f), new Vector3(1.48f, 0.04f, 0.96f), p.Steel, false);
            Box("Ponte_Pe_A", g.transform, new Vector3(-1.95f, 0.42f, -0.20f), new Vector3(0.08f, 0.84f, 0.08f), p.Steel, false);
            Box("Ponte_Pe_B", g.transform, new Vector3(-1.95f, 0.42f,  0.70f), new Vector3(0.08f, 0.84f, 0.08f), p.Steel, false);

            // Carrinho e bancada real de inspeção realocados junto à Sala de Qualidade B2 (Norte-Leste — ZERO invasão na Sala SENAI!)
            SpawnCenteredFactoryPrefab($"{UfBgPref}/Cart.prefab",  "Carrinho_Qualidade_B2_Real", parent, new Vector3(12.2f, 0f, -8.8f), 0f, 1.6f, true);
            SpawnCenteredFactoryPrefab($"{UfBgPref}/Line_08.prefab", "Estacao_Inspecao_B2_Real", parent, new Vector3(7.7f, 0f, -13.2f), 0f, 3.2f, true);

            // Interação direta [E] na Célula Robótica: testar Cortina de Luz / Parada NR-12!
            var inter = g.AddComponent<MvpInteractable>();
            inter.kind = InteractableKind.MachineInspectRobot;
            inter.itemId = "Maquina_Robo_NR12";
            inter.displayLabel = "Célula Robótica 6-Eixos · Acionar/Rearmar Cortina NR-12";
            inter.interactRadius = 3.8f;
            inter.roboticArm = motion;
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

        private static void BuildSouthWestSubstationFence(Transform parent, DetailPalette p)
        {
            var sub = new GameObject("Subestacao_380V_Compressores_SW");
            sub.transform.SetParent(parent, false);
            sub.transform.localPosition = new Vector3(-32.2f, 0f, 17.2f);
            BuildSafetyFenceSegment(sub.transform, "Grade_Sub_N", new Vector3(0f, 0f, -3.1f), 8.2f, 0f, p);
            BuildSafetyFenceSegment(sub.transform, "Grade_Sub_E", new Vector3(4.1f, 0f, 0f), 6.2f, 90f, p);
            Box("Transformador_380V", sub.transform, new Vector3(-1.4f, 0.95f, 0.5f), new Vector3(1.8f, 1.9f, 1.5f), p.MachineBlue, true);
            Box("Quadro_Geral_380V",  sub.transform, new Vector3(-3.3f, 1.10f, -0.6f), new Vector3(0.7f, 2.2f, 2.2f), p.DarkFrame, true);
            BuildOverheadSectorSign(sub.transform, "Placa_Subestacao_SW", new Vector3(0f, 4.9f, -0.2f), 0f,
                "SUBESTAÇÃO 380V (LOTO) & COMPRESSORES NR-13", new Color(0.76f, 0.14f, 0.14f), 4.6f, 0.68f, true, p);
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

            // Extintores de incêndio vermelhos (PQS/CO2) encostados em colunas/divisórias (ZERO obstrução na saída do Vestiário!)
            Vector3[] extPos =
            {
                new Vector3(-13.1f, 0f, -5.2f),
                new Vector3(  2.1f, 0f, -5.2f),
                new Vector3(  6.2f, 0f, -5.2f),
                new Vector3( 19.5f, 0f, -5.2f),
                new Vector3(-18.5f, 0f, 13.8f),
                new Vector3( 19.5f, 0f, 13.8f)
            };
            for (int i = 0; i < extPos.Length; i++)
            {
                var ex = new GameObject($"Extintor_NR23_{i + 1}");
                ex.transform.SetParent(safe.transform, false);
                ex.transform.localPosition = extPos[i];
                Cyl("Cilindro_Extintor", ex.transform, new Vector3(0f, 0.36f, 0f), new Vector3(0.18f, 0.32f, 0.18f), p.Red, false);
                Box("Suporte_Piso",      ex.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.30f, 0.08f, 0.30f), p.Yellow, false);
                Box("Placa_Extintor",    ex.transform, new Vector3(0f, 1.35f, 0f), new Vector3(0.28f, 0.28f, 0.03f), p.Red, false);
                Cyl("Haste_Placa",       ex.transform, new Vector3(0f, 0.72f, -0.10f), new Vector3(0.03f, 0.72f, 0.03f), p.DarkFrame, false);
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
            Box("Tril_Sup", g.transform, new Vector3(0f, 0.92f, 0f), new Vector3(len, 0.14f, 0.08f), p.Yellow, false);
            Box("Tril_Mid", g.transform, new Vector3(0f, 0.48f, 0f), new Vector3(len, 0.14f, 0.08f), p.Yellow, false);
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
                ("Placa_S5",     new Vector3(-28.0f, 5.1f,  3.5f), -90f,  "S5 · MANUTENÇÃO & SUBESTAÇÃO LOTO",          new Color(0.76f, 0.14f, 0.14f)),
                ("Placa_PassG2", new Vector3( 29.0f, 5.1f,  3.8f),  90f,  "SAÍDA PV-400 → GALPÃO 2 · LOGÍSTICA",         new Color(0.08f, 0.54f, 0.30f))
            };

            foreach (var s in signs)
            {
                BuildOverheadSectorSign(grp.transform, s.id, s.pos, s.rotY, s.title, s.col, 3.8f, 0.68f, s.pos.y > 4.0f, p);
            }

            // Onda C: Placas Normativas NR-26 / NBR 7195, Endereçamento de Porta-Paletes, Faixas de Pedestre e Baia Quarentena B2!
            BuildIndustrialSignageAndCrosswalks(grp.transform, p);
        }

        private static void BuildIndustrialSignageAndCrosswalks(Transform parent, DetailPalette p)
        {
            var sig = new GameObject("Sinalizacao_NR26_Enderecamento_Quarentena");
            sig.transform.SetParent(parent, false);

            // 1. Placas Normativas NR-26 / NBR 7195 do Galpão 1 (Produção, Qualidade e Segurança)
            (string id, Vector3 pos, float rotY, string txt, Color bg, float w, float h)[] nrSigns =
            {
                ("NR06_EPI_Obrig",   new Vector3(-15.5f, 2.05f, -5.35f), 180f, "OBRIGATÓRIO USO DE EPI (NR-06)\nCALÇADO · ÓCULOS · PROTETOR AURICULAR", new Color(0.08f, 0.36f, 0.78f), 1.85f, 0.52f),
                ("NR12_AGV_Aisle",   new Vector3(  5.5f, 2.25f, -5.35f), 180f, "ROTA AUTÔNOMA AGV MILK RUN\nGALPÃO 2 ↔ LINHAS A / B / C",              new Color(0.06f, 0.48f, 0.62f), 2.05f, 0.50f),
                ("B2_Quarentena",    new Vector3(  4.2f, 2.15f, -12.2f), 180f, "ÁREA DE QUARENTENA · ETIQUETA VERMELHA\nLOTES NÃO CONFORMES (BLOCO 2)", new Color(0.76f, 0.14f, 0.16f), 2.05f, 0.52f)
            };
            foreach (var n in nrSigns)
            {
                BuildOverheadSectorSign(sig.transform, n.id, n.pos, n.rotY, n.txt, n.bg, n.w, n.h, false, p);
                if (n.id == "B2_Quarentena")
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

            // 4. Baia Física de Quarentena (Etiqueta Vermelha) junto à Sala de Qualidade B2!
            var quar = new GameObject("Baia_Quarentena_B2");
            quar.transform.SetParent(sig.transform, false);
            quar.transform.position = new Vector3(4.2f, 0f, -10.5f);
            Box("Borda_Quar_N", quar.transform, new Vector3(0f, 0.014f, -0.95f), new Vector3(2.0f, 0.01f, 0.10f), p.Red, false);
            Box("Borda_Quar_S", quar.transform, new Vector3(0f, 0.014f,  0.95f), new Vector3(2.0f, 0.01f, 0.10f), p.Red, false);
            Box("Borda_Quar_O", quar.transform, new Vector3(-0.95f, 0.014f, 0f), new Vector3(0.10f, 0.01f, 2.0f), p.Red, false);
            Box("Borda_Quar_L", quar.transform, new Vector3( 0.95f, 0.014f, 0f), new Vector3(0.10f, 0.01f, 2.0f), p.Red, false);
            GameObject ep = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/WarehousePack/Prefabs/EuroPallet.prefab");
            GameObject pb = AssetDatabase.LoadAssetAtPath<GameObject>($"{UwBgPref}/PlasticBox_A.prefab");
            if (ep != null)
            {
                var pInst = (GameObject)PrefabUtility.InstantiatePrefab(ep);
                pInst.name = "Palete_Quarentena_B2";
                pInst.transform.SetParent(quar.transform, false);
                pInst.transform.localPosition = Vector3.zero;
                AddBoundsBoxCollider(pInst);
            }
            if (pb != null)
            {
                var bInst = (GameObject)PrefabUtility.InstantiatePrefab(pb);
                bInst.name = "Caixa_NOK_Quarentena";
                bInst.transform.SetParent(quar.transform, false);
                bInst.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                AddBoundsBoxCollider(bInst);
            }
        }

        private static Font _cachedSignFont;
        private static bool _cachedSignFontIsBold;

        private static Font GetSignFont()
        {
            if (_cachedSignFont != null) return _cachedSignFont;
            try
            {
                string[] osFonts = Font.GetOSInstalledFontNames();
                if (osFonts != null)
                {
                    string[] prefs = { "Segoe UI Bold", "Segoe UI Semibold", "Arial Bold", "Segoe UI", "Arial" };
                    for (int p = 0; p < prefs.Length; p++)
                    {
                        for (int i = 0; i < osFonts.Length; i++)
                        {
                            if (string.Equals(osFonts[i], prefs[p], System.StringComparison.OrdinalIgnoreCase))
                            {
                                _cachedSignFont = Font.CreateDynamicFontFromOSFont(osFonts[i], 72);
                                if (_cachedSignFont != null)
                                {
                                    string low = osFonts[i].ToLowerInvariant();
                                    _cachedSignFontIsBold = low.Contains("bold") || low.Contains("semibold");
                                    return _cachedSignFont;
                                }
                            }
                        }
                    }
                }
            }
            catch { /* fallback */ }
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
                Cyl("Cabo_Esq", g.transform, new Vector3(-width * 0.42f, 1.8f, 0f), new Vector3(0.025f, 1.8f, 0.025f), p.Steel, false);
                Cyl("Cabo_Dir", g.transform, new Vector3( width * 0.42f, 1.8f, 0f), new Vector3(0.025f, 1.8f, 0.025f), p.Steel, false);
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

            float pxW = 1280f;
            float pxH = Mathf.Max(200f, pxW * (height / Mathf.Max(0.1f, width)));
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
            txt.fontSize = Mathf.RoundToInt(maxFontSize * 1.25f);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 28;
            txt.resizeTextMaxSize = Mathf.RoundToInt(maxFontSize * 1.25f);
            txt.lineSpacing = 1.08f;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.raycastTarget = false;
            txt.text = title;
            StretchRect(txtGo.GetComponent<RectTransform>(), 18f, 18f, 12f, 12f);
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

        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider)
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

        private static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider, Quaternion? rot = null)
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
    }
}
