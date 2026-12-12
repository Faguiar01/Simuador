using System;
using System.Collections.Generic;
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
    /// Construtor de alta densidade do Complexo Industrial de 2 Galpões (PraxisVirtual Pro):
    /// - Recorte geométrico exato de vãos (porta única do Mezanino PCP + passagem larga Galpão 1 <-> Galpão 2)
    /// - Lounge Corporativo & Café do Escritório PCP (2º Andar) + Analistas sentados
    /// - Dispenser Automático Realista de EPIs NR-06 (sem bancada e sem cubos primitivos)
    /// - Departamento de Manutenção Industrial completo sob o Mezanino + Subestação LOTO 380V + Líder Marcos
    /// - Galpão 2 — Centro Logístico Integrado (4 Ruas de Porta-Paletes 100% cheios nos 3 níveis, Picking/Kanban,
    ///   Central CONAMA 275, 5 Docas de Recebimento/Expedição, Empilhadeira NR-11, Operadores, Juliana e 4 Caminhões!)
    /// </summary>
    public static class IndustrialComplexBuilder
    {
        private const string WpPref = "Assets/WarehousePack/Prefabs/URP";
        private const string UwBgPref = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Background/Prefabs";
        private const string UwMovPref = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Movable/Prefabs";
        private const string UfBgPref = "Assets/UnityFactorySceneHDRP/Scene_Factory/Background/Prefabs";

        // =========================================================================
        // 1. RECORTE GEOMÉTRICO EXATO DE MALHAS (PORTA PCP + PASSAGEM GALPÃO 1 -> 2)
        // =========================================================================

        public static void EnsureBuildingMeshReadable()
        {
            const string fbxPath = "Assets/UnityWarehouseSceneHDRP/Scene_Warehouse/Background/Models/Building.fbx";
            var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp != null && !imp.isReadable)
            {
                imp.isReadable = true;
                imp.SaveAndReimport();
            }
        }

        public static void ResetCarvedMeshesFolder()
        {
            const string meshDir = "Assets/_Project/Meshes";
            if (!Directory.Exists(meshDir))
            {
                Directory.CreateDirectory(meshDir);
                return;
            }
            foreach (var file in Directory.GetFiles(meshDir, "*.asset"))
            {
                string assetPath = file.Replace("\\", "/");
                int idx = assetPath.IndexOf("Assets/", StringComparison.OrdinalIgnoreCase);
                if (idx >= 0) AssetDatabase.DeleteAsset(assetPath.Substring(idx));
            }
        }

        /// <summary>
        /// Remove exatamente os triângulos dentro de worldCutBox (subdividindo triângulos de borda para corte limpo)
        /// e salva a malha recortada como asset em Assets/_Project/Meshes para persistir em builds .exe.
        /// IMPORTANTE: EnsureBuildingMeshReadable() DEVE ser chamado ANTES de instanciar Building.prefab!
        /// </summary>
        public static void CarveOpeningInMeshes(GameObject root, Bounds worldCutBox, string[] nameContainsFilter, string tagPrefix, string[] nameExcludeFilter = null)
        {
            if (root == null) return;

            const string meshDir = "Assets/_Project/Meshes";
            Directory.CreateDirectory(meshDir);

            int carvedCount = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(false))
            {
                if (mf == null || mf.sharedMesh == null || !mf.gameObject.activeInHierarchy) continue;
                var rend = mf.GetComponent<Renderer>();
                if (rend == null || !rend.bounds.Intersects(worldCutBox)) continue;

                string low = mf.name.ToLowerInvariant();
                if (nameExcludeFilter != null && nameExcludeFilter.Length > 0)
                {
                    bool excluded = false;
                    for (int e = 0; e < nameExcludeFilter.Length; e++)
                    {
                        if (low.Contains(nameExcludeFilter[e])) { excluded = true; break; }
                    }
                    if (excluded) continue;
                }
                if (nameContainsFilter != null && nameContainsFilter.Length > 0)
                {
                    bool matched = false;
                    for (int f = 0; f < nameContainsFilter.Length; f++)
                    {
                        if (low.Contains(nameContainsFilter[f])) { matched = true; break; }
                    }
                    if (!matched) continue;
                }

                Mesh src = mf.sharedMesh;
                if (!src.isReadable) continue;

                Mesh carved = BuildCarvedMesh(src, mf.transform.localToWorldMatrix, worldCutBox, out int removedTris);
                if (removedTris == 0) continue;
                if (carved == null)
                {
                    // Todos os triângulos da submalha estavam dentro do vão -> oculta completamente!
                    mf.gameObject.SetActive(false);
                    continue;
                }

                string safeName = $"{tagPrefix}_{mf.name}_{carvedCount++}".Replace(" ", "_").Replace("/", "_");
                string assetPath = $"{meshDir}/{safeName}.asset";
                var oldAsset = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
                if (oldAsset != null) AssetDatabase.DeleteAsset(assetPath);
                AssetDatabase.CreateAsset(carved, assetPath);

                mf.sharedMesh = carved;
                var mc = mf.GetComponent<MeshCollider>();
                if (mc != null)
                {
                    mc.sharedMesh = null;
                    mc.sharedMesh = carved;
                }
            }
        }

        private struct TriVert
        {
            public Vector3 pos;
            public Vector3 norm;
            public Vector2 uv;
            public Vector4 tan;
        }

        private static Mesh BuildCarvedMesh(Mesh src, Matrix4x4 l2w, Bounds cutBox, out int removedTris)
        {
            removedTris = 0;
            Vector3[] srcVerts = src.vertices;
            Vector3[] srcNorms = src.normals;
            Vector2[] srcUvs = src.uv;
            Vector4[] srcTans = src.tangents;
            bool hasNorms = srcNorms != null && srcNorms.Length == srcVerts.Length;
            bool hasUvs = srcUvs != null && srcUvs.Length == srcVerts.Length;
            bool hasTans = srcTans != null && srcTans.Length == srcVerts.Length;

            int subCount = src.subMeshCount;
            var outVerts = new List<Vector3>(srcVerts.Length);
            var outNorms = hasNorms ? new List<Vector3>(srcVerts.Length) : null;
            var outUvs = hasUvs ? new List<Vector2>(srcVerts.Length) : null;
            var outTans = hasTans ? new List<Vector4>(srcVerts.Length) : null;
            var subIndices = new List<int>[subCount];

            for (int s = 0; s < subCount; s++)
            {
                int[] tris = src.GetTriangles(s);
                var dst = new List<int>(tris.Length);
                subIndices[s] = dst;

                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    TriVert a = MakeVert(tris[i], srcVerts, srcNorms, srcUvs, srcTans, hasNorms, hasUvs, hasTans);
                    TriVert b = MakeVert(tris[i + 1], srcVerts, srcNorms, srcUvs, srcTans, hasNorms, hasUvs, hasTans);
                    TriVert c = MakeVert(tris[i + 2], srcVerts, srcNorms, srcUvs, srcTans, hasNorms, hasUvs, hasTans);

                    ClipTriangleRecursive(a, b, c, l2w, cutBox, 0, dst, outVerts, outNorms, outUvs, outTans, ref removedTris);
                }
            }

            if (removedTris == 0 || outVerts.Count == 0) return null;

            var mesh = new Mesh
            {
                name = src.name + "_Carved",
                indexFormat = outVerts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            mesh.SetVertices(outVerts);
            if (outNorms != null) mesh.SetNormals(outNorms);
            if (outUvs != null) mesh.SetUVs(0, outUvs);
            if (outTans != null) mesh.SetTangents(outTans);
            mesh.subMeshCount = subCount;
            for (int s = 0; s < subCount; s++)
                mesh.SetTriangles(subIndices[s], s);

            mesh.RecalculateBounds();
            if (outNorms == null) mesh.RecalculateNormals();
            return mesh;
        }

        private static TriVert MakeVert(int idx, Vector3[] v, Vector3[] n, Vector2[] uv, Vector4[] t, bool hn, bool huv, bool ht)
        {
            return new TriVert
            {
                pos = v[idx],
                norm = hn ? n[idx] : Vector3.up,
                uv = huv ? uv[idx] : Vector2.zero,
                tan = ht ? t[idx] : new Vector4(1, 0, 0, 1)
            };
        }

        private static TriVert MidVert(TriVert p, TriVert q)
        {
            return new TriVert
            {
                pos = (p.pos + q.pos) * 0.5f,
                norm = (p.norm + q.norm).normalized,
                uv = (p.uv + q.uv) * 0.5f,
                tan = Vector4.Lerp(p.tan, q.tan, 0.5f)
            };
        }

        private static void ClipTriangleRecursive(TriVert a, TriVert b, TriVert c, Matrix4x4 l2w, Bounds cutBox, int depth,
            List<int> dst, List<Vector3> outV, List<Vector3> outN, List<Vector2> outU, List<Vector4> outT, ref int removed)
        {
            Vector3 wa = l2w.MultiplyPoint3x4(a.pos);
            Vector3 wb = l2w.MultiplyPoint3x4(b.pos);
            Vector3 wc = l2w.MultiplyPoint3x4(c.pos);

            Bounds tb = new Bounds(wa, Vector3.zero);
            tb.Encapsulate(wb);
            tb.Encapsulate(wc);

            // Totalmente fora da caixa de recorte -> mantém intacto
            if (!tb.Intersects(cutBox))
            {
                EmitTri(a, b, c, dst, outV, outN, outU, outT);
                return;
            }

            bool inA = cutBox.Contains(wa);
            bool inB = cutBox.Contains(wb);
            bool inC = cutBox.Contains(wc);

            // Totalmente dentro da caixa de recorte -> descarta!
            if (inA && inB && inC)
            {
                removed++;
                return;
            }

            float eAB = (wa - wb).sqrMagnitude;
            float eBC = (wb - wc).sqrMagnitude;
            float eCA = (wc - wa).sqrMagnitude;
            float maxEdgeSqr = Mathf.Max(eAB, Mathf.Max(eBC, eCA));

            // Subdivide a aresta mais longa quando atravessa a borda do vão (até 7 níveis ou aresta <= 0.20m)
            if (depth < 7 && maxEdgeSqr > 0.04f)
            {
                if (eAB >= eBC && eAB >= eCA)
                {
                    TriVert m = MidVert(a, b);
                    ClipTriangleRecursive(a, m, c, l2w, cutBox, depth + 1, dst, outV, outN, outU, outT, ref removed);
                    ClipTriangleRecursive(m, b, c, l2w, cutBox, depth + 1, dst, outV, outN, outU, outT, ref removed);
                }
                else if (eBC >= eAB && eBC >= eCA)
                {
                    TriVert m = MidVert(b, c);
                    ClipTriangleRecursive(a, b, m, l2w, cutBox, depth + 1, dst, outV, outN, outU, outT, ref removed);
                    ClipTriangleRecursive(a, m, c, l2w, cutBox, depth + 1, dst, outV, outN, outU, outT, ref removed);
                }
                else
                {
                    TriVert m = MidVert(c, a);
                    ClipTriangleRecursive(a, b, m, l2w, cutBox, depth + 1, dst, outV, outN, outU, outT, ref removed);
                    ClipTriangleRecursive(m, b, c, l2w, cutBox, depth + 1, dst, outV, outN, outU, outT, ref removed);
                }
                return;
            }

            // Folha: descarta se o centroide do sub-triângulo está dentro do vão
            Vector3 center = (wa + wb + wc) / 3f;
            if (cutBox.Contains(center))
            {
                removed++;
                return;
            }
            EmitTri(a, b, c, dst, outV, outN, outU, outT);
        }

        private static void EmitTri(TriVert a, TriVert b, TriVert c, List<int> dst,
            List<Vector3> outV, List<Vector3> outN, List<Vector2> outU, List<Vector4> outT)
        {
            int idx = outV.Count;
            outV.Add(a.pos); outV.Add(b.pos); outV.Add(c.pos);
            if (outN != null) { outN.Add(a.norm); outN.Add(b.norm); outN.Add(c.norm); }
            if (outU != null) { outU.Add(a.uv); outU.Add(b.uv); outU.Add(c.uv); }
            if (outT != null) { outT.Add(a.tan); outT.Add(b.tan); outT.Add(c.tan); }
            dst.Add(idx); dst.Add(idx + 1); dst.Add(idx + 2);
        }

        // =========================================================================
        // 2. LOUNGE CORPORATIVO & ESTAÇÃO DE CAFÉ DO ESCRITÓRIO PCP (2º ANDAR)
        // =========================================================================

        public static void BuildPcpLoungeAndCoffeeBar(Transform parent, Vector3 cornerPos, float rotY,
            IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var lounge = new GameObject("Lounge_Cafe_Escritorio_PCP");
            lounge.transform.SetParent(parent, false);
            lounge.transform.position = cornerPos;
            lounge.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Tapete corporativo escuro delimitando o lounge
            Box("Tapete_Lounge", lounge.transform, new Vector3(0f, 0.012f, 0f), new Vector3(2.85f, 0.015f, 3.10f), p.OfficeFloor, false);

            // Sofá Corporativo em L (slate escuro + almofadas + pés metálicos finos)
            var sofa = new GameObject("Sofa_Corporativo_L");
            sofa.transform.SetParent(lounge.transform, false);
            sofa.transform.localPosition = new Vector3(0.75f, 0f, -0.35f);
            // Trecho principal encostado na parede Leste (+X) olhando para o interior (-X)
            Box("Base_Sofa_A",   sofa.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.78f, 0.20f, 2.10f), p.DarkFrame, true);
            Box("Assento_A1",    sofa.transform, new Vector3(-0.04f, 0.39f, -0.66f), new Vector3(0.70f, 0.13f, 0.64f), p.LockerSteel, false);
            Box("Assento_A2",    sofa.transform, new Vector3(-0.04f, 0.39f,  0.00f), new Vector3(0.70f, 0.13f, 0.64f), p.LockerSteel, false);
            Box("Assento_A3",    sofa.transform, new Vector3(-0.04f, 0.39f,  0.66f), new Vector3(0.70f, 0.13f, 0.64f), p.LockerSteel, false);
            Box("Encosto_A",     sofa.transform, new Vector3(0.32f, 0.62f, 0f), new Vector3(0.16f, 0.54f, 2.10f), p.DarkFrame, true);
            Box("Almof_Enc_1",   sofa.transform, new Vector3(0.20f, 0.62f, -0.66f), new Vector3(0.12f, 0.38f, 0.62f), p.Blue, false);
            Box("Almof_Enc_2",   sofa.transform, new Vector3(0.20f, 0.62f,  0.00f), new Vector3(0.12f, 0.38f, 0.62f), p.Blue, false);
            Box("Almof_Enc_3",   sofa.transform, new Vector3(0.20f, 0.62f,  0.66f), new Vector3(0.12f, 0.38f, 0.62f), p.Blue, false);
            Box("Braco_Norte",   sofa.transform, new Vector3(0f, 0.44f, -1.06f), new Vector3(0.78f, 0.42f, 0.12f), p.DarkFrame, false);
            // Chaise / retorno em L (lado Sul)
            Box("Base_Sofa_L",   sofa.transform, new Vector3(-0.68f, 0.24f, 0.68f), new Vector3(0.78f, 0.20f, 0.74f), p.DarkFrame, true);
            Box("Assento_L",     sofa.transform, new Vector3(-0.68f, 0.39f, 0.68f), new Vector3(0.72f, 0.13f, 0.68f), p.LockerSteel, false);
            Box("Encosto_L",     sofa.transform, new Vector3(-0.68f, 0.62f, 0.99f), new Vector3(0.78f, 0.54f, 0.14f), p.DarkFrame, true);
            // Pés inox slim
            float[] lx = { -0.32f, 0.32f };
            float[] lz = { -0.96f, 0.96f };
            foreach (float x in lx)
                foreach (float z in lz)
                    Cyl($"Pe_Sofa_{x}_{z}", sofa.transform, new Vector3(x, 0.07f, z), new Vector3(0.05f, 0.07f, 0.05f), p.Steel, false);

            // Mesa de Centro Baixa (Carvalho + Estrutura Preta + Catálogo/Xícara)
            var table = new GameObject("Mesa_Centro_PCP");
            table.transform.SetParent(lounge.transform, false);
            table.transform.localPosition = new Vector3(-0.42f, 0f, -0.45f);
            Box("Tampo_Centro", table.transform, new Vector3(0f, 0.40f, 0f), new Vector3(0.62f, 0.045f, 1.05f), p.DeskWood, true);
            Box("Estrutura_1",  table.transform, new Vector3(0f, 0.20f, -0.44f), new Vector3(0.56f, 0.38f, 0.04f), p.DarkFrame, false);
            Box("Estrutura_2",  table.transform, new Vector3(0f, 0.20f,  0.44f), new Vector3(0.56f, 0.38f, 0.04f), p.DarkFrame, false);
            Box("Revista_Lean", table.transform, new Vector3(0.04f, 0.43f, -0.18f), new Vector3(0.24f, 0.015f, 0.32f), p.CeilingWhite, false);
            Cyl("Xicara_Mesa",  table.transform, new Vector3(-0.10f, 0.46f, 0.24f), new Vector3(0.08f, 0.045f, 0.08f), p.CeilingWhite, false);

            // Balcão de Café & Espresso Corporativo encostado ao fundo do lounge
            var coffee = new GameObject("Estacao_Cafe_Espresso_PCP");
            coffee.transform.SetParent(lounge.transform, false);
            coffee.transform.localPosition = new Vector3(0.82f, 0f, 1.55f);
            Box("Balcao_Cafe_Base", coffee.transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.62f, 0.88f, 1.32f), p.DarkFrame, true);
            Box("Balcao_Cafe_Tampo", coffee.transform, new Vector3(0f, 0.90f, 0f), new Vector3(0.66f, 0.045f, 1.38f), p.DeskWood, true);
            // Máquina de Café Espresso Profissional (aço escovado + reservatório + bico + painel LED)
            Box("Espresso_Corpo",  coffee.transform, new Vector3(0.06f, 1.14f, -0.25f), new Vector3(0.36f, 0.44f, 0.34f), p.MonitorDark, false);
            Box("Espresso_Frente", coffee.transform, new Vector3(-0.12f, 1.18f, -0.25f), new Vector3(0.03f, 0.36f, 0.30f), p.Steel, false);
            Box("Espresso_LED",    coffee.transform, new Vector3(-0.14f, 1.30f, -0.25f), new Vector3(0.015f, 0.06f, 0.18f), p.ScreenGlow, false);
            Box("Espresso_Bandeja",coffee.transform, new Vector3(-0.16f, 0.95f, -0.25f), new Vector3(0.14f, 0.04f, 0.28f), p.Steel, false);
            Cyl("Espresso_Xicara", coffee.transform, new Vector3(-0.16f, 1.01f, -0.25f), new Vector3(0.075f, 0.045f, 0.075f), p.CeilingWhite, false);
            // Garrafa térmica + pilha de copos + porta-sachês
            Cyl("Garrafa_Termica", coffee.transform, new Vector3(0.02f, 1.08f, 0.22f), new Vector3(0.13f, 0.16f, 0.13f), p.Steel, false);
            Cyl("Copos_Pilha",     coffee.transform, new Vector3(-0.08f, 1.03f, 0.44f), new Vector3(0.08f, 0.11f, 0.08f), p.CeilingWhite, false);
            Box("Porta_Saches",    coffee.transform, new Vector3(0.08f, 0.96f, 0.45f), new Vector3(0.16f, 0.08f, 0.18f), p.DarkFrame, false);
            // Placa discreta na parede acima da estação de café
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(coffee.transform, "Placa_Espaco_Cafe",
                new Vector3(0.30f, 1.75f, 0f), 90f, "ESPAÇO CAFÉ & LOUNGE · PCP", new Color(0.18f, 0.24f, 0.32f), 1.15f, 0.26f, false, p);
        }

        // =========================================================================
        // 3. DISPENSER AUTOMÁTICO REALISTA DE EPIs NR-06 (ZERO MESA / ZERO CUBOS!)
        // =========================================================================

        public static GameObject BuildRealisticEpiDispenser(Transform parent, Vector3 worldPos, float rotY,
            GameObject gateB1, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var dispRoot = new GameObject("Estacao_Vestiario_NR06");
            dispRoot.transform.SetParent(parent, false);
            dispRoot.transform.position = worldPos;
            dispRoot.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Usa o gabinete industrial PBR real Controller_1.prefab (Unity Factory) como corpo principal do Dispenser Automático!
            var realCabinet = IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab(
                $"{UfBgPref}/Controller_1.prefab", "Gabinete_Industrial_Dispenser_Real",
                dispRoot.transform, new Vector3(-0.62f, 0f, 0f), 0f, 1.15f, true);

            // Módulo Vending Automático de EPIs ao lado com leitor de crachá, gaveta de retirada e tela touchscreen 4K!
            var vending = new GameObject("Maquina_Dispenser_EPI_NR06");
            vending.transform.SetParent(dispRoot.transform, false);
            vending.transform.localPosition = new Vector3(0.52f, 0f, 0f);

            Box("Corpo_Aco_Escuro",   vending.transform, new Vector3(0f, 1.05f, 0f),      new Vector3(1.18f, 2.10f, 0.72f), p.DarkFrame, true);
            Box("Lateral_Inox_Esq",   vending.transform, new Vector3(-0.58f, 1.05f, 0.02f), new Vector3(0.05f, 2.08f, 0.74f), p.Steel, false);
            Box("Lateral_Inox_Dir",   vending.transform, new Vector3( 0.58f, 1.05f, 0.02f), new Vector3(0.05f, 2.08f, 0.74f), p.Steel, false);
            Box("Topo_Faixa_Azul",    vending.transform, new Vector3(0f, 2.02f, 0.365f),  new Vector3(1.12f, 0.16f, 0.03f), p.Blue, false);
            Box("Painel_Touch_Mold",  vending.transform, new Vector3(0f, 1.38f, 0.365f),  new Vector3(0.96f, 0.94f, 0.04f), p.MonitorDark, false);
            Box("Leitor_Cracha_RFID", vending.transform, new Vector3(0.40f, 0.80f, 0.38f), new Vector3(0.16f, 0.22f, 0.04f), p.Cyan, false);
            Box("Bandeja_Retirada",   vending.transform, new Vector3(-0.08f, 0.44f, 0.35f), new Vector3(0.76f, 0.36f, 0.12f), p.MonitorDark, false);
            Box("Tampa_Retirada_Acr", vending.transform, new Vector3(-0.08f, 0.48f, 0.41f), new Vector3(0.72f, 0.28f, 0.02f), p.AcrylicClear, false);
            Box("LED_Status_Verde",   vending.transform, new Vector3(-0.08f, 0.64f, 0.38f), new Vector3(0.74f, 0.025f, 0.02f), p.Green, false);
            Box("Rodape_Base_Aco",    vending.transform, new Vector3(0f, 0.07f, 0.02f),   new Vector3(1.22f, 0.14f, 0.76f), p.Steel, false);

            // Tela Touchscreen HD 4K World-Space mostrando catálogo NR-06 com CAs e instrução [E]!
            BuildEpiDispenserTouchscreen(vending.transform, new Vector3(0f, 1.38f, 0.392f), 0.90f, 0.88f);

            // Se Controller_1 não existir no projeto, espelha um segundo módulo de armário dispenser acoplado
            if (realCabinet == null)
            {
                Box("Modulo_Estoque_EPI_Aux", dispRoot.transform, new Vector3(-0.62f, 1.05f, 0f), new Vector3(0.98f, 2.10f, 0.72f), p.LockerSteel, true);
            }

            // Iluminação focal convidativa no Dispenser
            var lightGo = new GameObject("Luz_Dispenser_EPI");
            lightGo.transform.SetParent(dispRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(0.3f, 2.35f, 0.95f);
            var pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(0.22f, 0.84f, 1.0f);
            pl.intensity = 2.8f;
            pl.range = 5.5f;
            pl.shadows = LightShadows.None;

            // Interação [E] DIRETAMENTE na máquina (ponto de interação na frente do leitor!)
            var inter = dispRoot.AddComponent<MvpInteractable>();
            inter.kind = InteractableKind.VestiarioNr06;
            inter.itemId = "Trigger_Vestiario";
            inter.displayLabel = "Dispenser Automático de EPIs (NR-06) · Retirar Kit Completo";
            inter.interactRadius = 3.8f;
            inter.gateToUnlock = gateB1;

            var marker = dispRoot.AddComponent<DiegeticStationMarker>();
            marker.ringRadius = 1.15f;
            return dispRoot;
        }

        private static void BuildEpiDispenserTouchscreen(Transform parent, Vector3 localPos, float width, float height)
        {
            var cGo = new GameObject("Tela_Touchscreen_EPI_NR06");
            cGo.transform.SetParent(parent, false);
            cGo.transform.localPosition = localPos;
            cGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var rt = cGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560f, 540f);
            rt.localScale = new Vector3(width / 560f, height / 540f, 1f);

            var bg = cGo.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.09f, 0.14f, 1f);
            bg.raycastTarget = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Header azul SENAI
            var hdr = new GameObject("Header");
            hdr.transform.SetParent(cGo.transform, false);
            var hdrImg = hdr.AddComponent<Image>();
            hdrImg.color = new Color(0.08f, 0.42f, 0.78f, 1f);
            hdrImg.raycastTarget = false;
            var hRt = hdr.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 0.82f); hRt.anchorMax = new Vector2(1f, 1f);
            hRt.offsetMin = Vector2.zero; hRt.offsetMax = Vector2.zero;

            var hTxtGo = new GameObject("Title");
            hTxtGo.transform.SetParent(hdr.transform, false);
            var hTxt = hTxtGo.AddComponent<Text>();
            hTxt.font = font; hTxt.fontStyle = FontStyle.Bold; hTxt.fontSize = 24;
            hTxt.color = Color.white; hTxt.alignment = TextAnchor.MiddleCenter;
            hTxt.raycastTarget = false;
            hTxt.text = "DISPENSER AUTOMÁTICO · NR-06\nCONTROLE BIOMÉTRICO DE EPIs";
            Stretch(hTxtGo.GetComponent<RectTransform>(), 8f, 8f, 4f, 4f);

            // Inventário limpo com CA real
            var body = new GameObject("Body");
            body.transform.SetParent(cGo.transform, false);
            var bTxt = body.AddComponent<Text>();
            bTxt.font = font; bTxt.fontSize = 21; bTxt.lineSpacing = 1.45f;
            bTxt.color = new Color(0.88f, 0.96f, 1f); bTxt.alignment = TextAnchor.UpperLeft;
            bTxt.raycastTarget = false;
            bTxt.text =
                "• [01] CAPACETE CLASSE B\n     CA 31469  |  ESTOQUE: OK\n" +
                "• [02] CALÇADO SEGURANÇA COMPOSITE\n     CA 42108  |  ESTOQUE: OK\n" +
                "• [03] ÓCULOS POLICARBONATO INCOLOR\n     CA 11268  |  ESTOQUE: OK\n" +
                "• [04] PROTETOR AURICULAR 19 dB\n     CA 14235  |  ESTOQUE: OK";
            var bRt = body.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.16f); bRt.anchorMax = new Vector2(1f, 0.80f);
            bRt.offsetMin = new Vector2(22f, 8f); bRt.offsetMax = new Vector2(-18f, -10f);

            // Rodapé CTA verde
            var ftr = new GameObject("Footer");
            ftr.transform.SetParent(cGo.transform, false);
            var ftrImg = ftr.AddComponent<Image>();
            ftrImg.color = new Color(0.08f, 0.58f, 0.34f, 1f);
            ftrImg.raycastTarget = false;
            var fRt = ftr.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f); fRt.anchorMax = new Vector2(1f, 0.15f);
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;

            var fTxtGo = new GameObject("CTA");
            fTxtGo.transform.SetParent(ftr.transform, false);
            var fTxt = fTxtGo.AddComponent<Text>();
            fTxt.font = font; fTxt.fontStyle = FontStyle.Bold; fTxt.fontSize = 22;
            fTxt.color = Color.white; fTxt.alignment = TextAnchor.MiddleCenter;
            fTxt.raycastTarget = false;
            fTxt.text = "PRESSIONE [E] PARA RETIRAR KIT NR-06";
            Stretch(fTxtGo.GetComponent<RectTransform>(), 8f, 8f, 4f, 4f);
        }

        // =========================================================================
        // 4. DEPARTAMENTO DE MANUTENÇÃO COMPLETO SOB O MEZANINO + LOTO 380V + MARCOS
        // =========================================================================

        public static void BuildUnderMezzanineMaintenanceDept(Transform parent, SimulationRunner runner,
            JotaRadioClient jota, RuntimeAnimatorController acIdle, RuntimeAnimatorController acStand,
            IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var maint = new GameObject("Departamento_Manutencao_Sob_Mezanino");
            maint.transform.SetParent(parent, false);

            // Área sob o mezanino: X ∈ [-37.8 .. -30.8], Z ∈ [-19.0 .. -5.2] (altura livre 2.95m!)
            // Faixa de demarcação limpa laranja/cinza + iluminação interna sob o mezanino
            Box("Piso_Oficina_Manutencao", maint.transform, new Vector3(-34.4f, 0.012f, -12.0f), new Vector3(7.0f, 0.015f, 13.8f), p.OfficeFloor, false);
            BuildFloorBorder(maint.transform, "Borda_Manutencao_Mezanino", new Vector3(-34.4f, 0.016f, -12.0f), 7.1f, 13.9f, p.Yellow);

            for (int i = 0; i < 2; i++)
            {
                var mlGo = new GameObject($"Luz_Manutencao_SobMez_{i + 1}");
                mlGo.transform.SetParent(maint.transform, false);
                mlGo.transform.position = new Vector3(-34.2f, 2.75f, -15.5f + i * 6.8f);
                var ml = mlGo.AddComponent<Light>();
                ml.type = LightType.Point;
                ml.color = new Color(0.96f, 0.98f, 1.0f);
                ml.intensity = 7.5f;
                ml.range = 11.5f;
                ml.shadows = LightShadows.None;
            }

            // Placa de fachada na viga do mezanino identificando o Departamento de Manutenção
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(maint.transform, "Placa_Depto_Manutencao_Mezanino",
                new Vector3(-30.5f, 2.72f, -11.8f), -90f,
                "S5 · MANUTENÇÃO INDUSTRIAL & LOTO (NR-10/12)",
                new Color(0.76f, 0.24f, 0.08f), 4.6f, 0.46f, false, p);

            // 1. Bancadas de Manutenção Industriais reais encostadas na parede Oeste sob o mezanino
            SpawnCleanPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Manutencao_Mecanica", maint.transform,
                new Vector3(-36.6f, 0f, -16.4f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            SpawnCleanPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Manutencao_Eletrica", maint.transform,
                new Vector3(-36.6f, 0f, -12.6f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            SpawnCleanPrefab($"{WpPref}/StackingTote.prefab", "Caixa_Ferramentas_Mec_1", maint.transform,
                new Vector3(-36.6f, 0.88f, -16.7f), Quaternion.identity, Vector3.one * 0.85f);
            SpawnCleanPrefab($"{UwBgPref}/PlasticBox_A.prefab", "Caixa_Pecas_Eletricas", maint.transform,
                new Vector3(-36.6f, 0.88f, -12.5f), Quaternion.identity, Vector3.one * 0.85f);

            // Item #3: 3 Estantes Industriais encostadas APENAS na parede Oeste (100% livres da tela CMMS 4K na parede Norte!)
            // com caixas KLT exatamente centralizadas nos decks reais da BoltlessShelvingUnit (X=0.25/0.65, Y=0.503/0.923, Z=-0.22)!
            float[] shelfZs = { -14.6f, -10.6f, -8.2f };
            for (int i = 0; i < shelfZs.Length; i++)
            {
                Vector3 sp = new Vector3(-36.9f, 0f, shelfZs[i]);
                Quaternion sr = Quaternion.Euler(0f, 90f, 0f);
                var sh = SpawnCleanPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", $"Estante_Almox_Manut_{i + 1}", maint.transform, sp, sr, Vector3.one);
                if (sh != null)
                {
                    SpawnCleanPrefab($"{WpPref}/StackingTote.prefab", $"Tote_Manut_{i}_A", sh.transform, new Vector3(0.25f, 0.503f, -0.22f), Quaternion.identity, Vector3.one * 0.72f);
                    SpawnCleanPrefab($"{WpPref}/StackingTote.prefab", $"Tote_Manut_{i}_B", sh.transform, new Vector3(0.65f, 0.503f, -0.22f), Quaternion.identity, Vector3.one * 0.72f);
                    SpawnCleanPrefab($"{UwBgPref}/PlasticBox_B.prefab", $"Box_Manut_{i}_C", sh.transform, new Vector3(0.45f, 0.923f, -0.22f), Quaternion.identity, Vector3.one * 0.74f);
                }
            }

            // 3. Gabinete Industrial Alto de Comando CLP (Controller_1 — removido Controller_2 pequeno!)
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Painel_Diagnostico_CLP_Manut",
                maint.transform, new Vector3(-32.0f, 0f, -18.2f), 0f, 1.55f, true);

            // 4. Carrinhos móveis de manutenção (Trolley + Cart + Wagon) organizados dentro da oficina!
            SpawnCleanPrefab($"{UwBgPref}/Trolley.prefab", "Carrinho_Manutencao_Preventiva", maint.transform,
                new Vector3(-32.8f, 0f, -13.4f), Quaternion.Euler(0f, -35f, 0f), Vector3.one);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Cart.prefab", "Carrinho_Ferramentas_LOTO_Real",
                maint.transform, new Vector3(-32.8f, 0f, -8.5f), 90f, 1.45f, true);

            // 5. Painel Master de Ordens de Manutenção & LOTO 4K montado na parede Norte sob o mezanino
            IndustrialFactoryDetailsBuilder.BuildCanvasIhmMonitor(maint.transform, "Painel_CMMS_Manutencao_4K",
                new Vector3(-34.8f, 1.65f, -18.85f), 180f, 2.25f, 1.05f, runner, "SCADA_GLOBAL", p);

            // 6. Subestação Elétrica LOTO 380V limpa e realista na parede Oeste (3 gabinetes industriais altos Controller_1!)
            var sub = new GameObject("Subestacao_LOTO_380V_Real");
            sub.transform.SetParent(maint.transform, false);
            Box("Tapete_Isolante_NR10", sub.transform, new Vector3(-35.2f, 0.015f, 4.0f), new Vector3(1.8f, 0.02f, 5.6f), p.DarkFrame, false);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Quadro_Geral_380V_A",
                sub.transform, new Vector3(-37.2f, 0f, 2.4f), 90f, 1.65f, true);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Quadro_Geral_380V_B",
                sub.transform, new Vector3(-37.2f, 0f, 4.1f), 90f, 1.65f, true);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Quadro_Automacao_NR12",
                sub.transform, new Vector3(-37.2f, 0f, 5.8f), 90f, 1.65f, true);
            SpawnCleanPrefab($"{WpPref}/BlankAFrameSign.prefab", "Cavalete_NR10_LOTO", sub.transform,
                new Vector3(-34.2f, 0f, 2.2f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);

            // Estação de Compressor & Ar Comprimido Realista (Line_09.prefab ou gabinete alto Controller_1 — nunca pedestal pequeno!)
            var compUnit = IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Line_09.prefab", "Unidade_Ar_Comprimido_NR13_Real",
                sub.transform, new Vector3(-36.4f, 0f, 10.6f), 90f, 2.8f, true);
            if (compUnit == null)
            {
                compUnit = IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Unidade_Ar_Comprimido_NR13_Real",
                    sub.transform, new Vector3(-36.4f, 0f, 10.6f), 90f, 1.8f, true);
            }
            if (compUnit != null)
            {
                var compInt = compUnit.AddComponent<MvpInteractable>();
                compInt.kind = InteractableKind.MachineInspectCompressor;
                compInt.itemId = "Maquina_Compressor_NR13";
                compInt.displayLabel = "Unidade de Ar Comprimido (NR-13) · Inspecionar Pressão / Temp";
                compInt.interactRadius = 3.4f;
            }
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(sub.transform, "Placa_NR10_Subestacao_Oeste",
                new Vector3(-37.4f, 3.05f, 4.2f), -90f,
                "PERIGO · ALTA TENSÃO 380V\nBLOQUEIO LOTO OBRIGATÓRIO (NR-10 / NR-12)",
                new Color(0.86f, 0.56f, 0.04f), 2.35f, 0.58f, false, p);

            // Estação interativa LOTO posicionada exatamente em frente ao Quadro 380V real!
            var stB5Loto = new GameObject("Estacao_B5_LOTO_380V");
            stB5Loto.transform.SetParent(sub.transform, false);
            stB5Loto.transform.localPosition = new Vector3(-35.2f, 0f, 4.2f);
            var lotoAlert = Box("Sinalizador_Energizado_380V", stB5Loto.transform, new Vector3(-1.3f, 2.45f, 0f), new Vector3(0.32f, 0.32f, 0.32f), p.Red, false);
            var lotoSafe = Box("Sinalizador_LOTO_EnergiaZero", stB5Loto.transform, new Vector3(-1.3f, 2.45f, 0f), new Vector3(0.32f, 0.32f, 0.32f), p.Green, false);
            lotoSafe.SetActive(false);

            var intLoto = stB5Loto.AddComponent<MvpInteractable>();
            intLoto.kind = InteractableKind.B5Loto;
            intLoto.itemId = "B5_LOTO";
            intLoto.displayLabel = "Bloco 3/5 · Painel 380V — Bloqueio LOTO (4 Passos NR-10/12)";
            intLoto.interactRadius = 3.4f;
            intLoto.problemVisual = lotoAlert;
            intLoto.fixedVisual = lotoSafe;
            var lotoMarker = stB5Loto.AddComponent<DiegeticStationMarker>();
            lotoMarker.ringRadius = 1.15f;

            // 7. Técnico de Manutenção trabalhando na bancada + Líder de Manutenção MARCOS (NPC conversável!)
            MvpFactorySceneGenerator.SpawnStyledWorker("Tecnico_Manutencao_Andre", maint.transform,
                new Vector3(-35.5f, 0f, -16.2f), Quaternion.Euler(0f, -90f, 0f),
                new Color(0.32f, 0.38f, 0.46f), new Color(0.86f, 0.18f, 0.14f), acIdle, false, false, false);

            var marcos = MvpFactorySceneGenerator.SpawnStyledWorker("NPC_Manutencao", maint.transform,
                new Vector3(-31.8f, 0f, -10.8f), Quaternion.Euler(0f, 88f, 0f),
                new Color(0.68f, 0.22f, 0.16f), new Color(0.92f, 0.20f, 0.16f), acStand, true, false, false);
            if (marcos != null)
            {
                var mInt = marcos.AddComponent<MvpInteractable>();
                mInt.kind = InteractableKind.ChefiaNpc;
                mInt.itemId = "NPC_Manutencao";
                mInt.displayLabel = "Falar com Marcos (Líder de Manutenção & LOTO)";
                mInt.interactRadius = 3.2f;
                mInt.npcPersona = "Marcos (Líder de Manutenção & LOTO)";
                mInt.jotaClient = jota;
            }
        }

        // =========================================================================
        // 5. GALPÃO 2 — CENTRO LOGÍSTICO INTEGRADO (68x44m CONECTADO A LESTE!)
        // =========================================================================

        public static void BuildLogisticsHall2(Transform root, float hall1MaxX, float hallMinZ, float hallMaxZ,
            SimulationRunner runner, JotaRadioClient jota, RuntimeAnimatorController acIdle, RuntimeAnimatorController acTablet,
            RuntimeAnimatorController acWalk, IndustrialFactoryDetailsBuilder.DetailPalette p,
            Material floorEpoxy, Material wallConcrete, Material wallCorrugated, Material roofDeck, Material steelCol,
            Material skylightGlass, Material orangeMat, Material violetMat)
        {
            var g2 = new GameObject("Galpao2_Centro_Logistico_Integrado");
            g2.transform.SetParent(root, false);

            float g2MinX = hall1MaxX;
            float g2Width = 68.0f;
            float g2MaxX = g2MinX + g2Width;
            float g2MidX = (g2MinX + g2MaxX) * 0.5f;
            float g2Depth = hallMaxZ - hallMinZ;
            float g2MidZ = (hallMinZ + hallMaxZ) * 0.5f;

            // --- A) ARQUITETURA COMPLETA DO GALPÃO 2 (PISO, PAREDES, COBERTURA, CLARABOIAS, ILUMINAÇÃO) ---
            Box("Piso_Epoxi_Galpao2", g2.transform, new Vector3(g2MidX, -0.25f, g2MidZ), new Vector3(g2Width + 1.0f, 0.5f, g2Depth + 1.0f), floorEpoxy, true);

            // Parede Norte e Sul completas
            BuildLayeredWall(g2.transform, "G2_Parede_Norte", new Vector3(g2MidX, 0f, hallMinZ), g2Width + 0.6f, 0f, wallConcrete, wallCorrugated, p.Yellow);
            BuildLayeredWall(g2.transform, "G2_Parede_Sul",   new Vector3(g2MidX, 0f, hallMaxZ), g2Width + 0.6f, 0f, wallConcrete, wallCorrugated, p.Yellow);

            // Parede Oeste (divisa com Galpão 1) aberta no vão central Z ∈ [-4.8 .. +13.2] (18m de passagem livre!)
            float passMinZ = -4.8f;
            float passMaxZ = 13.2f;
            float westNorthLen = Mathf.Max(1f, passMinZ - hallMinZ);
            float westSouthLen = Mathf.Max(1f, hallMaxZ - passMaxZ);
            BuildLayeredWall(g2.transform, "G2_Parede_Oeste_Norte", new Vector3(g2MinX, 0f, (hallMinZ + passMinZ) * 0.5f), westNorthLen, 90f, wallConcrete, wallCorrugated, p.Yellow);
            BuildLayeredWall(g2.transform, "G2_Parede_Oeste_Sul",   new Vector3(g2MinX, 0f, (passMaxZ + hallMaxZ) * 0.5f), westSouthLen, 90f, wallConcrete, wallCorrugated, p.Yellow);
            // Verga superior acima da passagem (Y = 5.2 .. 9.3m) + pórtico estrutural amarelo/escuro!
            Box("Verga_Passagem_G1_G2", g2.transform, new Vector3(g2MinX, 7.25f, (passMinZ + passMaxZ) * 0.5f), new Vector3(0.45f, 4.1f, passMaxZ - passMinZ + 0.4f), wallCorrugated, true);
            Box("Batente_Passagem_N",   g2.transform, new Vector3(g2MinX, 2.6f, passMinZ), new Vector3(0.55f, 5.2f, 0.35f), p.Yellow, true);
            Box("Batente_Passagem_S",   g2.transform, new Vector3(g2MinX, 2.6f, passMaxZ), new Vector3(0.55f, 5.2f, 0.35f), p.Yellow, true);
            Box("Viga_Portal_Topo",     g2.transform, new Vector3(g2MinX, 5.25f, (passMinZ + passMaxZ) * 0.5f), new Vector3(0.58f, 0.32f, passMaxZ - passMinZ + 0.6f), p.DarkFrame, false);

            // Placa dupla-face gigante no Pórtico de Integração entre Galpão 1 e Galpão 2!
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(g2.transform, "Placa_Portal_Integracao_G1_G2",
                new Vector3(g2MinX, 5.65f, 4.2f), 90f,
                "← GALPÃO 1: PRODUÇÃO, QUALIDADE & MANUTENÇÃO   |   GALPÃO 2: CENTRO LOGÍSTICO INTEGRADO →",
                new Color(0.08f, 0.36f, 0.68f), 11.5f, 0.85f, false, p);

            // Parede Leste com 5 VÃOS REAIS DE DOCAS (Z = -13, -6, +2, +9, +15.5) deixando ver os caminhões acoplados!
            float[] dockZs = { -13.0f, -6.0f, 2.0f, 9.0f, 15.5f };
            float dockW = 3.2f;
            float dockH = 3.6f;
            // Painel contínuo superior acima das docas (Y = 3.6 .. 9.3m)
            Box("G2_Leste_Superior", g2.transform, new Vector3(g2MaxX, 6.45f, g2MidZ), new Vector3(0.38f, 5.7f, g2Depth + 0.4f), wallCorrugated, true);
            // Pilares de parede entre os 5 vãos de doca
            float cursorZ = hallMinZ;
            for (int d = 0; d < dockZs.Length; d++)
            {
                float dMin = dockZs[d] - dockW * 0.5f;
                float dMax = dockZs[d] + dockW * 0.5f;
                if (dMin - cursorZ > 0.25f)
                {
                    float segLen = dMin - cursorZ;
                    Box($"G2_Leste_Pilar_{d}", g2.transform, new Vector3(g2MaxX, dockH * 0.5f, (cursorZ + dMin) * 0.5f),
                        new Vector3(0.42f, dockH, segLen), wallConcrete, true);
                }
                cursorZ = dMax;
            }
            if (hallMaxZ - cursorZ > 0.25f)
            {
                Box("G2_Leste_Pilar_Final", g2.transform, new Vector3(g2MaxX, dockH * 0.5f, (cursorZ + hallMaxZ) * 0.5f),
                    new Vector3(0.42f, dockH, hallMaxZ - cursorZ), wallConcrete, true);
            }

            // Item #22: Cobertura metálica 100% CONTÍNUA e VEDADA de parede a parede (ZERO frestas de céu azul!)
            // + 3 faixas de claraboias LED/translúcidas embutidas sob a cobertura com moldura metálica!
            Box("G2_Telhado_Continuo_Vedado", g2.transform, new Vector3(g2MidX, 9.42f, g2MidZ),
                new Vector3(g2Width + 1.2f, 0.22f, g2Depth + 1.2f), roofDeck, false);
            float[] skyZs = { -11.5f, 0.5f, 12.0f };
            foreach (float sz in skyZs)
            {
                Box($"G2_Claraboia_Moldura_{sz:0}", g2.transform, new Vector3(g2MidX, 9.30f, sz), new Vector3(g2Width - 2.6f, 0.08f, 3.05f), p.DarkFrame, false);
                var sky = Box($"G2_Claraboia_Difusor_{sz:0}", g2.transform, new Vector3(g2MidX, 9.25f, sz), new Vector3(g2Width - 3.0f, 0.05f, 2.75f), skylightGlass, false);
                sky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            // Terças longitudinais e treliças metálicas + pilares laterais
            for (float tx = g2MinX + 6f; tx <= g2MaxX - 4f; tx += 10f)
            {
                Box($"G2_Trelica_Top_{tx:0}", g2.transform, new Vector3(tx, 9.05f, g2MidZ), new Vector3(0.28f, 0.26f, g2Depth - 0.6f), steelCol, false);
                Box($"G2_Pilar_N_{tx:0}", g2.transform, new Vector3(tx, 4.6f, hallMinZ + 0.45f), new Vector3(0.42f, 9.2f, 0.42f), steelCol, true);
                Box($"G2_Prot_N_{tx:0}",  g2.transform, new Vector3(tx, 0.55f, hallMinZ + 0.45f), new Vector3(0.54f, 1.1f, 0.54f), p.Yellow, false);
                Box($"G2_Pilar_S_{tx:0}", g2.transform, new Vector3(tx, 4.6f, hallMaxZ - 0.45f), new Vector3(0.42f, 9.2f, 0.42f), steelCol, true);
                Box($"G2_Prot_S_{tx:0}",  g2.transform, new Vector3(tx, 0.55f, hallMaxZ - 0.45f), new Vector3(0.54f, 1.1f, 0.54f), p.Yellow, false);
            }

            // Iluminação High-Bay + Light Probes + 3 Reflection Probes no Galpão 2
            float[] g2Lx = { g2MinX + 10f, g2MinX + 26f, g2MinX + 42f, g2MinX + 58f };
            float[] g2Lz = { -11f, 2f, 14f };
            foreach (float x in g2Lx)
            {
                foreach (float z in g2Lz)
                {
                    var plGo = new GameObject($"G2_BayLight_{x:0}_{z:0}");
                    plGo.transform.SetParent(g2.transform, false);
                    plGo.transform.position = new Vector3(x, 7.6f, z);
                    var pl = plGo.AddComponent<Light>();
                    pl.type = LightType.Point;
                    pl.color = new Color(0.96f, 0.98f, 1.0f);
                    pl.intensity = 20f;
                    pl.range = 14.5f;
                    pl.shadows = LightShadows.None;
                }
            }

            var lp2Go = new GameObject("LightProbeGroup_Galpao2");
            lp2Go.transform.SetParent(g2.transform, false);
            var lpg2 = lp2Go.AddComponent<LightProbeGroup>();
            var lp2 = new List<Vector3>(60);
            for (int ix = 0; ix < 6; ix++)
            {
                float px = Mathf.Lerp(g2MinX + 6f, g2MaxX - 6f, ix / 5f);
                for (int iz = 0; iz < 5; iz++)
                {
                    float pz = Mathf.Lerp(hallMinZ + 4f, hallMaxZ - 4f, iz / 4f);
                    lp2.Add(new Vector3(px, 1.5f, pz));
                    lp2.Add(new Vector3(px, 4.4f, pz));
                }
            }
            lpg2.probePositions = lp2.ToArray();

            float[] g2ProbesX = { g2MinX + 14f, g2MidX, g2MaxX - 14f };
            for (int i = 0; i < g2ProbesX.Length; i++)
            {
                var pGo = new GameObject($"ReflectionProbe_G2_{i + 1}");
                pGo.transform.SetParent(g2.transform, false);
                pGo.transform.position = new Vector3(g2ProbesX[i], 3.2f, g2MidZ);
                var rp = pGo.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Realtime;
                rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                rp.resolution = 256;
                rp.boxProjection = true;
                rp.size = new Vector3(26f, 10.5f, g2Depth + 2f);
                rp.intensity = 0.85f;
                rp.blendDistance = 2.0f;
            }

            // Faixas amarelas contínuas vindas da Passagem do Galpão 1 até o coração do Galpão 2!
            Box("G2_Faixa_Norte_A", g2.transform, new Vector3(g2MinX + 26f, 0.015f, -4.5f), new Vector3(54f, 0.01f, 0.14f), p.Yellow, false);
            Box("G2_Faixa_Norte_B", g2.transform, new Vector3(g2MinX + 26f, 0.015f, -2.0f), new Vector3(54f, 0.01f, 0.14f), p.Yellow, false);
            Box("G2_Faixa_Sul_A",   g2.transform, new Vector3(g2MinX + 26f, 0.015f, 10.5f), new Vector3(54f, 0.01f, 0.14f), p.Yellow, false);
            Box("G2_Faixa_Sul_B",   g2.transform, new Vector3(g2MinX + 26f, 0.015f, 13.0f), new Vector3(54f, 0.01f, 0.14f), p.Yellow, false);

            // Item #20: Faixa de Pedestre Zebrada com listras PARALELAS às linhas amarelas (empilhadas transversalmente em Z!)
            var cw2 = new GameObject("G2_Faixa_Pedestre");
            cw2.transform.SetParent(g2.transform, false);
            cw2.transform.position = new Vector3(g2MinX + 16.5f, 0.015f, -3.25f);
            for (int s = -2; s <= 2; s++)
                Box($"Listra_{s + 3}", cw2.transform, new Vector3(0f, 0f, s * 0.44f), new Vector3(1.95f, 0.008f, 0.24f), p.CeilingWhite, false);

            // --- B) Itens #15 & #18: 4 RUAS LONGAS DE PORTA-PALETES (9 VÃOS = 24,3 m!) COM PALETES 100% APOIADOS NAS LONGARINAS! ---
            float rackStartX = g2MinX + 18.5f; // X ≈ 57.5 .. 81.8 (9 vãos completos de 2,70m, deixando 13 m livres até as docas!)
            const int rackBays = 9;
            BuildFull3LevelPalletRackRun(g2.transform, "G2_RackRun_RuaA_Recebimento",  new Vector3(rackStartX, 0f, -16.5f), 0f, rackBays, 0);
            BuildFull3LevelPalletRackRun(g2.transform, "G2_RackRun_RuaB_Armazenagem",  new Vector3(rackStartX, 0f, -10.5f), 0f, rackBays, 1);
            BuildFull3LevelPalletRackRun(g2.transform, "G2_RackRun_RuaC_PickingFIFO",  new Vector3(rackStartX, 0f,   2.8f), 0f, rackBays, 2);
            BuildFull3LevelPalletRackRun(g2.transform, "G2_RackRun_RuaD_Expedicao",    new Vector3(rackStartX, 0f,   8.0f), 0f, rackBays, 3);

            // Item #14: Placas de Endereçamento montadas LIMPO acima da viga superior (Y = 6.65m, centradas em Z = ruaZ - 0.55m — ZERO recorte nas longarinas!)
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(g2.transform, "G2_End_RuaA", new Vector3(rackStartX - 0.2f, 6.65f, -17.05f), -90f, "RUA A · RECEBIMENTO · NÍVEIS 01–04", new Color(0.10f, 0.30f, 0.56f), 2.35f, 0.46f, true, p);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(g2.transform, "G2_End_RuaB", new Vector3(rackStartX - 0.2f, 6.65f, -11.05f), -90f, "RUA B · ARMAZENAGEM FIFO · 01–04",   new Color(0.10f, 0.30f, 0.56f), 2.35f, 0.46f, true, p);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(g2.transform, "G2_End_RuaC", new Vector3(rackStartX - 0.2f, 6.65f,   2.25f), -90f, "RUA C · SUPERMERCADO KANBAN · 01–04",new Color(0.08f, 0.48f, 0.34f), 2.35f, 0.46f, true, p);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(g2.transform, "G2_End_RuaD", new Vector3(rackStartX - 0.2f, 6.65f,   7.45f), -90f, "RUA D · EXPEDIÇÃO PRONTA · 01–04",   new Color(0.76f, 0.38f, 0.06f), 2.35f, 0.46f, true, p);

            // Placas aéreas de macro-setores do Galpão 2 elevadas com folga (Y = 6.9m) sobre corredores livres
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(g2.transform, "Placa_G2_Picking",     new Vector3(g2MinX + 9.5f,  6.4f, -11.5f), 180f, "LOGÍSTICA · PICKING & KANBAN FIFO", new Color(0.08f, 0.54f, 0.32f), 4.6f, 0.72f, true, p);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(g2.transform, "Placa_G2_Armazenagem", new Vector3(rackStartX + 12.0f, 7.1f, -3.6f), 0f, "ARMAZENAMENTO VERTICAL · PORTA-PALETES (RUAS A–D)", new Color(0.10f, 0.36f, 0.72f), 5.8f, 0.74f, true, p);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(g2.transform, "Placa_G2_Recebimento", new Vector3(g2MaxX - 10.5f, 6.4f, -9.5f),  90f, "DOCAS 01–02 · RECEBIMENTO & CONFERÊNCIA NF", new Color(0.12f, 0.42f, 0.76f), 5.0f, 0.72f, true, p);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(g2.transform, "Placa_G2_Expedicao",   new Vector3(g2MaxX - 10.5f, 6.4f,  9.5f),  90f, "DOCAS 03–05 · EXPEDIÇÃO & EMPILHADEIRA NR-11", new Color(0.84f, 0.42f, 0.06f), 5.2f, 0.72f, true, p);

            // --- C) ÁREA DE PICKING, SUPERMERCADO KANBAN 4K & ALMOXARIFADO (Oeste-Norte do Galpão 2) ---
            float pickX = g2MinX + 9.5f;
            BuildFloorBorder(g2.transform, "Borda_G2_Picking", new Vector3(pickX, 0.016f, -12.0f), 13.5f, 10.5f, p.Green);

            // Flow-Racks / Estantes de Picking com caixas KLT exatamente centralizadas nos decks!
            for (int f = 0; f < 3; f++)
            {
                var sh = SpawnCleanPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", $"FlowRack_Picking_{f + 1}", g2.transform,
                    new Vector3(pickX - 3.6f + f * 2.4f, 0f, -16.8f), Quaternion.identity, Vector3.one);
                if (sh != null)
                {
                    SpawnCleanPrefab($"{WpPref}/StackingTote.prefab", $"PickTote_{f}_1", sh.transform, new Vector3(0.25f, 0.503f, -0.22f), Quaternion.identity, Vector3.one * 0.72f);
                    SpawnCleanPrefab($"{WpPref}/StackingTote.prefab", $"PickTote_{f}_2", sh.transform, new Vector3(0.65f, 0.503f, -0.22f), Quaternion.identity, Vector3.one * 0.72f);
                    SpawnCleanPrefab($"{UwBgPref}/PlasticBox_A.prefab", $"PickBox_{f}_3", sh.transform, new Vector3(0.45f, 0.923f, -0.22f), Quaternion.identity, Vector3.one * 0.74f);
                }
            }
            SpawnCleanPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Picking_Separacao_1", g2.transform, new Vector3(pickX - 2.5f, 0f, -11.8f), Quaternion.identity, Vector3.one);
            SpawnCleanPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Picking_Separacao_2", g2.transform, new Vector3(pickX + 1.8f, 0f, -11.8f), Quaternion.identity, Vector3.one);
            SpawnCleanPrefab($"{UwBgPref}/Trolley.prefab", "Carrinho_Picking_01", g2.transform, new Vector3(pickX - 4.4f, 0f, -9.2f), Quaternion.Euler(0f, 25f, 0f), Vector3.one);
            SpawnCleanPrefab($"{UwBgPref}/Trolley.prefab", "Carrinho_Picking_02", g2.transform, new Vector3(pickX + 0.6f, 0f, -9.6f), Quaternion.Euler(0f, -18f, 0f), Vector3.one);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Wagon.prefab", "Comboio_MilkRun_G2", g2.transform, new Vector3(pickX - 2.2f, 0f, -7.2f), 0f, 2.2f, true);

            // Item #21: Estação B4 — Quadro Digital 4K Supermercado Kanban / FIFO (substitui bloco primitivo de 3 cores + carrinho afastado!)
            var stB4Kanban = new GameObject("Estacao_B4_Kanban");
            stB4Kanban.transform.SetParent(g2.transform, false);
            stB4Kanban.transform.position = new Vector3(pickX + 4.8f, 0f, -6.6f);
            Box("Base_Kanban_4K",  stB4Kanban.transform, new Vector3(0f, 0.04f, 0f), new Vector3(2.15f, 0.08f, 0.52f), p.DarkFrame, true);
            Box("Poste_Kanban_E",  stB4Kanban.transform, new Vector3(-0.92f, 1.05f, 0f), new Vector3(0.09f, 2.10f, 0.09f), steelCol, false);
            Box("Poste_Kanban_D",  stB4Kanban.transform, new Vector3( 0.92f, 1.05f, 0f), new Vector3(0.09f, 2.10f, 0.09f), steelCol, false);
            IndustrialFactoryDetailsBuilder.BuildCanvasIhmMonitor(stB4Kanban.transform, "Monitor_Kanban_FIFO_4K",
                new Vector3(0f, 1.56f, 0f), 180f, 2.25f, 1.08f, runner, "PCP_KANBAN", p);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(stB4Kanban.transform, "Cabecalho_Kanban_FIFO",
                new Vector3(0f, 2.34f, 0f), 180f, "SUPERMERCADO KANBAN · FIFO & LEI DE LITTLE  [E]",
                new Color(0.08f, 0.52f, 0.34f), 2.30f, 0.34f, false, p);
            var kbInt = stB4Kanban.AddComponent<MvpInteractable>();
            kbInt.kind = InteractableKind.B4Kanban;
            kbInt.itemId = "B4_KANBAN";
            kbInt.displayLabel = "Bloco 4 · Configurar Kanban / FIFO & Lei de Little (Galpão 2)";
            kbInt.interactRadius = 2.6f;
            stB4Kanban.AddComponent<DiegeticStationMarker>().ringRadius = 1.20f;

            // --- D) Item #13: CENTRAL AMBIENTAL CONAMA 275 / NR-25 COM COLETORES INDUSTRIAIS REALISTAS + RÓTULOS! ---
            float conamaX = g2MinX + 11.0f;
            BuildFloorBorder(g2.transform, "Borda_G2_CONAMA", new Vector3(conamaX, 0.016f, 16.8f), 9.2f, 5.4f, p.Green);
            var stB4Conama = new GameObject("Estacao_B4_Ecoponto_CONAMA");
            stB4Conama.transform.SetParent(g2.transform, false);
            stB4Conama.transform.position = new Vector3(conamaX, 0f, 16.8f);
            (string code, string label, Color uiCol, Material mat)[] conamaBins =
            {
                ("Papel",    "PAPEL\nAZUL",        new Color(0.10f, 0.38f, 0.78f), p.Blue),
                ("Plastico", "PLÁSTICO\nVERMELHO", new Color(0.78f, 0.14f, 0.14f), p.Red),
                ("Metal",    "METAL\nAMARELO",     new Color(0.84f, 0.62f, 0.04f), p.Yellow),
                ("Vidro",    "VIDRO\nVERDE",       new Color(0.10f, 0.56f, 0.30f), p.Green),
                ("Perigoso", "PERIGOSOS\nLARANJA", new Color(0.86f, 0.40f, 0.06f), orangeMat)
            };
            for (int i = 0; i < conamaBins.Length; i++)
            {
                BuildRealisticConamaBin(stB4Conama.transform, $"Coletor_CONAMA_{conamaBins[i].code}",
                    new Vector3((i - 2) * 1.12f, 0f, 0.4f), conamaBins[i].label, conamaBins[i].uiCol, conamaBins[i].mat, p);
            }
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(stB4Conama.transform, "Placa_G2_CONAMA_275",
                new Vector3(0f, 2.45f, 0.85f), 0f, "CENTRAL AMBIENTAL CONAMA 275 / NR-25\nSEGREGAÇÃO OBRIGATÓRIA DE RESÍDUOS",
                new Color(0.08f, 0.54f, 0.30f), 3.6f, 0.60f, false, p);
            var conInt = stB4Conama.AddComponent<MvpInteractable>();
            conInt.kind = InteractableKind.B4Conama;
            conInt.itemId = "B4_RESIDUOS";
            conInt.displayLabel = "Bloco 4 · Ecoponto — Triagem CONAMA 275 / NR-25 (Galpão 2)";
            conInt.interactRadius = 3.6f;
            stB4Conama.AddComponent<DiegeticStationMarker>().ringRadius = 1.35f;

            // --- E) ÁREA DE RECEBIMENTO (Docas 01–02) & EXPEDIÇÃO / 2 EMPILHADEIRAS DIRIGÍVEIS NR-11 (Docas 03–05) ---
            float dockFloorX = g2MaxX - 11.5f;
            BuildFloorBorder(g2.transform, "Borda_G2_Recebimento", new Vector3(dockFloorX + 3.0f, 0.016f, -9.5f), 14.0f, 13.0f, p.Blue);
            BuildFloorBorder(g2.transform, "Borda_G2_Expedicao",   new Vector3(dockFloorX + 3.0f, 0.016f,  9.0f), 14.0f, 15.0f, orangeMat);

            // Item #17: Posto de Conferência de Entrada COMPLETO (mesa com monitor ERP, leitor, caixas e prancheta!)
            var recDesk = SpawnCleanPrefab($"{WpPref}/PackingTable.prefab", "Mesa_Conferencia_Recebimento", g2.transform,
                new Vector3(dockFloorX - 0.8f, 0f, -14.2f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            if (recDesk != null)
            {
                Box("Monitor_ERP_Base",  recDesk.transform, new Vector3(0.0f, 0.90f, -0.18f), new Vector3(0.24f, 0.04f, 0.16f), p.DarkFrame, false);
                Box("Monitor_ERP_Haste", recDesk.transform, new Vector3(0.0f, 1.04f, -0.22f), new Vector3(0.06f, 0.24f, 0.05f), p.DarkFrame, false);
                Box("Monitor_ERP_Tela",  recDesk.transform, new Vector3(0.0f, 1.20f, -0.18f), new Vector3(0.62f, 0.36f, 0.04f), p.MonitorDark, false);
                Box("Monitor_ERP_Glow",  recDesk.transform, new Vector3(0.0f, 1.20f, -0.155f), new Vector3(0.56f, 0.30f, 0.01f), p.ScreenGlow, false);
                Box("Teclado_ERP_Rec",   recDesk.transform, new Vector3(0.0f, 0.90f,  0.10f), new Vector3(0.42f, 0.025f, 0.14f), p.MonitorDark, false);
                Box("Manifesto_NF_OP",   recDesk.transform, new Vector3(-0.46f, 0.90f, 0.08f), new Vector3(0.24f, 0.02f, 0.32f), p.CeilingWhite, false);
                SpawnCleanPrefab($"{WpPref}/StackingTote.prefab", "Caixa_Amostra_Receb", recDesk.transform, new Vector3(0.52f, 0.88f, 0f), Quaternion.identity, Vector3.one * 0.65f);
            }
            SpawnCleanPrefab($"{WpPref}/HandPalletJack.prefab", "Paleteira_Recebimento_01", g2.transform,
                new Vector3(dockFloorX + 2.8f, 0f, -12.5f), Quaternion.Euler(0f, -80f, 0f), Vector3.one);
            SpawnCleanPrefab($"{WpPref}/HandPalletJack.prefab", "Paleteira_Expedicao_01", g2.transform,
                new Vector3(dockFloorX + 4.2f, 0f, 14.8f), Quaternion.Euler(0f, -95f, 0f), Vector3.one);

            // Item #19: Empilhadeira Retrátil (Reachlift) 100% DIRIGÍVEL com elevação de mastro e engate de paletes [G]!
            var rlGo = MvpFactorySceneGenerator.SpawnVehicleCleanPublic($"{UwMovPref}/Reachlift.prefab", "Empilhadeira_Retratil_G2",
                g2.transform, new Vector3(rackStartX + 27.6f, 0f, -6.2f), Quaternion.Euler(0f, -165f, 0f));
            if (rlGo != null)
            {
                var rlDrive = rlGo.AddComponent<ForkliftDrivable>();
                rlDrive.isReachlift = true;
                rlDrive.vehicleLabel = "Empilhadeira Retrátil NR-11";
                rlDrive.driverSeatOffset = new Vector3(0.18f, 0.24f, -0.58f);
                rlDrive.forkCarryOffset = new Vector3(0f, 0.08f, 1.78f);
                rlDrive.maxForkHeight = 2.65f;

                var rlInt = rlGo.AddComponent<MvpInteractable>();
                rlInt.kind = InteractableKind.ReachliftChecklist;
                rlInt.itemId = "Veiculo_Reachlift_NR11";
                rlInt.displayLabel = "Dirigir Empilhadeira Retrátil (NR-11 · Requer EPI · [G] Palete)";
                rlInt.interactRadius = 3.6f;
                rlInt.forklift = rlDrive;
            }

            // Empilhadeira Contrapeso Dirigível NR-11 (Forklift) pronta na Área de Expedição!
            var flGo = MvpFactorySceneGenerator.SpawnVehicleCleanPublic($"{UwMovPref}/Forklift.prefab", "Empilhadeira_Forklift_Doca",
                g2.transform, new Vector3(dockFloorX + 0.5f, 0f, 7.2f), Quaternion.Euler(0f, 88f, 0f));
            if (flGo != null)
            {
                var drive = flGo.AddComponent<ForkliftDrivable>();
                drive.isReachlift = false;
                drive.vehicleLabel = "Empilhadeira Contrapeso NR-11";
                var flInt = flGo.AddComponent<MvpInteractable>();
                flInt.kind = InteractableKind.ForkliftDrive;
                flInt.itemId = "Veiculo_Forklift_NR11";
                flInt.displayLabel = "Dirigir Empilhadeira Contrapeso (NR-11 · Requer EPI · [G] Palete)";
                flInt.interactRadius = 3.6f;
                flInt.forklift = drive;
            }

            // Paletes de Recebimento (Docas 1-2) e 4 Paletes de Expedição engatáveis [G] por AMBAS empilhadeiras!
            var rec1 = BuildLoadedPalletFull(g2.transform, "Palete_Receb_01", new Vector3(g2MaxX - 5.2f, 0f, -13.2f), 0);
            if (rec1 != null) rec1.AddComponent<ForkliftCarryablePallet>();
            var rec2 = BuildLoadedPalletFull(g2.transform, "Palete_Receb_02", new Vector3(g2MaxX - 5.2f, 0f, -11.4f), 1);
            if (rec2 != null) rec2.AddComponent<ForkliftCarryablePallet>();
            var rec3 = BuildLoadedPalletFull(g2.transform, "Palete_Receb_03", new Vector3(g2MaxX - 5.2f, 0f,  -6.2f), 2);
            if (rec3 != null) rec3.AddComponent<ForkliftCarryablePallet>();

            float[] shipPalZs = { 2.2f, 5.2f, 9.2f, 12.2f };
            for (int i = 0; i < shipPalZs.Length; i++)
            {
                var sp = BuildLoadedPalletFull(g2.transform, $"Palete_Expedicao_NR11_{i + 1}", new Vector3(g2MaxX - 5.5f, 0f, shipPalZs[i]), i + 1);
                if (sp != null) sp.AddComponent<ForkliftCarryablePallet>();
            }

            // Item #16: Placa NR-11 Empilhadeira SUSPENSA NO ALTO (Y = 5.65m com cabos — NUNCA colide com a empilhadeira!)
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(g2.transform, "Placa_G2_NR11_Forklift",
                new Vector3(dockFloorX - 2.2f, 5.65f, 1.5f), 90f,
                "ATENÇÃO · TRÁFEGO DE EMPILHADEIRA · MÁX. 5 KM/H · BUZINE (NR-11)",
                new Color(0.86f, 0.56f, 0.04f), 3.65f, 0.62f, true, p);

            // --- F) 5 PORTAS DE DOCA + BUMPERS + PÁTIO EXTERNO ASFALTADO + 4 CAMINHÕES ACOPLADOS! ---
            Box("Patio_Externo_Docas_Asfalto", g2.transform, new Vector3(g2MaxX + 11.0f, -0.58f, g2MidZ),
                new Vector3(22.0f, 0.40f, g2Depth + 8.0f), p.DarkFrame, true);

            // Barreira invisível de segurança na borda das docas para o aprendiz não cair no pátio externo
            var dockGuard = new GameObject("Colisor_Borda_Docas_G2");
            dockGuard.transform.SetParent(g2.transform, false);
            dockGuard.transform.position = new Vector3(g2MaxX - 0.15f, 1.8f, g2MidZ);
            dockGuard.AddComponent<BoxCollider>().size = new Vector3(0.35f, 3.6f, g2Depth);

            for (int d = 0; d < dockZs.Length; d++)
            {
                float dz = dockZs[d];
                bool isReceiving = d < 2;
                bool hasTruck = (d == 0 || d == 1 || d == 3 || d == 4); // 2 caminhões no Recebimento + 2 na Expedição!

                // Porta seccional aberta acima (Y = 2.65m) nas docas com caminhão para enxergar a carga acoplada!
                SpawnCleanPrefab($"{WpPref}/SectionalOverheadDoor.prefab", $"G2_Porta_Doca_0{d + 1}", g2.transform,
                    new Vector3(g2MaxX - 0.28f, hasTruck ? 2.55f : 0f, dz), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
                SpawnCleanPrefab($"{WpPref}/DockBumper.prefab", $"G2_Bumper_Esq_0{d + 1}", g2.transform,
                    new Vector3(g2MaxX + 0.18f, 0.35f, dz - 1.55f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
                SpawnCleanPrefab($"{WpPref}/DockBumper.prefab", $"G2_Bumper_Dir_0{d + 1}", g2.transform,
                    new Vector3(g2MaxX + 0.18f, 0.35f, dz + 1.55f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);

                // Placa de identificação de cada Doca acima do vão
                IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(g2.transform, $"Placa_Doca_0{d + 1}",
                    new Vector3(g2MaxX - 0.35f, 4.15f, dz), 90f,
                    isReceiving ? $"DOCA 0{d + 1} · RECEBIMENTO" : $"DOCA 0{d + 1} · EXPEDIÇÃO",
                    isReceiving ? new Color(0.10f, 0.40f, 0.76f) : new Color(0.84f, 0.42f, 0.06f), 2.4f, 0.42f, false, p);

                if (hasTruck)
                {
                    BuildRealisticDockSemiTruck(g2.transform,
                        isReceiving ? $"Caminhao_Recebimento_0{d + 1}" : $"Caminhao_Expedicao_0{d + 1}",
                        new Vector3(g2MaxX + 0.35f, -0.38f, dz), isReceiving ? p.Blue : orangeMat, p);
                }
            }

            // --- G) OPERADORES LOGÍSTICOS ANIMADOS + CONFERENTE PAULO [E] + SUPERVISORA JULIANA [E] + PATRULHA! ---
            MvpFactorySceneGenerator.SpawnStyledWorker("Operador_Picking_Rafael", g2.transform,
                new Vector3(pickX - 2.2f, 0f, -10.4f), Quaternion.Euler(0f, 180f, 0f),
                new Color(0.24f, 0.56f, 0.44f), new Color(0.95f, 0.80f, 0.12f), acIdle, false, true, false);

            // Item #17: Conferente de Recebimento PAULO 100% interativo [E] junto à Mesa de Conferência NF x OP!
            var paulo = MvpFactorySceneGenerator.SpawnStyledWorker("NPC_Conferente", g2.transform,
                new Vector3(dockFloorX + 0.4f, 0f, -14.2f), Quaternion.Euler(0f, -95f, 0f),
                new Color(0.28f, 0.50f, 0.72f), new Color(0.95f, 0.80f, 0.12f), acTablet, true, true, false);
            if (paulo != null)
            {
                var pInt = paulo.AddComponent<MvpInteractable>();
                pInt.kind = InteractableKind.ChefiaNpc;
                pInt.itemId = "NPC_Conferente";
                pInt.displayLabel = "Falar com Paulo (Conferente de Recebimento · Docas 01–02)";
                pInt.interactRadius = 3.4f;
                pInt.npcPersona = "Paulo (Conferente de Recebimento · Docas 01–02)";
                pInt.jotaClient = jota;
            }

            MvpFactorySceneGenerator.SpawnStyledWorker("Operador_Expedicao_Diego", g2.transform,
                new Vector3(dockFloorX + 2.8f, 0f, 10.5f), Quaternion.Euler(0f, -110f, 0f),
                new Color(0.45f, 0.62f, 0.52f), new Color(0.95f, 0.80f, 0.12f), acIdle, false, true, false);

            var juliana = MvpFactorySceneGenerator.SpawnStyledWorker("NPC_Logistica", g2.transform,
                new Vector3(pickX + 1.0f, 0f, -9.0f), Quaternion.Euler(0f, -135f, 0f),
                new Color(0.16f, 0.56f, 0.42f), new Color(0.95f, 0.96f, 0.98f), acTablet, true, true, true);
            if (juliana != null)
            {
                var jInt = juliana.AddComponent<MvpInteractable>();
                jInt.kind = InteractableKind.ChefiaNpc;
                jInt.itemId = "NPC_Logistica";
                jInt.displayLabel = "Falar com Juliana (Supervisora de Logística & Almoxarifado)";
                jInt.interactRadius = 3.0f;
                jInt.npcPersona = "Juliana (Supervisora de Logística & Almoxarifado)";
                jInt.jotaClient = jota;
            }

            // Operador de Logística caminhando exclusivamente nos corredores abertos do Galpão 2 (100% livre de racks e empilhadeiras!)
            float g2EastLaneX = rackStartX + 31.7f; // ~89.1m: livre entre Retrátil (85.0) e Docas (94+)
            float g2WestLaneX = rackStartX - 2.6f;  // ~54.8m: livre entre Picking/Kanban e protetores de Bay_1 (>=56.1)
            var g2Walker = MvpFactorySceneGenerator.SpawnStyledWorker("Operador_Logistica_Patrulha_G2", g2.transform,
                new Vector3(g2EastLaneX, 0f, -3.25f), Quaternion.identity,
                new Color(0.22f, 0.48f, 0.72f), new Color(0.95f, 0.78f, 0.10f), acWalk != null ? acWalk : acIdle, true, true, false);
            if (g2Walker != null)
            {
                var wp = g2Walker.AddComponent<NpcPatrolWalker>();
                wp.walkSpeed = 1.40f;
                wp.pauseAtPointSec = 2.5f;
                wp.waypoints = new[]
                {
                    new Vector3(g2EastLaneX, 0f, -3.25f),
                    new Vector3(g2EastLaneX, 0f, 11.75f),
                    new Vector3(g2WestLaneX, 0f, 11.75f),
                    new Vector3(g2WestLaneX, 0f, -3.25f)
                };
            }

            Debug.Log($"[PraxisVirtual] Galpão 2 (Centro Logístico Integrado) construído em X:[{g2MinX:0.0}..{g2MaxX:0.0}] com 4 Ruas 9-vãos × 4 níveis rentes, teto 100% vedado, 5 Docas e 4 Caminhões!");
        }

        // =========================================================================
        // 6. PORTA-PALETES 100% ENCAIXADOS NAS LONGARINAS, CONAMA REALISTA & CAMINHÕES
        // =========================================================================

        private static void BuildRealisticConamaBin(Transform parent, string name, Vector3 localPos,
            string label, Color uiCol, Material binMat, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var bin = new GameObject(name);
            bin.transform.SetParent(parent, false);
            bin.transform.localPosition = localPos;

            // Rodízios escuros + chassi base metálico
            Box("Base_Chassi", bin.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.68f, 0.06f, 0.62f), p.DarkFrame, false);
            Cyl("Roda_FL", bin.transform, new Vector3(-0.26f, 0.045f, -0.22f), new Vector3(0.09f, 0.03f, 0.09f), p.MonitorDark, false, Quaternion.Euler(0f, 0f, 90f));
            Cyl("Roda_FR", bin.transform, new Vector3( 0.26f, 0.045f, -0.22f), new Vector3(0.09f, 0.03f, 0.09f), p.MonitorDark, false, Quaternion.Euler(0f, 0f, 90f));
            Cyl("Roda_RL", bin.transform, new Vector3(-0.26f, 0.045f,  0.22f), new Vector3(0.09f, 0.03f, 0.09f), p.MonitorDark, false, Quaternion.Euler(0f, 0f, 90f));
            Cyl("Roda_RR", bin.transform, new Vector3( 0.26f, 0.045f,  0.22f), new Vector3(0.09f, 0.03f, 0.09f), p.MonitorDark, false, Quaternion.Euler(0f, 0f, 90f));

            // Corpo industrial reforçado com nervuras verticais + aro superior preto
            Box("Corpo_Coletor", bin.transform, new Vector3(0f, 0.56f, 0f), new Vector3(0.64f, 0.90f, 0.58f), binMat, true);
            Box("Nervura_Esq",   bin.transform, new Vector3(-0.33f, 0.56f, 0f), new Vector3(0.03f, 0.84f, 0.42f), p.DarkFrame, false);
            Box("Nervura_Dir",   bin.transform, new Vector3( 0.33f, 0.56f, 0f), new Vector3(0.03f, 0.84f, 0.42f), p.DarkFrame, false);
            Box("Aro_Superior",  bin.transform, new Vector3(0f, 1.03f, 0f), new Vector3(0.70f, 0.06f, 0.64f), p.DarkFrame, false);

            // Capuz / tampa inclinada com bocal frontal de descarte escuro + alça traseira inox
            Box("Capuz_Tras",    bin.transform, new Vector3(0f, 1.24f,  0.14f), new Vector3(0.66f, 0.36f, 0.32f), binMat, false);
            var hoodTop = Box("Capuz_Topo", bin.transform, new Vector3(0f, 1.40f, -0.02f), new Vector3(0.66f, 0.06f, 0.54f), binMat, false);
            hoodTop.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            Box("Bocal_Descarte",bin.transform, new Vector3(0f, 1.20f, -0.26f), new Vector3(0.46f, 0.22f, 0.08f), p.MonitorDark, false);
            Box("Alca_Inox",     bin.transform, new Vector3(0f, 0.96f,  0.34f), new Vector3(0.48f, 0.04f, 0.06f), p.Steel, false);

            // Placa frontal legível identificando o tipo de resíduo na face voltada ao corredor (-Z)!
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(bin.transform, $"Etiqueta_{name}",
                new Vector3(0f, 0.62f, -0.32f), 0f, label, uiCol, 0.54f, 0.30f, false, p);
        }

        private static void BuildFull3LevelPalletRackRun(Transform parent, string name, Vector3 startPos, float rotY, int bays, int seedOffset)
        {
            var run = new GameObject(name);
            run.transform.SetParent(parent, false);
            run.transform.localPosition = startPos;
            run.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            // Coordenadas EXATAS extraídas da URPScene.unity oficial do WarehousePack:
            // - Passo exato entre vãos = 2.70 m (StartBay + AddOnBays perfeitamente conectados!)
            // - Centro Z da profundidade do rack = -0.55 m (100% sobre as duas longarinas laranjas!)
            // - Alturas exatas dos 4 níveis = 0.000 m (térreo), 1.861 m (1ª longarina), 3.661 m (2ª longarina), 5.461 m (3ª longarina)!
            const float bayPitch = 2.70f;
            float[] levelYs = { 0.0f, 1.861f, 3.661f, 5.461f };

            for (int i = 0; i < bays; i++)
            {
                string prefPath = i == 0 ? $"{WpPref}/PalletRack_StartBay.prefab" : $"{WpPref}/PalletRack_AddOnBay.prefab";
                Vector3 bayPos = new Vector3(i * bayPitch, 0f, 0f);
                SpawnCleanPrefab(prefPath, $"Bay_{i + 1}", run.transform, bayPos, Quaternion.identity, Vector3.one);

                if (i == 0 || i == bays - 1)
                {
                    SpawnCleanPrefab($"{WpPref}/RackUprightPostProtector.prefab", $"Protetor_F_{i}", run.transform,
                        bayPos + new Vector3(0f, 0f, -1.08f), Quaternion.identity, Vector3.one);
                    SpawnCleanPrefab($"{WpPref}/RackUprightPostProtector.prefab", $"Protetor_B_{i}", run.transform,
                        bayPos + new Vector3(0f, 0f, 0.02f), Quaternion.identity, Vector3.one);
                }

                for (int lv = 0; lv < levelYs.Length; lv++)
                {
                    float y = levelYs[lv];
                    BuildLoadedPalletFull(run.transform, $"Carga_B{i}_L{lv}_A", bayPos + new Vector3(0.75f, y, -0.55f), i + lv + seedOffset);
                    BuildLoadedPalletFull(run.transform, $"Carga_B{i}_L{lv}_B", bayPos + new Vector3(1.85f, y, -0.55f), i + lv + seedOffset + 2);
                }
            }
        }

        private static GameObject BuildLoadedPalletFull(Transform parent, string name, Vector3 localPos, int variant)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            SpawnCleanPrefab($"{WpPref}/EuroPallet.prefab", "EuroPallet", g.transform, Vector3.zero, Quaternion.identity, Vector3.one);

            string[] boxes =
            {
                $"{UwBgPref}/Cardboard_A1.prefab",
                $"{UwBgPref}/Cardboard_B1.prefab",
                $"{WpPref}/AssembledCardboardBox.prefab",
                $"{WpPref}/StackingTote.prefab",
                $"{UwBgPref}/PlasticBox_A.prefab"
            };
            string b1 = boxes[Mathf.Abs(variant) % boxes.Length];
            string b2 = boxes[Mathf.Abs(variant + 1) % boxes.Length];
            SpawnCleanPrefab(b1, "Carga_A", g.transform, new Vector3(-0.22f, 0.15f, 0f), Quaternion.Euler(0f, (variant * 13) % 14 - 7, 0f), Vector3.one);
            SpawnCleanPrefab(b2, "Carga_B", g.transform, new Vector3( 0.24f, 0.15f, 0.04f), Quaternion.Euler(0f, (variant * 7) % 12 - 6, 0f), Vector3.one);
            return g;
        }

        /// <summary>
        /// Caminhão Baú / Carreta Industrial estacionado de ré encostado na doca (apontando para +X fora do galpão).
        /// </summary>
        private static void BuildRealisticDockSemiTruck(Transform parent, string name, Vector3 rearBumperWorldPos,
            Material fleetAccentMat, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var trk = new GameObject(name);
            trk.transform.SetParent(parent, false);
            trk.transform.position = rearBumperWorldPos;

            // Baú / Semirreboque 9.2m x 2.55m x 2.65m com traseira aberta na doca (piso, teto, laterais e frente reais!)
            Box("Bau_Piso",        trk.transform, new Vector3(4.6f, 1.04f, 0f),    new Vector3(9.1f, 0.14f, 2.55f), p.DeskWood, true);
            Box("Bau_Teto",        trk.transform, new Vector3(4.6f, 3.68f, 0f),    new Vector3(9.1f, 0.12f, 2.55f), p.CeilingWhite, false);
            Box("Bau_Lat_Esq",     trk.transform, new Vector3(4.6f, 2.36f, -1.24f),new Vector3(9.1f, 2.56f, 0.08f), p.CeilingWhite, true);
            Box("Bau_Lat_Dir",     trk.transform, new Vector3(4.6f, 2.36f,  1.24f),new Vector3(9.1f, 2.56f, 0.08f), p.CeilingWhite, true);
            Box("Bau_Frente",      trk.transform, new Vector3(9.12f, 2.36f, 0f),   new Vector3(0.10f, 2.56f, 2.55f), p.CeilingWhite, true);
            Box("Bau_Faixa_Esq",   trk.transform, new Vector3(4.6f, 2.36f, -1.29f),new Vector3(9.12f, 0.52f, 0.02f), fleetAccentMat, false);
            Box("Bau_Faixa_Dir",   trk.transform, new Vector3(4.6f, 2.36f,  1.29f),new Vector3(9.12f, 0.52f, 0.02f), fleetAccentMat, false);
            Box("Bau_Chassi_Aco",  trk.transform, new Vector3(4.8f, 0.88f, 0f),    new Vector3(8.9f, 0.24f, 2.20f), p.DarkFrame, false);
            Box("Parachoque_Tras", trk.transform, new Vector3(0.08f, 0.56f, 0f), new Vector3(0.14f, 0.22f, 2.40f), p.Steel, false);
            Box("Lanterna_Esq",    trk.transform, new Vector3(0.04f, 0.96f, -1.05f), new Vector3(0.06f, 0.16f, 0.36f), p.Red, false);
            Box("Lanterna_Dir",    trk.transform, new Vector3(0.04f, 0.96f,  1.05f), new Vector3(0.06f, 0.16f, 0.36f), p.Red, false);

            // Interior visível de carga na boca traseira do baú (paletes dentro do caminhão!)
            BuildLoadedPalletFull(trk.transform, "Palete_Dentro_Bau_1", new Vector3(0.75f, 1.06f, -0.55f), 0);
            BuildLoadedPalletFull(trk.transform, "Palete_Dentro_Bau_2", new Vector3(0.75f, 1.06f,  0.55f), 2);

            // Rodas duplas traseiras da carreta (2 eixos) + eixo da cabine + eixo dianteiro
            float[] axleXs = { 1.6f, 2.95f, 9.6f, 11.6f };
            for (int a = 0; a < axleXs.Length; a++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Cyl($"Pneu_{a}_{side}", trk.transform, new Vector3(axleXs[a], 0.50f, side * 1.12f),
                        new Vector3(0.96f, 0.18f, 0.96f), p.MonitorDark, false, Quaternion.Euler(90f, 0f, 0f));
                    Cyl($"Roda_Aro_{a}_{side}", trk.transform, new Vector3(axleXs[a], 0.50f, side * 1.15f),
                        new Vector3(0.52f, 0.19f, 0.52f), p.Steel, false, Quaternion.Euler(90f, 0f, 0f));
                }
            }

            // Cavalo Mecânico / Cabine (X = 9.4 .. 12.4)
            Box("Cabine_Chassi",   trk.transform, new Vector3(10.6f, 0.86f, 0f), new Vector3(3.4f, 0.34f, 2.15f), p.DarkFrame, true);
            Box("Cabine_Corpo",    trk.transform, new Vector3(11.0f, 2.10f, 0f), new Vector3(2.45f, 2.15f, 2.45f), fleetAccentMat, true);
            Box("Cabine_Teto",     trk.transform, new Vector3(10.8f, 3.30f, 0f), new Vector3(2.15f, 0.35f, 2.30f), p.CeilingWhite, false);
            Box("ParaBrisa",       trk.transform, new Vector3(12.24f, 2.42f, 0f), new Vector3(0.06f, 0.88f, 2.22f), p.MonitorDark, false);
            Box("Grade_Frontal",   trk.transform, new Vector3(12.26f, 1.48f, 0f), new Vector3(0.06f, 0.72f, 1.75f), p.DarkFrame, false);
            Box("Farol_Esq",       trk.transform, new Vector3(12.27f, 1.15f, -0.92f), new Vector3(0.06f, 0.22f, 0.36f), p.SkylightEmissive, false);
            Box("Farol_Dir",       trk.transform, new Vector3(12.27f, 1.15f,  0.92f), new Vector3(0.06f, 0.22f, 0.36f), p.SkylightEmissive, false);
            Box("Parachoque_Diant",trk.transform, new Vector3(12.35f, 0.74f, 0f), new Vector3(0.22f, 0.32f, 2.48f), p.Steel, false);
            Cyl("Escapamento_Inox",trk.transform, new Vector3(9.72f, 2.45f, -1.25f), new Vector3(0.11f, 1.25f, 0.11f), p.Steel, false);
        }

        // =========================================================================
        // HELPERS PRIVADOS
        // =========================================================================

        private static void BuildLayeredWall(Transform parent, string name, Vector3 pos, float length, float rotY,
            Material wallConcrete, Material wallCorrugated, Material yellowMat)
        {
            var w = new GameObject(name);
            w.transform.SetParent(parent, false);
            w.transform.localPosition = pos;
            w.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Box("Base_Concreto",   w.transform, new Vector3(0f, 1.2f, 0f), new Vector3(length, 2.4f, 0.40f), wallConcrete, true);
            Box("Painel_Metalico", w.transform, new Vector3(0f, 5.85f, 0f), new Vector3(length, 6.9f, 0.34f), wallCorrugated, true);
            Box("Faixa_Seg_A",     w.transform, new Vector3(0f, 1.05f, 0.21f), new Vector3(length, 0.12f, 0.02f), yellowMat, false);
            Box("Faixa_Seg_B",     w.transform, new Vector3(0f, 1.05f, -0.21f), new Vector3(length, 0.12f, 0.02f), yellowMat, false);
        }

        private static void BuildFloorBorder(Transform parent, string name, Vector3 center, float w, float d, Material mat)
        {
            var f = new GameObject(name);
            f.transform.SetParent(parent, false);
            f.transform.localPosition = center;
            float t = 0.12f;
            Box("N", f.transform, new Vector3(0f, 0f, -d * 0.5f), new Vector3(w, 0.01f, t), mat, false);
            Box("S", f.transform, new Vector3(0f, 0f,  d * 0.5f), new Vector3(w, 0.01f, t), mat, false);
            Box("W", f.transform, new Vector3(-w * 0.5f, 0f, 0f), new Vector3(t, 0.01f, d), mat, false);
            Box("E", f.transform, new Vector3( w * 0.5f, 0f, 0f), new Vector3(t, 0.01f, d), mat, false);
        }

        private static GameObject SpawnCleanPrefab(string assetPath, string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            var pref = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (pref == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pref);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = localScale;
            if (!assetPath.ToLowerInvariant().Contains("overhead"))
                IndustrialFactoryDetailsBuilder.AddBoundsBoxCollider(inst);
            return inst;
        }

        private static void Stretch(RectTransform rt, float l, float r, float t, float b)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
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
