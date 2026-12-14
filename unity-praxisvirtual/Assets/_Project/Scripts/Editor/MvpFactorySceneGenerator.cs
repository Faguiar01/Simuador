using System;
using System.IO;
using System.Linq;
using PraxisVirtual.Unity;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UObject = UnityEngine.Object;

namespace PraxisVirtual.Editor
{
    /// <summary>
    /// Construtor 1-clique do Galpão Industrial Realista 68m x 44m (Unity 6 URP PBR):
    /// Menu: PraxisVirtual -> 2. Gerar Galpão Realista 68x44m (1 Clique)
    /// - Converte automaticamente materiais HDRP -> URP PBR (zero rosa!)
    /// - Ativa MSAA 4x, 4 Shadow Cascades, Soft Shadows, SSAO, ACES Filmic, Bloom e Reflection Probes
    /// - Popula a planta com prefabs reais (WarehousePack + UnityWarehouse): racks, paletes, caixas,
    ///   docas seccionais, luminárias High-Bay LED, Forklift, Reachlift, AGV Palletrobot e Workers animados!
    /// - Mantém 100% da lógica DES/OEE/PhysX/5S/NR-06/JOTA/.simlab v3 intacta.
    /// </summary>
    public static class MvpFactorySceneGenerator
    {
        private const string WpPref = "Assets/WarehousePack/Prefabs/URP";
        private const string UwBgPref = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Background/Prefabs";
        private const string UwBgTex = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Background/Textures";
        private const string UwMovPref = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Movable/Prefabs";
        private const string UwMovTex = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Movable/Textures";
        private const string UwAnimDir = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/AnimationSample/Models";
        private const string UfBgPref = "Assets/UnityFactorySceneHDRP/Scene_Factory/Background/Prefabs";
        private const string UfMovPref = "Assets/UnityFactorySceneHDRP/Scene_Factory/Movable/Prefabs";

        [MenuItem("PraxisVirtual/2. Gerar Galpão Realista 68x44m (1 Clique)")]
        public static void GenerateRealisticFactoryScene()
        {
            // 0. Garante leitura do Building.fbx ANTES de instanciar qualquer objeto na cena e limpa malhas recortadas antigas
            IndustrialComplexBuilder.EnsureBuildingMeshReadable();
            IndustrialComplexBuilder.ResetCarvedMeshesFolder();

            // 1. Converte todos os materiais HDRP de UnityWarehouseSceneHDRP para URP Lit PBR
            HdrpToUrpMaterialConverter.ConvertAllWarehouseMaterials();

            // 2. Configura URP High-Visual Pipeline + SSAO + Post-Processing ACES + Skybox
            EnsureUrpHighVisualPipeline();
            VolumeProfile postProfile = EnsurePostProcessingProfile();

            // 3. Garante animações em loop e cria AnimatorControllers do Worker
            EnsureWorkerClipsLoop();
            var acPlayer = BuildPlayerAnimatorController();
            var acIdle = BuildSingleClipController("AC_WorkerIdle", $"{UwAnimDir}/Standing2.fbx");
            var acStand1 = BuildSingleClipController("AC_WorkerStand1", $"{UwAnimDir}/Standing1.fbx");
            var acTablet1 = BuildSingleClipController("AC_WorkerTablet1", $"{UwAnimDir}/UsingTablet1.fbx");
            var acTablet2 = BuildSingleClipController("AC_WorkerTablet2", $"{UwAnimDir}/UsingTablet2.fbx");

            // 4. Remove cena anterior gerada (preservando Main Camera se já existir)
            var existing = GameObject.Find("=== PRAXISVIRTUAL_MVP ===");
            if (existing != null) UObject.DestroyImmediate(existing);
            var strayParcel = GameObject.Find("ShippedParcel");
            if (strayParcel != null) UObject.DestroyImmediate(strayParcel);

            var root = new GameObject("=== PRAXISVIRTUAL_MVP ===");

            // 5. Cria materiais arquitetônicos PBR usando texturas reais de UnityWarehouseSceneHDRP
            var mats = CreateArchitecturalPbrMaterials();
            var pal = CreateDetailPalette(mats);

            // 6. Cria prefabs reais de peças OK / NOK para as esteiras PhysX (usa Product.prefab real do Unity Factory!)
            string realProdPath = AssetDatabase.LoadAssetAtPath<GameObject>($"{UfMovPref}/Product.prefab") != null
                ? $"{UfMovPref}/Product.prefab"
                : $"{WpPref}/ShippedParcel.prefab";
            GameObject okPartPrefab = CreateRealPartPrefab("Assets/_Project/Prefabs/Part_OK.prefab", realProdPath, mats.PartOkFallback, false);
            GameObject nokPartPrefab = CreateRealPartPrefab("Assets/_Project/Prefabs/Part_NOK.prefab", realProdPath, mats.PartNokMat, true);

            // 7. Post-Processing Volume Global + Sol (Claraboias) + Reflection Probes
            CreateLightingAndPostProcess(root.transform, postProfile);

            // 8. SimulationManager (criado antes do Galpão para alimentar o Painel 4K do Escritório PCP no 2º andar!)
            var simMgrGo = new GameObject("SimulationManager");
            simMgrGo.transform.SetParent(root.transform);
            var runner = simMgrGo.AddComponent<SimulationRunner>();
            var jota = simMgrGo.AddComponent<JotaRadioClient>();
            jota.runner = runner;
            var modal = simMgrGo.AddComponent<MissionStationModal>();
            modal.jotaClient = jota;
            var npcDlg = simMgrGo.AddComponent<NpcDialogOverlay>();
            npcDlg.jotaClient = jota;
            var senaiBrief = simMgrGo.AddComponent<TrainingBriefingModal>();
            senaiBrief.jotaClient = jota;
            simMgrGo.AddComponent<EpiDispenserModal>();
            var hud = simMgrGo.AddComponent<MvpIndustrialHud>();
            hud.runner = runner;
            var audioEngine = simMgrGo.AddComponent<IndustrialAudioEngine>();
            audioEngine.runner = runner;

            // 9. Galpão 1 (Produção, Qualidade, Manutenção, PCP 2º Andar) + Passagem Leste aberta para o Galpão 2!
            GameObject gateB1 = BuildArchitecturalHall(root.transform, runner, jota, acIdle, acTablet2, mats, pal, out Bounds hall1Bounds);

            // 10. 3 Linhas de Produção Industriais Detalhadas + PhysX + IHM 4K Vivo + Operadores Animados (Galpão 1)
            audioEngine.conveyorAudioAnchors = BuildProductionLines(root.transform, runner, mats, pal, okPartPrefab, nokPartPrefab, acIdle);

            // 11. Sala de Qualidade B2 + Áreas Produtivas Complementares do Galpão 1 (DDS/Kaizen, Kit Massinha, Metrologia/SMED, Embalagem, Oficina SW) + Manutenção sob Mezanino!
            PopulateWarehouseSectors(root.transform, runner, mats, pal, acIdle, acPlayer, hall1Bounds.max.x);
            IndustrialComplexBuilder.BuildUnderMezzanineMaintenanceDept(root.transform, runner, jota, acIdle, acStand1, pal);

            // 11B. GALPÃO 2 — CENTRO LOGÍSTICO INTEGRADO (4 Ruas 9-vãos 100% cheias, Picking/Kanban 4K, CONAMA realista, 5 Docas, 2 Empilhadeiras dirigíveis e 4 Caminhões!)
            IndustrialComplexBuilder.BuildLogisticsHall2(root.transform,
                hall1Bounds.max.x, hall1Bounds.min.z, hall1Bounds.max.z,
                runner, jota, acIdle, acTablet2, acPlayer, pal,
                mats.FloorEpoxy, mats.WallConcrete, mats.WallCorrugated, mats.RoofDeck,
                mats.SteelColumn, mats.SkylightGlass, mats.SafetyOrange, mats.SafetyViolet);

            // 12. AGV Autônomo (Palletrobot.prefab) em Rota Milk Run conectando Galpão 2 (Picking) <-> Galpão 1 (Linhas A/B/C)!
            audioEngine.agvAudioAnchor = BuildMilkRunAgv(root.transform, runner, mats, hall1Bounds.max.x);

            // 13. Dispenser Automático Realista de EPIs NR-06 [E] + Sala Fechada CCO 4.0 + Estações B2/B3/B4/B5 + Centro de Treinamento SENAI + Máquinas & Infraestrutura!
            BuildVestiarioStation(root.transform, gateB1, pal);
            BuildOfficeAndBlock2To5Stations(root.transform, runner, acIdle, acPlayer, mats, pal);
            SenaiTrainingCenterBuilder.BuildSenaiTrainingCenter(root.transform, runner, jota, acIdle, pal);
            IndustrialFactoryDetailsBuilder.BuildIndustrialMachinesAndInfrastructure(root.transform, runner, pal);

            // 14. 8 Desvios 5S / NR-23 com Props Reais (Antes -> Depois)
            BuildObstacles5S(root.transform, mats);

            // 15. Chefias de Chão de Fábrica (Fernanda SST, Carlos Produção, Roberto 2º Turno — Helena PCP 2º andar, Marcos Manutenção e Juliana Logística já acoplados!)
            BuildChefiasNpcs(root.transform, jota, acIdle, acStand1, acTablet1, acTablet2);

            // 16. Avatar do Aprendiz (Worker.prefab Animado Idle/Walk!) + Câmera URP SMAA + Espaguete
            GameObject playerGo = BuildAnimatedPlayer(root.transform, runner, hud, acPlayer, mats);

            AssetDatabase.SaveAssets();
            var activeScene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene, "Assets/_Project/Scenes/PraxisVirtual_MVP.unity");
            Selection.activeGameObject = playerGo;
            Debug.Log("[PraxisVirtual] Complexo Industrial de 2 Galpões (Galpão 1 Produção + Galpão 2 Logística + 6 Chefias IA + 4 Caminhões) gerado com sucesso! Aperte PLAY (▶)!");
        }

        // =========================================================================
        // 1. URP PIPELINE + SSAO + POST-PROCESSING + REFLECTION PROBES
        // =========================================================================

        private static void EnsureUrpHighVisualPipeline()
        {
            const string settingsDir = "Assets/_Project/Settings";
            const string rpPath = settingsDir + "/PraxisVirtual_URP.asset";
            const string rendPath = settingsDir + "/PraxisVirtual_URP_Renderer.asset";
            Directory.CreateDirectory(settingsDir);

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendPath);
            }

            // Garante Screen Space Ambient Occlusion (SSAO) para sombras de contato fotográficas!
            EnsureSsaoFeature(rendererData);

            var rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPath);
            if (rpAsset == null)
            {
                rpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(rpAsset, rpPath);
            }

            // Configura alta fidelidade mantendo 60+ FPS em PCs de laboratório escolar
            rpAsset.shadowDistance = 85f;
            rpAsset.shadowCascadeCount = 4;
            rpAsset.msaaSampleCount = 4;
            rpAsset.supportsHDR = true;
            rpAsset.supportsCameraDepthTexture = true;

            var rpSo = new SerializedObject(rpAsset);
            SetProp(rpSo, "m_SoftShadowsSupported", true);
            SetProp(rpSo, "m_SoftShadowQuality", 2);
            SetProp(rpSo, "m_MainLightShadowmapResolution", 2048);
            SetProp(rpSo, "m_AdditionalLightsPerObjectLimit", 8);
            SetProp(rpSo, "m_ReflectionProbeBlending", true);
            SetProp(rpSo, "m_ReflectionProbeBoxProjection", true);
            SetProp(rpSo, "m_ColorGradingMode", 1); // HighDynamicRange
            rpSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rpAsset);

            GraphicsSettings.defaultRenderPipeline = rpAsset;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = rpAsset;
            }

            // Skybox Procedural realista + luz ambiente Trilight equilibrada
            var skyMat = EnsureProceduralSkybox();
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.70f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.49f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.28f, 0.32f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.80f, 0.85f);
            RenderSettings.fogDensity = 0.0038f;
            DynamicGI.UpdateEnvironment();
        }

        private static void EnsureSsaoFeature(UniversalRendererData rendererData)
        {
            if (rendererData.rendererFeatures != null && rendererData.rendererFeatures.Any(f => f is ScreenSpaceAmbientOcclusion))
                return;

            var ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            ssao.name = "ScreenSpaceAmbientOcclusion";
            AssetDatabase.AddObjectToAsset(ssao, rendererData);

            var ssaoSo = new SerializedObject(ssao);
            var settings = ssaoSo.FindProperty("m_Settings");
            if (settings != null)
            {
                SetRelFloat(settings, "Intensity", 0.85f);
                SetRelFloat(settings, "Radius", 0.35f);
                SetRelFloat(settings, "DirectLightingStrength", 0.25f);
                SetRelBool(settings, "AfterOpaque", false);
            }
            ssaoSo.ApplyModifiedPropertiesWithoutUndo();

            var rdSo = new SerializedObject(rendererData);
            var feats = rdSo.FindProperty("m_RendererFeatures");
            var featMap = rdSo.FindProperty("m_RendererFeatureMap");
            if (feats != null)
            {
                int idx = feats.arraySize;
                feats.InsertArrayElementAtIndex(idx);
                feats.GetArrayElementAtIndex(idx).objectReferenceValue = ssao;
            }
            if (featMap != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out _, out long localId))
            {
                int idx = featMap.arraySize;
                featMap.InsertArrayElementAtIndex(idx);
                featMap.GetArrayElementAtIndex(idx).longValue = localId;
            }
            rdSo.ApplyModifiedPropertiesWithoutUndo();
            rendererData.SetDirty();
            EditorUtility.SetDirty(rendererData);
        }

        private static VolumeProfile EnsurePostProcessingProfile()
        {
            const string path = "Assets/_Project/Settings/PraxisVirtual_PostProcess.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            if (!profile.TryGet<Tonemapping>(out var tone))
            {
                tone = profile.Add<Tonemapping>(true);
                if (!AssetDatabase.IsSubAsset(tone)) AssetDatabase.AddObjectToAsset(tone, profile);
            }
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
                if (!AssetDatabase.IsSubAsset(bloom)) AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.05f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.26f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;

            if (!profile.TryGet<ColorAdjustments>(out var ca))
            {
                ca = profile.Add<ColorAdjustments>(true);
                if (!AssetDatabase.IsSubAsset(ca)) AssetDatabase.AddObjectToAsset(ca, profile);
            }
            ca.postExposure.overrideState = true;
            ca.postExposure.value = 0.10f;
            ca.contrast.overrideState = true;
            ca.contrast.value = 10f;
            ca.saturation.overrideState = true;
            ca.saturation.value = 6f;

            if (!profile.TryGet<Vignette>(out var vig))
            {
                vig = profile.Add<Vignette>(true);
                if (!AssetDatabase.IsSubAsset(vig)) AssetDatabase.AddObjectToAsset(vig, profile);
            }
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.14f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.45f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static Material EnsureProceduralSkybox()
        {
            const string path = "Assets/_Project/Materials/Mat_IndustrialSky.mat";
            Directory.CreateDirectory("Assets/_Project/Materials");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null) return null;
            if (mat == null)
            {
                mat = new Material(skyShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = skyShader;

            mat.SetFloat("_SunSize", 0.04f);
            mat.SetFloat("_AtmosphereThickness", 0.85f);
            mat.SetColor("_SkyTint", new Color(0.45f, 0.58f, 0.74f));
            mat.SetColor("_GroundColor", new Color(0.28f, 0.30f, 0.34f));
            mat.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateLightingAndPostProcess(Transform root, VolumeProfile postProfile)
        {
            var lightGroup = new GameObject("Iluminacao_PostProcess_Reflexos");
            lightGroup.transform.SetParent(root);

            // Global Post-Processing Volume (ACES + Bloom + Contraste + Vignette)
            var volGo = new GameObject("Global_Volume_ACES");
            volGo.transform.SetParent(lightGroup.transform);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = postProfile;

            // Sol principal entrando em ângulo pelas claraboias (sombras macias estilo Visual Components / FlexSim!)
            var sunGo = new GameObject("Directional_Sun_Skylights");
            sunGo.transform.SetParent(lightGroup.transform);
            sunGo.transform.rotation = Quaternion.Euler(54f, -36f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.98f, 0.94f);
            sun.intensity = 1.55f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.54f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.35f;
            RenderSettings.sun = sun;

            // Luz de preenchimento fria equilibrada (rebatimento indireto do galpão)
            var fillGo = new GameObject("Directional_BounceFill");
            fillGo.transform.SetParent(lightGroup.transform);
            fillGo.transform.rotation = Quaternion.Euler(35f, 145f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.84f, 0.90f, 0.98f);
            fill.intensity = 0.56f;
            fill.shadows = LightShadows.None;

            // Malha de 70 Light Probes cobrindo os 68x44m (iluminação indireta suave em avatares, empilhadeira e máquinas!)
            var lpGo = new GameObject("LightProbeGroup_Galpao_68x44");
            lpGo.transform.SetParent(lightGroup.transform);
            var lpg = lpGo.AddComponent<LightProbeGroup>();
            var lpList = new System.Collections.Generic.List<Vector3>(70);
            for (int ix = 0; ix < 7; ix++)
            {
                float px = Mathf.Lerp(-28f, 28f, ix / 6f);
                for (int iz = 0; iz < 5; iz++)
                {
                    float pz = Mathf.Lerp(-17f, 18f, iz / 4f);
                    lpList.Add(new Vector3(px, 1.5f, pz));
                    lpList.Add(new Vector3(px, 4.4f, pz));
                }
            }
            lpg.probePositions = lpList.ToArray();

            // 3 Reflection Probes Box-Projected para reflexos reais no piso epóxi!
            float[] probeXs = { -22f, 0f, 22f };
            for (int i = 0; i < probeXs.Length; i++)
            {
                var pGo = new GameObject($"ReflectionProbe_Bay_{i + 1}");
                pGo.transform.SetParent(lightGroup.transform);
                pGo.transform.position = new Vector3(probeXs[i], 3.2f, 0.5f);
                var rp = pGo.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Realtime;
                rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
                rp.resolution = 256;
                rp.boxProjection = true;
                rp.size = new Vector3(26f, 10.5f, 45f);
                rp.intensity = 0.90f;
                rp.blendDistance = 2.0f;
            }
        }

        // =========================================================================
        // 2. MATERIAIS ARQUITETÔNICOS PBR COM TEXTURAS REAIS
        // =========================================================================

        private sealed class ArchMaterials
        {
            public Material FloorEpoxy;
            public Material WallConcrete;
            public Material WallCorrugated;
            public Material RoofDeck;
            public Material SteelColumn;
            public Material SkylightGlass;
            public Material OfficeWall;
            public Material OfficeGlass;
            public Material ConveyorBelt;
            public Material ConveyorFrame;
            public Material ControlPanel;
            public Material ExitSign;
            public Material SafetyYellow;
            public Material SafetyGreen;
            public Material SafetyRed;
            public Material SafetyOrange;
            public Material SafetyBlue;
            public Material SafetyCyan;
            public Material SafetyViolet;
            public Material OilSpill;
            public Material EpiVest;
            public Material PartOkFallback;
            public Material PartNokMat;
            public Material HazardWhiteboard;
            public Material OkWhiteboard;
            public Material DeskWood;
            public Material MonitorDark;
            public Material ScreenGlow;
            public Material LockerSteel;
        }

        private static ArchMaterials CreateArchitecturalPbrMaterials()
        {
            var m = new ArchMaterials();

            // Piso epóxi cinza-azulado brilhante com textura + normal real do UnityWarehouse!
            m.FloorEpoxy = MakePbrMat("Mat_Real_FloorEpoxy", new Color(0.76f, 0.82f, 0.85f), 0.08f, 0.72f,
                $"{UwBgTex}/Floor.tga", $"{UwBgTex}/Floor_Normal.tga", new Vector2(14f, 9f), 0.30f);

            // Parede inferior concreto armado + painel superior metálico trapezoidal
            m.WallConcrete = MakePbrMat("Mat_Real_WallConcrete", new Color(0.84f, 0.85f, 0.86f), 0.02f, 0.22f,
                $"{UwBgTex}/WallConcrete.tga", null, new Vector2(18f, 1f));
            m.WallCorrugated = MakePbrMat("Mat_Real_WallCorrugated", new Color(0.88f, 0.90f, 0.92f), 0.32f, 0.44f,
                $"{UwBgTex}/WallPanel_001.tga", null, new Vector2(22f, 2f));
            m.RoofDeck = MakePbrMat("Mat_Real_RoofDeck", new Color(0.74f, 0.78f, 0.82f), 0.35f, 0.38f,
                null, $"{UwBgTex}/Ceiling_N.tga", new Vector2(16f, 10f), 0.45f);
            m.SteelColumn = MakePbrMat("Mat_Real_SteelColumn", new Color(0.38f, 0.43f, 0.48f), 0.68f, 0.56f,
                $"{UwBgTex}/SteelFrame.tga", $"{UwBgTex}/SteelFrame_Link_N.tga", new Vector2(1f, 3f), 0.5f);

            // Claraboia luminosa (emite luz solar suave no Bloom!)
            m.SkylightGlass = MakeUrpSolid("Mat_Real_Skylight", new Color(0.92f, 0.97f, 1.0f), 0.0f, 0.90f, true, 1.45f);

            // Divisórias de escritório / vestiário e vidro transparente real
            m.OfficeWall = MakePbrMat("Mat_Real_OfficeWall", new Color(0.86f, 0.88f, 0.90f), 0.05f, 0.32f,
                $"{UwBgTex}/Prefab_Wall.tga", $"{UwBgTex}/Prefab_Wall_Normal.tga", new Vector2(4f, 1f), 0.4f);
            m.OfficeGlass = MakeTransparentGlass("Mat_Real_OfficeGlass", new Color(0.72f, 0.86f, 0.95f, 0.26f));

            // Correia de borracha estriada (textura gerada 128x128 para rolar UV visivelmente!)
            Texture2D beltTex = EnsureConveyorRubberTexture();
            m.ConveyorBelt = MakeUrpSolid("Mat_Real_ConveyorBelt", Color.white, 0.05f, 0.28f);
            m.ConveyorBelt.SetTexture("_BaseMap", beltTex);
            m.ConveyorBelt.SetTextureScale("_BaseMap", new Vector2(1f, 7f));
            EditorUtility.SetDirty(m.ConveyorBelt);

            m.ConveyorFrame = MakeUrpSolid("Mat_Real_ConveyorFrame", new Color(0.18f, 0.24f, 0.31f), 0.72f, 0.58f);
            m.ControlPanel = MakePbrMat("Mat_Real_ControlPanel", Color.white, 0.35f, 0.50f,
                $"{UwBgTex}/Controll_BoxA.tga", $"{UwBgTex}/Controll_BoxA_N.tga", Vector2.one, 0.6f);
            m.ExitSign = MakePbrMat("Mat_Real_ExitSign", Color.white, 0.05f, 0.45f,
                $"{UwBgTex}/Exit.tga", null, Vector2.one);
            m.ExitSign.EnableKeyword("_EMISSION");
            m.ExitSign.SetColor("_EmissionColor", new Color(0.15f, 0.95f, 0.35f) * 1.4f);
            EditorUtility.SetDirty(m.ExitSign);

            // Cores industriais PBR calibradas (zero neon artificial!)
            m.SafetyYellow = MakeUrpSolid("Mat_SafetyYellow", new Color(0.92f, 0.70f, 0.06f), 0.15f, 0.52f);
            m.SafetyGreen = MakeUrpSolid("Mat_SafetyGreen", new Color(0.10f, 0.58f, 0.32f), 0.15f, 0.48f);
            m.SafetyRed = MakeUrpSolid("Mat_SafetyRed", new Color(0.78f, 0.14f, 0.14f), 0.20f, 0.46f);
            m.SafetyOrange = MakeUrpSolid("Mat_SafetyOrange", new Color(0.88f, 0.40f, 0.08f), 0.22f, 0.48f);
            m.SafetyBlue = MakeUrpSolid("Mat_IndustrialBlue", new Color(0.12f, 0.36f, 0.72f), 0.30f, 0.52f);
            m.SafetyCyan = MakeUrpSolid("Mat_SectorCyan", new Color(0.10f, 0.58f, 0.74f), 0.12f, 0.55f);
            m.SafetyViolet = MakeUrpSolid("Mat_SectorViolet", new Color(0.42f, 0.26f, 0.68f), 0.12f, 0.48f);
            m.OilSpill = MakeUrpSolid("Mat_OilSpill", new Color(0.05f, 0.05f, 0.06f), 0.20f, 0.94f);
            m.EpiVest = MakeUrpSolid("Mat_EpiVest", new Color(0.76f, 0.94f, 0.22f), 0.05f, 0.42f, true, 0.35f);
            m.PartOkFallback = MakeUrpSolid("Mat_PartOK", new Color(0.76f, 0.56f, 0.34f), 0.05f, 0.25f);
            m.PartNokMat = MakeUrpSolid("Mat_PartNOK", new Color(0.86f, 0.14f, 0.14f), 0.15f, 0.45f, true, 0.65f);
            m.HazardWhiteboard = MakeUrpSolid("Mat_BoardAlert", new Color(0.82f, 0.22f, 0.18f), 0.05f, 0.65f);
            m.OkWhiteboard = MakeUrpSolid("Mat_BoardOk", new Color(0.14f, 0.68f, 0.38f), 0.05f, 0.65f);
            m.DeskWood = MakeUrpSolid("Mat_OfficeDeskWood", new Color(0.56f, 0.42f, 0.28f), 0.04f, 0.36f);
            m.MonitorDark = MakeUrpSolid("Mat_MonitorDark", new Color(0.06f, 0.09f, 0.13f), 0.25f, 0.78f);
            m.ScreenGlow = MakeUrpSolid("Mat_ScreenGlow", new Color(0.12f, 0.56f, 0.86f), 0.05f, 0.82f, true, 0.9f);
            m.LockerSteel = MakeUrpSolid("Mat_LockerSteel", new Color(0.36f, 0.44f, 0.52f), 0.45f, 0.48f);

            return m;
        }

        private static IndustrialFactoryDetailsBuilder.DetailPalette CreateDetailPalette(ArchMaterials m)
        {
            return new IndustrialFactoryDetailsBuilder.DetailPalette
            {
                Steel = m.SteelColumn,
                DarkFrame = m.ConveyorFrame,
                OfficeWall = m.OfficeWall,
                OfficeGlass = m.OfficeGlass,
                OfficeFloor = MakeUrpSolid("Mat_OfficeTileFloor", new Color(0.24f, 0.27f, 0.31f), 0.08f, 0.52f),
                CeilingWhite = MakeUrpSolid("Mat_OfficeCeiling", new Color(0.90f, 0.92f, 0.94f), 0.02f, 0.25f),
                DeskWood = m.DeskWood,
                MonitorDark = m.MonitorDark,
                ScreenGlow = m.ScreenGlow,
                LockerSteel = m.LockerSteel,
                MachineBlue = MakeUrpSolid("Mat_MachineBlue", new Color(0.10f, 0.34f, 0.58f), 0.48f, 0.56f),
                RobotOrange = MakeUrpSolid("Mat_RobotKukaOrange", new Color(0.94f, 0.36f, 0.04f), 0.38f, 0.62f),
                Yellow = m.SafetyYellow,
                Red = m.SafetyRed,
                Green = m.SafetyGreen,
                Blue = m.SafetyBlue,
                Cyan = m.SafetyCyan,
                PipeBlue = MakeUrpSolid("Mat_PipeAirBlue", new Color(0.08f, 0.46f, 0.86f), 0.42f, 0.55f),
                PipeRed = MakeUrpSolid("Mat_PipeFireRed", new Color(0.82f, 0.12f, 0.12f), 0.40f, 0.52f),
                AcrylicClear = MakeTransparentGlass("Mat_AcrylicGuard", new Color(0.80f, 0.92f, 0.98f, 0.22f)),
                SkylightEmissive = m.SkylightGlass
            };
        }

        private static Texture2D EnsureConveyorRubberTexture()
        {
            const string texPath = "Assets/_Project/Materials/Tex_ConveyorRubber.png";
            Directory.CreateDirectory("Assets/_Project/Materials");
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (existing != null) return existing;

            var tex = new Texture2D(128, 128, TextureFormat.RGB24, true);
            for (int y = 0; y < 128; y++)
            {
                bool rib = (y % 16) < 4;
                bool edge = false;
                for (int x = 0; x < 128; x++)
                {
                    edge = x < 6 || x > 121;
                    float v = edge ? 0.22f : (rib ? 0.17f : 0.09f);
                    float grain = (((x * 37 + y * 91) % 13) - 6) * 0.003f;
                    Color c = edge ? new Color(0.32f, 0.34f, 0.36f) : new Color(v + grain, v + grain, v + 0.01f + grain);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            UObject.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        // =========================================================================
        // 3. ESTRUTURA ARQUITETÔNICA REALISTA 68m x 44m
        // =========================================================================

        private static GameObject BuildArchitecturalHall(Transform root, SimulationRunner runner, JotaRadioClient jota,
            RuntimeAnimatorController acIdle, RuntimeAnimatorController acTablet, ArchMaterials m,
            IndustrialFactoryDetailsBuilder.DetailPalette pal, out Bounds hall1Bounds)
        {
            var env = new GameObject("Galpao1_Arquitetura_Producao");
            env.transform.SetParent(root);

            // Tenta usar o Building.prefab REAL do pacote Unity Warehouse (escadas com corrimão sólido, escritório PCP 2º andar com porta única e passagem Leste aberta!)
            bool usedRealBuilding = IndustrialFactoryDetailsBuilder.TryBuildRealWarehouseShell(
                env.transform, runner, jota, acIdle, acTablet, pal, out hall1Bounds);

            if (!usedRealBuilding)
            {
                // Fallback arquitetônico limpo caso o pacote UnityWarehouse não esteja instalado
                CreateBox("Piso_Epoxi_68x44", env.transform, new Vector3(0f, -0.25f, 0.5f), new Vector3(68f, 0.5f, 44f), m.FloorEpoxy);
                BuildLayeredWall(env.transform, "Parede_Norte", new Vector3(0f, 0f, -21.5f), 68.4f, 0f, m);
                BuildLayeredWall(env.transform, "Parede_Sul",   new Vector3(0f, 0f,  22.5f), 68.4f, 0f, m);
                BuildLayeredWall(env.transform, "Parede_Oeste", new Vector3(-34f, 0f, 0.5f), 44.4f, 90f, m);
                BuildLayeredWall(env.transform, "Parede_Leste", new Vector3( 34f, 0f, 0.5f), 44.4f, 90f, m);

                var roofGrp = new GameObject("Cobertura_Claraboias");
                roofGrp.transform.SetParent(env.transform);
                float[] roofStripsZ = { -16.5f, -5.5f, 5.5f, 16.5f };
                foreach (float rz in roofStripsZ)
                {
                    var panel = CreateBox($"Teto_Telha_{rz}", roofGrp.transform, new Vector3(0f, 9.35f, rz), new Vector3(68.4f, 0.16f, 6.8f), m.RoofDeck, false);
                    panel.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
                }
                float[] skyStripsZ = { -11f, 0f, 11f };
                foreach (float sz in skyStripsZ)
                {
                    var sky = CreateBox($"Claraboia_Solar_{sz}", roofGrp.transform, new Vector3(0f, 9.42f, sz), new Vector3(66f, 0.08f, 3.8f), m.SkylightGlass, false);
                    sky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }

                var structGrp = new GameObject("Estrutura_Aco_Luminarias");
                structGrp.transform.SetParent(env.transform);
                for (float tx = -28f; tx <= 28f; tx += 8f)
                {
                    CreateBox($"Trelica_Top_{tx}", structGrp.transform, new Vector3(tx, 9.1f, 0.5f), new Vector3(0.28f, 0.25f, 43.6f), m.SteelColumn, false);
                    CreateBox($"Trelica_Bot_{tx}", structGrp.transform, new Vector3(tx, 8.2f, 0.5f), new Vector3(0.24f, 0.20f, 43.6f), m.SteelColumn, false);
                    BuildSteelColumn(structGrp.transform, new Vector3(tx, 0f, -21.1f), m);
                    BuildSteelColumn(structGrp.transform, new Vector3(tx, 0f,  22.1f), m);
                }

                var docksGrp = new GameObject("Docas_Seccionais_Leste");
                docksGrp.transform.SetParent(env.transform);
                float[] dockZs = { -10f, -2f, 6f, 14f };
                for (int i = 0; i < dockZs.Length; i++)
                {
                    float dz = dockZs[i];
                    SpawnPrefab($"{WpPref}/SectionalOverheadDoor.prefab", $"Porta_Doca_0{i + 1}", docksGrp.transform,
                        new Vector3(33.75f, 0f, dz), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
                    SpawnPrefab($"{WpPref}/DockBumper.prefab", $"Bumper_Esq_0{i + 1}", docksGrp.transform,
                        new Vector3(33.7f, 0.65f, dz - 1.65f), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
                    SpawnPrefab($"{WpPref}/DockBumper.prefab", $"Bumper_Dir_0{i + 1}", docksGrp.transform,
                        new Vector3(33.7f, 0.65f, dz + 1.65f), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
                }
            }
            // Placas de Saída de Emergência iluminadas (Exit.tga)
            CreateBox("Placa_EXIT_Norte", env.transform, new Vector3(-14f, 3.4f, -21.2f), new Vector3(0.9f, 0.35f, 0.08f), m.ExitSign, false);
            CreateBox("Placa_EXIT_Leste", env.transform, new Vector3(33.6f, 4.2f, 2f), new Vector3(0.08f, 0.35f, 0.9f), m.ExitSign, false);

            // Faixas demarcatórias amarelas de segurança e áreas operacionais do Galpão 1 (contínuas até a passagem do Galpão 2!)
            BuildFloorMarkings(env.transform, m, hall1Bounds.max.x);

            // Complexo Setor 1 EXPANDIDO (13,7m x 13,9m — aproveitando toda a faixa ociosa até a parede Norte Z = -19.4!):
            // - Sala 1A (Leste: X -18.0..-13.5, Z -14.2..-5.5): Recepção & Integração SST (Eng. Fernanda + Bebedouro + Poltronas)
            // - Sala 1B (Oeste/Norte: X -27.2..-18.0, Z -14.2..-9.4 + Banheiros/Chuveiros Z -19.4..-14.2): Vestiário Industrial 100% FECHADO!
            // - Sala 1C (Saída: X -27.2..-18.0, Z -9.4..-5.5): Estação Moderna de EPIs NR-06 com Vitrine Iluminada -> Portão Bloco 1!
            var vestWalls = new GameObject("Divisorias_Vestiario_Qualidade");
            vestWalls.transform.SetParent(env.transform);

            // Envelope externo fechado até a parede Norte (Z = -19.4) e Oeste (X = -27.2)
            CreateBox("Vest_Parede_Oeste",  vestWalls.transform, new Vector3(-27.20f, 1.6f, -12.45f), new Vector3(0.18f, 3.2f, 14.0f), m.OfficeWall, true);
            CreateBox("Vest_Parede_Norte",  vestWalls.transform, new Vector3(-20.35f, 1.6f, -19.40f), new Vector3(13.8f, 3.2f, 0.18f), m.OfficeWall, true);
            CreateBox("Vest_Parede_LesteN", vestWalls.transform, new Vector3(-13.50f, 1.6f, -16.80f), new Vector3(0.18f, 3.2f,  5.3f), m.OfficeWall, true);
            CreateBox("Vest_Forro_Teto",    vestWalls.transform, new Vector3(-20.35f, 3.22f, -12.45f), new Vector3(13.85f, 0.12f, 14.05f), m.OfficeWall, true);

            // 4 Luminárias LED no forro + 2 Pontos de Luz internos bem distribuídos (respeitando orçamento URP!)
            CreateBox("Vest_Luminaria_1A",  vestWalls.transform, new Vector3(-15.75f, 3.14f, -9.85f),  new Vector3(1.6f, 0.04f, 0.55f), m.SkylightGlass, false);
            CreateBox("Vest_Luminaria_1B",  vestWalls.transform, new Vector3(-22.60f, 3.14f, -11.80f), new Vector3(2.0f, 0.04f, 0.55f), m.SkylightGlass, false);
            CreateBox("Vest_Luminaria_1C",  vestWalls.transform, new Vector3(-22.60f, 3.14f, -7.45f),  new Vector3(2.0f, 0.04f, 0.55f), m.SkylightGlass, false);
            CreateBox("Vest_Luminaria_WC",  vestWalls.transform, new Vector3(-20.35f, 3.14f, -16.80f), new Vector3(3.2f, 0.04f, 0.55f), m.SkylightGlass, false);

            var l1Go = new GameObject("Luz_Interna_Recepcao_1A");
            l1Go.transform.SetParent(vestWalls.transform);
            l1Go.transform.position = new Vector3(-15.75f, 2.85f, -9.85f);
            var l1 = l1Go.AddComponent<Light>();
            l1.type = LightType.Point; l1.color = new Color(0.97f, 0.98f, 1.0f); l1.intensity = 9.0f; l1.range = 12.0f; l1.shadows = LightShadows.None;

            var l2Go = new GameObject("Luz_Interna_Vestiario_1B_1C");
            l2Go.transform.SetParent(vestWalls.transform);
            l2Go.transform.position = new Vector3(-22.40f, 2.85f, -12.60f);
            var l2 = l2Go.AddComponent<Light>();
            l2.type = LightType.Point; l2.color = new Color(0.96f, 0.98f, 1.0f); l2.intensity = 11.5f; l2.range = 15.5f; l2.shadows = LightShadows.None;

            // Divisórias internas SÓLIDAS (Vestiário & Banheiros 100% privativos — ZERO vidro aberto para o vestiário!)
            // 1) Parede Norte da Recepção (Z=-14.2, X: -18.0..-13.5) + parede separando Banheiros/Chuveiros (Z=-14.2, X: -27.2..-18.0 com portal em X -21.2..-18.8!)
            CreateBox("Parede_Recepcao_Norte_1A", vestWalls.transform, new Vector3(-15.75f, 1.6f, -14.20f), new Vector3(4.55f, 3.2f, 0.16f), m.OfficeWall, true);
            CreateBox("Parede_WC_Sul_Oeste",      vestWalls.transform, new Vector3(-24.20f, 1.6f, -14.20f), new Vector3(6.00f, 3.2f, 0.16f), m.OfficeWall, true);
            CreateBox("Parede_WC_Sul_Leste",      vestWalls.transform, new Vector3(-18.40f, 1.6f, -14.20f), new Vector3(0.80f, 3.2f, 0.16f), m.OfficeWall, true);
            CreateBox("Verga_Portal_WC",          vestWalls.transform, new Vector3(-20.00f, 2.95f, -14.20f), new Vector3(2.45f, 0.50f, 0.16f), m.OfficeWall, false);

            // 2) Parede Leste-Oeste em Z=-9.4 separando Vestiário Fechado (1B) do Hall de Saída / Estação de EPIs (1C), com portal em X -23.8..-21.2!
            CreateBox("Parede_Vest_1B_1C_Oeste", vestWalls.transform, new Vector3(-25.50f, 1.6f, -9.40f), new Vector3(3.40f, 3.2f, 0.16f), m.OfficeWall, true);
            CreateBox("Parede_Vest_1B_1C_Leste", vestWalls.transform, new Vector3(-19.60f, 1.6f, -9.40f), new Vector3(3.20f, 3.2f, 0.16f), m.OfficeWall, true);
            CreateBox("Verga_Portal_1B_1C",      vestWalls.transform, new Vector3(-22.50f, 2.95f, -9.40f), new Vector3(2.65f, 0.50f, 0.16f), m.OfficeWall, false);

            // 3) Parede Norte-Sul em X=-18.0 separando Recepção 1A (Leste) do Vestiário 1B & Hall EPIs 1C (Oeste), com portal em Z -13.2..-10.6!
            CreateBox("Parede_1A_1B_Norte", vestWalls.transform, new Vector3(-18.00f, 1.6f, -13.70f), new Vector3(0.16f, 3.2f, 1.05f), m.OfficeWall, true);
            CreateBox("Parede_1A_1C_Sul",   vestWalls.transform, new Vector3(-18.00f, 1.6f,  -8.05f), new Vector3(0.16f, 3.2f, 5.15f), m.OfficeWall, true);
            CreateBox("Verga_Portal_1A_1B", vestWalls.transform, new Vector3(-18.00f, 2.95f, -11.90f), new Vector3(0.16f, 0.50f, 2.65f), m.OfficeWall, false);

            // Divisória Leste da Recepção SST (X=-13.5) dividida em Norte + Sul deixando vão aberto de 2,80 m (Z=-11.4..-8.6) p/ o Túnel Coberto do Centro SENAI!
            BuildGlassPartition(vestWalls.transform, "Div_Recepcao_Leste_N",  new Vector3(-13.50f, 0f, -12.80f), 2.80f, 90f, m);
            BuildGlassPartition(vestWalls.transform, "Div_Recepcao_Leste_S",  new Vector3(-13.50f, 0f,  -7.05f), 3.10f, 90f, m);
            CreateBox("Verga_Portal_Tunel_SST", vestWalls.transform, new Vector3(-13.50f, 2.98f, -10.00f), new Vector3(0.16f, 0.44f, 2.85f), m.OfficeWall, false);
            BuildGlassPartition(vestWalls.transform, "Div_Recepcao_Sul",      new Vector3(-15.75f, 0f, -5.50f), 4.5f,  0f, m);
            BuildGlassPartition(vestWalls.transform, "Div_EpiHall_Sul_Oeste", new Vector3(-24.45f, 0f, -5.50f), 5.5f,  0f, m);
            CreateBox("Div_EpiHall_Sul_Leste", vestWalls.transform, new Vector3(-18.35f, 1.6f, -5.50f), new Vector3(0.72f, 3.2f, 0.16f), m.OfficeWall, true);
            // (Antiga Div_Qual_Almox em X=5.80 substituída pela parede panorâmica de vidro Oeste do Centro de Treinamento SENAI em X=6.00!)

            // Porta Automática Biométrica NR-06 na saída da Estação de EPIs (X = -20.2, Z = -5.5):
            // Trava em VERMELHO sem EPI NR-06; após retirar EPIs no Dispenser, abre e FECHA automaticamente por sensor de presença!
            GameObject gateB1 = IndustrialComplexBuilder.BuildAutomaticSensorDoor(
                vestWalls.transform, "Portao_Bloco1_EPI", new Vector3(-20.2f, 0f, -5.5f), 0f, 2.95f, pal, requireBasicEpi: true, runner: runner);

            return gateB1;
        }

        private static void BuildLayeredWall(Transform parent, string name, Vector3 pos, float length, float rotY, ArchMaterials m)
        {
            var w = new GameObject(name);
            w.transform.SetParent(parent, false);
            w.transform.localPosition = pos;
            w.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            // Muro base concreto 2.4m (com colisor)
            CreateBox("Base_Concreto", w.transform, new Vector3(0f, 1.2f, 0f), new Vector3(length, 2.4f, 0.42f), m.WallConcrete, true);
            // Fechamento metálico trapezoidal superior até 9.3m
            CreateBox("Painel_Metalico", w.transform, new Vector3(0f, 5.85f, 0f), new Vector3(length, 6.9f, 0.34f), m.WallCorrugated, true);
            // Rodapé / faixa de proteção amarela discreta
            CreateBox("Faixa_Seguranca", w.transform, new Vector3(0f, 1.05f, 0.22f), new Vector3(length, 0.12f, 0.02f), m.SafetyYellow, false);
            CreateBox("Faixa_Seguranca_Verso", w.transform, new Vector3(0f, 1.05f, -0.22f), new Vector3(length, 0.12f, 0.02f), m.SafetyYellow, false);
        }

        private static void BuildSteelColumn(Transform parent, Vector3 pos, ArchMaterials m)
        {
            var col = new GameObject($"Pilar_Aco_{pos.x}_{pos.z}");
            col.transform.SetParent(parent, false);
            col.transform.localPosition = pos;
            CreateBox("HBeam", col.transform, new Vector3(0f, 4.6f, 0f), new Vector3(0.42f, 9.2f, 0.42f), m.SteelColumn, true);
            CreateBox("Protetor_Base", col.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.54f, 1.1f, 0.54f), m.SafetyYellow, false);
        }

        private static void BuildGlassPartition(Transform parent, string name, Vector3 pos, float length, float rotY, ArchMaterials m)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            CreateBox("Base_Painel", g.transform, new Vector3(0f, 0.55f, 0f), new Vector3(length, 1.1f, 0.14f), m.OfficeWall, true);
            CreateBox("Vidro_Industrial", g.transform, new Vector3(0f, 1.95f, 0f), new Vector3(length, 1.7f, 0.05f), m.OfficeGlass, true);
            CreateBox("Perfil_Sup", g.transform, new Vector3(0f, 2.85f, 0f), new Vector3(length, 0.12f, 0.16f), m.SteelColumn, false);
        }

        private static void BuildFloorMarkings(Transform parent, ArchMaterials m, float hall1MaxX)
        {
            var grp = new GameObject("Sinalizacao_Piso_5S");
            grp.transform.SetParent(parent);

            // Corredores principais Leste-Oeste do Galpão 1 estendidos até a Passagem de Integração com o Galpão 2!
            float laneStart = -29.0f;
            float laneLen = Mathf.Max(58f, hall1MaxX - laneStart + 0.5f);
            float laneMid = (laneStart + hall1MaxX + 0.5f) * 0.5f;
            CreateBox("Faixa_Norte_A", grp.transform, new Vector3(laneMid, 0.015f, -4.5f), new Vector3(laneLen, 0.01f, 0.14f), m.SafetyYellow, false);
            CreateBox("Faixa_Norte_B", grp.transform, new Vector3(laneMid, 0.015f, -2.0f), new Vector3(laneLen, 0.01f, 0.14f), m.SafetyYellow, false);
            CreateBox("Faixa_Sul_A",   grp.transform, new Vector3(laneMid, 0.015f, 10.5f), new Vector3(laneLen, 0.01f, 0.14f), m.SafetyYellow, false);
            CreateBox("Faixa_Sul_B",   grp.transform, new Vector3(laneMid, 0.015f, 13.0f), new Vector3(laneLen, 0.01f, 0.14f), m.SafetyYellow, false);

            // Perímetro discreto dos setores do Galpão 1 (Setor 1 SST/Vestiário, Centro SENAI colado à Segurança e Sala Qualidade B2!)
            BuildFloorFrame(grp.transform, "Borda_S1_Vestiario",    new Vector3(-20.35f, 0.015f, -12.45f), 13.4f, 13.5f, m.SafetyCyan);
            BuildFloorFrame(grp.transform, "Borda_S2_Qualidade",    new Vector3(  8.80f, 0.015f,  -9.00f), 12.2f,  6.4f, m.SafetyViolet);
        }

        private static void BuildFloorFrame(Transform parent, string name, Vector3 center, float w, float d, Material mat)
        {
            var f = new GameObject(name);
            f.transform.SetParent(parent, false);
            f.transform.localPosition = center;
            float t = 0.12f;
            CreateBox("N", f.transform, new Vector3(0f, 0f, -d * 0.5f), new Vector3(w, 0.01f, t), mat, false);
            CreateBox("S", f.transform, new Vector3(0f, 0f,  d * 0.5f), new Vector3(w, 0.01f, t), mat, false);
            CreateBox("W", f.transform, new Vector3(-w * 0.5f, 0f, 0f), new Vector3(t, 0.01f, d), mat, false);
            CreateBox("E", f.transform, new Vector3( w * 0.5f, 0f, 0f), new Vector3(t, 0.01f, d), mat, false);
        }

        // =========================================================================
        // 4. LINHAS DE PRODUÇÃO INDUSTRIAIS DETALHADAS + OPERADORES ANIMADOS
        // =========================================================================

        private static Transform[] BuildProductionLines(Transform root, SimulationRunner runner, ArchMaterials m,
            IndustrialFactoryDetailsBuilder.DetailPalette pal, GameObject okPrefab, GameObject nokPrefab, RuntimeAnimatorController acIdle)
        {
            var linesParent = new GameObject("Linhas_Producao_PhysX");
            linesParent.transform.SetParent(root);

            (string id, float x, float z, float yaw, string opName)[] lineDefs =
            {
                ("Linha_A", -14.5f, 3.8f, 90f, "Operador_LinhaA_Marcia"),
                ("Linha_B",   0.5f, 3.8f, 90f, "Operador_LinhaB_Tiago"),
                ("Linha_C",  15.5f, 3.8f, 90f, "Operador_LinhaC_Lucas")
            };
            var anchors = new Transform[lineDefs.Length];
            int idx = 0;

            foreach (var (lid, lx, lzPos, lyaw, opName) in lineDefs)
            {
                var lineGo = new GameObject(lid);
                lineGo.transform.SetParent(linesParent.transform);
                lineGo.transform.position = new Vector3(lx, 0f, lzPos);
                lineGo.transform.rotation = Quaternion.Euler(0f, lyaw, 0f);
                anchors[idx++] = lineGo.transform;

                // Moldura de piso da célula produtiva
                BuildFloorFrame(lineGo.transform, "Celula_Piso", new Vector3(0f, 0.008f, 0f), 6.2f, 10.6f, m.SafetyYellow);

                // Chassi metálico da esteira (longarinas, guias laterais inox, pés com sapatas, roletes + túneis de entrada/saída!)
                CreateBox("Longarina_Esq", lineGo.transform, new Vector3(-0.74f, 0.90f, 0f), new Vector3(0.10f, 0.22f, 8.8f), m.ConveyorFrame, false);
                CreateBox("Longarina_Dir", lineGo.transform, new Vector3( 0.74f, 0.90f, 0f), new Vector3(0.10f, 0.22f, 8.8f), m.ConveyorFrame, false);
                CreateBox("Guia_Inox_Esq", lineGo.transform, new Vector3(-0.68f, 1.07f, 0f), new Vector3(0.03f, 0.09f, 8.6f), m.SteelColumn, false);
                CreateBox("Guia_Inox_Dir", lineGo.transform, new Vector3( 0.68f, 1.07f, 0f), new Vector3(0.03f, 0.09f, 8.6f), m.SteelColumn, false);

                // Estação Alimentadora / Túnel de Entrada fechado (Z = -4.40) + Motorredutor acoplado (zero ponta solta no ar!)
                CreateBox("Entrada_Col_Esq",  lineGo.transform, new Vector3(-0.78f, 0.85f, -4.42f), new Vector3(0.14f, 1.70f, 0.56f), m.ConveyorFrame, true);
                CreateBox("Entrada_Col_Dir",  lineGo.transform, new Vector3( 0.78f, 0.85f, -4.42f), new Vector3(0.14f, 1.70f, 0.56f), m.ConveyorFrame, true);
                CreateBox("Entrada_Cabecote", lineGo.transform, new Vector3( 0.00f, 1.62f, -4.42f), new Vector3(1.72f, 0.34f, 0.62f), m.SafetyBlue, false);
                CreateBox("Entrada_Motor",    lineGo.transform, new Vector3(-0.98f, 0.72f, -4.15f), new Vector3(0.32f, 0.30f, 0.44f), m.SteelColumn, false);
                CreateBox("Entrada_Rolo",     lineGo.transform, new Vector3( 0.00f, 0.92f, -4.35f), new Vector3(1.40f, 0.16f, 0.22f), m.SteelColumn, false);

                // Estação de Acúmulo / Transbordo de Saída conectada ao Palete de Saída (Z = +4.42)
                CreateBox("Saida_Mesa_Roletes", lineGo.transform, new Vector3(0f, 0.88f, 4.46f), new Vector3(1.48f, 0.14f, 0.58f), m.ConveyorFrame, true);
                CreateBox("Saida_Batente",      lineGo.transform, new Vector3(0f, 1.03f, 4.72f), new Vector3(1.44f, 0.16f, 0.06f), m.SafetyYellow, false);
                CreateBox("Saida_Pe_Esq",       lineGo.transform, new Vector3(-0.68f, 0.42f, 4.60f), new Vector3(0.08f, 0.84f, 0.08f), m.SteelColumn, false);
                CreateBox("Saida_Pe_Dir",       lineGo.transform, new Vector3( 0.68f, 0.42f, 4.60f), new Vector3(0.08f, 0.84f, 0.08f), m.SteelColumn, false);

                for (float lz = -4.0f; lz <= 4.0f; lz += 2.0f)
                {
                    CreateBox($"Pe_Esq_{lz}", lineGo.transform, new Vector3(-0.70f, 0.44f, lz), new Vector3(0.08f, 0.88f, 0.08f), m.SteelColumn, false);
                    CreateBox($"Pe_Dir_{lz}", lineGo.transform, new Vector3( 0.70f, 0.44f, lz), new Vector3(0.08f, 0.88f, 0.08f), m.SteelColumn, false);
                    CreateBox($"Travessa_{lz}", lineGo.transform, new Vector3(0f, 0.26f, lz), new Vector3(1.42f, 0.06f, 0.06f), m.SteelColumn, false);
                }

                // Correia com Rigidbody + ConveyorBeltPhysX + fluxo contínuo de peças pré-populadas!
                var beltGo = CreateBox("Correia_PhysX", lineGo.transform, new Vector3(0f, 0.92f, 0f), new Vector3(1.36f, 0.12f, 8.6f), m.ConveyorBelt);
                var rb = beltGo.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                var conv = beltGo.AddComponent<ConveyorBeltPhysX>();
                conv.lineId = lid;
                conv.runner = runner;
                conv.beltRenderer = beltGo.GetComponent<Renderer>();
                conv.okPartPrefab = okPrefab;
                conv.nokPartPrefab = nokPrefab;

                var sp = new GameObject("SpawnPoint");
                sp.transform.SetParent(lineGo.transform, false);
                sp.transform.localPosition = new Vector3(0f, 1.25f, -3.7f);
                conv.spawnPoint = sp.transform;

                // Item #6: Gabinete Elétrico/CLP Industrial ALTO (Controller_1.prefab) em todas as 3 linhas (ZERO pedestal pequeno Controller_2/3!)
                var realCtrl = IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", $"Painel_CLP_Real_{lid}",
                    lineGo.transform, new Vector3(1.55f, 0f, -3.15f), 0f, 1.25f, true);
                if (realCtrl == null)
                {
                    CreateBox("Gabinete_CLP", lineGo.transform, new Vector3(1.55f, 0.95f, -3.2f), new Vector3(0.65f, 1.75f, 0.45f), m.ControlPanel, true);
                    CreateBox("Pedestal_CLP", lineGo.transform, new Vector3(1.55f, 0.06f, -3.2f), new Vector3(0.72f, 0.12f, 0.52f), m.SafetyYellow, false);
                }

                // Bancada de Trabalho Real (Na Linha C vai para o lado esquerdo -X deixando o lado direito 100% livre para o Robô 6-Eixos!)
                Vector3 benchPos = lid == "Linha_C" ? new Vector3(-2.05f, 0f, 2.2f) : new Vector3(2.05f, 0f, 1.2f);
                Quaternion benchRot = lid == "Linha_C" ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.Euler(0f, -90f, 0f);
                SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Apoio", lineGo.transform, benchPos, benchRot, Vector3.one);

                // Flow-Rack Buffer com 6 Caixas KLT centralizadas exatamente nos decks da BoltlessShelvingUnit!
                var flowShelf = SpawnPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", "FlowRack_Buffer", lineGo.transform,
                    new Vector3(-1.85f, 0f, -3.4f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
                var slots = new GameObject[6];
                for (int b = 0; b < 6; b++)
                {
                    int shelfLevel = b / 2; // 0, 1, 2 -> decks 0.503, 0.923, 1.343
                    float sy = shelfLevel == 0 ? 0.503f : (shelfLevel == 1 ? 0.923f : 1.343f);
                    float sx = (b % 2 == 0) ? 0.25f : 0.65f;
                    Transform slotParent = flowShelf != null ? flowShelf.transform : lineGo.transform;
                    Vector3 bPos = flowShelf != null ? new Vector3(sx, sy, -0.22f) : new Vector3(-1.85f, 0.42f + shelfLevel * 0.44f, -3.7f + (b % 2) * 0.55f);
                    var tote = SpawnPrefab($"{WpPref}/StackingTote.prefab", $"BufTote_{b}", slotParent, bPos, Quaternion.identity, Vector3.one * 0.72f);
                    slots[b] = tote != null ? tote : CreateBox($"BufBox_{b}", slotParent, bPos, new Vector3(0.32f, 0.24f, 0.32f), m.SafetyBlue, false);
                }
                conv.inputBufferVisualSlots = slots;

                // Palete real na saída da esteira com empilhamento progressivo de até 6 caixas (começa com 2 visíveis!)
                SpawnPrefab($"{WpPref}/EuroPallet.prefab", "Palete_Saida", lineGo.transform,
                    new Vector3(0f, 0f, 5.25f), Quaternion.identity, Vector3.one);
                var outSlots = new GameObject[6];
                for (int ob = 0; ob < 6; ob++)
                {
                    int col = ob % 2;
                    int row = (ob / 2) % 3;
                    Vector3 opPos = new Vector3((col == 0 ? -0.24f : 0.24f), 0.145f + (row / 2) * 0.32f, 5.08f + (row % 2) * 0.36f);
                    var boxOut = SpawnPrefab($"{WpPref}/AssembledCardboardBox.prefab", $"Saida_Box_{ob}", lineGo.transform, opPos, Quaternion.identity, Vector3.one * 0.72f);
                    if (boxOut == null) boxOut = CreateBox($"Saida_Box_{ob}", lineGo.transform, opPos, new Vector3(0.36f, 0.30f, 0.36f), m.DeskWood, false);
                    boxOut.SetActive(ob < 2);
                    outSlots[ob] = boxOut;
                }
                conv.outputPalletVisualSlots = outSlots;

                // Torre Andon Industrial de 3 cores com lentes HDR emissivas (zero Point Light extra -> respeita limite URP <= 8 luzes/objeto!)
                CreateBox("Torre_Andon_Poste", lineGo.transform, new Vector3(1.55f, 2.35f, -3.2f), new Vector3(0.08f, 1.25f, 0.08f), m.SteelColumn, false);
                var lVerde    = CreateBox("Lente_Verde",    lineGo.transform, new Vector3(1.55f, 2.75f, -3.2f), new Vector3(0.18f, 0.16f, 0.18f), m.SafetyGreen, false);
                var lAmarela  = CreateBox("Lente_Amarela",  lineGo.transform, new Vector3(1.55f, 2.95f, -3.2f), new Vector3(0.18f, 0.16f, 0.18f), m.SafetyYellow, false);
                var lVermelha = CreateBox("Lente_Vermelha", lineGo.transform, new Vector3(1.55f, 3.15f, -3.2f), new Vector3(0.18f, 0.16f, 0.18f), m.SafetyRed, false);
                conv.andonGreenLens = lVerde.GetComponent<Renderer>();
                conv.andonAmberLens = lAmarela.GetComponent<Renderer>();
                conv.andonRedLens   = lVermelha.GetComponent<Renderer>();

                // Operador de Linha Real com Uniforme Branco de Fábrica trabalhando na estação (na Linha B coloca 2 operadores frente a frente!)
                SpawnStyledWorker(opName, lineGo.transform, new Vector3(-1.45f, 0f, 0.8f), Quaternion.Euler(0f, 88f, 0f),
                    new Color(0.92f, 0.95f, 0.98f), new Color(0.95f, 0.80f, 0.12f), acIdle, false, true);
                if (lid == "Linha_B")
                {
                    SpawnStyledWorker("Operadora_LinhaB_Camila", lineGo.transform, new Vector3(1.45f, 0f, -0.8f), Quaternion.Euler(0f, -92f, 0f),
                        new Color(0.92f, 0.95f, 0.98f), new Color(0.95f, 0.80f, 0.12f), acIdle, false, true, true);
                }

                // Monitor IHM 4K Vivo da Linha (Canvas World-Space nítido: OP, OEE, Ciclo, Buffer e OK/NOK!)
                IndustrialFactoryDetailsBuilder.BuildCanvasIhmMonitor(lineGo.transform, $"IHM_4K_{lid}", new Vector3(1.55f, 1.62f, -3.52f), 0f, 1.32f, 0.80f, runner, lid, pal);

                // Calha Desviadora Inox + Coletor Aberto de Rejeito NOK Poka-Yoke (substitui bloco vermelho sólido!)
                var rej = new GameObject("Calha_Rejeito_PokaYoke");
                rej.transform.SetParent(lineGo.transform, false);
                rej.transform.localPosition = new Vector3(1.32f, 0f, -1.65f);
                var chute = CreateBox("Calha_Inox", rej.transform, new Vector3(-0.34f, 0.72f, 0f), new Vector3(0.62f, 0.04f, 0.52f), m.SteelColumn, false);
                chute.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
                CreateBox("Coletor_Fundo", rej.transform, new Vector3(0.08f, 0.05f, 0f), new Vector3(0.62f, 0.06f, 0.78f), m.SafetyRed, true);
                CreateBox("Coletor_Esq",   rej.transform, new Vector3(-0.21f, 0.30f, 0f), new Vector3(0.05f, 0.48f, 0.78f), m.SafetyRed, false);
                CreateBox("Coletor_Dir",   rej.transform, new Vector3( 0.37f, 0.30f, 0f), new Vector3(0.05f, 0.48f, 0.78f), m.SafetyRed, false);
                CreateBox("Coletor_Frt",   rej.transform, new Vector3(0.08f, 0.30f, -0.37f), new Vector3(0.62f, 0.48f, 0.05f), m.SafetyRed, false);
                CreateBox("Coletor_Trs",   rej.transform, new Vector3(0.08f, 0.30f,  0.37f), new Vector3(0.62f, 0.48f, 0.05f), m.SafetyRed, false);
                IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(rej.transform, "Placa_Rejeito_NOK",
                    new Vector3(0.08f, 0.34f, -0.42f), 0f, "REJEITO NOK\nPOKA-YOKE", new Color(0.76f, 0.14f, 0.14f), 0.56f, 0.24f, false, pal);
            }

            // Buffers FIFO intermediários conectando fisicamente as 3 Fases: Linha A -> Buffer FIFO 1 -> Linha B -> Buffer FIFO 2 -> Linha C!
            float[] fifoXs = { -7.0f, 8.0f };
            for (int f = 0; f < fifoXs.Length; f++)
            {
                var fifo = new GameObject($"Buffer_FIFO_{f + 1}");
                fifo.transform.SetParent(linesParent.transform, false);
                fifo.transform.localPosition = new Vector3(fifoXs[f], 0f, 3.8f);
                BuildFloorFrame(fifo.transform, "Borda_FIFO", Vector3.zero, 2.6f, 4.2f, m.SafetyCyan);
                CreateBox("Mesa_Transicao_FIFO", fifo.transform, new Vector3(0f, 0.88f, 0f), new Vector3(2.2f, 0.12f, 1.35f), m.ConveyorFrame, true);
                CreateBox("Pe_FIFO_W", fifo.transform, new Vector3(-0.95f, 0.42f, 0f), new Vector3(0.08f, 0.84f, 1.25f), m.SteelColumn, false);
                CreateBox("Pe_FIFO_E", fifo.transform, new Vector3( 0.95f, 0.42f, 0f), new Vector3(0.08f, 0.84f, 1.25f), m.SteelColumn, false);
                SpawnPrefab($"{WpPref}/StackingTote.prefab", $"FIFO_Tote_{f + 1}_A", fifo.transform, new Vector3(-0.45f, 0.95f, -0.22f), Quaternion.identity, Vector3.one * 0.78f);
                SpawnPrefab($"{WpPref}/StackingTote.prefab", $"FIFO_Tote_{f + 1}_B", fifo.transform, new Vector3( 0.45f, 0.95f,  0.22f), Quaternion.identity, Vector3.one * 0.78f);
                var rack = SpawnPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", $"Rack_FIFO_{f + 1}", fifo.transform, new Vector3(0f, 0f, -1.55f), Quaternion.identity, Vector3.one);
                if (rack != null)
                {
                    SpawnPrefab($"{WpPref}/StackingTote.prefab", $"Rack_Tote_{f}_1", rack.transform, new Vector3(0.26f, 0.503f, -0.22f), Quaternion.identity, Vector3.one * 0.72f);
                    SpawnPrefab($"{WpPref}/StackingTote.prefab", $"Rack_Tote_{f}_2", rack.transform, new Vector3(0.64f, 0.923f, -0.22f), Quaternion.identity, Vector3.one * 0.72f);
                }
                IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(fifo.transform, $"Placa_FIFO_{f + 1}",
                    new Vector3(0f, 2.35f, 0f), 0f, $"BUFFER FIFO {f + 1}\nFLUXO PUXADO PV-400",
                    new Color(0.08f, 0.44f, 0.58f), 1.75f, 0.44f, false, pal);
            }
            return anchors;
        }

        // =========================================================================
        // 5. ALMOXARIFADO, DOCAS, QUALIDADE, OFICINA LOTO & VEÍCULOS REAIS
        // =========================================================================

        private static void PopulateWarehouseSectors(Transform root, SimulationRunner runner, ArchMaterials m,
            IndustrialFactoryDetailsBuilder.DetailPalette pal, RuntimeAnimatorController acIdle, RuntimeAnimatorController acWalk, float hall1MaxX)
        {
            var props = new GameObject("Setores_Produtivos_Galpao1");
            props.transform.SetParent(root);

            // 1. SALA DE QUALIDADE B2 (Norte-Centro-Leste do Galpão 1: X +3.5..+14.8, Z -12.0..-6.0, ao lado do Centro SENAI e CCO!)
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Qualidade_01", props.transform,
                new Vector3(5.6f, 0f, -9.6f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Qualidade_02", props.transform,
                new Vector3(9.8f, 0f, -9.6f), Quaternion.identity, Vector3.one);
            var estAmostra = SpawnPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", "Estante_Amostras_B2", props.transform,
                new Vector3(3.4f, 0f, -10.8f), Quaternion.identity, Vector3.one);
            if (estAmostra != null)
            {
                SpawnPrefab($"{WpPref}/StackingTote.prefab", "Amostra_Padrao_1", estAmostra.transform, new Vector3(0.26f, 0.503f, -0.22f), Quaternion.identity, Vector3.one * 0.72f);
                SpawnPrefab($"{WpPref}/StackingTote.prefab", "Amostra_Padrao_2", estAmostra.transform, new Vector3(0.64f, 0.503f, -0.22f), Quaternion.identity, Vector3.one * 0.72f);
                SpawnPrefab($"{WpPref}/StackingTote.prefab", "Amostra_Padrao_3", estAmostra.transform, new Vector3(0.45f, 0.923f, -0.22f), Quaternion.identity, Vector3.one * 0.72f);
            }
            SpawnPrefab($"{UwBgPref}/PlasticBox_A.prefab", "Caixa_Quarentena_A", props.transform,
                new Vector3(5.6f, 0.88f, -9.6f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{UwBgPref}/PlasticBox_B.prefab", "Caixa_Quarentena_B", props.transform,
                new Vector3(9.8f, 0.88f, -9.6f), Quaternion.identity, Vector3.one);

            SpawnStyledWorker("Inspetora_Qualidade_Bia", props.transform, new Vector3(7.7f, 0f, -10.6f),
                Quaternion.Euler(0f, 180f, 0f), new Color(0.92f, 0.94f, 0.98f), new Color(0.96f, 0.96f, 0.98f), acIdle, false, true, true);

            // 2. FAIXA SUL (Oeste -> Leste): OFICINA MECÂNICA & FERRAMENTARIA (X: -26 .. -12, Z: +14.0 .. +20.4)
            // (Nota: Subestação 380V LOTO e Compressores NR-13 agora ocupam X: -36.5 .. -27.5 em área isolada!)
            var swZone = new GameObject("Oficina_Ferramentaria_SW_G1");
            swZone.transform.SetParent(props.transform, false);
            BuildFloorFrame(swZone.transform, "Borda_Oficina_SW", new Vector3(-19.5f, 0.015f, 17.2f), 13.0f, 6.2f, m.SafetyOrange);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(swZone.transform, "Placa_Oficina_SW",
                new Vector3(-19.5f, 4.9f, 17.0f), 0f, "OFICINA MECÂNICA & FERRAMENTARIA",
                new Color(0.76f, 0.28f, 0.08f), 4.6f, 0.68f, true, pal);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Line_02.prefab", "Estacao_Usinagem_Ferramentaria",
                swZone.transform, new Vector3(-23.2f, 0f, 17.6f), 0f, 3.6f, true);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Line_03.prefab", "Bancada_Testes_Pneumaticos",
                swZone.transform, new Vector3(-18.8f, 0f, 17.6f), 0f, 3.4f, true);
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Ferramentaria_01", swZone.transform, new Vector3(-15.0f, 0f, 18.6f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{WpPref}/StackingTote.prefab", "Kit_Ferramentas_SW", swZone.transform, new Vector3(-15.0f, 0.88f, 18.6f), Quaternion.identity, Vector3.one * 0.82f);
            for (int r = 0; r < 2; r++)
            {
                var sh = SpawnPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", $"Estante_Sobressalentes_SW_{r + 1}", swZone.transform,
                    new Vector3(-16.4f + r * 1.15f, 0f, 15.2f), Quaternion.identity, Vector3.one);
                if (sh != null)
                {
                    SpawnPrefab($"{WpPref}/StackingTote.prefab", $"Tote_SW_{r}_A", sh.transform, new Vector3(0.25f, 0.503f, -0.22f), Quaternion.identity, Vector3.one * 0.72f);
                    SpawnPrefab($"{WpPref}/StackingTote.prefab", $"Tote_SW_{r}_B", sh.transform, new Vector3(0.65f, 0.503f, -0.22f), Quaternion.identity, Vector3.one * 0.72f);
                    SpawnPrefab($"{UwBgPref}/PlasticBox_B.prefab", $"Box_SW_{r}_C", sh.transform, new Vector3(0.45f, 0.923f, -0.22f), Quaternion.identity, Vector3.one * 0.74f);
                }
            }
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Wagon.prefab", "Carrinho_Manut_Pesada_SW",
                swZone.transform, new Vector3(-13.8f, 0f, 15.6f), -90f, 2.2f, true);
            SpawnStyledWorker("Mecanico_Manutencao_Ricardo", swZone.transform, new Vector3(-15.0f, 0f, 17.2f),
                Quaternion.Euler(0f, 10f, 0f), new Color(0.32f, 0.38f, 0.48f), new Color(0.88f, 0.18f, 0.14f), acIdle, false, false, false);

            // 3. FAIXA SUL (Centro): ÁREA DDS & GESTÃO À VISTA KAIZEN (X: -11.5 .. +1.5, Z: +14.0 .. +20.4)
            var ddsZone = new GameObject("Area_DDS_Kaizen_GestaoVista_G1");
            ddsZone.transform.SetParent(props.transform, false);
            BuildFloorFrame(ddsZone.transform, "Borda_Area_DDS", new Vector3(-5.0f, 0.015f, 17.2f), 12.2f, 6.2f, m.SafetyCyan);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(ddsZone.transform, "Placa_Area_DDS",
                new Vector3(-5.0f, 4.9f, 17.0f), 0f, "ÁREA DDS · GESTÃO À VISTA KAIZEN & 5S",
                new Color(0.08f, 0.46f, 0.68f), 4.6f, 0.68f, true, pal);
            CreateBox("Suporte_DDS_Esq", ddsZone.transform, new Vector3(-6.6f, 0.95f, 19.3f), new Vector3(0.10f, 1.90f, 0.10f), m.SteelColumn, true);
            CreateBox("Suporte_DDS_Dir", ddsZone.transform, new Vector3(-3.4f, 0.95f, 19.3f), new Vector3(0.10f, 1.90f, 0.10f), m.SteelColumn, true);
            IndustrialFactoryDetailsBuilder.BuildCanvasIhmMonitor(ddsZone.transform, "Painel_DDS_GestaoVista_4K",
                new Vector3(-5.0f, 1.72f, 19.22f), 0f, 3.15f, 1.32f, runner, "SCADA_GLOBAL", pal);
            for (int b = 0; b < 3; b++)
            {
                float bx = -8.6f + b * 3.6f;
                CreateBox($"Banco_DDS_Ass_{b}", ddsZone.transform, new Vector3(bx, 0.44f, 15.8f), new Vector3(2.4f, 0.08f, 0.46f), m.DeskWood, true);
                CreateBox($"Banco_DDS_PeA_{b}", ddsZone.transform, new Vector3(bx - 0.95f, 0.21f, 15.8f), new Vector3(0.10f, 0.42f, 0.40f), m.SteelColumn, false);
                CreateBox($"Banco_DDS_PeB_{b}", ddsZone.transform, new Vector3(bx + 0.95f, 0.21f, 15.8f), new Vector3(0.10f, 0.42f, 0.40f), m.SteelColumn, false);
            }
            SpawnStyledWorker("Operador_DDS_Joao", ddsZone.transform, new Vector3(-9.0f, 0f, 17.5f),
                Quaternion.Euler(0f, 55f, 0f), new Color(0.24f, 0.48f, 0.78f), new Color(0.95f, 0.78f, 0.10f), acIdle, false, true, false);
            SpawnStyledWorker("Operadora_DDS_Larissa", ddsZone.transform, new Vector3(-1.2f, 0f, 17.6f),
                Quaternion.Euler(0f, -55f, 0f), new Color(0.24f, 0.48f, 0.78f), new Color(0.95f, 0.78f, 0.10f), acIdle, false, true, true);

            // Célula de Retrabalho & Dinâmica Takt (Kit Massinha) — Sul-Centro-Leste (X: +3.0 .. +17.0, Z: +14.0 .. +20.4)
            var subZone = new GameObject("Celula_Submontagem_Retrabalho_G1");
            subZone.transform.SetParent(props.transform, false);
            BuildFloorFrame(subZone.transform, "Borda_Submontagem", new Vector3(10.0f, 0.015f, 17.2f), 13.0f, 6.2f, m.SafetyGreen);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(subZone.transform, "Placa_Submontagem_Takt",
                new Vector3(10.0f, 4.9f, 17.0f), 0f, "RETRABALHO, KIT MASSINHA & TAKT",
                new Color(0.08f, 0.54f, 0.34f), 4.6f, 0.68f, true, pal);
            float[] benchXs = { 5.2f, 9.4f, 13.6f };
            for (int i = 0; i < benchXs.Length; i++)
            {
                SpawnPrefab($"{WpPref}/PackingTable.prefab", $"Bancada_Submontagem_{i + 1}", subZone.transform,
                    new Vector3(benchXs[i], 0f, 17.4f), Quaternion.identity, Vector3.one);
                SpawnPrefab($"{WpPref}/StackingTote.prefab", $"Kit_Submont_{i + 1}", subZone.transform,
                    new Vector3(benchXs[i] - 0.32f, 0.88f, 17.4f), Quaternion.identity, Vector3.one * 0.76f);
                SpawnPrefab($"{UwBgPref}/PlasticBox_A.prefab", $"Peca_Submont_{i + 1}", subZone.transform,
                    new Vector3(benchXs[i] + 0.36f, 0.88f, 17.4f), Quaternion.identity, Vector3.one * 0.76f);
            }
            SpawnPrefab($"{UwBgPref}/Trolley.prefab", "Carrinho_Submont_1", subZone.transform, new Vector3(15.8f, 0f, 16.5f), Quaternion.Euler(0f, -20f, 0f), Vector3.one);
            SpawnPrefab($"{WpPref}/EuroPallet.prefab", "Palete_Submont_WIP", subZone.transform, new Vector3(15.8f, 0f, 18.8f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{WpPref}/AssembledCardboardBox.prefab", "Caixa_Submont_WIP", subZone.transform, new Vector3(15.8f, 0.145f, 18.8f), Quaternion.identity, Vector3.one);
            SpawnStyledWorker("Operador_Submont_Felipe", subZone.transform, new Vector3(9.4f, 0f, 16.2f),
                Quaternion.Euler(0f, 0f, 0f), new Color(0.88f, 0.93f, 0.98f), new Color(0.95f, 0.78f, 0.12f), acIdle, false, true, false);

            // 4. ASAS LESTE DO GALPÃO 1:
            // 4A) Nordeste (X: +20.0 .. +35.5, Z: -18.6 .. -6.0): LAB. SMART 4.0 & AUTOMAÇÃO (CLP · SENSORES M18 · INSTRUMENTAÇÃO)
            var neZone = new GameObject("Lab_Smart40_Automacao_NE");
            neZone.transform.SetParent(props.transform, false);
            BuildFloorFrame(neZone.transform, "Borda_Lab_Smart40", new Vector3(27.5f, 0.015f, -12.4f), 14.4f, 11.4f, m.SafetyCyan);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(neZone.transform, "Placa_Lab_Smart40_NE",
                new Vector3(27.5f, 5.0f, -12.2f), 180f, "LAB. SMART 4.0 & AUTOMAÇÃO (CLP · SENSORES M18)",
                new Color(0.06f, 0.42f, 0.66f), 5.2f, 0.68f, true, pal);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Line_01.prefab", "Bancada_Instrumentacao_40",
                neZone.transform, new Vector3(23.5f, 0f, -14.8f), 0f, 4.2f, true);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Line_05.prefab", "Celula_Didatica_CLP_Sensores",
                neZone.transform, new Vector3(31.2f, 0f, -14.8f), 0f, 4.0f, true);
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Sensores_M18", neZone.transform, new Vector3(24.5f, 0f, -9.2f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Testes_CLP",   neZone.transform, new Vector3(29.5f, 0f, -9.2f), Quaternion.identity, Vector3.one);
            for (int r = 0; r < 2; r++)
            {
                var sh = SpawnPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", $"Estante_Componentes_40_{r + 1}", neZone.transform,
                    new Vector3(33.6f, 0f, -10.5f + r * 2.1f), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
                if (sh != null)
                {
                    SpawnPrefab($"{WpPref}/StackingTote.prefab", $"Comp40_Tote_{r}_A", sh.transform, new Vector3(0.45f, 0.503f, -0.22f), Quaternion.identity, Vector3.one * 0.78f);
                    SpawnPrefab($"{UwBgPref}/PlasticBox_A.prefab", $"Comp40_Box_{r}_B", sh.transform, new Vector3(0.45f, 0.923f, -0.22f), Quaternion.identity, Vector3.one * 0.78f);
                }
            }
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Cart.prefab", "Carrinho_Instrumentacao_NE",
                neZone.transform, new Vector3(27.0f, 0f, -7.8f), 90f, 1.55f, true);
            SpawnStyledWorker("Engenheiro_Automacao_Andre", neZone.transform, new Vector3(24.5f, 0f, -10.4f),
                Quaternion.Euler(0f, 175f, 0f), new Color(0.88f, 0.92f, 0.96f), new Color(0.96f, 0.96f, 0.98f), acIdle, true, true, false);

            // 4B) Sudeste (X: +19.5 .. +35.5, Z: +13.8 .. +20.2): EMBALAGEM FINAL, PESAGEM & TRANSFERÊNCIA → GALPÃO 2
            var seZone = new GameObject("Area_Embalagem_Saida_G1_SE");
            seZone.transform.SetParent(props.transform, false);
            BuildFloorFrame(seZone.transform, "Borda_Embalagem_SE", new Vector3(27.0f, 0.015f, 17.0f), 15.0f, 6.4f, m.SafetyOrange);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(seZone.transform, "Placa_Embalagem_SE",
                new Vector3(27.0f, 4.9f, 16.8f), 0f, "EMBALAGEM FINAL, PESAGEM & SAÍDA → GALPÃO 2",
                new Color(0.82f, 0.42f, 0.08f), 4.8f, 0.68f, true, pal);
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Embalagem_01", seZone.transform, new Vector3(21.8f, 0f, 17.8f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Embalagem_02", seZone.transform, new Vector3(25.2f, 0f, 17.8f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{WpPref}/AssembledCardboardBox.prefab", "Caixa_Embal_1", seZone.transform, new Vector3(21.8f, 0.88f, 17.8f), Quaternion.identity, Vector3.one * 0.8f);
            SpawnPrefab($"{WpPref}/ShippedParcel.prefab",         "Caixa_Embal_2", seZone.transform, new Vector3(25.2f, 0.88f, 17.8f), Quaternion.identity, Vector3.one * 0.85f);
            for (int pIdx = 0; pIdx < 4; pIdx++)
            {
                float px = 28.4f + (pIdx % 2) * 2.0f;
                float pz = 15.8f + (pIdx / 2) * 2.2f;
                SpawnPrefab($"{WpPref}/EuroPallet.prefab", $"Palete_SaidaG1_{pIdx + 1}", seZone.transform, new Vector3(px, 0f, pz), Quaternion.identity, Vector3.one);
                SpawnPrefab($"{UwBgPref}/Cardboard_A1.prefab", $"Carga_SaidaG1_{pIdx + 1}", seZone.transform, new Vector3(px, 0.145f, pz), Quaternion.Euler(0f, pIdx * 8f, 0f), Vector3.one);
            }
            SpawnPrefab($"{WpPref}/HandPalletJack.prefab", "Paleteira_Transferencia_G1", seZone.transform, new Vector3(33.2f, 0f, 16.5f), Quaternion.Euler(0f, 80f, 0f), Vector3.one);
            SpawnStyledWorker("Operador_Embalagem_Marcos", seZone.transform, new Vector3(23.5f, 0f, 16.4f),
                Quaternion.Euler(0f, 15f, 0f), new Color(0.24f, 0.50f, 0.78f), new Color(0.95f, 0.78f, 0.12f), acIdle, false, true, false);

            // 5. ITEM #7 — OPERADOR DE ABASTECIMENTO PATRULHANDO AO VIVO ENTRE GALPÃO 1 E GALPÃO 2!
            var patrolOp = SpawnStyledWorker("Operador_Logistica_Patrulha", props.transform,
                new Vector3(17.5f, 0f, -3.9f), Quaternion.identity,
                new Color(0.18f, 0.56f, 0.42f), new Color(0.95f, 0.78f, 0.10f), acWalk != null ? acWalk : acIdle, true, true, false);
            if (patrolOp != null)
            {
                var wp = patrolOp.AddComponent<NpcPatrolWalker>();
                wp.walkSpeed = 1.45f;
                wp.pauseAtPointSec = 2.6f;
                wp.waypoints = new[]
                {
                    new Vector3(17.5f, 0f, -4.1f),
                    new Vector3(hall1MaxX + 9.0f, 0f, -4.1f),
                    new Vector3(hall1MaxX + 9.0f, 0f, 12.2f),
                    new Vector3(17.5f, 0f, 12.2f)
                };
            }
        }

        private static Transform BuildMilkRunAgv(Transform root, SimulationRunner runner, ArchMaterials m, float hall1MaxX)
        {
            float agvEastX = hall1MaxX + 12.2f; // Entra até o Picking do Galpão 2 atravessando a passagem aberta!
            var agvGo = SpawnVehicleClean($"{UwMovPref}/Palletrobot.prefab", "AGV_MilkRun_Autonomo", root,
                new Vector3(agvEastX, 0f, -3.25f), Quaternion.Euler(0f, -90f, 0f));
            if (agvGo == null)
            {
                agvGo = CreateBox("AGV_MilkRun_Fallback", root, new Vector3(agvEastX, 0.22f, -3.25f), new Vector3(1.2f, 0.44f, 1.6f), m.SafetyYellow, false);
            }

            // Item #23: Mede exatamente o topo real do Palletrobot.prefab para encaixar o palete e as caixas 100% rentes (ZERO flutuação!)
            float robotTopY = 0.21f;
            var agvRends = agvGo.GetComponentsInChildren<Renderer>(false);
            if (agvRends != null && agvRends.Length > 0)
            {
                float maxY = agvRends[0].bounds.max.y;
                for (int i = 1; i < agvRends.Length; i++)
                    if (agvRends[i].bounds.max.y > maxY) maxY = agvRends[i].bounds.max.y;
                robotTopY = Mathf.Clamp(maxY - agvGo.transform.position.y, 0.14f, 0.28f);
            }

            // Palete + caixas KLT apoiados fisicamente sobre o deck do AGV (sem colisor nos itens filhos para nunca interferir)
            var palGo = SpawnPrefab($"{WpPref}/EuroPallet.prefab", "AGV_Palete", agvGo.transform,
                new Vector3(0f, robotTopY - 0.008f, 0f), Quaternion.identity, Vector3.one * 0.85f);
            var t1Go = SpawnPrefab($"{WpPref}/StackingTote.prefab", "AGV_Tote_1", agvGo.transform,
                new Vector3(-0.20f, robotTopY + 0.118f, 0f), Quaternion.identity, Vector3.one * 0.78f);
            var t2Go = SpawnPrefab($"{WpPref}/StackingTote.prefab", "AGV_Tote_2", agvGo.transform,
                new Vector3( 0.20f, robotTopY + 0.118f, 0f), Quaternion.identity, Vector3.one * 0.78f);
            foreach (var childObj in new[] { palGo, t1Go, t2Go })
            {
                if (childObj == null) continue;
                foreach (var c in childObj.GetComponentsInChildren<Collider>(true)) UObject.DestroyImmediate(c);
            }

            // Item #8: Colisor físico SÓLIDO no corpo do AGV para o avatar do aprendiz NUNCA passar por dentro do robô!
            var solidCol = agvGo.AddComponent<BoxCollider>();
            solidCol.center = new Vector3(0f, 0.44f, 0f);
            solidCol.size = new Vector3(1.06f, 0.88f, 1.34f);

            var beaconGo = new GameObject("AGV_Beacon");
            beaconGo.transform.SetParent(agvGo.transform, false);
            beaconGo.transform.localPosition = new Vector3(0f, 0.82f, 0.52f);
            var bLight = beaconGo.AddComponent<Light>();
            bLight.type = LightType.Point;
            bLight.color = new Color(1f, 0.65f, 0.05f);
            bLight.intensity = 1.6f;
            bLight.range = 4.5f;

            var patrol = agvGo.AddComponent<AgvMilkRunPatrol>();
            patrol.runner = runner;
            patrol.beaconLight = bLight;
            patrol.cruiseSpeed = 2.4f;
            // Rota Milk Run REAL integrando os 2 Galpões centrada nos corredores amarelos livres!
            patrol.waypoints = new[]
            {
                new Vector3(agvEastX, 0f, -3.25f),
                new Vector3(-20.2f,   0f, -3.25f),
                new Vector3(-20.2f,   0f, 11.75f),
                new Vector3(agvEastX, 0f, 11.75f)
            };
            return agvGo.transform;
        }

        // =========================================================================
        // 6. VESTIÁRIO NR-06 (DISPENSER REALISTA), 8 DESVIOS 5S & CHEFIAS RIGGED
        // =========================================================================

        private static void BuildVestiarioStation(Transform root, GameObject gateB1, IndustrialFactoryDetailsBuilder.DetailPalette pal)
        {
            // Máquina Dispenser Moderna de EPIs + Vitrine Iluminada posicionada NA SAÍDA (Hall 1C, X=-18.45, Z=-7.85, rotY=-90° olhando p/ Oeste -X)!
            IndustrialComplexBuilder.BuildRealisticEpiDispenser(root, new Vector3(-18.45f, 0f, -7.85f), -90f, gateB1, pal);
            // Mobília completa das 3 Zonas do Setor 1: 1A Recepção SST + 1B Vestiário/Banheiros/Chuveiros Fechados + 1C Hall EPIs!
            IndustrialComplexBuilder.BuildSector1ReceptionAndLockerDetails(root, pal);
        }

        private static void BuildOfficeAndBlock2To5Stations(Transform root, SimulationRunner runner,
            RuntimeAnimatorController acIdle, RuntimeAnimatorController acWalk, ArchMaterials m, IndustrialFactoryDetailsBuilder.DetailPalette pal)
        {
            var grp = new GameObject("Escritorio_CCO_e_Estacoes_B2_B5");
            grp.transform.SetParent(root);

            // (Armários numerados 01–06, bancos de troca, Espelho NR-06 e Recepção SST agora são montados por BuildSector1ReceptionAndLockerDetails!)

            // --- B) SALA FECHADA E ENVIDRAÇADA DO ESCRITÓRIO CCO 4.0 COM ENGENHEIROS TRABALHANDO + PATRULHA! ---
            IndustrialFactoryDetailsBuilder.BuildEnclosedCcoOffice(grp.transform, runner, acIdle, acWalk, pal, out GameObject stSmart40, out GameObject stAudit);
            AttachMission(stSmart40, InteractableKind.B5Smart40Terminal, "B5_SMART40", "Bloco 5 · Terminal CLP Smart 4.0 & Copiloto IA (PraxisOS)", m, new Vector3(0f, 1.35f, 0f));
            AttachMission(stAudit, InteractableKind.B5Auditoria, "B5_AUDIT", "Bloco 5 · Auditoria Integrada MSEP (9/9) & Exportar .simlab", m, new Vector3(0f, 1.35f, 0f));

            // --- C) BLOCO 2 — SALA DE QUALIDADE (Conferência 6 Lotes + Poka-Yoke) ---
            var stB2Conf = CreateMissionNode(grp.transform, "Estacao_B2_Conferencia", new Vector3(5.6f, 0f, -9.6f));
            AttachMission(stB2Conf, InteractableKind.B2Conferencia, "B2_CONF_OP", "Bloco 2 · Conferência de 6 Lotes contra OP (Qualidade)", m, new Vector3(0f, 1.4f, 0f));

            var stB2Poka = CreateMissionNode(grp.transform, "Estacao_B2_PokaYoke", new Vector3(9.8f, 0f, -9.6f));
            AttachMission(stB2Poka, InteractableKind.B2PokaYoke, "B2_POKAYOKE", "Bloco 2 · Implantar Poka-Yoke nas Esteiras", m, new Vector3(0f, 1.4f, 0f));

            // --- D) BLOCO 3 — ERGONOMIA NR-17 (Fase 2 · Linha B Submontagem) com ativos PBR reais! ---
            var stB3Ergo = CreateMissionNode(grp.transform, "Estacao_B3_Ergonomia", new Vector3(0.5f, 0f, 7.2f));
            var ergoAntes = new GameObject("Posto_Baixo_Antes_NR17");
            ergoAntes.transform.SetParent(stB3Ergo.transform, false);
            SpawnPrefab($"{WpPref}/EuroPallet.prefab", "Palete_Chao_NR17", ergoAntes.transform, Vector3.zero, Quaternion.identity, Vector3.one);
            SpawnPrefab($"{UwBgPref}/Cardboard_A1.prefab", "Carga_Baixa_1", ergoAntes.transform, new Vector3(-0.18f, 0.15f, 0f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{WpPref}/StackingTote.prefab", "Carga_Baixa_2", ergoAntes.transform, new Vector3(0.28f, 0.15f, 0.08f), Quaternion.identity, Vector3.one);

            var ergoDepois = new GameObject("Mesa_Pantografica_NR17_OK");
            ergoDepois.transform.SetParent(stB3Ergo.transform, false);
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Cintura_NR17", ergoDepois.transform, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            CreateBox("Tesoura_Pantografica_A", ergoDepois.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.65f, 0.08f, 0.95f), m.SafetyYellow, false);
            SpawnPrefab($"{WpPref}/StackingTote.prefab", "Caixa_Cintura_OK", ergoDepois.transform, new Vector3(0f, 0.88f, 0f), Quaternion.identity, Vector3.one);
            SpawnPrefab($"{WpPref}/HandPalletJack.prefab", "Paleteira_Aux_NR17", ergoDepois.transform, new Vector3(1.15f, 0f, 0.2f), Quaternion.Euler(0f, -80f, 0f), Vector3.one);
            ergoDepois.SetActive(false);

            var intErgo = AttachMission(stB3Ergo, InteractableKind.B3Ergonomia, "B3_ERGO", "Bloco 3 · Adequação Ergonômica NR-17 (Fase 2 · Linha B)", m, new Vector3(0f, 1.35f, 0f));
            intErgo.problemVisual = ergoAntes;
            intErgo.fixedVisual = ergoDepois;

            // --- E) BLOCO 4 — SETUP RÁPIDO SMED (Fase 1 · Linha A Injeção PA66) com ativos reais + Quadro Sombra 4K! ---
            var stB4Smed = CreateMissionNode(grp.transform, "Estacao_B4_SMED", new Vector3(-17.8f, 0f, 0.6f));
            var smedAntes = new GameObject("Setup_Desorganizado_Antes");
            smedAntes.transform.SetParent(stB4Smed.transform, false);
            SpawnPrefab($"{UwBgPref}/Trolley.prefab", "Carrinho_Molde_Antes", smedAntes.transform, Vector3.zero, Quaternion.Euler(0f, 22f, 0f), Vector3.one);
            SpawnPrefab($"{WpPref}/StackingTote.prefab", "Ferramentas_Soltas_SMED", smedAntes.transform, new Vector3(0.65f, 0f, 0.35f), Quaternion.Euler(0f, -25f, 0f), Vector3.one);

            var smedDepois = new GameObject("Estacao_Preset_SMED_OK");
            smedDepois.transform.SetParent(stB4Smed.transform, false);
            SpawnPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Preset_Externo", smedDepois.transform, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(smedDepois.transform, "Quadro_Sombra_SMED_4K",
                new Vector3(0.45f, 1.45f, 0f), 90f, "QUADRO SOMBRA SMED · SETUP ≤ 55 s\nENGATES RÁPIDOS · PRESET EXTERNO · NR-12", new Color(0.08f, 0.52f, 0.34f), 1.45f, 0.56f, false, pal);
            smedDepois.SetActive(false);

            var intSmed = AttachMission(stB4Smed, InteractableKind.B4Smed, "B4_MILKRUN_SMED", "Bloco 4 · Setup Rápido SMED (Fase 1 · Injetora Linha A)", m, new Vector3(0f, 1.4f, 0f));
            intSmed.problemVisual = smedAntes;
            intSmed.fixedVisual = smedDepois;

            // Placa de orientação NR-12 de EPI Obrigatório na Área de Produção / Setup SMED & Robô!
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(grp.transform, "Placa_NR12_EPI_Producao_SMED",
                new Vector3(0.5f, 3.45f, 0.6f), 0f,
                "FLUXO PRODUTIVO PV-400 (INJEÇÃO · SUBMONTAGEM · ROBÔ NR-12)\nEPI OBRIGATÓRIO: LUVAS ANTICORTE NÍVEL 5 (CA 35412)",
                new Color(0.10f, 0.36f, 0.64f), 4.20f, 0.66f, true, pal);
            // (Kanban/FIFO e Ecoponto CONAMA 275 agora moram no Galpão 2 Logística; Painel 380V LOTO agora mora na Subestação Real sob o Mezanino!)
        }

        private static GameObject CreateMissionNode(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go;
        }

        private static MvpInteractable AttachMission(GameObject go, InteractableKind kind, string id, string label, ArchMaterials m, Vector3 beaconLocalPos)
        {
            var inter = go.AddComponent<MvpInteractable>();
            inter.kind = kind;
            inter.itemId = id;
            inter.displayLabel = label;
            inter.interactRadius = 3.0f;

            // Anel diegético luminoso no piso substitui Point Light extra (mantém orçamento URP <= 5 luzes/objeto!)
            var marker = go.AddComponent<DiegeticStationMarker>();
            marker.ringRadius = 1.15f;
            return inter;
        }

        private static void BuildObstacles5S(Transform root, ArchMaterials m)
        {
            var obsParent = new GameObject("Obstaculos_5S_NR23");
            obsParent.transform.SetParent(root);

            (string id, string lbl, float x, float z)[] obsList =
            {
                ("Obs_Hidrante_01",          "Abrigo de Hidrante Obstruído (NR-23)", -18.8f,  2.5f),
                ("Obs_CaixaCorredor_01",     "Caixas na Faixa Amarela (5S Seiton)",   -6.8f, -1.25f),
                ("Obs_OleoPiso_01",          "Mancha de Óleo sem Contenção (SST)",     0.0f,  9.3f),
                ("Obs_DescarteIrregular_01", "Descarte Irregular Misturado (CONAMA)", 15.8f,  8.0f),
                ("Obs_CarrinhoTravado_01",   "Paleteira Travada Corredor Sul (NR-11)",11.5f, 10.2f),
                ("Obs_FerramentaSolta_01",   "Ferramentas Espalhadas Linha A (5S)",  -15.8f,  7.2f),
                ("Obs_FioExposto_01",        "Cabo Solto no Corredor (NR-10)",         5.8f, -1.25f),
                ("Obs_QuadroGestao_01",      "Quadro Gestão à Vista Desatualizado",    3.2f, -5.2f)
            };

            foreach (var (oid, olbl, ox, oz) in obsList)
            {
                var oGo = new GameObject(oid);
                oGo.transform.SetParent(obsParent.transform);
                oGo.transform.position = new Vector3(ox, 0f, oz);

                var prob = new GameObject("Problema_Antes");
                prob.transform.SetParent(oGo.transform, false);
                var fix = new GameObject("Corrigido_Depois");
                fix.transform.SetParent(oGo.transform, false);

                // Visual realista dedicado por tipo de desvio 5S / NR!
                switch (oid)
                {
                    case "Obs_Hidrante_01":
                        // Abrigo de Hidrante NR-23 montado em pedestal metálico ancorado no chão (zero bloco suspenso no ar!)
                        CreateBox("Base_Hidrante_NR23",     oGo.transform, new Vector3(-0.75f, 0.03f, 0f), new Vector3(0.42f, 0.06f, 0.55f), m.SteelColumn, false);
                        CreateBox("Poste_Hidrante_NR23",    oGo.transform, new Vector3(-0.75f, 0.48f, 0f), new Vector3(0.12f, 0.90f, 0.12f), m.SteelColumn, true);
                        CreateBox("Gabinete_Hidrante_NR23", oGo.transform, new Vector3(-0.75f, 1.25f, 0f), new Vector3(0.30f, 0.84f, 0.68f), m.SafetyRed, true);
                        CreateBox("Visor_Hidrante_NR23",    oGo.transform, new Vector3(-0.59f, 1.28f, 0f), new Vector3(0.02f, 0.42f, 0.46f), m.OfficeGlass, false);
                        SpawnPrefab($"{WpPref}/AssembledCardboardBox.prefab", "Caixa_Bloq1", prob.transform, new Vector3(0.15f, 0f, 0f), Quaternion.Euler(0, 18, 0), Vector3.one);
                        SpawnPrefab($"{WpPref}/ShippedParcel.prefab", "Caixa_Bloq2", prob.transform, new Vector3(0.15f, 0.46f, 0.02f), Quaternion.Euler(0, -14, 0), Vector3.one);
                        BuildFloorFrame(fix.transform, "Area_Livre_NR23", new Vector3(0f, 0.015f, 0f), 1.4f, 1.4f, m.SafetyGreen);
                        break;

                    case "Obs_CaixaCorredor_01":
                        SpawnPrefab($"{UwBgPref}/Cardboard_A1.prefab", "Caixa_A", prob.transform, new Vector3(-0.25f, 0f, 0.1f), Quaternion.Euler(0, 27, 0), Vector3.one);
                        SpawnPrefab($"{UwBgPref}/Cardboard_B2.prefab", "Caixa_B", prob.transform, new Vector3(0.35f, 0f, -0.15f), Quaternion.Euler(0, -35, 0), Vector3.one);
                        SpawnPrefab($"{WpPref}/EuroPallet.prefab", "Palete_Org", fix.transform, new Vector3(0f, 0f, -1.2f), Quaternion.identity, Vector3.one * 0.8f);
                        SpawnPrefab($"{WpPref}/StackingTote.prefab", "Tote_Org", fix.transform, new Vector3(0f, 0.14f, -1.2f), Quaternion.identity, Vector3.one);
                        break;

                    case "Obs_OleoPiso_01":
                        CreateBox("Poca_Oleo", prob.transform, new Vector3(0f, 0.014f, 0f), new Vector3(1.5f, 0.01f, 1.1f), m.OilSpill, false);
                        SpawnPrefab($"{WpPref}/BlankAFrameSign.prefab", "Cavalete_Contido", fix.transform, Vector3.zero, Quaternion.identity, Vector3.one);
                        break;

                    case "Obs_DescarteIrregular_01":
                        // Caixas apoiadas 100% planas sobre o piso (rotação apenas no eixo Y — nunca enterradas!)
                        SpawnPrefab($"{UwBgPref}/Cardboard_C1.prefab", "Sucata_Papel", prob.transform, new Vector3(-0.35f, 0f, 0f), Quaternion.Euler(0f, 28f, 0f), Vector3.one);
                        SpawnPrefab($"{UwBgPref}/PlasticBox_A.prefab", "Sucata_Plast", prob.transform, new Vector3(0.55f, 0f, 0.25f), Quaternion.Euler(0f, -40f, 0f), Vector3.one);
                        CreateBox("Coletor_Azul",  fix.transform, new Vector3(-0.45f, 0.45f, 0f), new Vector3(0.42f, 0.9f, 0.42f), m.SafetyBlue, false);
                        CreateBox("Coletor_Verm",  fix.transform, new Vector3( 0.0f,  0.45f, 0f), new Vector3(0.42f, 0.9f, 0.42f), m.SafetyRed, false);
                        CreateBox("Coletor_Amar",  fix.transform, new Vector3( 0.45f, 0.45f, 0f), new Vector3(0.42f, 0.9f, 0.42f), m.SafetyYellow, false);
                        break;

                    case "Obs_CarrinhoTravado_01":
                        SpawnPrefab($"{WpPref}/HandPalletJack.prefab", "Paleteira_Travada", prob.transform, Vector3.zero, Quaternion.Euler(0, 52, 0), Vector3.one);
                        // Baia organizada posicionada em localZ = +3.3m (worldZ = 13.5m, fora da faixa do AGV Z = 11.75m!)
                        SpawnPrefab($"{WpPref}/HandPalletJack.prefab", "Paleteira_Baia", fix.transform, new Vector3(0f, 0f, 3.3f), Quaternion.identity, Vector3.one);
                        BuildFloorFrame(fix.transform, "Baia_OK", new Vector3(0f, 0.015f, 3.3f), 1.0f, 1.8f, m.SafetyGreen);
                        break;

                    case "Obs_FerramentaSolta_01":
                        // Caixas KLT desalinhadas sobre o piso (apoiadas planas em Y=0 — nunca enterradas pela metade!)
                        SpawnPrefab($"{WpPref}/StackingTote.prefab", "Caixa_Desorg_1", prob.transform, new Vector3(0f, 0f, 0f), Quaternion.Euler(0f, 32f, 0f), Vector3.one);
                        SpawnPrefab($"{WpPref}/StackingTote.prefab", "Caixa_Desorg_2", prob.transform, new Vector3(0.46f, 0f, 0.24f), Quaternion.Euler(0f, -24f, 0f), Vector3.one);
                        SpawnPrefab($"{WpPref}/StackingTote.prefab", "Caixa_NoPosto", fix.transform, Vector3.zero, Quaternion.identity, Vector3.one);
                        break;

                    case "Obs_FioExposto_01":
                        CreateBox("Cabo_Solto_1", prob.transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.8f, 0.05f, 0.08f), m.OilSpill, false);
                        CreateBox("Cabo_Solto_2", prob.transform, new Vector3(0.1f, 0.03f, 0.25f), new Vector3(1.4f, 0.05f, 0.08f), m.SafetyRed, false);
                        CreateBox("Passa_Cabo_NR10", fix.transform, new Vector3(0f, 0.04f, 0.1f), new Vector3(1.9f, 0.07f, 0.38f), m.SafetyYellow, false);
                        break;

                    default: // Quadro Gestão à Vista
                        CreateBox("Suporte_Quadro", oGo.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.08f, 1.8f, 0.08f), m.SteelColumn, false);
                        CreateBox("Quadro_Vermelho", prob.transform, new Vector3(0f, 1.55f, 0f), new Vector3(1.5f, 1.0f, 0.08f), m.HazardWhiteboard, false);
                        CreateBox("Quadro_Verde_OK", fix.transform,  new Vector3(0f, 1.55f, 0f), new Vector3(1.5f, 1.0f, 0.08f), m.OkWhiteboard, false);
                        break;
                }

                // Cone/baliza visual emissiva de desvio 5S (substitui Point Light extra -> zero estouro do limite URP!)
                var alertBeacon = CreateBox("Sinalizador_5S_Alerta", prob.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.24f, 0.32f, 0.24f), m.PartNokMat, false);
                alertBeacon.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

                fix.SetActive(false);

                var inter = oGo.AddComponent<MvpInteractable>();
                inter.kind = InteractableKind.Obstacle5S;
                inter.itemId = oid;
                inter.displayLabel = olbl;
                inter.interactRadius = 2.8f;
                inter.problemVisual = prob;
                inter.fixedVisual = fix;
            }
        }

        private static void BuildChefiasNpcs(Transform root, JotaRadioClient jota,
            RuntimeAnimatorController acIdle, RuntimeAnimatorController acStand1, RuntimeAnimatorController acTablet1, RuntimeAnimatorController acTablet2)
        {
            var npcParent = new GameObject("Chefias_JOTA");
            npcParent.transform.SetParent(root);

            RuntimeAnimatorController acListen = BuildSingleClipController("AC_WorkerListen", $"{UwAnimDir}/Listening.fbx");

            // 1) Eng. Fernanda SENTADA na cadeira atrás da mesa da Recepção SST (Sala 1A), de frente para o aprendiz (+Z, rotY=0°), com cabelo castanho em coque!
            var fernandaGo = SpawnStyledWorker("NPC_Fernanda", npcParent.transform,
                new Vector3(-15.75f, -0.20f, -13.21f), Quaternion.Euler(0f, 0f, 0f),
                new Color(0.76f, 0.96f, 0.86f), new Color(0.16f, 0.76f, 0.34f), acIdle, false, true, true);
            if (fernandaGo != null)
            {
                var fCap = fernandaGo.GetComponent<CapsuleCollider>();
                if (fCap != null) UObject.DestroyImmediate(fCap);
                // Sem capacete dentro do escritório da Recepção (capacete verde real repousa sobre a mesa!)
                foreach (var r in fernandaGo.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    var matsR = r.sharedMaterials;
                    for (int mi = 0; mi < matsR.Length; mi++)
                    {
                        if (matsR[mi] != null && (matsR[mi].name.ToLowerInvariant().Contains("helnet") || matsR[mi].name.ToLowerInvariant().Contains("helmet")))
                            r.enabled = false;
                    }
                }
                var fStyle = fernandaGo.GetComponent<NpcAppearanceStyler>();
                if (fStyle != null) fStyle.wearingHelmet = false;
                var seatPose = fernandaGo.AddComponent<SeatedNpcPose>();
                seatPose.headPitchDeg = 3f;
                seatPose.typingAmplitudeDeg = 1.6f;

                var fMarker = fernandaGo.AddComponent<DiegeticStationMarker>();
                fMarker.ringRadius = 0.90f;
                fMarker.localOffset = new Vector3(0f, 0.23f, 1.38f);

                var fInter = fernandaGo.AddComponent<MvpInteractable>();
                fInter.kind = InteractableKind.ChefiaNpc;
                fInter.itemId = "NPC_Fernanda";
                fInter.displayLabel = "Falar com Fernanda (Eng. SST & Meio Ambiente)";
                fInter.interactRadius = 4.4f;
                fInter.npcPersona = "Fernanda (Eng. SST & Meio Ambiente)";
                fInter.jotaClient = jota;
            }

            // 2) Demais chefias no chão de fábrica (Helena PCP 2º andar, Marcos Manutenção e Juliana Logística já acoplados!)
            (string id, string nome, float x, float z, float rotY, Color uniform, Color helmet, RuntimeAnimatorController ac, bool tablet, bool useWhiteFactoryCoat, bool isFemale)[] npcs =
            {
                ("NPC_Carlos",   "Carlos (Supervisor de Produção)",      -5.0f,   0.4f, 175f, new Color(0.24f, 0.50f, 0.88f), new Color(0.14f, 0.38f, 0.86f), acStand1,  false, false, false),
                ("NPC_Roberto",  "Roberto (Líder do 2º Turno · DDS)",    -9.5f,  17.4f, 180f, new Color(0.92f, 0.54f, 0.22f), new Color(0.95f, 0.46f, 0.08f), acListen,  false, true,  false)
            };

            foreach (var n in npcs)
            {
                var npcGo = SpawnStyledWorker(n.id, npcParent.transform, new Vector3(n.x, 0f, n.z),
                    Quaternion.Euler(0f, n.rotY, 0f), n.uniform, n.helmet, n.ac, n.tablet, n.useWhiteFactoryCoat, n.isFemale);

                var inter = npcGo.AddComponent<MvpInteractable>();
                inter.kind = InteractableKind.ChefiaNpc;
                inter.itemId = n.id;
                inter.displayLabel = $"Falar com {n.nome}";
                inter.interactRadius = 3.0f;
                inter.npcPersona = n.nome;
                inter.jotaClient = jota;
            }
        }

        // =========================================================================
        // 7. AVATAR DO APRENDIZ ANIMADO (Worker.prefab) + CÂMERA SMAA
        // =========================================================================

        private static GameObject BuildAnimatedPlayer(Transform root, SimulationRunner runner, MvpIndustrialHud hud,
            RuntimeAnimatorController acPlayer, ArchMaterials m)
        {
            var playerGo = new GameObject("Player_Avatar");
            playerGo.transform.SetParent(root);
            // Nasce na Sala 1A (Recepção & Integração SST) voltado para o Norte (-Z), de frente para a Eng. Fernanda!
            playerGo.transform.position = new Vector3(-15.75f, 0.05f, -9.2f);
            playerGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.78f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.90f, 0f);
            cc.skinWidth = 0.01f;
            cc.slopeLimit = 65f;
            cc.stepOffset = 0.28f;

            // Avatar começa na Recepção SST em ROUPA CIVIL (SEM capacete e SEM EPIs!) até se trocar no Vestiário NR-06!
            var workerVisual = SpawnStyledWorker("Worker_Player_Model", playerGo.transform, Vector3.zero, Quaternion.identity,
                new Color(0.74f, 0.78f, 0.83f), new Color(0.96f, 0.78f, 0.10f), acPlayer, false, true, false);
            if (workerVisual != null)
            {
                foreach (var r in workerVisual.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    var matsR = r.sharedMaterials;
                    for (int mi = 0; mi < matsR.Length; mi++)
                    {
                        if (matsR[mi] != null && (matsR[mi].name.ToLowerInvariant().Contains("helnet") || matsR[mi].name.ToLowerInvariant().Contains("helmet")))
                            r.enabled = false;
                    }
                }
            }
            var animator = workerVisual != null ? workerVisual.GetComponentInChildren<Animator>() : null;

            // Materiais PBR claros aplicados caso equipe EPI sem customização prévia
            string playerMatBase = AssetDatabase.LoadAssetAtPath<GameObject>($"{UfMovPref}/Worker.prefab") != null
                ? $"{UfMovPref}".Replace("/Prefabs", "/Materials")
                : $"{UwMovPref}".Replace("/Prefabs", "/Materials");
            Material epiBodyMat   = CreateTintedWorkerMaterial("Mat_Player_EPI_OK_Body",   $"{playerMatBase}/Worker_Body.mat",   new Color(0.18f, 0.44f, 0.86f));
            Material epiHelmetMat = CreateTintedWorkerMaterial("Mat_Player_EPI_OK_Helmet", $"{playerMatBase}/Worker_Helnet.mat", new Color(0.96f, 0.78f, 0.10f));

            var lineGoSp = new GameObject("Spaghetti_LineRenderer");
            lineGoSp.transform.SetParent(root);
            lineGoSp.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var lr = lineGoSp.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.TransformZ;
            lr.startWidth = 0.06f;
            lr.endWidth = 0.06f;
            lr.sharedMaterial = m.SafetyCyan;

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.clearFlags = CameraClearFlags.Skybox;
            mainCam.fieldOfView = 55f;
            mainCam.nearClipPlane = 0.15f;
            mainCam.farClipPlane = 240f;
            mainCam.transform.position = new Vector3(-14.2f, 2.25f, -6.7f);
            mainCam.transform.LookAt(new Vector3(-15.6f, 1.20f, -11.4f));
            var camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;

            playerGo.AddComponent<PlayerEpiVisualController>();
            var ctrl = playerGo.AddComponent<MvpPlayerController>();
            ctrl.runner = runner;
            ctrl.orbitalCamera = mainCam;
            ctrl.epiActiveBodyMat = epiBodyMat;
            ctrl.epiActiveHelmetMat = epiHelmetMat;
            ctrl.spaghettiLine = lr;
            ctrl.characterAnimator = animator;
            hud.player = ctrl;

            return playerGo;
        }

        // =========================================================================
        // 8. HELPERS DE PREFABS, WORKERS ANIMADOS E MATERIAIS
        // =========================================================================

        internal static GameObject SpawnStyledWorker(string name, Transform parent, Vector3 localPos, Quaternion localRot,
            Color uniformTint, Color helmetTint, RuntimeAnimatorController ac, bool withTablet, bool useFactoryWhiteWorker = false, bool isFemale = false)
        {
            // Se houver modelo feminino gratuito Mixamo/CC0 em Assets/_Project/Avatars/Female_Worker.prefab, usa automaticamente!
            string customFemale = "Assets/_Project/Avatars/Female_Worker.prefab";
            bool hasCustomFemale = isFemale && AssetDatabase.LoadAssetAtPath<GameObject>(customFemale) != null;
            string workerPath = hasCustomFemale
                ? customFemale
                : ((useFactoryWhiteWorker && AssetDatabase.LoadAssetAtPath<GameObject>($"{UfMovPref}/Worker.prefab") != null)
                    ? $"{UfMovPref}/Worker.prefab"
                    : $"{UwMovPref}/Worker.prefab");
            Vector3 bodyScale = hasCustomFemale
                ? Vector3.one
                : (isFemale ? new Vector3(0.91f, 0.94f, 0.91f) : new Vector3(1.02f, 1.02f, 1.01f));
            var inst = SpawnPrefab(workerPath, name, parent, localPos, localRot, bodyScale);
            if (inst == null)
            {
                inst = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                inst.name = name;
                inst.transform.SetParent(parent, false);
                inst.transform.localPosition = localPos + Vector3.up * 0.9f;
                return inst;
            }

            // Aplica Animator + Avatar humanoide do Worker correspondente
            var anim = inst.GetComponentInChildren<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            string modelPath = workerPath.Replace("/Prefabs/Worker.prefab", "/Models/Worker.fbx");
            var workerAvatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
            if (workerAvatar != null) anim.avatar = workerAvatar;
            anim.runtimeAnimatorController = ac;
            anim.applyRootMotion = false;

            // Tinta PBR diferenciada preservando texturas reais Worker_Body.tga + Normal!
            string safeKey = name.Replace(" ", "_");
            string matBaseDir = workerPath.Replace("/Prefabs/Worker.prefab", "/Materials");
            Material bodyMat = CreateTintedWorkerMaterial($"Mat_{safeKey}_Body", $"{matBaseDir}/Worker_Body.mat", uniformTint);
            Material helmMat = CreateTintedWorkerMaterial($"Mat_{safeKey}_Helmet", $"{matBaseDir}/Worker_Helnet.mat", helmetTint);

            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var shared = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    string mn = shared[i].name.ToLowerInvariant();
                    if (mn.Contains("body") && bodyMat != null) { shared[i] = bodyMat; changed = true; }
                    else if ((mn.Contains("helnet") || mn.Contains("helmet")) && helmMat != null) { shared[i] = helmMat; changed = true; }
                }
                if (changed) r.sharedMaterials = shared;
            }

            if (isFemale && !hasCustomFemale && name != "Worker_Player_Model")
            {
                var st = inst.AddComponent<NpcAppearanceStyler>();
                st.isFemale = true;
                st.wearingHelmet = true; // Fernanda/analistas sem capacete ajustam para false!
                st.hairToneName = name.Contains("Helena") ? "Preto" : "Castanho";
                st.hairColor = name.Contains("Helena") ? new Color(0.12f, 0.10f, 0.09f) : new Color(0.24f, 0.14f, 0.08f);
            }

            if (withTablet)
            {
                SpawnPrefab("Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/AnimationSample/Pefabs/Tablet.prefab",
                    "Tablet_Industrial", inst.transform, new Vector3(0.05f, 1.22f, 0.35f), Quaternion.Euler(25f, 180f, 0f), Vector3.one);
            }

            // Colisor sólido nos NPCs humanos (operadores e chefias) para o aprendiz nunca atravessar outro trabalhador!
            if (name != "Worker_Player_Model" && inst.GetComponent<Collider>() == null)
            {
                var cap = inst.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 0.88f, 0f);
                cap.radius = 0.34f;
                cap.height = 1.76f;
            }

            return inst;
        }

        private static Material CreateTintedWorkerMaterial(string newMatName, string srcMatPath, Color tint)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>(srcMatPath);
            if (src == null) return null;
            string dstPath = $"Assets/_Project/Materials/{newMatName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(dstPath);
            var mat = existing != null ? existing : new Material(src);
            mat.CopyPropertiesFromMaterial(src);
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            mat.shader = urpLit != null ? urpLit : src.shader;
            mat.SetColor("_BaseColor", tint);
            if (existing == null) AssetDatabase.CreateAsset(mat, dstPath);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureWorkerClipsLoop()
        {
            string[] animFiles = { "Standing1.fbx", "Standing2.fbx", "Listening.fbx", "UsingTablet1.fbx", "UsingTablet2.fbx" };
            foreach (string af in animFiles)
            {
                string path = $"{UwAnimDir}/{af}";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;
                var clips = importer.clipAnimations;
                if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
                bool modified = false;
                for (int i = 0; i < clips.Length; i++)
                {
                    if (!clips[i].loopTime)
                    {
                        clips[i].loopTime = true;
                        modified = true;
                    }
                }
                if (modified)
                {
                    importer.clipAnimations = clips;
                    importer.SaveAndReimport();
                }
            }
        }

        private static RuntimeAnimatorController BuildPlayerAnimatorController()
        {
            Directory.CreateDirectory("Assets/_Project/Animations");
            const string path = "Assets/_Project/Animations/AC_PlayerWorker.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);

            var sm = ac.layers[0].stateMachine;
            var idleState = sm.AddState("Idle");
            var walkState = sm.AddState("Walk");
            idleState.motion = LoadFirstClip($"{UwAnimDir}/Standing2.fbx");
            walkState.motion = LoadFirstClip($"{UwAnimDir}/Walking.fbx");
            sm.defaultState = idleState;

            var toWalk = idleState.AddTransition(walkState);
            toWalk.hasExitTime = false;
            toWalk.duration = 0.12f;
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            var toIdle = walkState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.15f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            EditorUtility.SetDirty(ac);
            return ac;
        }

        private static RuntimeAnimatorController BuildSingleClipController(string name, string fbxPath)
        {
            Directory.CreateDirectory("Assets/_Project/Animations");
            string path = $"Assets/_Project/Animations/{name}.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ac.layers[0].stateMachine;
            var st = sm.AddState("Loop");
            st.motion = LoadFirstClip(fbxPath);
            sm.defaultState = st;
            EditorUtility.SetDirty(ac);
            return ac;
        }

        private static AnimationClip LoadFirstClip(string fbxPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(fbxPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase));
        }

        internal static GameObject SpawnVehicleCleanPublic(string prefabPath, string name, Transform parent, Vector3 pos, Quaternion rot)
        {
            return SpawnVehicleClean(prefabPath, name, parent, pos, rot);
        }

        private static GameObject SpawnVehicleClean(string prefabPath, string name, Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = SpawnPrefab(prefabPath, name, parent, pos, rot, Vector3.one);
            if (go == null) return null;

            // Desempacota instância para limpar de vez scripts HDRP ausentes (zero warnings no Console!)
            if (PrefabUtility.IsPartOfPrefabInstance(go))
            {
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            }
            foreach (var l in go.GetComponentsInChildren<Light>(true))
            {
                l.intensity = Mathf.Clamp(l.intensity, 0.5f, 3.0f);
                l.shadows = LightShadows.None;
            }
            IndustrialFactoryDetailsBuilder.AddBoundsBoxCollider(go);
            return go;
        }

        private static GameObject SpawnPrefab(string assetPath, string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            var pref = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (pref == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pref);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = localScale;

            // Garante colisor físico sólido em TODOS os móveis, racks, caixas, paletes, carrinhos e placas no chão!
            string low = assetPath.ToLowerInvariant();
            bool skipCollider = low.Contains("highbaylight") || low.Contains("floorline") || low.Contains("worker") || low.Contains("tablet")
                                || name.StartsWith("AGV_") || name.StartsWith("BufTote") || name.StartsWith("Palete_Saida") || name.StartsWith("Saida_Box");
            if (!skipCollider)
            {
                IndustrialFactoryDetailsBuilder.AddBoundsBoxCollider(inst);
            }
            return inst;
        }

        private static GameObject CreateRealPartPrefab(string outPrefabPath, string sourcePrefabPath, Material overrideMat, bool forceRed)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outPrefabPath) ?? "Assets/_Project/Prefabs");
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePrefabPath);
            GameObject tmp;
            if (src != null)
            {
                tmp = (GameObject)PrefabUtility.InstantiatePrefab(src);
                PrefabUtility.UnpackPrefabInstance(tmp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var t in tmp.GetComponentsInChildren<Transform>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                }
                var rends = tmp.GetComponentsInChildren<Renderer>(false);
                if (rends != null && rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    if (maxDim > 0.01f) tmp.transform.localScale = Vector3.one * (0.44f / maxDim);
                }
                if (forceRed)
                {
                    foreach (var r in tmp.GetComponentsInChildren<Renderer>()) r.sharedMaterial = overrideMat;
                }
                if (tmp.GetComponentInChildren<Collider>() == null)
                {
                    IndustrialFactoryDetailsBuilder.AddBoundsBoxCollider(tmp);
                }
            }
            else
            {
                tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tmp.transform.localScale = new Vector3(0.45f, 0.28f, 0.40f);
                tmp.GetComponent<Renderer>().sharedMaterial = overrideMat;
            }

            var rb = tmp.GetComponent<Rigidbody>();
            if (rb == null) rb = tmp.AddComponent<Rigidbody>();
            rb.mass = 2.0f;
            var prefab = PrefabUtility.SaveAsPrefabAsset(tmp, outPrefabPath);
            UObject.DestroyImmediate(tmp);
            return prefab;
        }

        private static Material MakePbrMat(string matName, Color tint, float metallic, float smoothness,
            string albedoPath, string normalPath, Vector2 tiling, float bumpScale = 0.6f)
        {
            var mat = MakeUrpSolid(matName, tint, metallic, smoothness);
            if (!string.IsNullOrEmpty(albedoPath))
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                if (tex != null)
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetTextureScale("_BaseMap", tiling);
                }
            }
            if (!string.IsNullOrEmpty(normalPath))
            {
                var nTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                if (nTex != null)
                {
                    mat.SetTexture("_BumpMap", nTex);
                    mat.SetTextureScale("_BumpMap", tiling);
                    mat.SetFloat("_BumpScale", bumpScale);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeUrpSolid(string matName, Color color, float metallic = 0.1f, float smoothness = 0.4f, bool emissive = false, float emissiveMul = 1.6f)
        {
            const string matDir = "Assets/_Project/Materials";
            Directory.CreateDirectory(matDir);
            string path = $"{matDir}/{matName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = existing != null ? existing : new Material(shader);
            mat.shader = shader;
            mat.shaderKeywords = Array.Empty<string>();
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * emissiveMul);
            }
            if (existing == null) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeTransparentGlass(string matName, Color color)
        {
            var mat = MakeUrpSolid(matName, color, 0.05f, 0.92f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true)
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

        private static Light CreateAndonLight(Transform parent, Vector3 localPos, Color col, bool enabled)
        {
            var lGo = new GameObject($"Andon_{col}");
            lGo.transform.SetParent(parent, false);
            lGo.transform.localPosition = localPos;
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = 2.2f;
            l.range = 4.2f;
            l.shadows = LightShadows.None;
            l.enabled = enabled;
            return l;
        }

        private static void SetProp(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
        }

        private static void SetProp(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        private static void SetRelFloat(SerializedProperty parent, string name, float value)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.floatValue = value;
        }

        private static void SetRelBool(SerializedProperty parent, string name, bool value)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.boolValue = value;
        }
    }
}
