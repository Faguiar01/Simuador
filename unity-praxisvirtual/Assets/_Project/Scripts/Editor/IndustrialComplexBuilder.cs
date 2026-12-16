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

            // Sofá Corporativo em L (slate escuro + almofadas + pés metálicos finos + collider sólido + sentável [E]!)
            var sofa = new GameObject("Sofa_Corporativo_L");
            sofa.transform.SetParent(lounge.transform, false);
            sofa.transform.localPosition = new Vector3(0.75f, 0f, -0.35f);
            var sofaSolidCol = sofa.AddComponent<BoxCollider>();
            sofaSolidCol.center = new Vector3(-0.08f, 0.55f, 0.05f);
            sofaSolidCol.size = new Vector3(0.95f, 1.10f, 2.25f);
            var sofaSeat = sofa.AddComponent<SittableSeat>();
            sofaSeat.seatLabel = "Sofá do Lounge PCP";
            sofaSeat.seatLocalOffset = new Vector3(-0.06f, -0.22f, -0.10f);
            sofaSeat.standLocalOffset = new Vector3(-0.88f, 0.06f, -0.10f);
            sofaSeat.seatFacingLocalYaw = -90f;
            var sofaInter = sofa.AddComponent<MvpInteractable>();
            sofaInter.kind = InteractableKind.SitSeat;
            sofaInter.itemId = "Assento_Sofa_PCP";
            sofaInter.displayLabel = "Sentar no Sofá do Lounge PCP";
            sofaInter.interactRadius = 2.2f;
            sofaInter.sittableSeat = sofaSeat;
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
        // 3. SETOR 1 COMPLETO: RECEPÇÃO & INTEGRAÇÃO SST (1A) + VESTIÁRIO & DISPENSER NR-06 (1B)
        // =========================================================================

        public static GameObject BuildRealisticEpiDispenser(Transform parent, Vector3 worldPos, float rotY,
            GameObject gateB1, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var dispRoot = new GameObject("Estacao_Vestiario_NR06");
            dispRoot.transform.SetParent(parent, false);
            dispRoot.transform.position = worldPos;
            dispRoot.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Módulo Vending Automático de EPIs com leitor RFID, bandeja articulada, LED de status animado e tela HD!
            // (Removido Controller_1.prefab que ficava desalinhado na frente do Dispenser; agora a frente da máquina e da vitrine ficam 100% livres)

            // Vitrine Moderna Iluminada de Vidro acoplada exibindo EPIs evidentes em prateleiras (Capacete real, Óculos, Abafador, Luvas!)
            BuildModernEpiShowcaseCabinet(dispRoot.transform, new Vector3(1.66f, 0f, 0f), p);

            // Módulo Vending Automático de EPIs com leitor RFID, bandeja articulada, LED de status animado e tela HD!
            var vending = new GameObject("Maquina_Dispenser_EPI_NR06");
            vending.transform.SetParent(dispRoot.transform, false);
            vending.transform.localPosition = new Vector3(0.42f, 0f, 0f);

            Box("Corpo_Aco_Escuro",   vending.transform, new Vector3(0f, 1.05f, 0f),       new Vector3(1.22f, 2.10f, 0.72f), p.DarkFrame, true);
            Box("Lateral_Inox_Esq",   vending.transform, new Vector3(-0.60f, 1.05f, 0.02f),new Vector3(0.05f, 2.08f, 0.74f), p.Steel, false);
            Box("Lateral_Inox_Dir",   vending.transform, new Vector3( 0.60f, 1.05f, 0.02f),new Vector3(0.05f, 2.08f, 0.74f), p.Steel, false);
            Box("Topo_Faixa_Azul",    vending.transform, new Vector3(0f, 2.02f, 0.365f),   new Vector3(1.16f, 0.16f, 0.03f), p.Blue, false);
            Box("Painel_Touch_Mold",  vending.transform, new Vector3(0f, 1.40f, 0.365f),   new Vector3(1.00f, 0.96f, 0.04f), p.MonitorDark, false);
            var rfidPad = Box("Leitor_Cracha_RFID", vending.transform, new Vector3(0.42f, 0.76f, 0.38f), new Vector3(0.18f, 0.24f, 0.04f), p.Cyan, false);
            Box("Bandeja_Retirada",   vending.transform, new Vector3(-0.10f, 0.42f, 0.34f),new Vector3(0.76f, 0.36f, 0.14f), p.MonitorDark, false);

            // Pivô superior da tampa acrílica da bandeja (abre suavemente ao liberar EPIs!)
            var trayPivot = new GameObject("Pivot_Tampa_Bandeja");
            trayPivot.transform.SetParent(vending.transform, false);
            trayPivot.transform.localPosition = new Vector3(-0.10f, 0.59f, 0.41f);
            Box("Tampa_Retirada_Acr", trayPivot.transform, new Vector3(0f, -0.15f, 0f), new Vector3(0.72f, 0.28f, 0.02f), p.AcrylicClear, false);

            var statusLed = Box("LED_Status_Dispenser", vending.transform, new Vector3(-0.10f, 0.65f, 0.385f), new Vector3(0.76f, 0.04f, 0.025f), p.Cyan, false);
            Box("Rodape_Base_Aco", vending.transform, new Vector3(0f, 0.07f, 0.02f), new Vector3(1.26f, 0.14f, 0.76f), p.Steel, false);

            // Tela Touchscreen HD 4K World-Space com referências para atualização em tempo real!
            BuildEpiDispenserTouchscreen(vending.transform, new Vector3(0f, 1.40f, 0.392f), 0.94f, 0.90f, out Text footerTxt, out Image footerBg);

            // Iluminação focal discreta na vitrine do Dispenser
            var lightGo = new GameObject("Luz_Dispenser_EPI");
            lightGo.transform.SetParent(dispRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(0.35f, 2.35f, 1.15f);
            var pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(0.26f, 0.86f, 1.0f);
            pl.intensity = 2.6f;
            pl.range = 4.6f;
            pl.shadows = LightShadows.None;

            // Controlador 3D de feedback (LED + Tampa + Tela 3D + Semáforo do Portão B1)
            var ctrl3D = dispRoot.AddComponent<EpiDispenser3DController>();
            ctrl3D.trayDoorTransform = trayPivot.transform;
            ctrl3D.statusLedRenderer = statusLed.GetComponent<Renderer>();
            ctrl3D.rfidLedRenderer = rfidPad.GetComponent<Renderer>();
            ctrl3D.screenFooterText = footerTxt;
            ctrl3D.screenFooterBg = footerBg;
            if (gateB1 != null)
            {
                var gateInd = gateB1.transform.Find("Semaforo_Portao_B1");
                if (gateInd != null) ctrl3D.gateIndicatorRenderer = gateInd.GetComponent<Renderer>();
            }

            // Interação [E] DIRETAMENTE na máquina
            var inter = dispRoot.AddComponent<MvpInteractable>();
            inter.kind = InteractableKind.VestiarioNr06;
            inter.itemId = "Trigger_Vestiario";
            inter.displayLabel = "Dispenser Automático de EPIs (NR-06) · Retirar Kit Completo";
            inter.interactRadius = 3.6f;
            inter.gateToUnlock = gateB1;

            // Anel azul no piso deslocado exatamente EM FRENTE à tela touchscreen (+1.55m em Z local — nunca embaixo da máquina!)
            var marker = dispRoot.AddComponent<DiegeticStationMarker>();
            marker.ringRadius = 0.85f;
            marker.localOffset = new Vector3(0.32f, 0.03f, 1.55f);
            return dispRoot;
        }

        /// <summary>
        /// Mobília completa e funcional do Setor 1 dividido em:
        /// - Sala 1A (Leste: X -17.4..-13.5): Recepção & Integração SST (onde o Aprendiz nasce junto à Eng. Fernanda!)
        /// - Sala 1B (Oeste: X -23.0..-17.4): Vestiário Industrial completo (6 armários numerados, 2 bancos + tapete, Espelho NR-06, Lava-Olhos e Totem Álcool Gel!)
        /// </summary>
        public static void BuildSector1ReceptionAndLockerDetails(Transform parent, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var s1 = new GameObject("Setor1_Recepcao_SST_e_Vestiario_Detalhes");
            s1.transform.SetParent(parent, false);

            // =========================================================
            // SALA 1A: RECEPÇÃO & INTEGRAÇÃO SST (X: -18.0 .. -13.5, Z: -14.2 .. -5.5)
            // =========================================================
            Box("Piso_Corporativo_Recepcao_1A", s1.transform, new Vector3(-15.75f, 0.014f, -9.85f), new Vector3(4.45f, 0.015f, 8.60f), p.OfficeFloor, false);

            // Estação / Mesa de Integração SST (com Eng. Fernanda sentada de frente p/ o aluno!)
            var desk = new GameObject("Mesa_Integracao_SST_1A");
            desk.transform.SetParent(s1.transform, false);
            desk.transform.position = new Vector3(-15.75f, 0f, -12.55f);
            Box("Tampo_Recepcao", desk.transform, new Vector3(0f, 0.76f, 0f), new Vector3(1.92f, 0.055f, 0.82f), p.DeskWood, true);
            var deskSolid = desk.AddComponent<BoxCollider>();
            deskSolid.center = new Vector3(0f, 0.50f, 0f);
            deskSolid.size = new Vector3(1.94f, 1.00f, 0.86f);
            Box("Frente_Balcao",  desk.transform, new Vector3(0f, 0.39f, 0.38f), new Vector3(1.88f, 0.72f, 0.05f), p.DarkFrame, false);
            Box("Faixa_Ciano_Bal",desk.transform, new Vector3(0f, 0.58f, 0.415f), new Vector3(1.82f, 0.06f, 0.02f), p.Cyan, false);
            Box("Pe_Esq",         desk.transform, new Vector3(-0.90f, 0.38f, 0f), new Vector3(0.06f, 0.76f, 0.76f), p.Steel, false);
            Box("Pe_Dir",         desk.transform, new Vector3( 0.90f, 0.38f, 0f), new Vector3(0.06f, 0.76f, 0.76f), p.Steel, false);

            Box("Mon_Base",  desk.transform, new Vector3(-0.58f, 0.80f,  0.10f), new Vector3(0.22f, 0.03f, 0.16f), p.DarkFrame, false);
            Box("Mon_Haste", desk.transform, new Vector3(-0.58f, 0.95f,  0.14f), new Vector3(0.05f, 0.26f, 0.05f), p.DarkFrame, false);
            Box("Mon_Tela",  desk.transform, new Vector3(-0.58f, 1.10f,  0.10f), new Vector3(0.58f, 0.34f, 0.035f), p.MonitorDark, false);
            Box("Mon_Glow",  desk.transform, new Vector3(-0.58f, 1.10f,  0.078f), new Vector3(0.52f, 0.28f, 0.01f), p.ScreenGlow, false);
            Box("Teclado",   desk.transform, new Vector3( 0.00f, 0.80f, -0.14f), new Vector3(0.42f, 0.02f, 0.14f), p.MonitorDark, false);
            Box("Mouse_SST", desk.transform, new Vector3( 0.30f, 0.80f, -0.14f), new Vector3(0.07f, 0.025f, 0.11f), p.MonitorDark, false);
            Box("Prancheta", desk.transform, new Vector3( 0.36f, 0.80f,  0.16f), new Vector3(0.26f, 0.02f, 0.34f), p.CeilingWhite, false);
            // Capacete REAL 3D (malha Worker_Helnet extraída do Worker.fbx) da Eng. Fernanda pousado sobre a mesa!
            SpawnRealHardHatProp("Capacete_SST_Mesa_Real", desk.transform, new Vector3(0.68f, 0.788f, 0.14f), 145f, new Color(0.16f, 0.76f, 0.34f), p.Green);

            // Cadeira giratória centralizada atrás da mesa
            Box("Cad_Assento", desk.transform, new Vector3(0f, 0.46f, -0.66f), new Vector3(0.50f, 0.075f, 0.48f), p.MonitorDark, false);
            Box("Cad_Encosto", desk.transform, new Vector3(0f, 0.82f, -0.88f), new Vector3(0.48f, 0.64f, 0.065f), p.Green, false);
            Box("Cad_Braco_E", desk.transform, new Vector3(-0.26f, 0.64f, -0.66f), new Vector3(0.05f, 0.05f, 0.34f), p.DarkFrame, false);
            Box("Cad_Braco_D", desk.transform, new Vector3( 0.26f, 0.64f, -0.66f), new Vector3(0.05f, 0.05f, 0.34f), p.DarkFrame, false);
            Cyl("Cad_Pistao",  desk.transform, new Vector3(0f, 0.23f, -0.66f), new Vector3(0.065f, 0.23f, 0.065f), p.Steel, false);
            Cyl("Cad_Base",    desk.transform, new Vector3(0f, 0.04f, -0.66f), new Vector3(0.56f, 0.03f, 0.56f), p.DarkFrame, false);

            // Quadro Mural HD SINGLE-SIDED na parede Norte da Recepção (Z = -14.08)
            IndustrialFactoryDetailsBuilder.BuildWallSign(s1.transform, "Quadro_Seguranca_Recepcao_1A",
                new Vector3(-15.75f, 2.05f, -14.06f), 180f,
                "RECEPÇÃO & INTEGRAÇÃO SST · SENAI AIAP\nMETA: ZERO ACIDENTES · 1º EPC → 2º EPI NR-06",
                new Color(0.06f, 0.42f, 0.30f), 3.45f, 0.84f, p, 92);

            // Área de Espera Corporativa (lado Sul da Sala 1A: 2 poltronas sentáveis [E] + mesinha + planta + BEBEDOURO REALISTA 20L!)
            BuildReceptionArmchair(s1.transform, "Poltrona_Recepcao_1", new Vector3(-16.65f, 0f, -6.35f), 180f, p);
            BuildReceptionArmchair(s1.transform, "Poltrona_Recepcao_2", new Vector3(-14.75f, 0f, -6.35f), 180f, p);
            var coffeeRec = new GameObject("Mesa_Centro_Recepcao_1A");
            coffeeRec.transform.SetParent(s1.transform, false);
            coffeeRec.transform.position = new Vector3(-15.70f, 0f, -7.45f);
            var cRecCol = coffeeRec.AddComponent<BoxCollider>();
            cRecCol.center = new Vector3(0f, 0.48f, 0f);
            cRecCol.size = new Vector3(1.14f, 0.96f, 0.60f);
            Box("Mesa_Centro_Rec_Tampo", coffeeRec.transform, new Vector3(0f, 0.42f, 0f), new Vector3(1.10f, 0.045f, 0.56f), p.DeskWood, false);
            Box("Mesa_Centro_Rec_PeA",   coffeeRec.transform, new Vector3(-0.47f, 0.21f, 0f), new Vector3(0.05f, 0.40f, 0.48f), p.DarkFrame, false);
            Box("Mesa_Centro_Rec_PeB",   coffeeRec.transform, new Vector3( 0.47f, 0.21f, 0f), new Vector3(0.05f, 0.40f, 0.48f), p.DarkFrame, false);
            Box("Manual_NR06_Mesa",      coffeeRec.transform, new Vector3(-0.10f, 0.455f, 0f), new Vector3(0.28f, 0.018f, 0.36f), p.Blue, false);

            // Bebedouro Industrial 20L REALISTA (movido p/ Z=-12.80 deixando livre o portal do Túnel Envidraçado para a Sala SENAI!)
            BuildRealisticWaterCooler(s1.transform, "Bebedouro_Recepcao_1A", new Vector3(-13.95f, 0f, -12.80f), -90f, p);

            // Vaso de Planta Botânico no canto Nordeste da Recepção
            BuildOfficePlant(s1.transform, "Vaso_Planta_Recepcao_NE", new Vector3(-14.12f, 0f, -13.45f), p);

            // Placa sobre o portal interno Recepção SST (1A) <-> Vestiário Fechado (1B)
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(s1.transform, "Placa_Portal_1A_1B",
                new Vector3(-18.00f, 2.54f, -11.90f), 90f,
                "VESTIÁRIO (TROCA DE UNIFORME)  ·  RECEPÇÃO SST",
                new Color(0.08f, 0.44f, 0.72f), 2.55f, 0.42f, false, p);

            // =========================================================
            // SALA 1B-SUL: VESTIÁRIO INDUSTRIAL FECHADO (X: -27.2 .. -18.0, Z: -14.2 .. -9.4)
            // =========================================================
            Box("Tapete_Vestiario_1B", s1.transform, new Vector3(-23.2f, 0.012f, -11.8f), new Vector3(6.4f, 0.014f, 3.8f), p.OfficeFloor, false);

            // 8 Armários Individuais de Aço numerados (4 na parede Oeste X=-26.72 virados p/ +X + 4 na divisória Norte Z=-13.78 virados p/ +Z Sul!)
            for (int i = 0; i < 4; i++)
            {
                float lz = -13.55f + i * 1.12f;
                BuildSteelLockerUnit(s1.transform, $"Armario_Vestiario_0{i + 1}", new Vector3(-26.72f, 0f, lz), 0f, p);
            }
            for (int i = 0; i < 4; i++)
            {
                float lx = -25.85f + i * 1.12f;
                BuildSteelLockerUnit(s1.transform, $"Armario_Vestiario_0{i + 5}", new Vector3(lx, 0f, -13.78f), -90f, p);
            }

            // PORTAS AUTOMÁTICAS COM SENSOR DE PRESENÇA (abrem e fecham suavemente mantendo o Vestiário 100% privativo!)
            BuildAutomaticSensorDoor(s1.transform, "Porta_Sensor_Recepcao_Vestiario", new Vector3(-18.00f, 0f, -11.90f), 90f, 2.55f, p);
            BuildAutomaticSensorDoor(s1.transform, "Porta_Sensor_Vestiario_EPI",      new Vector3(-22.50f, 0f,  -9.40f),  0f, 2.55f, p);

            // PORTA CORPORATIVA DE ENTRADA / SAÍDA DA FÁBRICA (Fim de Turno — deslocada p/ Z=-6.55 deixando o Túnel SENAI livre em Z=-10.0!)
            var exitDoor = new GameObject("Porta_Saida_Externa_Turno");
            exitDoor.transform.SetParent(s1.transform, false);
            exitDoor.transform.position = new Vector3(-13.62f, 0f, -6.55f);
            Box("Batente_Top",  exitDoor.transform, new Vector3(0f, 2.38f, 0f),     new Vector3(0.14f, 0.12f, 1.56f), p.DarkFrame, false);
            Box("Batente_N",    exitDoor.transform, new Vector3(0f, 1.18f, -0.74f), new Vector3(0.14f, 2.36f, 0.10f), p.DarkFrame, false);
            Box("Batente_S",    exitDoor.transform, new Vector3(0f, 1.18f,  0.74f), new Vector3(0.14f, 2.36f, 0.10f), p.DarkFrame, false);
            Box("Folha_Vidro",  exitDoor.transform, new Vector3(0f, 1.16f,  0f),    new Vector3(0.05f, 2.26f, 1.36f), p.AcrylicClear, false);
            Box("Puxador_Inox", exitDoor.transform, new Vector3(-0.07f, 1.10f, 0.45f), new Vector3(0.04f, 0.52f, 0.04f), p.Steel, false);
            IndustrialFactoryDetailsBuilder.BuildWallSign(exitDoor.transform, "Placa_Saida_Externa",
                new Vector3(-0.08f, 2.66f, 0f), 90f, "SAÍDA DA FÁBRICA\nFIM DE TURNO [E]",
                new Color(0.10f, 0.44f, 0.34f), 1.48f, 0.44f, p, 84);
            var exitInt = exitDoor.AddComponent<MvpInteractable>();
            exitInt.kind = InteractableKind.FactoryExitDoor;
            exitInt.itemId = "Porta_Saida_Fabrica";
            exitInt.displayLabel = "Porta de Saída da Fábrica · Encerrar Turno (Após devolver EPI e uniforme)";
            exitInt.interactRadius = 2.6f;

            // Estação Interativa [E] nos Armários p/ Trocar Roupa Civil pelo Uniforme da Empresa!
            var lockerStation = new GameObject("Estacao_Troca_Uniforme_Vestiario");
            lockerStation.transform.SetParent(s1.transform, false);
            lockerStation.transform.position = new Vector3(-24.20f, 0f, -12.60f);
            var lInt = lockerStation.AddComponent<MvpInteractable>();
            lInt.kind = InteractableKind.LockerUniformChange;
            lInt.itemId = "Armarios_Troca_Uniforme";
            lInt.displayLabel = "Armários do Vestiário · Trocar Roupa Civil pelo Uniforme da Empresa";
            lInt.interactRadius = 3.2f;
            var lMarker = lockerStation.AddComponent<DiegeticStationMarker>();
            lMarker.ringRadius = 0.80f;
            lMarker.localOffset = new Vector3(0f, 0.03f, 0.25f);

            IndustrialFactoryDetailsBuilder.BuildWallSign(s1.transform, "Placa_Armarios_Uniforme",
                new Vector3(-24.20f, 2.48f, -14.08f), 180f,
                "VESTIÁRIO INDUSTRIAL · TROCA DE UNIFORME [E]",
                new Color(0.10f, 0.38f, 0.68f), 3.30f, 0.44f, p, 88);

            // 2 Bancos de Troca Industriais sólidos e sentáveis [E] no centro do Vestiário
            float[] benchXs = { -24.8f, -20.0f };
            for (int b = 0; b < benchXs.Length; b++)
            {
                var bn = new GameObject($"Banco_Vestiario_0{b + 1}");
                bn.transform.SetParent(s1.transform, false);
                bn.transform.position = new Vector3(benchXs[b], 0f, -11.45f);
                var bnCol = bn.AddComponent<BoxCollider>();
                bnCol.center = new Vector3(0f, 0.45f, 0f);
                bnCol.size = new Vector3(0.52f, 0.90f, 2.08f);
                Box("Assento", bn.transform, new Vector3(0f, 0.44f, 0f),     new Vector3(0.46f, 0.07f, 2.05f), p.DeskWood, false);
                Box("Pe_N",    bn.transform, new Vector3(0f, 0.21f, -0.82f), new Vector3(0.40f, 0.40f, 0.09f), p.DarkFrame, false);
                Box("Pe_S",    bn.transform, new Vector3(0f, 0.21f,  0.82f), new Vector3(0.40f, 0.40f, 0.09f), p.DarkFrame, false);
                Box("Long",    bn.transform, new Vector3(0f, 0.14f,  0f),    new Vector3(0.07f, 0.06f, 1.64f), p.Steel, false);

                var seat = bn.AddComponent<SittableSeat>();
                seat.seatLabel = $"Banco do Vestiário 0{b + 1}";
                seat.seatLocalOffset = new Vector3(b == 0 ? 0.05f : -0.05f, -0.22f, 0f);
                seat.standLocalOffset = new Vector3(b == 0 ? 0.78f : -0.78f, 0.06f, 0f);
                seat.seatFacingLocalYaw = b == 0 ? 90f : -90f;
                var sInt = bn.AddComponent<MvpInteractable>();
                sInt.kind = InteractableKind.SitSeat;
                sInt.itemId = $"Assento_Banco_Vestiario_0{b + 1}";
                sInt.displayLabel = $"Sentar no Banco do Vestiário 0{b + 1}";
                sInt.interactRadius = 2.0f;
                sInt.sittableSeat = seat;
            }

            // =========================================================
            // SALA 1B-NORTE: SANITÁRIOS EM BOXES FECHADOS, CHUVEIROS & LAVATÓRIOS (X: -27.2 .. -13.5, Z: -19.4 .. -14.2)
            // =========================================================
            BuildRestroomAndShowersArea(s1.transform, p);

            // Placa sobre o portal ligando Vestiário Fechado (1B) -> Hall de Saída & Estação de EPIs (1C)
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(s1.transform, "Placa_Portal_1B_1C",
                new Vector3(-22.50f, 2.54f, -9.40f), 0f,
                "ESTAÇÃO DE EPIs NR-06  ·  SAÍDA P/ FÁBRICA",
                new Color(0.06f, 0.50f, 0.36f), 2.55f, 0.42f, false, p);

            // =========================================================
            // SALA 1C: HALL DE SAÍDA & ESTAÇÃO MODERNA DE EPIs (X: -27.2 .. -18.0, Z: -9.4 .. -5.5)
            // =========================================================
            // Espelho REAL em tempo real de Conferência NR-06 na parede Oeste (X = -27.04, voltado p/ Leste +X!)
            var mir = new GameObject("Espelho_Conferencia_NR06");
            mir.transform.SetParent(s1.transform, false);
            mir.transform.position = new Vector3(-27.04f, 0f, -7.45f);
            Box("Moldura_Espelho", mir.transform, new Vector3(0f, 1.38f, 0f), new Vector3(0.055f, 1.76f, 1.16f), p.DarkFrame, false);
            Box("Aro_Inox_Esp",    mir.transform, new Vector3(0.024f, 1.38f, 0f), new Vector3(0.02f, 1.68f, 1.08f), p.Steel, false);
            BuildRealtimeMirrorQuad("Espelho_Real_NR06", mir.transform, new Vector3(0.042f, 1.38f, 0f), Quaternion.Euler(0f, -90f, 0f), 1.02f, 1.62f);
            IndustrialFactoryDetailsBuilder.BuildWallSign(mir.transform, "Placa_Espelho_NR06",
                new Vector3(0.05f, 2.54f, 0f), -90f, "CONFERÊNCIA NR-06\nBOTINA · ÓCULOS · AURICULAR",
                new Color(0.07f, 0.48f, 0.32f), 1.46f, 0.50f, p, 96);

            // Totem Cilíndrico Inox de Álcool Gel 70% + Lixeira Seletiva Cônica com Pedal (virados p/ SUL +Z = rotY +90°, ZERO cubos!)
            BuildRealisticHygieneTotemAndBin(s1.transform, new Vector3(-25.35f, 0f, -8.92f), 90f, p);

            // Placa de Saída acima do Portão Bloco 1
            IndustrialFactoryDetailsBuilder.BuildWallSign(s1.transform, "Placa_Saida_Fabrica_PortaoB1",
                new Vector3(-20.20f, 2.70f, -5.68f), 0f,
                "ACESSO AO CHÃO DE FÁBRICA · KIT BÁSICO NR-06 OBRIGATÓRIO",
                new Color(0.08f, 0.38f, 0.72f), 3.10f, 0.48f, p, 92);
        }

        private static void BuildSteelLockerUnit(Transform parent, string name, Vector3 pos, float rotY, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var lockGo = new GameObject(name);
            lockGo.transform.SetParent(parent, false);
            lockGo.transform.position = pos;
            lockGo.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            Box("Corpo",     lockGo.transform, new Vector3(0f, 1.02f, 0f),      new Vector3(0.54f, 2.04f, 1.06f), p.LockerSteel, true);
            Box("Porta_A",   lockGo.transform, new Vector3(0.275f, 1.02f, -0.25f), new Vector3(0.03f, 1.92f, 0.46f), p.Steel, false);
            Box("Porta_B",   lockGo.transform, new Vector3(0.275f, 1.02f,  0.25f), new Vector3(0.03f, 1.92f, 0.46f), p.Steel, false);
            Box("Pux_A",     lockGo.transform, new Vector3(0.30f, 1.15f, -0.08f), new Vector3(0.025f, 0.14f, 0.03f), p.DarkFrame, false);
            Box("Pux_B",     lockGo.transform, new Vector3(0.30f, 1.15f,  0.08f), new Vector3(0.025f, 0.14f, 0.03f), p.DarkFrame, false);
            Box("Faixa_Top", lockGo.transform, new Vector3(0.28f, 1.98f, 0f),   new Vector3(0.04f, 0.08f, 1.02f), p.Blue, false);
        }

        /// <summary>
        /// Vitrine Moderna Iluminada de Vidro acoplada à Máquina de EPIs exibindo EPIs evidentes em prateleiras!
        /// </summary>
        private static void BuildModernEpiShowcaseCabinet(Transform parent, Vector3 localPos, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var cab = new GameObject("Vitrine_EPIs_Evidentes_Moderna");
            cab.transform.SetParent(parent, false);
            cab.transform.localPosition = localPos;

            Box("Fundo_Vitrine",   cab.transform, new Vector3(0f, 1.05f, -0.34f), new Vector3(1.16f, 2.10f, 0.05f), p.DarkFrame, true);
            Box("Lat_Esq_Vit",     cab.transform, new Vector3(-0.56f, 1.05f, 0f), new Vector3(0.05f, 2.10f, 0.72f), p.DarkFrame, true);
            Box("Lat_Dir_Vit",     cab.transform, new Vector3( 0.56f, 1.05f, 0f), new Vector3(0.05f, 2.10f, 0.72f), p.DarkFrame, true);
            Box("Topo_Vit",        cab.transform, new Vector3(0f, 2.06f, 0f),     new Vector3(1.18f, 0.10f, 0.74f), p.DarkFrame, false);
            Box("Faixa_LED_Topo",  cab.transform, new Vector3(0f, 1.99f, 0.05f),  new Vector3(1.04f, 0.03f, 0.52f), p.SkylightEmissive, false);
            Box("Base_Vit",        cab.transform, new Vector3(0f, 0.14f, 0f),     new Vector3(1.18f, 0.28f, 0.74f), p.DarkFrame, true);
            Box("Vidro_Frontal",   cab.transform, new Vector3(0f, 1.16f, 0.35f),  new Vector3(1.08f, 1.72f, 0.02f), p.AcrylicClear, false);

            // 3 Prateleiras de aço inox iluminadas exibindo EPIs evidentes
            float[] shelfYs = { 0.55f, 1.08f, 1.56f };
            for (int s = 0; s < shelfYs.Length; s++)
                Box($"Prateleira_{s}", cab.transform, new Vector3(0f, shelfYs[s], -0.02f), new Vector3(1.06f, 0.035f, 0.56f), p.Steel, false);

            // Prateleira Superior (Y=1.58): 2 Capacetes REAIS 3D (amarelo + verde SST)!
            SpawnRealHardHatProp("Vitrine_Capacete_Amarelo", cab.transform, new Vector3(-0.26f, 1.58f, 0.02f), 180f, new Color(0.96f, 0.78f, 0.10f), p.Yellow);
            SpawnRealHardHatProp("Vitrine_Capacete_Verde",   cab.transform, new Vector3( 0.26f, 1.58f, 0.02f), 165f, new Color(0.16f, 0.76f, 0.34f), p.Green);

            // Prateleira Média (Y=1.10): Óculos Policarbonato curvo + Abafador Concha laranja + Respirador PFF2 (malhas suaves!)
            AttachSmoothMeshProp("Vitrine_Oculos_Smooth", cab.transform, SmoothEpiMeshBuilder.BuildWrapGlassesLensMesh(0.11f, 54f, 0.055f, 0.005f, 22),
                new Vector3(-0.32f, 1.17f, 0.08f), Quaternion.Euler(0f, 180f, 0f), p.Cyan);
            AttachSmoothMeshProp("Vitrine_Abafador_E", cab.transform, SmoothEpiMeshBuilder.BuildEllipsoidShellMesh("VitCupE", 0.045f, 0.065f, 0.055f, 18, 12),
                new Vector3(-0.04f, 1.18f, 0.04f), Quaternion.identity, p.Yellow);
            AttachSmoothMeshProp("Vitrine_Abafador_D", cab.transform, SmoothEpiMeshBuilder.BuildEllipsoidShellMesh("VitCupD", 0.045f, 0.065f, 0.055f, 18, 12),
                new Vector3( 0.08f, 1.18f, 0.04f), Quaternion.identity, p.Yellow);
            AttachSmoothMeshProp("Vitrine_Respirador_PFF2", cab.transform, SmoothEpiMeshBuilder.BuildRespiratorCupMesh(0.075f, 0.068f, 0.060f, 18, 12),
                new Vector3( 0.34f, 1.18f, 0.05f), Quaternion.Euler(-15f, 0f, 0f), p.CeilingWhite);

            // Prateleira Inferior (Y=0.57): Kits embalados (Botinas NR-06 + Luvas Isolantes NR-10 + Colete NR-11 dobrado!)
            Box("Kit_Botina_Caixa",  cab.transform, new Vector3(-0.30f, 0.67f, 0.02f), new Vector3(0.32f, 0.18f, 0.24f), p.MonitorDark, false);
            Box("Kit_Botina_Selo",   cab.transform, new Vector3(-0.30f, 0.67f, 0.145f), new Vector3(0.22f, 0.07f, 0.01f), p.Yellow, false);
            Box("Kit_Colete_Dob",    cab.transform, new Vector3( 0.04f, 0.64f, 0.02f), new Vector3(0.28f, 0.11f, 0.24f), p.Yellow, false);
            Box("Kit_Colete_Faixa",  cab.transform, new Vector3( 0.04f, 0.64f, 0.145f), new Vector3(0.28f, 0.035f, 0.01f), p.CeilingWhite, false);
            Box("Kit_Luvas_NR10",    cab.transform, new Vector3( 0.36f, 0.64f, 0.02f), new Vector3(0.24f, 0.10f, 0.24f), p.Red, false);
        }

        /// <summary>
        /// Bebedouro Industrial 20L REALISTA: corpo inox/grafite, nicho rebaixado de verdade com grade escorredora,
        /// torneiras azul/vermelha, garrafão 20L curvo (Lathe suave) com água cristalina e suporte transparente de copos!
        /// </summary>
        private static void BuildRealisticWaterCooler(Transform parent, string name, Vector3 worldPos, float rotY, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var cooler = new GameObject(name);
            cooler.transform.SetParent(parent, false);
            cooler.transform.position = worldPos;
            cooler.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var col = cooler.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.75f, 0f);
            col.size = new Vector3(0.56f, 1.50f, 0.46f);

            // Base escura com pés niveladores + Gabinete inox escovado com nicho REBAIXADO real (não placa colada!)
            Box("Base_Preta",        cooler.transform, new Vector3(0f, 0.03f, 0f),     new Vector3(0.40f, 0.06f, 0.38f), p.DarkFrame, false);
            Box("Corpo_Inferior",    cooler.transform, new Vector3(0f, 0.34f, 0f),     new Vector3(0.38f, 0.56f, 0.36f), p.Steel, false);
            Box("Corpo_Traseiro",    cooler.transform, new Vector3(0f, 0.78f, -0.07f), new Vector3(0.38f, 0.34f, 0.22f), p.Steel, false);
            Box("Nicho_Lat_Esq",     cooler.transform, new Vector3(-0.165f, 0.78f, 0.09f), new Vector3(0.05f, 0.34f, 0.18f), p.Steel, false);
            Box("Nicho_Lat_Dir",     cooler.transform, new Vector3( 0.165f, 0.78f, 0.09f), new Vector3(0.05f, 0.34f, 0.18f), p.Steel, false);
            Box("Nicho_Fundo_Esc",   cooler.transform, new Vector3(0f, 0.78f, 0.042f), new Vector3(0.28f, 0.32f, 0.02f), p.MonitorDark, false);
            Box("Topo_Gabinete",     cooler.transform, new Vector3(0f, 0.99f, 0f),     new Vector3(0.39f, 0.09f, 0.37f), p.CeilingWhite, false);
            // Grade escorredora inox + bandeja coletora no fundo do nicho
            Box("Bandeja_Pingos",    cooler.transform, new Vector3(0f, 0.625f, 0.11f), new Vector3(0.29f, 0.022f, 0.16f), p.DarkFrame, false);
            for (int g = -3; g <= 3; g++)
                Box($"Grade_{g}", cooler.transform, new Vector3(g * 0.036f, 0.640f, 0.11f), new Vector3(0.012f, 0.008f, 0.14f), p.Steel, false);
            // 2 Torneiras ergonômicas (Azul = Gelada, Vermelha = Natural) + bicos cromados
            Box("Torneira_Gelada",   cooler.transform, new Vector3(-0.07f, 0.89f, 0.10f), new Vector3(0.045f, 0.055f, 0.075f), p.Blue, false);
            Cyl("Bico_Gelada",       cooler.transform, new Vector3(-0.07f, 0.855f, 0.12f), new Vector3(0.018f, 0.025f, 0.018f), p.Steel, false);
            Box("Torneira_Natural",  cooler.transform, new Vector3( 0.07f, 0.89f, 0.10f), new Vector3(0.045f, 0.055f, 0.075f), p.Red, false);
            Cyl("Bico_Natural",      cooler.transform, new Vector3( 0.07f, 0.855f, 0.12f), new Vector3(0.018f, 0.025f, 0.018f), p.Steel, false);
            // Colarinho branco superior + Garrafão 20L REALISTA modelado por revolução suave (ombro curvo, anéis, água interna!)
            Cyl("Colarinho_Apoio",   cooler.transform, new Vector3(0f, 1.045f, 0f), new Vector3(0.26f, 0.035f, 0.26f), p.CeilingWhite, false);
            Vector2[] jugProfile =
            {
                new Vector2(0.042f, 0.00f), new Vector2(0.042f, 0.05f), new Vector2(0.115f, 0.12f),
                new Vector2(0.142f, 0.18f), new Vector2(0.142f, 0.26f), new Vector2(0.132f, 0.28f),
                new Vector2(0.142f, 0.30f), new Vector2(0.142f, 0.39f), new Vector2(0.132f, 0.41f),
                new Vector2(0.142f, 0.43f), new Vector2(0.135f, 0.49f), new Vector2(0.095f, 0.51f),
                new Vector2(0.001f, 0.51f)
            };
            AttachSmoothMeshProp("Garrafao_20L_Real", cooler.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("WaterJug20L", jugProfile, 28),
                new Vector3(0f, 1.03f, 0f), Quaternion.identity, p.AcrylicClear);
            // Volume interno de água cristalina azul-claro (75% cheio!)
            Cyl("Agua_Interna_20L",  cooler.transform, new Vector3(0f, 1.24f, 0f), new Vector3(0.24f, 0.14f, 0.24f), p.Cyan, false);
            // Suporte lateral de copos descartáveis (tubo transparente + pilha branca de copos por dentro!) + mini lixeira de copos
            Cyl("Tubo_Copos_Ext",    cooler.transform, new Vector3(0.245f, 0.84f, 0.02f), new Vector3(0.088f, 0.22f, 0.088f), p.AcrylicClear, false);
            Cyl("Pilha_Copos_Int",   cooler.transform, new Vector3(0.245f, 0.80f, 0.02f), new Vector3(0.068f, 0.16f, 0.068f), p.CeilingWhite, false);
            Cyl("Tampa_Copos_Top",   cooler.transform, new Vector3(0.245f, 1.06f, 0.02f), new Vector3(0.092f, 0.018f, 0.092f), p.DarkFrame, false);
            Cyl("Bico_Copos_Inf",    cooler.transform, new Vector3(0.245f, 0.62f, 0.02f), new Vector3(0.082f, 0.025f, 0.082f), p.DarkFrame, false);
            Cyl("Lixeira_Copos",     cooler.transform, new Vector3(0.28f, 0.24f, 0.06f),  new Vector3(0.14f, 0.24f, 0.14f), p.DarkFrame, false);
        }

        /// <summary>
        /// Área Privativa de Banheiros em Boxes Fechados, Chuveiros de Banho e Bancada de Lavatórios (Z: -19.4 .. -14.2)!
        /// </summary>
        private static void BuildRestroomAndShowersArea(Transform parent, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var wc = new GameObject("Vestiario_Banheiros_e_Chuveiros_Fechados");
            wc.transform.SetParent(parent, false);

            // Piso cerâmico claro impermeável da área molhada (X: -27.1..-13.6, Z: -19.3..-14.3)
            Box("Piso_Ceramico_Area_Molhada", wc.transform, new Vector3(-20.35f, 0.013f, -16.80f), new Vector3(13.4f, 0.014f, 4.95f), p.OfficeFloor, false);

            // 1. 3 BOXES SANITÁRIOS FECHADOS (lado Oeste: X = -26.4, -24.8, -23.2; encostados na parede Norte Z = -19.3)
            float[] wcXs = { -26.35f, -24.75f, -23.15f };
            Vector2[] toiletBowlProf =
            {
                new Vector2(0.11f, 0.00f), new Vector2(0.12f, 0.18f), new Vector2(0.19f, 0.34f),
                new Vector2(0.21f, 0.41f), new Vector2(0.17f, 0.42f), new Vector2(0.08f, 0.28f)
            };
            for (int i = 0; i < wcXs.Length; i++)
            {
                var stall = new GameObject($"Box_Sanitario_0{i + 1}");
                stall.transform.SetParent(wc.transform, false);
                stall.transform.position = new Vector3(wcXs[i], 0f, -18.25f);
                // Divisórias sólidas de box (altura 2.15m) + porta fechada/entreaberta com trinco inox!
                Box("Div_Box_Dir", stall.transform, new Vector3(0.78f, 1.12f, 0f), new Vector3(0.06f, 2.08f, 1.95f), p.LockerSteel, true);
                Box("Front_Esq",   stall.transform, new Vector3(-0.56f, 1.12f, 0.96f), new Vector3(0.42f, 2.08f, 0.06f), p.LockerSteel, true);
                Box("Front_Dir",   stall.transform, new Vector3( 0.56f, 1.12f, 0.96f), new Vector3(0.42f, 2.08f, 0.06f), p.LockerSteel, true);
                // Porta do box interativa [E] (abre, entra fechando automático e depois reabre ao sair!)
                var doorPivot = new GameObject("Porta_Box");
                doorPivot.transform.SetParent(stall.transform, false);
                doorPivot.transform.localPosition = new Vector3(-0.35f, 0f, 0.96f);
                var wcDoorLeaf = Box("Folha_Porta", doorPivot.transform, new Vector3(0.35f, 1.08f, 0f), new Vector3(0.68f, 1.92f, 0.045f), p.CeilingWhite, true);
                Box("Trinco_Inox", doorPivot.transform, new Vector3(0.62f, 1.02f, 0.03f), new Vector3(0.08f, 0.04f, 0.03f), p.Steel, false);
                var wcCtrl = stall.AddComponent<RestroomStallController>();
                wcCtrl.isShower = false;
                wcCtrl.useSlidingDoor = false;
                wcCtrl.hingedOpenAngleY = -88f;
                wcCtrl.doorTransform = doorPivot.transform;
                wcCtrl.doorBlockingCollider = wcDoorLeaf.GetComponent<Collider>();
                var wcInt = stall.AddComponent<MvpInteractable>();
                wcInt.kind = InteractableKind.RestroomStall;
                wcInt.itemId = $"Sanitario_Box_0{i + 1}";
                wcInt.displayLabel = $"Abrir Porta do Sanitário 0{i + 1}";
                wcInt.interactRadius = 1.9f;
                wcInt.restroomStall = wcCtrl;
                // Vaso Sanitário realista (bacia Lathe curva + caixa acoplada + assento + papeleira!)
                AttachSmoothMeshProp("Vaso_Bacia_Porcelana", stall.transform,
                    SmoothEpiMeshBuilder.BuildLatheMesh($"Toilet_{i}", toiletBowlProf, 20),
                    new Vector3(0f, 0f, -0.45f), Quaternion.identity, p.CeilingWhite);
                Box("Caixa_Acoplada", stall.transform, new Vector3(0f, 0.64f, -0.78f), new Vector3(0.38f, 0.42f, 0.18f), p.CeilingWhite, true);
                Box("Botao_Descarga", stall.transform, new Vector3(0f, 0.86f, -0.78f), new Vector3(0.07f, 0.02f, 0.04f), p.Steel, false);
                Cyl("Papeleira_WC",   stall.transform, new Vector3(0.68f, 0.72f, -0.25f), new Vector3(0.11f, 0.06f, 0.11f), p.CeilingWhite, false, Quaternion.Euler(0f, 0f, 90f));
            }
            IndustrialFactoryDetailsBuilder.BuildWallSign(wc.transform, "Placa_Sanitarios_Box",
                new Vector3(-24.75f, 2.52f, -19.26f), 180f, "SANITÁRIOS · BOXES INDIVIDUAIS",
                new Color(0.14f, 0.34f, 0.56f), 2.80f, 0.40f, p, 84);

            // 2. 3 BOXES DE CHUVEIRO DE BANHO INDUSTRIAL (centro: X = -20.8, -19.2, -17.6; Z = -18.25)
            float[] shXs = { -20.85f, -19.25f, -17.65f };
            for (int i = 0; i < shXs.Length; i++)
            {
                var sh = new GameObject($"Box_Chuveiro_Banho_0{i + 1}");
                sh.transform.SetParent(wc.transform, false);
                sh.transform.position = new Vector3(shXs[i], 0f, -18.25f);
                Box("Div_Chuv_Esq", sh.transform, new Vector3(-0.78f, 1.12f, 0f), new Vector3(0.06f, 2.15f, 1.95f), p.CeilingWhite, true);
                if (i == shXs.Length - 1)
                    Box("Div_Chuv_Dir", sh.transform, new Vector3(0.78f, 1.12f, 0f), new Vector3(0.06f, 2.15f, 1.95f), p.CeilingWhite, true);
                // Box frontal com vidro temperado fosco + porta deslizante interativa [E] + jato de água ao fechar!
                Box("Trilho_Box_Top", sh.transform, new Vector3(0f, 2.08f, 0.96f), new Vector3(1.52f, 0.06f, 0.06f), p.Steel, false);
                Box("Vidro_Fixo_Box", sh.transform, new Vector3(-0.36f, 1.06f, 0.96f), new Vector3(0.76f, 1.98f, 0.03f), p.AcrylicClear, true);
                var shDoor = Box("Vidro_Porta_Box", sh.transform, new Vector3(0.36f, 1.06f, 0.92f), new Vector3(0.76f, 1.98f, 0.03f), p.AcrylicClear, true);
                Cyl("Ralo_Inox",      sh.transform, new Vector3(0f, 0.022f, -0.20f), new Vector3(0.14f, 0.01f, 0.14f), p.Steel, false);
                Cyl("Cano_Ducha",     sh.transform, new Vector3(0f, 2.08f, -0.80f), new Vector3(0.028f, 0.22f, 0.028f), p.Steel, false, Quaternion.Euler(90f, 0f, 0f));
                Cyl("Ducha_Cabeca",   sh.transform, new Vector3(0f, 2.03f, -0.58f), new Vector3(0.16f, 0.025f, 0.16f), p.Steel, false, Quaternion.Euler(22f, 0f, 0f));
                Cyl("Registro_Agua",  sh.transform, new Vector3(0f, 1.18f, -0.94f), new Vector3(0.075f, 0.04f, 0.075f), p.Steel, false, Quaternion.Euler(90f, 0f, 0f));
                Box("Saboneteira",    sh.transform, new Vector3(0.32f, 1.14f, -0.92f), new Vector3(0.18f, 0.04f, 0.12f), p.Steel, false);
                var waterGo = Cyl("Jato_Agua_Chuveiro", sh.transform, new Vector3(0f, 1.02f, -0.44f), new Vector3(0.24f, 0.96f, 0.24f), p.OfficeGlass, false);
                waterGo.SetActive(false);

                var shCtrl = sh.AddComponent<RestroomStallController>();
                shCtrl.isShower = true;
                shCtrl.useSlidingDoor = true;
                shCtrl.slidingOpenOffset = new Vector3(-0.68f, 0f, 0f);
                shCtrl.doorTransform = shDoor.transform;
                shCtrl.doorBlockingCollider = shDoor.GetComponent<Collider>();
                shCtrl.waterStreamVisual = waterGo;

                var shInt = sh.AddComponent<MvpInteractable>();
                shInt.kind = InteractableKind.RestroomStall;
                shInt.itemId = $"Chuveiro_Box_0{i + 1}";
                shInt.displayLabel = $"Abrir Box de Chuveiro 0{i + 1}";
                shInt.interactRadius = 1.9f;
                shInt.restroomStall = shCtrl;
            }
            IndustrialFactoryDetailsBuilder.BuildWallSign(wc.transform, "Placa_Chuveiros_Banho",
                new Vector3(-19.25f, 2.52f, -19.26f), 180f, "CHUVEIROS · VESTIÁRIO",
                new Color(0.08f, 0.44f, 0.62f), 2.50f, 0.40f, p, 84);

            // 3. BANCADA DE LAVATÓRIOS (3 pias inox + torneiras + saboneteiras + espelho panorâmico no lado Leste X = -14.15!)
            var sink = new GameObject("Bancada_Lavatorios_Vestiario");
            sink.transform.SetParent(wc.transform, false);
            sink.transform.position = new Vector3(-14.15f, 0f, -16.85f);
            Box("Bancada_Granito", sink.transform, new Vector3(0f, 0.84f, 0f), new Vector3(0.64f, 0.08f, 3.60f), p.DarkFrame, true);
            Box("Saia_Bancada",    sink.transform, new Vector3(-0.30f, 0.72f, 0f), new Vector3(0.05f, 0.24f, 3.58f), p.DarkFrame, false);
            Box("Espelho_Pias_Mold", sink.transform, new Vector3(0.46f, 1.56f, 0f), new Vector3(0.04f, 1.05f, 3.45f), p.DarkFrame, false);
            BuildRealtimeMirrorQuad("Espelho_Real_Pias_WC", sink.transform, new Vector3(0.425f, 1.56f, 0f), Quaternion.Euler(0f, 90f, 0f), 3.36f, 0.96f);
            for (int k = -1; k <= 1; k++)
            {
                float pz = k * 1.12f;
                Cyl($"Cuba_Pia_{k}",    sink.transform, new Vector3(-0.02f, 0.875f, pz), new Vector3(0.38f, 0.025f, 0.44f), p.CeilingWhite, false);
                Cyl($"Torneira_P_{k}",  sink.transform, new Vector3( 0.16f, 0.97f,  pz), new Vector3(0.025f, 0.10f, 0.025f), p.Steel, false);
                Box($"Bica_Pia_{k}",    sink.transform, new Vector3( 0.09f, 1.04f,  pz), new Vector3(0.14f, 0.022f, 0.022f), p.Steel, false);
                Box($"Sabonete_P_{k}",  sink.transform, new Vector3( 0.26f, 1.18f,  pz + 0.28f), new Vector3(0.09f, 0.16f, 0.09f), p.CeilingWhite, false);
            }
        }

        /// <summary>
        /// Estação Combinada Chuveiro & Lava-Olhos de Emergência (ANSI Z358.1 / NR-26) reutilizável
        /// para instalação em áreas de risco químico/industrial (Manutenção/Óleo no Galpão 1 e Ecoponto CONAMA no Galpão 2!).
        /// </summary>
        public static void BuildEmergencyShowerAndEyewash(Transform parent, string name, Vector3 worldPos, float rotY, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var eyeWash = new GameObject(name);
            eyeWash.transform.SetParent(parent, false);
            eyeWash.transform.position = worldPos;
            eyeWash.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Box("Piso_Emerg_Verde", eyeWash.transform, new Vector3(-0.18f, 0.013f, 0f), new Vector3(0.95f, 0.010f, 0.95f), p.Green, false);
            Box("Piso_Emerg_Borda", eyeWash.transform, new Vector3(-0.18f, 0.015f, 0f), new Vector3(0.78f, 0.010f, 0.78f), p.DarkFrame, false);
            Cyl("Flange_Base",      eyeWash.transform, new Vector3(0.06f, 0.028f, 0f), new Vector3(0.32f, 0.025f, 0.32f), p.Green, true);
            for (int b = 0; b < 4; b++)
            {
                float ang = b * 90f * Mathf.Deg2Rad + 45f * Mathf.Deg2Rad;
                Cyl($"Parafuso_{b}", eyeWash.transform, new Vector3(0.06f + Mathf.Cos(ang) * 0.11f, 0.056f, Mathf.Sin(ang) * 0.11f), new Vector3(0.025f, 0.014f, 0.025f), p.Steel, false);
            }
            Cyl("Coluna_Principal", eyeWash.transform, new Vector3(0.06f, 1.16f, 0f), new Vector3(0.058f, 1.14f, 0.058f), p.Green, true);
            for (int r = 0; r < 5; r++)
                Cyl($"Faixa_Branca_{r}", eyeWash.transform, new Vector3(0.06f, 0.36f + r * 0.38f, 0f), new Vector3(0.062f, 0.045f, 0.062f), p.CeilingWhite, false);
            Cyl("Conexao_Tee_LO",   eyeWash.transform, new Vector3(0.06f, 0.92f, 0f), new Vector3(0.082f, 0.055f, 0.082f), p.Steel, false);
            Cyl("Braco_Tubo_LO",    eyeWash.transform, new Vector3(-0.10f, 0.92f, 0f), new Vector3(0.036f, 0.16f, 0.036f), p.Steel, false, Quaternion.Euler(0f, 0f, 90f));
            Cyl("Bacia_Inox_Base",  eyeWash.transform, new Vector3(-0.24f, 0.96f, 0f), new Vector3(0.36f, 0.032f, 0.36f), p.Steel, false);
            Cyl("Bacia_Inox_Aro",   eyeWash.transform, new Vector3(-0.24f, 1.00f, 0f), new Vector3(0.40f, 0.024f, 0.40f), p.Steel, false);
            Cyl("Bacia_Interior",   eyeWash.transform, new Vector3(-0.24f, 1.016f, 0f), new Vector3(0.33f, 0.010f, 0.33f), p.DarkFrame, false);
            Cyl("Bacia_Ralo",       eyeWash.transform, new Vector3(-0.24f, 1.022f, 0f), new Vector3(0.07f, 0.008f, 0.07f), p.MonitorDark, false);
            Cyl("Sifao_Dreno",      eyeWash.transform, new Vector3(-0.24f, 0.87f, 0f), new Vector3(0.042f, 0.075f, 0.042f), p.Steel, false);
            Cyl("Tubo_Esguichos",   eyeWash.transform, new Vector3(-0.20f, 1.035f, 0f), new Vector3(0.020f, 0.11f, 0.020f), p.Steel, false, Quaternion.Euler(90f, 0f, 0f));
            Cyl("Bico_Esq",         eyeWash.transform, new Vector3(-0.20f, 1.075f, -0.085f), new Vector3(0.028f, 0.038f, 0.028f), p.Steel, false, Quaternion.Euler(14f, 0f, 0f));
            Cyl("Tampa_Amarela_E",  eyeWash.transform, new Vector3(-0.20f, 1.105f, -0.092f), new Vector3(0.034f, 0.012f, 0.034f), p.Yellow, false);
            Cyl("Bico_Dir",         eyeWash.transform, new Vector3(-0.20f, 1.075f,  0.085f), new Vector3(0.028f, 0.038f, 0.028f), p.Steel, false, Quaternion.Euler(-14f, 0f, 0f));
            Cyl("Tampa_Amarela_D",  eyeWash.transform, new Vector3(-0.20f, 1.105f,  0.092f), new Vector3(0.034f, 0.012f, 0.034f), p.Yellow, false);
            Box("Placa_Empurre_LO", eyeWash.transform, new Vector3(-0.18f, 1.09f, 0.24f), new Vector3(0.11f, 0.14f, 0.018f), p.Yellow, false);
            Box("Haste_Valvula_LO", eyeWash.transform, new Vector3(-0.08f, 1.00f, 0.14f), new Vector3(0.022f, 0.022f, 0.20f), p.Steel, false);
            Box("Pedal_Base_LO",    eyeWash.transform, new Vector3(-0.22f, 0.075f, 0.06f), new Vector3(0.28f, 0.032f, 0.13f), p.Yellow, false);
            Cyl("Vareta_Pedal_LO",  eyeWash.transform, new Vector3(-0.06f, 0.50f, 0.08f), new Vector3(0.014f, 0.43f, 0.014f), p.Steel, false);
            Cyl("Cotovelo_Sup",     eyeWash.transform, new Vector3(0.06f, 2.28f, 0f), new Vector3(0.080f, 0.050f, 0.080f), p.Steel, false);
            Cyl("Braco_Chuveiro",   eyeWash.transform, new Vector3(-0.18f, 2.28f, 0f), new Vector3(0.044f, 0.26f, 0.044f), p.Green, false, Quaternion.Euler(0f, 0f, 90f));
            Cyl("Campanula_Chuv_1", eyeWash.transform, new Vector3(-0.38f, 2.18f, 0f), new Vector3(0.14f, 0.045f, 0.14f), p.Green, false);
            Cyl("Campanula_Chuv_2", eyeWash.transform, new Vector3(-0.38f, 2.11f, 0f), new Vector3(0.28f, 0.048f, 0.28f), p.Green, false);
            Cyl("Crivo_Inox_Chuv",  eyeWash.transform, new Vector3(-0.38f, 2.06f, 0f), new Vector3(0.24f, 0.012f, 0.24f), p.Steel, false);
            Cyl("Haste_Puxar_Chuv", eyeWash.transform, new Vector3(-0.14f, 1.92f, -0.14f), new Vector3(0.015f, 0.34f, 0.015f), p.Steel, false);
            Box("Alca_Triang_Base", eyeWash.transform, new Vector3(-0.14f, 1.56f, -0.14f), new Vector3(0.022f, 0.024f, 0.18f), p.Yellow, false);
            Box("Alca_Triang_E",    eyeWash.transform, new Vector3(-0.14f, 1.62f, -0.20f), new Vector3(0.020f, 0.12f, 0.020f), p.Yellow, false);
            Box("Alca_Triang_D",    eyeWash.transform, new Vector3(-0.14f, 1.62f, -0.08f), new Vector3(0.020f, 0.12f, 0.020f), p.Yellow, false);
            Cyl("Mastro_Placa_LO", eyeWash.transform, new Vector3(0.06f, 2.48f, 0f), new Vector3(0.036f, 0.22f, 0.036f), p.Green, false);
            IndustrialFactoryDetailsBuilder.BuildWallSign(eyeWash.transform, "Placa_LavaOlhos",
                new Vector3(0.11f, 2.66f, 0f), 90f, "CHUVEIRO E LAVA-OLHOS\nDE EMERGÊNCIA · NR-26",
                new Color(0.05f, 0.56f, 0.26f), 1.02f, 0.44f, p, 92);
        }

        private static void BuildRealtimeMirrorQuad(string name, Transform parent, Vector3 localPos, Quaternion localRot, float width, float height)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = localPos;
            q.transform.localRotation = localRot;
            q.transform.localScale = new Vector3(width, height, 1f);
            UObject.DestroyImmediate(q.GetComponent<Collider>());
            var mir = q.AddComponent<RealtimeMirror>();
            mir.localOutwardNormal = Vector3.back; // Frente do Quad Unity aponta para -Z local!
            mir.mirrorWidth = width;
            mir.mirrorHeight = height;
            mir.activationDistance = 7.5f;
        }

        /// <summary>
        /// Porta Automática Dupla de Correr acionada por Sensor Infravermelho de Presença (trilho superior + LED + 2 folhas jateadas!).
        /// Se requireBasicEpi == true, atua como Porta Biométrica NR-06 (trava em vermelho sem EPI e abre/fecha por sensor após liberar!).
        /// </summary>
        public static GameObject BuildAutomaticSensorDoor(Transform parent, string name, Vector3 worldPos, float rotY, float openingWidth,
            IndustrialFactoryDetailsBuilder.DetailPalette p, bool requireBasicEpi = false, SimulationRunner runner = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            float leafW = openingWidth * 0.5f;
            // Trilho superior de alumínio + sensor infravermelho preto central + LED indicador (Vermelho travada / Âmbar pronta / Verde aberta!)
            Box("Trilho_Sensor_Sup", root.transform, new Vector3(0f, 2.38f, 0f), new Vector3(openingWidth + 0.40f, 0.14f, 0.22f), p.DarkFrame, false);
            Box("Sensor_IR_Corpo",   root.transform, new Vector3(0f, 2.38f, 0.12f), new Vector3(0.32f, 0.08f, 0.06f), p.MonitorDark, false);
            Box("Sensor_IR_Verso",   root.transform, new Vector3(0f, 2.38f, -0.12f), new Vector3(0.32f, 0.08f, 0.06f), p.MonitorDark, false);
            var led = Box("Semaforo_Portao_B1", root.transform, new Vector3(0f, 2.32f, 0f), new Vector3(0.22f, 0.04f, 0.26f), requireBasicEpi ? p.Red : p.Yellow, false);

            // Folha Esquerda (desliza para -X local) + Folha Direita (desliza para +X local)
            var left = new GameObject("Folha_Esq");
            left.transform.SetParent(root.transform, false);
            left.transform.localPosition = new Vector3(-leafW * 0.5f, 0f, 0f);
            Box("Moldura_E_Base", left.transform, new Vector3(0f, 0.46f, 0f), new Vector3(leafW - 0.02f, 0.92f, 0.055f), p.LockerSteel, true);
            Box("Moldura_E_Vid",  left.transform, new Vector3(0f, 1.62f, 0f), new Vector3(leafW - 0.08f, 1.38f, 0.03f), p.AcrylicClear, true);
            Box("Moldura_E_Aro",  left.transform, new Vector3(leafW * 0.48f, 1.16f, 0f), new Vector3(0.05f, 2.32f, 0.065f), p.DarkFrame, false);
            Box("Faixa_Sinal_E",  left.transform, new Vector3(0f, 1.28f, 0f), new Vector3(leafW - 0.08f, 0.12f, 0.038f), requireBasicEpi ? p.Yellow : p.Cyan, false);

            var right = new GameObject("Folha_Dir");
            right.transform.SetParent(root.transform, false);
            right.transform.localPosition = new Vector3(leafW * 0.5f, 0f, 0f);
            Box("Moldura_D_Base", right.transform, new Vector3(0f, 0.46f, 0f), new Vector3(leafW - 0.02f, 0.92f, 0.055f), p.LockerSteel, true);
            Box("Moldura_D_Vid",  right.transform, new Vector3(0f, 1.62f, 0f), new Vector3(leafW - 0.08f, 1.38f, 0.03f), p.AcrylicClear, true);
            Box("Moldura_D_Aro",  right.transform, new Vector3(-leafW * 0.48f, 1.16f, 0f), new Vector3(0.05f, 2.32f, 0.065f), p.DarkFrame, false);
            Box("Faixa_Sinal_D",  right.transform, new Vector3(0f, 1.28f, 0f), new Vector3(leafW - 0.08f, 0.12f, 0.038f), requireBasicEpi ? p.Yellow : p.Cyan, false);

            var ctrl = root.AddComponent<SensorSlidingDoor>();
            ctrl.leftLeaf = left.transform;
            ctrl.rightLeaf = right.transform;
            ctrl.sensorLedRenderer = led.GetComponent<Renderer>();
            ctrl.runner = runner;
            ctrl.requireBasicEpi = requireBasicEpi;
            ctrl.slideDistance = leafW - 0.06f;
            ctrl.openRadius = 1.85f;
            ctrl.closeRadius = 2.35f;
            return root;
        }

        /// <summary>
        /// Totem Cilíndrico Inox de Álcool Gel 70% + Lixeira Cônica Seletiva de EPIs com Pedal (ZERO blocos quadrados!).
        /// Frente voltada para -X local (rotY = +90° aponta para o Sul +Z!).
        /// </summary>
        private static void BuildRealisticHygieneTotemAndBin(Transform parent, Vector3 worldPos, float rotY, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var totem = new GameObject("Totem_Higiene_e_Descarte_EPI");
            totem.transform.SetParent(parent, false);
            totem.transform.position = worldPos;
            totem.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Totem Cilíndrico em Aço Inox Escovado com base circular pesada, frasco translúcido de gel, bico cromado, aparador curvo e pedal!
            Cyl("Totem_Base_Circ",   totem.transform, new Vector3(0f, 0.022f, 0f), new Vector3(0.42f, 0.022f, 0.42f), p.DarkFrame, true);
            Cyl("Totem_Coluna_Inox", totem.transform, new Vector3(0f, 0.68f, 0f),  new Vector3(0.16f, 0.65f, 0.16f), p.Steel, true);
            Cyl("Totem_Anel_Azul",   totem.transform, new Vector3(0f, 1.32f, 0f),  new Vector3(0.175f, 0.04f, 0.175f), p.Blue, false);
            // Cabeçote frontal com dispensador real + reservatório transparente azul-gel + bico cromado + pingadeira + pedal
            Box("Totem_Suporte_Gel", totem.transform, new Vector3(-0.10f, 1.12f, 0f), new Vector3(0.08f, 0.34f, 0.16f), p.DarkFrame, false);
            Cyl("Totem_Frasco_Gel",  totem.transform, new Vector3(-0.13f, 1.16f, 0f), new Vector3(0.11f, 0.11f, 0.11f), p.AcrylicClear, false);
            Cyl("Totem_Liquido_Gel", totem.transform, new Vector3(-0.13f, 1.13f, 0f), new Vector3(0.088f, 0.075f, 0.088f), p.Cyan, false);
            Cyl("Totem_Bico_Inox",   totem.transform, new Vector3(-0.19f, 1.03f, 0f), new Vector3(0.022f, 0.045f, 0.022f), p.Steel, false, Quaternion.Euler(0f, 0f, 70f));
            Cyl("Totem_Aparador",    totem.transform, new Vector3(-0.17f, 0.89f, 0f), new Vector3(0.15f, 0.015f, 0.15f), p.DarkFrame, false);
            Box("Totem_Pedal_Pe",    totem.transform, new Vector3(-0.17f, 0.07f, 0f), new Vector3(0.18f, 0.024f, 0.09f), p.Yellow, false);
            IndustrialFactoryDetailsBuilder.BuildWallSign(totem.transform, "Placa_Totem_Higiene",
                new Vector3(0.04f, 1.66f, 0f), 90f, "HIGIENIZE AS MÃOS\nÁLCOOL EM GEL 70%",
                new Color(0.06f, 0.44f, 0.72f), 0.92f, 0.44f, p, 94);

            // Lixeira Industrial Cilíndrica Cônica Seletiva de EPIs (Lathe suave + tampa domo inox + abertura basculante + pedal!)
            var bin = new GameObject("Lixeira_Seletiva_EPI");
            bin.transform.SetParent(totem.transform, false);
            bin.transform.localPosition = new Vector3(0f, 0f, -0.78f);
            var binCol = bin.AddComponent<BoxCollider>();
            binCol.center = new Vector3(0f, 0.46f, 0f);
            binCol.size = new Vector3(0.46f, 0.92f, 0.46f);

            Vector2[] binBodyProf =
            {
                new Vector2(0.18f, 0.00f), new Vector2(0.19f, 0.05f), new Vector2(0.21f, 0.68f),
                new Vector2(0.225f, 0.71f), new Vector2(0.205f, 0.72f)
            };
            AttachSmoothMeshProp("Lix_Corpo_Conico", bin.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("EpiBinBody", binBodyProf, 26),
                Vector3.zero, Quaternion.identity, p.Blue);
            Vector2[] binDomeProf =
            {
                new Vector2(0.225f, 0.00f), new Vector2(0.222f, 0.08f), new Vector2(0.195f, 0.16f),
                new Vector2(0.135f, 0.22f), new Vector2(0.001f, 0.24f)
            };
            AttachSmoothMeshProp("Lix_Tampa_Domo_Inox", bin.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("EpiBinDome", binDomeProf, 26),
                new Vector3(0f, 0.71f, 0f), Quaternion.identity, p.Steel);
            Box("Lix_Boca_Basc",  bin.transform, new Vector3(-0.20f, 0.80f, 0f), new Vector3(0.04f, 0.12f, 0.22f), p.MonitorDark, false);
            Box("Lix_Pedal_Pe",   bin.transform, new Vector3(-0.24f, 0.05f, 0f), new Vector3(0.12f, 0.024f, 0.14f), p.Yellow, false);
            IndustrialFactoryDetailsBuilder.BuildWallSign(bin.transform, "Placa_Lixeira_EPI",
                new Vector3(-0.225f, 0.42f, 0f), 90f, "DESCARTE\nDE EPIs",
                new Color(0.06f, 0.30f, 0.62f), 0.30f, 0.22f, p, 80);
        }

        private static GameObject AttachSmoothMeshProp(string name, Transform parent, Mesh mesh, Vector3 localPos, Quaternion localRot, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static void BuildReceptionArmchair(Transform parent, string name, Vector3 pos, float rotY, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var c = new GameObject(name);
            c.transform.SetParent(parent, false);
            c.transform.position = pos;
            c.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            // Collider sólido de altura completa (1.05m) impedindo totalmente o avatar de subir ou atravessar o encosto!
            var solid = c.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, 0.52f, 0f);
            solid.size = new Vector3(0.84f, 1.04f, 0.80f);

            Box("Base",    c.transform, new Vector3(0f, 0.22f, 0f),    new Vector3(0.76f, 0.22f, 0.72f), p.DarkFrame, false);
            Box("Assento", c.transform, new Vector3(0f, 0.38f, 0.04f), new Vector3(0.68f, 0.12f, 0.64f), p.LockerSteel, false);
            Box("Encosto", c.transform, new Vector3(0f, 0.64f, -0.28f),new Vector3(0.76f, 0.56f, 0.16f), p.Blue, false);
            Box("Braco_E", c.transform, new Vector3(-0.35f, 0.44f, 0f),new Vector3(0.10f, 0.42f, 0.70f), p.DarkFrame, false);
            Box("Braco_D", c.transform, new Vector3( 0.35f, 0.44f, 0f),new Vector3(0.10f, 0.42f, 0.70f), p.DarkFrame, false);

            var seat = c.AddComponent<SittableSeat>();
            seat.seatLabel = "Poltrona da Recepção SST";
            seat.seatLocalOffset = new Vector3(0f, -0.22f, 0.08f);
            seat.standLocalOffset = new Vector3(0f, 0.06f, 0.82f);
            seat.seatFacingLocalYaw = 0f;
            var sInt = c.AddComponent<MvpInteractable>();
            sInt.kind = InteractableKind.SitSeat;
            sInt.itemId = $"Assento_{name}";
            sInt.displayLabel = "Sentar na Poltrona da Recepção SST";
            sInt.interactRadius = 2.0f;
            sInt.sittableSeat = seat;
        }

        /// <summary>
        /// Extrai a malha 3D REAL do capacete industrial (Worker_Helnet) direto do Worker.fbx (ZERO cilindro primitivo!)
        /// e a pousa perfeitamente apoiada sobre a superfície alvo.
        /// </summary>
        private static void SpawnRealHardHatProp(string name, Transform parent, Vector3 tableSurfacePos, float rotY, Color tint, Material fallbackMat)
        {
            const string fbxPath = "Assets/UnityFactorySceneHDRP/Scene_Factory/Movable/Models/Worker.fbx";
            Mesh helmetMesh = null;
            var subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            if (subAssets != null)
            {
                for (int i = 0; i < subAssets.Length; i++)
                {
                    if (subAssets[i] is Mesh m)
                    {
                        string low = m.name.ToLowerInvariant();
                        if (low.Contains("helm") || low.Contains("heln") || low.Contains("hat"))
                        {
                            helmetMesh = m;
                            break;
                        }
                    }
                }
            }

            if (helmetMesh == null) return;

            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = tableSurfacePos;
            holder.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            var meshGo = new GameObject("Helmet_Mesh");
            meshGo.transform.SetParent(holder.transform, false);
            var mf = meshGo.AddComponent<MeshFilter>();
            mf.sharedMesh = helmetMesh;
            var mr = meshGo.AddComponent<MeshRenderer>();

            // Clona material PBR real Worker_Helnet.mat com a cor solicitada!
            string safeMat = name.Replace(" ", "_");
            string matPath = $"Assets/_Project/Materials/Mat_Prop_{safeMat}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Material src = AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityFactorySceneHDRP/Scene_Factory/Movable/Materials/Worker_Helnet.mat");
                mat = src != null ? new Material(src) : new Material(fallbackMat);
                Directory.CreateDirectory("Assets/_Project/Materials");
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            mr.sharedMaterial = mat;

            // Alinha a base exata da malha do capacete (que no Worker.fbx está na altura da cabeça ~1.7m) sobre a superfície da mesa!
            Bounds b = helmetMesh.bounds;
            meshGo.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        }

        public static void BuildOfficePlant(Transform parent, string name, Vector3 pos, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var pl = new GameObject(name);
            pl.transform.SetParent(parent, false);
            pl.transform.position = pos;
            // Cachepot corporativo escalonado com borda metálica e substrato escuro
            Cyl("Vaso_Base",   pl.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.30f, 0.12f, 0.30f), p.DarkFrame, true);
            Cyl("Vaso_Corpo",  pl.transform, new Vector3(0f, 0.32f, 0f), new Vector3(0.36f, 0.14f, 0.36f), p.DarkFrame, true);
            Cyl("Vaso_Borda",  pl.transform, new Vector3(0f, 0.47f, 0f), new Vector3(0.39f, 0.025f, 0.39f), p.Steel, false);
            Cyl("Substrato",   pl.transform, new Vector3(0f, 0.46f, 0f), new Vector3(0.33f, 0.015f, 0.33f), p.MonitorDark, false);
            // 3 caules lenhosos + 14 folhas botânicas inclinadas em leque (visual natural, zero cilindros empilhados!)
            Cyl("Caule_Central", pl.transform, new Vector3(0f, 0.74f, 0f), new Vector3(0.038f, 0.28f, 0.038f), p.DeskWood, false);
            Cyl("Caule_Lat_A",   pl.transform, new Vector3(0.04f, 0.70f, 0.03f), new Vector3(0.028f, 0.24f, 0.028f), p.DeskWood, false, Quaternion.Euler(14f, 0f, -12f));
            Cyl("Caule_Lat_B",   pl.transform, new Vector3(-0.04f, 0.68f, -0.02f), new Vector3(0.028f, 0.22f, 0.028f), p.DeskWood, false, Quaternion.Euler(-12f, 0f, 14f));
            for (int i = 0; i < 14; i++)
            {
                float yaw = i * 52f;
                float layer = i < 6 ? 0f : (i < 11 ? 1f : 2f);
                float h = 0.80f + layer * 0.22f + (i % 2) * 0.04f;
                float rad = 0.17f - layer * 0.038f;
                float tilt = 42f - layer * 12f;
                float len = 0.30f - layer * 0.04f;
                float wid = 0.095f - layer * 0.012f;
                float radYaw = yaw * Mathf.Deg2Rad;
                var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leaf.name = $"Folha_{i}";
                leaf.transform.SetParent(pl.transform, false);
                leaf.transform.localPosition = new Vector3(Mathf.Sin(radYaw) * rad, h, Mathf.Cos(radYaw) * rad);
                leaf.transform.localRotation = Quaternion.Euler(tilt, yaw, (i % 2 == 0 ? 8f : -8f));
                leaf.transform.localScale = new Vector3(wid, 0.012f, len);
                leaf.GetComponent<Renderer>().sharedMaterial = p.Green;
                UObject.DestroyImmediate(leaf.GetComponent<Collider>());
            }
        }

        private static void BuildEpiDispenserTouchscreen(Transform parent, Vector3 localPos, float width, float height, out Text footerTxt, out Image footerBg)
        {
            var cGo = new GameObject("Tela_Touchscreen_EPI_NR06");
            cGo.transform.SetParent(parent, false);
            cGo.transform.localPosition = localPos;
            cGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var rt = cGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(620f, 590f);
            rt.localScale = new Vector3(width / 620f, height / 590f, 1f);

            var bg = cGo.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.08f, 0.13f, 1f);
            bg.raycastTarget = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Header azul SENAI
            var hdr = new GameObject("Header");
            hdr.transform.SetParent(cGo.transform, false);
            var hdrImg = hdr.AddComponent<Image>();
            hdrImg.color = new Color(0.08f, 0.44f, 0.80f, 1f);
            hdrImg.raycastTarget = false;
            var hRt = hdr.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 0.80f); hRt.anchorMax = new Vector2(1f, 1f);
            hRt.offsetMin = Vector2.zero; hRt.offsetMax = Vector2.zero;

            var hTxtGo = new GameObject("Title");
            hTxtGo.transform.SetParent(hdr.transform, false);
            var hTxt = hTxtGo.AddComponent<Text>();
            hTxt.font = font; hTxt.fontStyle = FontStyle.Bold; hTxt.fontSize = 30;
            hTxt.color = Color.white; hTxt.alignment = TextAnchor.MiddleCenter;
            hTxt.raycastTarget = false;
            hTxt.text = "DISPENSER AUTOMÁTICO\nCONTROLE DE EPIs · NR-06";
            Stretch(hTxtGo.GetComponent<RectTransform>(), 10f, 10f, 4f, 4f);

            // Inventário limpo e legível à distância
            var body = new GameObject("Body");
            body.transform.SetParent(cGo.transform, false);
            var bTxt = body.AddComponent<Text>();
            bTxt.font = font; bTxt.fontStyle = FontStyle.Bold; bTxt.fontSize = 26; bTxt.lineSpacing = 1.48f;
            bTxt.color = new Color(0.92f, 0.97f, 1f); bTxt.alignment = TextAnchor.UpperLeft;
            bTxt.raycastTarget = false;
            bTxt.text =
                "[01] BOTINA COMPOSITE · CA 42108\n" +
                "[02] ÓCULOS ANTIRRISCO · CA 11268\n" +
                "[03] PROTETOR AURICULAR · CA 14235\n" +
                "---------------------------------\n" +
                "AUDITORIA DE CA & CHECKLIST ATIVO";
            var bRt = body.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.18f); bRt.anchorMax = new Vector2(1f, 0.78f);
            bRt.offsetMin = new Vector2(24f, 10f); bRt.offsetMax = new Vector2(-20f, -12f);

            // Rodapé CTA verde (atualizado ao vivo pelo EpiDispenser3DController!)
            var ftr = new GameObject("Footer");
            ftr.transform.SetParent(cGo.transform, false);
            footerBg = ftr.AddComponent<Image>();
            footerBg.color = new Color(0.08f, 0.56f, 0.36f, 1f);
            footerBg.raycastTarget = false;
            var fRt = ftr.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f); fRt.anchorMax = new Vector2(1f, 0.17f);
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;

            var fTxtGo = new GameObject("CTA");
            fTxtGo.transform.SetParent(ftr.transform, false);
            footerTxt = fTxtGo.AddComponent<Text>();
            footerTxt.font = font; footerTxt.fontStyle = FontStyle.Bold; footerTxt.fontSize = 24;
            footerTxt.color = Color.white; footerTxt.alignment = TextAnchor.MiddleCenter;
            footerTxt.raycastTarget = false;
            footerTxt.text = "PRESSIONE [E] PARA RETIRAR KIT NR-06";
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

            // =========================================================================
            // A) S5 - MANUTENÇÃO INDUSTRIAL, PCM & LOTO (X -38.4..-30.2, Z -19.2..-4.4)
            // 100% Prefabs PBR Reais + Painel Digital PCM ao Vivo + Estação LOTO HD (ZERO blocos crus e ZERO duplicação da Ferramentaria!)
            // =========================================================================
            Box("Piso_Oficina_Manutencao", maint.transform, new Vector3(-34.3f, 0.012f, -11.8f), new Vector3(8.2f, 0.016f, 14.8f), p.OfficeFloor, false);
            BuildFloorBorder(maint.transform, "Borda_Manutencao_Mezanino", new Vector3(-34.3f, 0.018f, -11.8f), 8.2f, 14.8f, p.Yellow);

            // Paredes internas fechadas na face Oeste (X=-38.32), Norte (Z=-19.12) e fechamento parcial Sul (Z=-4.48)
            Box("Parede_Oeste_Manutencao",   maint.transform, new Vector3(-38.32f, 1.50f, -11.8f),  new Vector3(0.16f, 3.00f, 14.8f), p.OfficeWall, true);
            Box("Rodape_Oeste_Manutencao",   maint.transform, new Vector3(-38.22f, 0.14f, -11.8f),  new Vector3(0.04f, 0.28f, 14.6f), p.DarkFrame, false);
            Box("Parede_Norte_Manutencao",   maint.transform, new Vector3(-34.30f, 1.50f, -19.12f), new Vector3(8.20f, 3.00f, 0.16f), p.OfficeWall, true);
            Box("Rodape_Norte_Manutencao",   maint.transform, new Vector3(-34.30f, 0.14f, -19.02f), new Vector3(8.00f, 0.28f, 0.04f), p.DarkFrame, false);
            Box("MeiaParede_Sul_Manutencao", maint.transform, new Vector3(-36.20f, 1.50f, -4.48f),  new Vector3(4.20f, 3.00f, 0.16f), p.OfficeWall, true);
            Box("Faixa_Amarela_Sul_Manut",   maint.transform, new Vector3(-36.20f, 0.14f, -4.58f),  new Vector3(4.10f, 0.24f, 0.04f), p.Yellow, false);

            // 4 Luminárias LED lineares no teto sob o mezanino + 2 Point Lights suaves
            for (int l = 0; l < 4; l++)
                Box($"Lum_LED_Manut_{l + 1}", maint.transform, new Vector3(-34.2f, 2.94f, -17.2f + l * 3.6f), new Vector3(2.8f, 0.04f, 0.28f), p.SkylightEmissive, false);
            for (int i = 0; i < 2; i++)
            {
                var mlGo = new GameObject($"Luz_Manutencao_SobMez_{i + 1}");
                mlGo.transform.SetParent(maint.transform, false);
                mlGo.transform.position = new Vector3(-34.2f, 2.75f, -15.4f + i * 7.2f);
                var ml = mlGo.AddComponent<Light>();
                ml.type = LightType.Point;
                ml.color = new Color(0.96f, 0.98f, 1.0f);
                ml.intensity = 9.0f;
                ml.range = 12.5f;
                ml.shadows = LightShadows.None;
            }

            // Placa única institucional do Setor S5 (removida a placa duplicada de "Ferramentaria", que pertence à Faixa Sul!)
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(maint.transform, "Placa_Depto_Manutencao_Mezanino",
                new Vector3(-30.25f, 2.76f, -11.4f), -90f,
                "S5 · MANUTENÇÃO INDUSTRIAL, PCM & LOTO (NR-10/NR-12)",
                new Color(0.78f, 0.24f, 0.06f), 5.6f, 0.48f, false, p);

            // -------------------------------------------------------------------------
            // ZONA 1 (SUL SOB MEZANINO): ESTAÇÃO LOTO HD INTERATIVA [E] + BANCADA ELÉTRICA PBR REAL
            // -------------------------------------------------------------------------
            BuildRealisticLotoStation(maint.transform, new Vector3(-38.18f, 0f, -6.5f), p);

            SpawnCleanPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Manutencao_Eletrica", maint.transform,
                new Vector3(-35.8f, 0f, -6.2f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            SpawnCleanPrefab($"{WpPref}/StackingTote.prefab", "Maleta_Testes_Eletricos", maint.transform,
                new Vector3(-35.8f, 0.88f, -6.5f), Quaternion.identity, Vector3.one * 0.72f);
            SpawnCleanPrefab($"{UwBgPref}/PlasticBox_A.prefab", "Caixa_Componentes_CLP", maint.transform,
                new Vector3(-35.8f, 0.88f, -5.8f), Quaternion.identity, Vector3.one * 0.72f);
            MvpFactorySceneGenerator.SpawnStyledWorker("Tecnico_Eletrica_Lucas", maint.transform,
                new Vector3(-34.6f, 0f, -6.2f), Quaternion.Euler(0f, -90f, 0f),
                new Color(0.14f, 0.34f, 0.66f), new Color(0.95f, 0.78f, 0.12f), acIdle, false, true, false);

            // -------------------------------------------------------------------------
            // ZONA 2 (CENTRO SOB MEZANINO): DIAGNÓSTICO CLP, BANCADAS PBR REAIS & CARRINHOS DE MANUTENÇÃO (ZERO BLOCOS!)
            // -------------------------------------------------------------------------
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Painel_Diagnostico_CLP_Manut_1",
                maint.transform, new Vector3(-37.2f, 0f, -9.8f), 90f, 1.55f, true);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Painel_Diagnostico_CLP_Manut_2",
                maint.transform, new Vector3(-37.2f, 0f, -11.6f), 90f, 1.55f, true);

            // 2 Bancadas Industriais PBR reais (PackingTable) com caixas KLT e carrinhos móveis PBR (Cart + Trolley)!
            SpawnCleanPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Diagnostico_Manut_1", maint.transform,
                new Vector3(-33.8f, 0f, -9.5f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            SpawnCleanPrefab($"{WpPref}/StackingTote.prefab", "Kit_Inspecao_Manut_1", maint.transform,
                new Vector3(-33.8f, 0.88f, -9.2f), Quaternion.identity, Vector3.one * 0.75f);
            SpawnCleanPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Diagnostico_Manut_2", maint.transform,
                new Vector3(-33.8f, 0f, -12.6f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            SpawnCleanPrefab($"{UwBgPref}/PlasticBox_B.prefab", "Kit_Preditiva_Manut_2", maint.transform,
                new Vector3(-33.8f, 0.88f, -12.4f), Quaternion.identity, Vector3.one * 0.75f);

            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Cart.prefab", "Carrinho_Ferramentas_LOTO_Real",
                maint.transform, new Vector3(-31.8f, 0f, -9.4f), 90f, 1.45f, true);
            SpawnCleanPrefab($"{UwBgPref}/Trolley.prefab", "Carrinho_Manutencao_Preventiva", maint.transform,
                new Vector3(-31.8f, 0f, -12.6f), Quaternion.Euler(0f, -35f, 0f), Vector3.one);

            // -------------------------------------------------------------------------
            // ZONA 3 (NORTE SOB MEZANINO): ALMOXARIFADO DE SOBRESSALENTES PBR + PAINEL DIGITAL PCM AO VIVO + TERMINAL PCM [E]
            // -------------------------------------------------------------------------
            float[] shelfZs = { -14.2f, -16.2f, -18.0f };
            for (int r = 0; r < shelfZs.Length; r++)
            {
                var sh = SpawnCleanPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", $"Estante_Materiais_Manut_{r + 1}", maint.transform,
                    new Vector3(-37.4f, 0f, shelfZs[r]), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
                PopulateBoltlessShelfClean(sh, r);
            }

            // PAINEL DIGITAL PCM / CMMS AO VIVO (4K, atualiza automaticamente conforme o aluno ajusta o PCM e LOTO!)
            BuildLivePcmDigitalBoard(maint.transform, new Vector3(-33.5f, 1.88f, -18.96f), 4.50f, 1.72f, p);

            // ESTAÇÃO INTERATIVA PCM / CMMS [E] com mesa PBR real (PackingTable) + monitores + Tablet real!
            var pcmStation = new GameObject("Estacao_PCM_CMMS_Manutencao");
            pcmStation.transform.SetParent(maint.transform, false);
            pcmStation.transform.position = new Vector3(-33.5f, 0f, -16.8f);
            SpawnCleanPrefab($"{WpPref}/PackingTable.prefab", "Mesa_PCM_Real", pcmStation.transform, Vector3.zero, Quaternion.identity, Vector3.one);
            Box("PCM_Monitor_A",  pcmStation.transform, new Vector3(-0.36f, 1.18f, -0.18f), new Vector3(0.66f, 0.38f, 0.035f), p.MonitorDark, false);
            Box("PCM_Tela_A",     pcmStation.transform, new Vector3(-0.36f, 1.18f, -0.155f),new Vector3(0.60f, 0.32f, 0.015f), p.ScreenGlow, false);
            Box("PCM_Monitor_B",  pcmStation.transform, new Vector3( 0.36f, 1.18f, -0.18f), new Vector3(0.66f, 0.38f, 0.035f), p.MonitorDark, false);
            Box("PCM_Tela_B",     pcmStation.transform, new Vector3( 0.36f, 1.18f, -0.155f),new Vector3(0.60f, 0.32f, 0.015f), p.Cyan, false);
            Box("PCM_Base_A",     pcmStation.transform, new Vector3(-0.36f, 0.96f, -0.20f), new Vector3(0.06f, 0.16f, 0.06f), p.DarkFrame, false);
            Box("PCM_Base_B",     pcmStation.transform, new Vector3( 0.36f, 0.96f, -0.20f), new Vector3(0.06f, 0.16f, 0.06f), p.DarkFrame, false);
            Box("PCM_Teclado",    pcmStation.transform, new Vector3(0f, 0.90f, 0.14f),      new Vector3(0.44f, 0.022f, 0.14f), p.MonitorDark, false);

            var pcmInt = pcmStation.AddComponent<MvpInteractable>();
            pcmInt.kind = InteractableKind.MaintenancePcmTerminal;
            pcmInt.itemId = "Terminal_PCM_Manutencao_S5";
            pcmInt.displayLabel = "Terminal PCM / CMMS · Emitir OS, Parar Máquina & LOTO";
            pcmInt.interactRadius = 3.4f;
            var pcmMarker = pcmStation.AddComponent<DiegeticStationMarker>();
            pcmMarker.ringRadius = 1.05f;
            pcmMarker.localOffset = new Vector3(0f, 0.03f, 1.15f);

            // =========================================================================
            // B) CORREDOR NORTE · ROTA DE SEGURANÇA + PORTA CORTA-FOGO DE SAÍDA DE EMERGÊNCIA NR-23!
            // (100% malhas esculpidas Lathe realistas — ZERO cubos em lixeiras, cone, extintores, hidrante ou limpeza!)
            // =========================================================================
            var corr = new GameObject("Corredor_Norte_Rota_Seguranca");
            corr.transform.SetParent(maint.transform, false);

            // Pintura de Rota de Fuga (faixa verde central levando direto até a Porta de Saída de Emergência!)
            Box("Rota_Verde_Central", corr.transform, new Vector3(-28.70f, 0.014f, -12.0f), new Vector3(0.56f, 0.008f, 13.4f), p.Green, false);
            Box("Rota_Amarela_Oeste", corr.transform, new Vector3(-29.25f, 0.015f, -12.0f), new Vector3(0.10f, 0.009f, 13.4f), p.Yellow, false);
            Box("Rota_Amarela_Leste", corr.transform, new Vector3(-28.15f, 0.015f, -12.0f), new Vector3(0.10f, 0.009f, 13.4f), p.Yellow, false);
            for (int z = 0; z < 4; z++)
                Box($"Zebra_CorrN_{z}", corr.transform, new Vector3(-29.4f + z * 0.45f, 0.015f, -5.2f), new Vector3(0.24f, 0.008f, 0.95f), p.Yellow, false);

            // Guarda-corpos amarelos separando o Corredor Norte da Oficina de Manutenção (vão largo aberto p/ acesso!)
            Box("Guard_Corr_Poste1", corr.transform, new Vector3(-30.15f, 0.50f, -18.2f), new Vector3(0.09f, 1.00f, 0.09f), p.Yellow, true);
            Box("Guard_Corr_Poste2", corr.transform, new Vector3(-30.15f, 0.50f, -12.4f), new Vector3(0.09f, 1.00f, 0.09f), p.Yellow, true);
            Box("Guard_Corr_BarraN", corr.transform, new Vector3(-30.15f, 0.90f, -15.3f), new Vector3(0.07f, 0.08f, 5.85f), p.Yellow, false);
            Box("Guard_Corr_BarraM", corr.transform, new Vector3(-30.15f, 0.48f, -15.3f), new Vector3(0.07f, 0.08f, 5.85f), p.Yellow, false);

            // 1) PORTA REAL DE SAÍDA DE EMERGÊNCIA CORTA-FOGO NR-23 no fundo Norte (X = -28.70, Z = -19.04) para onde a seta aponta!
            BuildEmergencyExitDoor(corr.transform, new Vector3(-28.70f, 0f, -19.04f), p);

            // 2) Parede Leste do Corredor (face Oeste do Setor 1 em X=-27.28):
            IndustrialFactoryDetailsBuilder.BuildWallSign(corr.transform, "Placa_NR26_CorredorN",
                new Vector3(-27.32f, 2.25f, -6.8f), 90f, "NR-26 · EPI OBRIGATÓRIO\nCAPACETE · ÓCULOS · BOTINA",
                new Color(0.08f, 0.36f, 0.72f), 1.25f, 0.62f, p, 78);
            IndustrialFactoryDetailsBuilder.BuildWallSign(corr.transform, "Placa_Saida_Emerg_CorrN",
                new Vector3(-27.32f, 2.25f, -8.3f), 90f, "SAÍDA DE EMERGÊNCIA →",
                new Color(0.08f, 0.56f, 0.26f), 1.25f, 0.38f, p, 78);

            // 2 Extintores Esculpidos Realistas (Lathe + válvula + manômetro + mangueira!) + Caixa de Hidrante com vidro e mangueira!
            BuildRealisticFireExtinguisher(corr.transform, "Extintor_Real_CorrN_1", new Vector3(-27.46f, 0.62f, -6.50f), 90f, p);
            BuildRealisticFireExtinguisher(corr.transform, "Extintor_Real_CorrN_2", new Vector3(-27.46f, 0.62f, -7.12f), 90f, p);
            BuildRealisticFireHydrantBox(corr.transform, "Caixa_Hidrante_Real_CorrN", new Vector3(-27.36f, 1.15f, -8.25f), 90f, p);
            BuildFloorBorder(corr.transform, "Quad_Desobstruir_1", new Vector3(-27.72f, 0.017f, -6.80f), 0.78f, 1.15f, p.Red);
            BuildFloorBorder(corr.transform, "Quad_Desobstruir_2", new Vector3(-27.72f, 0.017f, -8.25f), 0.78f, 0.95f, p.Red);

            // Quadro Grande GESTÃO À VISTA - GALPÃO 1
            IndustrialFactoryDetailsBuilder.BuildWallSign(corr.transform, "Quadro_Gestao_Vista_Galpao1",
                new Vector3(-27.32f, 1.65f, -11.4f), 90f,
                "GESTÃO À VISTA · GALPÃO 1\nESTAMOS HÁ 142 DIAS SEM ACIDENTES\nOEE META: 85%  ·  5S ATIVO  ·  LOTO NR-10/12",
                new Color(0.08f, 0.34f, 0.64f), 3.40f, 1.28f, p, 84);

            // 3 Lixeiras Cônicas Realistas (Lathe + tampa domo + pedal + etiqueta!) + Cone Cônico Realista com faixas brancas!
            BuildConicalRecycleBin(corr.transform, "Lixeira_CorrN_Metal",    new Vector3(-27.56f, 0f, -13.60f), 0f, "METAL",    new Color(0.88f, 0.68f, 0.06f), p.Yellow, p);
            BuildConicalRecycleBin(corr.transform, "Lixeira_CorrN_Plastico", new Vector3(-27.56f, 0f, -14.22f), 0f, "PLÁSTICO", new Color(0.82f, 0.14f, 0.14f), p.Red,    p);
            BuildConicalRecycleBin(corr.transform, "Lixeira_CorrN_Papel",    new Vector3(-27.56f, 0f, -14.84f), 0f, "PAPEL",    new Color(0.08f, 0.38f, 0.78f), p.Blue,   p);
            BuildRealisticTrafficCone(corr.transform, "Cone_Transito_CorrN", new Vector3(-27.64f, 0f, -15.52f), p);

            // Estação de Limpeza 5S realista na lateral Leste (X=-27.34, Z=-17.0 — 100% fora da frente da Porta de Emergência!)
            BuildRealisticCleaning5SStation(corr.transform, new Vector3(-27.34f, 0f, -17.0f), p);

            // Espelho convexo de segurança no canto superior + Placa de Rota de Segurança
            Cyl("Espelho_Convexo_Aro", corr.transform, new Vector3(-27.45f, 2.95f, -17.8f), new Vector3(0.68f, 0.06f, 0.68f), p.Red, false, Quaternion.Euler(45f, -45f, 0f));
            Cyl("Espelho_Convexo_Vid", corr.transform, new Vector3(-27.48f, 2.93f, -17.77f), new Vector3(0.60f, 0.05f, 0.60f), p.Steel, false, Quaternion.Euler(45f, -45f, 0f));
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(corr.transform, "Placa_Fim_Corredor_Norte",
                new Vector3(-28.70f, 3.25f, -16.8f), 180f, "ROTA DE SEGURANÇA · SAÍDA DE EMERGÊNCIA",
                new Color(0.08f, 0.44f, 0.24f), 2.85f, 0.44f, true, p);

            // =========================================================================
            // C) SUBESTAÇÃO ELÉTRICA 380V (LOTO) & CASA DE COMPRESSORES NR-13 UNIFICADA NA PAREDE OESTE (X: -38.4..-32.2, Z: +0.8..+13.0)
            // Reúne os 3 painéis PBR Controller_1 + Estação B5_LOTO + Transformador + 2 Vasos NR-13 + Compressor + Gradil NR-10/12!
            // =========================================================================
            var sub = new GameObject("Subestacao_LOTO_380V_Real");
            sub.transform.SetParent(maint.transform, false);
            BuildFloorBorder(sub.transform, "Borda_Subestacao_Unificada", new Vector3(-35.4f, 0.016f, 6.8f), 6.0f, 12.2f, p.Yellow);
            Box("Tapete_Isolante_NR10", sub.transform, new Vector3(-35.3f, 0.015f, 4.1f), new Vector3(1.8f, 0.02f, 5.4f), p.DarkFrame, false);

            // 3 Painéis Elétricos 380V PBR reais (Controller_1) encostados na parede Oeste
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Quadro_Geral_380V_A",
                sub.transform, new Vector3(-37.3f, 0f, 2.4f), 90f, 1.65f, true);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Quadro_Geral_380V_B",
                sub.transform, new Vector3(-37.3f, 0f, 4.1f), 90f, 1.65f, true);
            IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Quadro_Automacao_NR12",
                sub.transform, new Vector3(-37.3f, 0f, 5.8f), 90f, 1.65f, true);
            SpawnCleanPrefab($"{WpPref}/BlankAFrameSign.prefab", "Cavalete_NR10_LOTO", sub.transform,
                new Vector3(-34.1f, 0f, 1.9f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);

            // Transformador 380V Industrial Aletado logo ao lado dos painéis (Z = 7.9)
            var tr = new GameObject("Transformador_380V_Aletado");
            tr.transform.SetParent(sub.transform, false);
            tr.transform.position = new Vector3(-36.9f, 0f, 7.9f);
            Box("Trafo_Tanque", tr.transform, new Vector3(0f, 0.92f, 0f), new Vector3(1.45f, 1.76f, 1.65f), p.MachineBlue, true);
            for (int f = -3; f <= 3; f++)
                Box($"Trafo_Aleta_{f}", tr.transform, new Vector3(0.78f, 0.94f, f * 0.21f), new Vector3(0.16f, 1.40f, 0.06f), p.Blue, false);
            for (int iso = -1; iso <= 1; iso++)
                Cyl($"Trafo_Isolador_{iso}", tr.transform, new Vector3(0f, 2.02f, iso * 0.42f), new Vector3(0.13f, 0.24f, 0.13f), p.OfficeWall, false);

            // Casa de Compressores NR-13 (Z = 10.2 .. 12.2): Unidade real Line_09 + 2 Vasos de Pressão Azuis esculpidos (Lathe!)
            var compUnit = IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Line_09.prefab", "Unidade_Ar_Comprimido_NR13_Real",
                sub.transform, new Vector3(-36.5f, 0f, 10.1f), 90f, 2.6f, true);
            if (compUnit == null)
            {
                compUnit = IndustrialFactoryDetailsBuilder.SpawnCenteredFactoryPrefab($"{UfBgPref}/Controller_1.prefab", "Unidade_Ar_Comprimido_NR13_Real",
                    sub.transform, new Vector3(-36.5f, 0f, 10.1f), 90f, 1.8f, true);
            }
            if (compUnit != null)
            {
                var compInt = compUnit.AddComponent<MvpInteractable>();
                compInt.kind = InteractableKind.MachineInspectCompressor;
                compInt.itemId = "Maquina_Compressor_NR13";
                compInt.displayLabel = "Unidade de Ar Comprimido (NR-13) · Inspecionar Pressão / Temp";
                compInt.interactRadius = 3.4f;
            }
            Vector2[] tankNr13Prof =
            {
                new Vector2(0.32f, 0.20f), new Vector2(0.42f, 0.34f), new Vector2(0.44f, 0.48f),
                new Vector2(0.44f, 1.88f), new Vector2(0.40f, 2.04f), new Vector2(0.24f, 2.16f), new Vector2(0.001f, 2.20f)
            };
            for (int v = 0; v < 2; v++)
            {
                float vx = -37.25f + v * 1.15f;
                AttachSmoothMeshProp($"Vaso_Pressao_NR13_{v + 1}", sub.transform,
                    SmoothEpiMeshBuilder.BuildLatheMesh($"Nr13Tank_{v}", tankNr13Prof, 24),
                    new Vector3(vx, 0f, 12.05f), Quaternion.identity, p.MachineBlue);
                Cyl($"Vaso_Pe_{v + 1}", sub.transform, new Vector3(vx, 0.12f, 12.05f), new Vector3(0.54f, 0.12f, 0.54f), p.DarkFrame, true);
                Cyl($"Vaso_Tubo_{v + 1}", sub.transform, new Vector3(vx, 2.52f, 12.05f), new Vector3(0.07f, 0.34f, 0.07f), p.PipeBlue, false);
            }
            Cyl("Coletor_Ar_NR13", sub.transform, new Vector3(-36.68f, 2.84f, 12.05f), new Vector3(0.08f, 0.72f, 0.08f), p.PipeBlue, false, Quaternion.Euler(0f, 0f, 90f));

            // Gradil amarelo de proteção NR-10 / NR-12 fechando Norte, Sul e metade Sul-Leste (deixando vão aberto na frente dos painéis 380V p/ acesso B5_LOTO!)
            IndustrialFactoryDetailsBuilder.BuildSafetyFencePublic(sub.transform, "Grade_Sub_Norte",  new Vector3(-35.4f, 0f,  0.75f), 5.8f,  0f, p);
            IndustrialFactoryDetailsBuilder.BuildSafetyFencePublic(sub.transform, "Grade_Sub_Sul",    new Vector3(-35.4f, 0f, 12.95f), 5.8f,  0f, p);
            IndustrialFactoryDetailsBuilder.BuildSafetyFencePublic(sub.transform, "Grade_Sub_LesteS", new Vector3(-32.45f, 0f,  9.75f), 6.4f, 90f, p);

            IndustrialFactoryDetailsBuilder.BuildWallSign(sub.transform, "Placa_NR10_Subestacao_Oeste",
                new Vector3(-37.8f, 3.05f, 4.1f), -90f,
                "PERIGO · ALTA TENSÃO 380V · LOTO (NR-10)\nEPI OBRIGATÓRIO: LUVAS ISOLANTES CLASSE 0 (CA 28910)",
                new Color(0.86f, 0.50f, 0.04f), 2.85f, 0.68f, p, 90);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(sub.transform, "Placa_Subestacao_Unificada_W",
                new Vector3(-34.6f, 4.45f, 6.8f), -90f,
                "SUBESTAÇÃO 380V (LOTO) & CASA DE COMPRESSORES NR-13",
                new Color(0.08f, 0.12f, 0.18f), 5.4f, 0.64f, true, p);

            var stB5Loto = new GameObject("Estacao_B5_LOTO_380V");
            stB5Loto.transform.SetParent(sub.transform, false);
            stB5Loto.transform.localPosition = new Vector3(-35.2f, 0f, 4.1f);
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

            // =========================================================================
            // D) EQUIPE DE MANUTENÇÃO: TÉCNICO ANDRÉ + LÍDER MARCOS (AO LADO DO TERMINAL PCM, SEM TAMPAR O PAINEL!)
            // =========================================================================
            MvpFactorySceneGenerator.SpawnStyledWorker("Tecnico_Manutencao_Andre", maint.transform,
                new Vector3(-35.0f, 0f, -12.6f), Quaternion.Euler(0f, 90f, 0f),
                new Color(0.14f, 0.34f, 0.66f), new Color(0.95f, 0.78f, 0.12f), acIdle, false, true, false);

            var marcos = MvpFactorySceneGenerator.SpawnStyledWorker("NPC_Manutencao", maint.transform,
                new Vector3(-31.2f, 0f, -16.4f), Quaternion.Euler(0f, -35f, 0f),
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

        // -------------------------------------------------------------------------
        // HELPERS REALISTAS DO SETOR S5 MANUTENÇÃO & CORREDOR DE SEGURANÇA (ZERO BLOCOS CRUS!)
        // -------------------------------------------------------------------------

        private static void BuildLivePcmDigitalBoard(Transform parent, Vector3 pos, float width, float height, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var g = new GameObject("Painel_Digital_PCM_AoVivo_4K");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            // Chassi ultra-slim de TV/Painel LED Industrial 4K
            Box("TV_PCM_Moldura", g.transform, new Vector3(0f, 0f, 0.04f), new Vector3(width + 0.12f, height + 0.12f, 0.07f), p.MonitorDark, false);

            var cGo = new GameObject("Canvas_PCM_Live");
            cGo.transform.SetParent(g.transform, false);
            cGo.transform.localPosition = new Vector3(0f, 0f, -0.005f);
            var canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = cGo.GetComponent<RectTransform>();
            float pxW = 1400f;
            float pxH = pxW * (height / width);
            rt.sizeDelta = new Vector2(pxW, pxH);
            rt.localScale = new Vector3(width / pxW, height / pxH, 1f);

            var bg = cGo.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.07f, 0.12f, 1f);
            bg.raycastTarget = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var ctrl = g.AddComponent<MaintenancePcmBoardController>();

            // Cabeçalho digital laranja/escuro
            var hdr = MakeWorldUiRect("Header", cGo.transform, new Vector2(0, 0.80f), new Vector2(1, 1f), new Color(0.08f, 0.14f, 0.24f, 1f));
            var hTitle = MakeWorldUiText("Title", hdr.transform, "PAINEL DIGITAL PCM / CMMS  ·  CONTROLE DE MANUTENÇÃO & CRONOGRAMA AO VIVO",
                30, FontStyle.Bold, new Color(0.98f, 0.68f, 0.20f), TextAnchor.UpperLeft, font);
            SetWorldOffsets(hTitle.rectTransform, 24, 34, -320, -10);

            ctrl.headerSubText = MakeWorldUiText("Sub", hdr.transform, "PLANTA 100% DISPONÍVEL · USE O TERMINAL PCM [E]",
                20, FontStyle.Normal, new Color(0.80f, 0.90f, 0.98f), TextAnchor.LowerLeft, font);
            SetWorldOffsets(ctrl.headerSubText.rectTransform, 24, 10, -320, -48);

            // Badge LOTO ao vivo no canto superior direito
            var lotoChip = MakeWorldUiRect("LotoChip", hdr.transform, new Vector2(0.77f, 0.22f), new Vector2(0.985f, 0.78f), new Color(0.68f, 0.42f, 0.06f, 1f));
            ctrl.lotoStatusBg = lotoChip.GetComponent<Image>();
            ctrl.lotoStatusText = MakeWorldUiText("LotoTxt", lotoChip.transform, "KIT LOTO: NA ESTAÇÃO", 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, font);
            SetWorldOffsets(ctrl.lotoStatusText.rectTransform, 8, 4, -8, -4);

            // 3 Linhas de Máquinas ao vivo
            string[] names = { "FASE 1 · INJETORA PA66 (LINHA A)", "FASE 2 · PORTAL POKA-YOKE (LINHA B)", "FASE 3 · CÉLULA ROBÓTICA NR-12 (LINHA C)" };
            for (int i = 0; i < 3; i++)
            {
                float yTop = 0.76f - i * 0.215f;
                float yBot = yTop - 0.19f;
                var row = MakeWorldUiRect($"Row_{i}", cGo.transform, new Vector2(0.02f, yBot), new Vector2(0.98f, yTop), new Color(0.07f, 0.11f, 0.18f, 1f));

                var mName = MakeWorldUiText("Name", row.transform, names[i], 24, FontStyle.Bold, Color.white, TextAnchor.UpperLeft, font);
                SetWorldOffsets(mName.rectTransform, 18, 40, -420, -8);

                ctrl.machineDetailTexts[i] = MakeWorldUiText("Detail", row.transform, "", 19, FontStyle.Normal, new Color(0.74f, 0.86f, 0.96f), TextAnchor.LowerLeft, font);
                SetWorldOffsets(ctrl.machineDetailTexts[i].rectTransform, 18, 8, -420, -44);

                var stChip = MakeWorldUiRect("StatusChip", row.transform, new Vector2(0.70f, 0.18f), new Vector2(0.985f, 0.82f), new Color(0.08f, 0.52f, 0.32f, 1f));
                ctrl.machineStatusBgs[i] = stChip.GetComponent<Image>();
                ctrl.machineStatusTexts[i] = MakeWorldUiText("StatusTxt", stChip.transform, "OPERANDO NORMAL", 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, font);
                SetWorldOffsets(ctrl.machineStatusTexts[i].rectTransform, 8, 4, -8, -4);
            }

            // Rodapé de histórico ao vivo
            var ftr = MakeWorldUiRect("Footer", cGo.transform, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.11f), new Color(0.06f, 0.10f, 0.16f, 1f));
            ctrl.footerSummaryText = MakeWorldUiText("FtrTxt", ftr.transform, "CRONOGRAMA PREVENTIVO ATIVO", 19, FontStyle.Bold, new Color(0.64f, 0.92f, 0.78f), TextAnchor.MiddleLeft, font);
            SetWorldOffsets(ctrl.footerSummaryText.rectTransform, 18, 4, -18, -4);

            ctrl.RefreshBoard();
        }

        private static void BuildRealisticLotoStation(Transform parent, Vector3 pos, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var lotoBoard = new GameObject("Estacao_LOTO_Parede_Manutencao");
            lotoBoard.transform.SetParent(parent, false);
            lotoBoard.transform.position = pos;

            // Quadro acrílico industrial vermelho com borda amarela + cabeçalho HD legível + 6 cadeados detalhados com arco em U!
            Box("Loto_Moldura_Amarela", lotoBoard.transform, new Vector3(0f, 1.62f, 0f), new Vector3(0.05f, 1.32f, 2.24f), p.Yellow, false);
            Box("Loto_Quadro_Vermelho", lotoBoard.transform, new Vector3(0.025f, 1.62f, 0f), new Vector3(0.04f, 1.24f, 2.16f), p.Red, false);
            IndustrialFactoryDetailsBuilder.BuildWallSign(lotoBoard.transform, "Placa_Estacao_LOTO_Cab",
                new Vector3(0.055f, 2.06f, 0f), -90f, "ESTAÇÃO LOTO · BLOQUEIO E ETIQUETAGEM (NR-10/12)\nPRESSIONE [E] PARA RETIRAR KIT CADEADO + ETIQUETA",
                new Color(0.76f, 0.10f, 0.10f), 2.10f, 0.36f, p, 72);

            for (int k = 0; k < 6; k++)
            {
                float kz = -0.78f + (k % 3) * 0.78f;
                float ky = 1.62f - (k / 3) * 0.40f;
                // Gancho inox + arco superior do cadeado + corpo metálico + etiqueta branca
                Cyl($"Loto_Gancho_{k}",  lotoBoard.transform, new Vector3(0.06f, ky + 0.08f, kz), new Vector3(0.025f, 0.04f, 0.025f), p.Steel, false, Quaternion.Euler(0f, 0f, 90f));
                Cyl($"Loto_Arco_{k}",    lotoBoard.transform, new Vector3(0.075f, ky + 0.03f, kz), new Vector3(0.07f, 0.05f, 0.07f), p.Steel, false, Quaternion.Euler(0f, 0f, 90f));
                Box($"Loto_Corpo_{k}",   lotoBoard.transform, new Vector3(0.08f, ky - 0.05f, kz), new Vector3(0.045f, 0.11f, 0.09f), (k % 2 == 0) ? p.Yellow : p.DarkFrame, false);
                Box($"Loto_Etiq_{k}",    lotoBoard.transform, new Vector3(0.065f, ky - 0.16f, kz), new Vector3(0.015f, 0.12f, 0.085f), p.CeilingWhite, false);
            }

            var lotoBoardInt = lotoBoard.AddComponent<MvpInteractable>();
            lotoBoardInt.kind = InteractableKind.MaintenanceLotoBoard;
            lotoBoardInt.itemId = "Estacao_Kit_LOTO_S5";
            lotoBoardInt.displayLabel = "Estação LOTO (NR-10/12) · Retirar / Devolver Kit Cadeado & Etiqueta";
            lotoBoardInt.interactRadius = 3.2f;
            var lotoBoardMarker = lotoBoard.AddComponent<DiegeticStationMarker>();
            lotoBoardMarker.ringRadius = 0.85f;
            lotoBoardMarker.localOffset = new Vector3(1.15f, 0.03f, 0f);
        }

        private static void BuildEmergencyExitDoor(Transform parent, Vector3 pos, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var door = new GameObject("Porta_Saida_Emergencia_NR23");
            door.transform.SetParent(parent, false);
            door.transform.position = pos;

            // Batente metálico grafite + folha corta-fogo industrial + visor superior de vidro + barra antipânico inox!
            Box("Batente_Esq",    door.transform, new Vector3(-0.68f, 1.12f, 0.06f), new Vector3(0.10f, 2.24f, 0.18f), p.DarkFrame, true);
            Box("Batente_Dir",    door.transform, new Vector3( 0.68f, 1.12f, 0.06f), new Vector3(0.10f, 2.24f, 0.18f), p.DarkFrame, true);
            Box("Batente_Sup",    door.transform, new Vector3( 0.00f, 2.22f, 0.06f), new Vector3(1.46f, 0.10f, 0.18f), p.DarkFrame, false);
            Box("Folha_CortaFogo",door.transform, new Vector3( 0.00f, 1.09f, 0.05f), new Vector3(1.24f, 2.16f, 0.08f), p.OfficeWall, true);
            Box("Faixa_Verde_Inf",door.transform, new Vector3( 0.00f, 0.20f, 0.095f),new Vector3(1.20f, 0.34f, 0.015f), p.Green, false);
            // Visor de vidro superior emoldurado
            Box("Visor_Mold",     door.transform, new Vector3( 0.00f, 1.66f, 0.092f),new Vector3(0.56f, 0.56f, 0.02f), p.DarkFrame, false);
            Box("Visor_Vidro",    door.transform, new Vector3( 0.00f, 1.66f, 0.098f),new Vector3(0.48f, 0.48f, 0.015f), p.OfficeGlass, false);
            // Barra Antipânico Horizontal em Aço Inox com 2 suportes vermelhos
            Box("Antipanico_BaseE",door.transform,new Vector3(-0.46f, 1.02f, 0.12f), new Vector3(0.08f, 0.14f, 0.08f), p.Red, false);
            Box("Antipanico_BaseD",door.transform,new Vector3( 0.46f, 1.02f, 0.12f), new Vector3(0.08f, 0.14f, 0.08f), p.Red, false);
            Cyl("Antipanico_Barra",door.transform,new Vector3( 0.00f, 1.02f, 0.16f), new Vector3(0.045f, 0.48f, 0.045f), p.Steel, false, Quaternion.Euler(0f, 0f, 90f));
            // Luminária de Emergência Dupla acima da porta + Placa Fotoluminescente NR-23
            Box("Lum_Emerg_Caixa", door.transform, new Vector3(0f, 2.86f, 0.08f), new Vector3(0.42f, 0.18f, 0.12f), p.CeilingWhite, false);
            Cyl("Lum_Emerg_FarolE",door.transform, new Vector3(-0.14f, 2.98f, 0.12f), new Vector3(0.10f, 0.06f, 0.10f), p.SkylightEmissive, false, Quaternion.Euler(90f, 0f, 0f));
            Cyl("Lum_Emerg_FarolD",door.transform, new Vector3( 0.14f, 2.98f, 0.12f), new Vector3(0.10f, 0.06f, 0.10f), p.SkylightEmissive, false, Quaternion.Euler(90f, 0f, 0f));
            IndustrialFactoryDetailsBuilder.BuildWallSign(door.transform, "Placa_Porta_Saida_Emerg",
                new Vector3(0f, 2.50f, 0.12f), 180f, "SAÍDA DE EMERGÊNCIA\nEMPURRE A BARRA ANTIPÂNICO",
                new Color(0.06f, 0.56f, 0.24f), 1.48f, 0.42f, p, 80);

            var inter = door.AddComponent<MvpInteractable>();
            inter.kind = InteractableKind.EmergencyExitDoor;
            inter.itemId = "Porta_Saida_Emergencia_CorrN";
            inter.displayLabel = "Porta Corta-Fogo · Saída de Emergência NR-23 (Verificar Barra Antipânico)";
            inter.interactRadius = 2.8f;
        }

        private static void BuildRealisticFireExtinguisher(Transform parent, string name, Vector3 pos, float rotY, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var ext = new GameObject(name);
            ext.transform.SetParent(parent, false);
            ext.transform.position = pos;
            ext.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Corpo cilíndrico com ombro curvo esculpido por Lathe suave (ZERO cilindro reto!)
            Vector2[] tankProf =
            {
                new Vector2(0.088f, 0.00f), new Vector2(0.092f, 0.04f), new Vector2(0.092f, 0.46f),
                new Vector2(0.082f, 0.53f), new Vector2(0.050f, 0.575f), new Vector2(0.026f, 0.595f),
                new Vector2(0.026f, 0.635f)
            };
            AttachSmoothMeshProp("Ext_Corpo_Lathe", ext.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("FireExtBody", tankProf, 22), Vector3.zero, Quaternion.identity, p.Red);
            // Colarinho metálico + Válvula + 2 alavancas/gatilho + Manômetro + Rótulo frontal + Mangueira lateral!
            Cyl("Ext_Colarinho", ext.transform, new Vector3(0f, 0.64f, 0f), new Vector3(0.056f, 0.02f, 0.056f), p.Steel, false);
            Box("Ext_Valvula",   ext.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.055f, 0.06f, 0.065f), p.MonitorDark, false);
            var hTop = Box("Ext_Gatilho_Sup", ext.transform, new Vector3(0f, 0.725f, 0.075f), new Vector3(0.025f, 0.016f, 0.14f), p.Steel, false);
            hTop.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            Box("Ext_Alca_Inf",  ext.transform, new Vector3(0f, 0.685f, 0.075f), new Vector3(0.025f, 0.016f, 0.13f), p.MonitorDark, false);
            Cyl("Ext_Manometro", ext.transform, new Vector3(0.036f, 0.68f, -0.02f), new Vector3(0.032f, 0.012f, 0.032f), p.Green, false, Quaternion.Euler(0f, 0f, 90f));
            Box("Ext_Rotulo",    ext.transform, new Vector3(0f, 0.28f, -0.092f), new Vector3(0.105f, 0.18f, 0.006f), p.CeilingWhite, false);
            Box("Ext_Faixa_Am",  ext.transform, new Vector3(0f, 0.35f, -0.095f), new Vector3(0.105f, 0.032f, 0.006f), p.Yellow, false);
            // Mangueira preta + bico difusor ao lado do cilindro
            Cyl("Ext_Mangueira", ext.transform, new Vector3(-0.095f, 0.42f, -0.02f), new Vector3(0.024f, 0.24f, 0.024f), p.MonitorDark, false);
            Cyl("Ext_Bico",      ext.transform, new Vector3(-0.095f, 0.16f, -0.02f), new Vector3(0.052f, 0.07f, 0.052f), p.MonitorDark, false);
            // Suporte metálico na parede
            Box("Ext_Suporte",   ext.transform, new Vector3(0f, 0.56f, 0.095f), new Vector3(0.12f, 0.06f, 0.03f), p.DarkFrame, false);
        }

        private static void BuildRealisticFireHydrantBox(Transform parent, string name, Vector3 pos, float rotY, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var hyd = new GameObject(name);
            hyd.transform.SetParent(parent, false);
            hyd.transform.position = pos;
            hyd.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Caixa metálica vermelha com moldura chanfrada, visor acrílico e mangueira branca enrolada visível lá dentro!
            Box("Hyd_Fundo",       hyd.transform, new Vector3(0f, 0f, 0.08f),      new Vector3(0.64f, 0.86f, 0.10f), p.Red, true);
            Box("Hyd_LatE",        hyd.transform, new Vector3(-0.30f, 0f, -0.01f), new Vector3(0.05f, 0.86f, 0.22f), p.Red, false);
            Box("Hyd_LatD",        hyd.transform, new Vector3( 0.30f, 0f, -0.01f), new Vector3(0.05f, 0.86f, 0.22f), p.Red, false);
            Box("Hyd_Topo",        hyd.transform, new Vector3( 0f, 0.41f, -0.01f), new Vector3(0.64f, 0.05f, 0.22f), p.Red, false);
            Box("Hyd_Base",        hyd.transform, new Vector3( 0f, -0.41f, -0.01f),new Vector3(0.64f, 0.05f, 0.22f), p.Red, false);
            Box("Hyd_Interior",    hyd.transform, new Vector3( 0f, 0f, 0.02f),     new Vector3(0.54f, 0.76f, 0.03f), p.DarkFrame, false);
            // Carretel + mangueira branca enrolada + registro metálico interno
            Cyl("Hyd_Mangueira_1", hyd.transform, new Vector3(0f, -0.06f, -0.02f), new Vector3(0.38f, 0.08f, 0.38f), p.CeilingWhite, false, Quaternion.Euler(90f, 0f, 0f));
            Cyl("Hyd_Miolo_Carret",hyd.transform, new Vector3(0f, -0.06f, -0.03f), new Vector3(0.16f, 0.09f, 0.16f), p.Red, false, Quaternion.Euler(90f, 0f, 0f));
            Cyl("Hyd_Registro",    hyd.transform, new Vector3(-0.16f, 0.24f, -0.02f), new Vector3(0.12f, 0.04f, 0.12f), p.Yellow, false, Quaternion.Euler(90f, 0f, 0f));
            Cyl("Hyd_Esguicho",    hyd.transform, new Vector3( 0.18f, 0.16f, -0.02f), new Vector3(0.045f, 0.16f, 0.045f), p.Steel, false);
            // Porta com visor acrílico transparente + puxador cromado
            Box("Hyd_Visor_Vidro", hyd.transform, new Vector3(0f, 0f, -0.115f),    new Vector3(0.52f, 0.72f, 0.015f), p.AcrylicClear, false);
            Box("Hyd_Puxador",     hyd.transform, new Vector3(0.24f, 0f, -0.135f), new Vector3(0.03f, 0.14f, 0.03f), p.Steel, false);
            IndustrialFactoryDetailsBuilder.BuildWallSign(hyd.transform, "Hyd_Label",
                new Vector3(0f, 0.50f, -0.02f), 0f, "HIDRANTE · NR-23", new Color(0.80f, 0.12f, 0.12f), 0.62f, 0.16f, p, 64);
        }

        private static void BuildConicalRecycleBin(Transform parent, string name, Vector3 pos, float rotY,
            string tag, Color uiCol, Material bodyMat, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var bin = new GameObject(name);
            bin.transform.SetParent(parent, false);
            bin.transform.position = pos;
            bin.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            var col = bin.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.44f, 0f);
            col.size = new Vector3(0.44f, 0.88f, 0.44f);

            Vector2[] bodyProf = { new Vector2(0.165f, 0f), new Vector2(0.175f, 0.05f), new Vector2(0.205f, 0.64f), new Vector2(0.215f, 0.67f) };
            AttachSmoothMeshProp("Bin_Corpo_Lathe", bin.transform, SmoothEpiMeshBuilder.BuildLatheMesh($"Bin_{name}", bodyProf, 24), Vector3.zero, Quaternion.identity, bodyMat);
            Vector2[] domeProf = { new Vector2(0.215f, 0f), new Vector2(0.210f, 0.07f), new Vector2(0.180f, 0.14f), new Vector2(0.115f, 0.19f), new Vector2(0.001f, 0.21f) };
            AttachSmoothMeshProp("Bin_Tampa_Domo", bin.transform, SmoothEpiMeshBuilder.BuildLatheMesh($"Dome_{name}", domeProf, 24), new Vector3(0f, 0.66f, 0f), Quaternion.identity, p.DarkFrame);
            Box("Bin_Abertura", bin.transform, new Vector3(-0.185f, 0.74f, 0f), new Vector3(0.04f, 0.11f, 0.19f), p.MonitorDark, false);
            Box("Bin_Pedal",    bin.transform, new Vector3(-0.22f, 0.045f, 0f), new Vector3(0.10f, 0.022f, 0.12f), p.Yellow, false);
            IndustrialFactoryDetailsBuilder.BuildWallSign(bin.transform, $"Tag_{tag}", new Vector3(-0.215f, 0.40f, 0f), 90f, tag, uiCol, 0.28f, 0.15f, p, 70);
        }

        private static void BuildRealisticTrafficCone(Transform parent, string name, Vector3 pos, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var cone = new GameObject(name);
            cone.transform.SetParent(parent, false);
            cone.transform.position = pos;
            Box("Cone_Base", cone.transform, new Vector3(0f, 0.022f, 0f), new Vector3(0.36f, 0.044f, 0.36f), p.MonitorDark, true);
            Vector2[] coneProf = { new Vector2(0.145f, 0.04f), new Vector2(0.038f, 0.68f), new Vector2(0.032f, 0.70f), new Vector2(0.001f, 0.70f) };
            AttachSmoothMeshProp("Cone_Corpo_Lathe", cone.transform, SmoothEpiMeshBuilder.BuildLatheMesh("TrafficCone", coneProf, 22), Vector3.zero, Quaternion.identity, p.RobotOrange);
            Vector2[] strip1 = { new Vector2(0.104f, 0.30f), new Vector2(0.088f, 0.40f) };
            Vector2[] strip2 = { new Vector2(0.072f, 0.49f), new Vector2(0.058f, 0.58f) };
            AttachSmoothMeshProp("Cone_Faixa1", cone.transform, SmoothEpiMeshBuilder.BuildLatheMesh("ConeStripe1", strip1, 22), Vector3.zero, Quaternion.identity, p.CeilingWhite);
            AttachSmoothMeshProp("Cone_Faixa2", cone.transform, SmoothEpiMeshBuilder.BuildLatheMesh("ConeStripe2", strip2, 22), Vector3.zero, Quaternion.identity, p.CeilingWhite);
        }

        private static void BuildRealisticCleaning5SStation(Transform parent, Vector3 pos, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var cl = new GameObject("Estacao_Limpeza_5S_Real");
            cl.transform.SetParent(parent, false);
            cl.transform.position = pos;

            Box("Quadro_5S_Base", cl.transform, new Vector3(0f, 1.32f, 0f), new Vector3(0.05f, 1.68f, 1.05f), p.CeilingWhite, false);
            IndustrialFactoryDetailsBuilder.BuildWallSign(cl.transform, "Placa_Limpeza_5S",
                new Vector3(-0.04f, 2.02f, 0f), 90f, "ESTAÇÃO DE LIMPEZA 5S", new Color(0.08f, 0.36f, 0.70f), 1.00f, 0.26f, p, 72);

            // Vassoura com cabo + base angulada + bloco de cerdas
            Cyl("Vassoura_Cabo",   cl.transform, new Vector3(-0.09f, 1.15f, -0.22f), new Vector3(0.028f, 0.62f, 0.028f), p.DeskWood, false);
            Box("Vassoura_Base",   cl.transform, new Vector3(-0.09f, 0.56f, -0.22f), new Vector3(0.05f, 0.05f, 0.28f), p.Blue, false);
            Box("Vassoura_Cerdas", cl.transform, new Vector3(-0.09f, 0.46f, -0.22f), new Vector3(0.045f, 0.14f, 0.26f), p.Yellow, false);

            // Rodo industrial com barra metálica e lâmina de borracha preta
            Cyl("Rodo_Cabo",     cl.transform, new Vector3(-0.09f, 1.15f, 0.22f), new Vector3(0.028f, 0.62f, 0.028f), p.Steel, false);
            Box("Rodo_Barra",    cl.transform, new Vector3(-0.09f, 0.56f, 0.22f), new Vector3(0.04f, 0.04f, 0.34f), p.Steel, false);
            Box("Rodo_Borracha", cl.transform, new Vector3(-0.09f, 0.50f, 0.22f), new Vector3(0.018f, 0.08f, 0.34f), p.MonitorDark, false);

            // Balde Cônico Realista esculpido por Lathe (ZERO cubo amarelo!)
            Vector2[] bucketProf = { new Vector2(0.13f, 0f), new Vector2(0.18f, 0.34f), new Vector2(0.19f, 0.36f), new Vector2(0.175f, 0.36f), new Vector2(0.125f, 0.02f) };
            AttachSmoothMeshProp("Balde_5S_Conico", cl.transform,
                SmoothEpiMeshBuilder.BuildLatheMesh("Bucket5S", bucketProf, 22), new Vector3(-0.28f, 0f, 0f), Quaternion.identity, p.Yellow);
        }

        private static GameObject MakeWorldUiRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static Text MakeWorldUiText(string name, Transform parent, string text, int fontSize, FontStyle style, Color col, TextAnchor align, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return t;
        }

        private static void SetWorldOffsets(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(right, top);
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

            // Flow-Racks / Estantes de Picking com caixas KLT 100% encaixadas pelo Bounds real da prateleira!
            for (int f = 0; f < 3; f++)
            {
                var sh = SpawnCleanPrefab($"{WpPref}/BoltlessShelvingUnit.prefab", $"FlowRack_Picking_{f + 1}", g2.transform,
                    new Vector3(pickX - 3.6f + f * 2.4f, 0f, -16.8f), Quaternion.identity, Vector3.one);
                PopulateBoltlessShelfClean(sh, f + 10);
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
            IndustrialFactoryDetailsBuilder.BuildWallSign(stB4Conama.transform, "Placa_G2_CONAMA_275",
                new Vector3(0f, 2.50f, 0.85f), 0f, "CENTRAL AMBIENTAL CONAMA 275 / NR-25\nEPI OBRIGATÓRIO: RESPIRADOR PFF2 + LUVA QUÍMICA (CA 38944)",
                new Color(0.08f, 0.52f, 0.28f), 4.10f, 0.72f, p, 88);
            var conInt = stB4Conama.AddComponent<MvpInteractable>();
            conInt.kind = InteractableKind.B4Conama;
            conInt.itemId = "B4_RESIDUOS";
            conInt.displayLabel = "Bloco 4 · Ecoponto — Triagem CONAMA 275 / NR-25 (Galpão 2)";
            conInt.interactRadius = 3.6f;
            stB4Conama.AddComponent<DiegeticStationMarker>().ringRadius = 1.35f;

            // Estação Combinada Chuveiro & Lava-Olhos de Emergência NR-26 ao lado do Ecoponto de Resíduos Perigosos CONAMA 275 (voltado p/ Norte -Z aberto!)
            BuildEmergencyShowerAndEyewash(g2.transform, "LavaOlhos_Chuveiro_CONAMA_G2", new Vector3(conamaX + 4.25f, 0f, 16.8f), -90f, p);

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
                flInt.displayLabel = "Dirigir Empilhadeira Contrapeso (NR-11 · Requer Capacete+Colete · [G] Palete)";
                flInt.interactRadius = 3.6f;
                flInt.forklift = drive;
            }

            // Placa de orientação NR-11 de EPI Obrigatório na zona das Empilhadeiras & Docas do Galpão 2!
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(g2.transform, "Placa_G2_EPI_NR11_Empilhadeiras",
                new Vector3(dockFloorX - 1.2f, 3.45f, 0.0f), 90f,
                "ZONA DE EMPILHADEIRAS & DOCAS · NR-11\nEPI OBRIGATÓRIO: CAPACETE + COLETE REFLETIVO (CA 31469)",
                new Color(0.08f, 0.36f, 0.68f), 3.80f, 0.72f, true, p);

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

            // --- G) ONDA 4 (Imagem 1): RECARGA DE BATERIAS NR-11, PALETES VAZIOS, STRETCH, STAGING (ROTAS A-D), POSTO WMS & DDS LOGÍSTICA! ---
            BuildHall2ExtraLogisticsZones(g2.transform, g2MinX, g2MaxX, acIdle, p);

            Debug.Log($"[PraxisVirtual] Galpão 2 (Centro Logístico Integrado) construído em X:[{g2MinX:0.0}..{g2MaxX:0.0}] com 4 Ruas 9-vãos × 4 níveis rentes, Recarga NR-11, Stretch, Staging A-D, Posto WMS, DDS, 5 Docas e 4 Caminhões!");
        }

        private static void BuildHall2ExtraLogisticsZones(Transform g2, float g2MinX, float g2MaxX,
            RuntimeAnimatorController acIdle, IndustrialFactoryDetailsBuilder.DetailPalette p)
        {
            var extra = new GameObject("G2_Setores_Logistica_Avancada_Onda4");
            extra.transform.SetParent(g2, false);

            // 1) ESTAÇÃO DE RECARGA DE BATERIAS NR-11 (Canto Sudoeste do Galpão 2: X = g2MinX+1.4 .. +6.2, Z = 15.0 .. 20.4)
            float batX = g2MinX + 3.6f;
            var bat = new GameObject("G2_Estacao_Recarga_Baterias_NR11");
            bat.transform.SetParent(extra.transform, false);
            bat.transform.position = new Vector3(batX, 0f, 17.8f);
            BuildFloorBorder(bat.transform, "Borda_Recarga_NR11", Vector3.zero, 4.8f, 5.2f, p.Yellow);
            // Guarda-corpos amarelos laterais das 2 baias de recarga
            for (int r = -1; r <= 1; r++)
            {
                float rx = r * 2.25f;
                Box($"Guard_Bat_P1_{r}", bat.transform, new Vector3(rx, 0.50f, -2.2f), new Vector3(0.10f, 1.00f, 0.10f), p.Yellow, true);
                Box($"Guard_Bat_P2_{r}", bat.transform, new Vector3(rx, 0.50f,  2.2f), new Vector3(0.10f, 1.00f, 0.10f), p.Yellow, true);
                Box($"Guard_Bat_Tr_{r}", bat.transform, new Vector3(rx, 0.90f,  0.0f), new Vector3(0.08f, 0.10f, 4.45f), p.Yellow, false);
            }
            // 2 Carregadores industriais amarelos de bateria tracionária na parede Sul
            for (int c = 0; c < 2; c++)
            {
                float cx = -1.10f + c * 2.20f;
                Box($"Carregador_Corpo_{c + 1}", bat.transform, new Vector3(cx, 0.72f, 2.35f), new Vector3(0.68f, 1.44f, 0.46f), p.DarkFrame, true);
                Box($"Carregador_Frente_{c + 1}",bat.transform, new Vector3(cx, 0.76f, 2.11f), new Vector3(0.56f, 0.88f, 0.04f), p.Yellow, false);
                Box($"Carregador_LED_{c + 1}",   bat.transform, new Vector3(cx, 1.28f, 2.11f), new Vector3(0.32f, 0.10f, 0.03f), p.Green, false);
            }
            IndustrialFactoryDetailsBuilder.BuildWallSign(bat.transform, "Placa_Recarga_Baterias_NR11",
                new Vector3(0f, 2.45f, 2.52f), 0f, "ESTAÇÃO DE RECARGA DE BATERIAS · NR-11\nUSE ÓCULOS + LUVA ISOLANTE · LAVA-OLHOS AO LADO",
                new Color(0.08f, 0.36f, 0.68f), 3.60f, 0.62f, p, 84);

            // 2) PALETES VAZIOS & LOGÍSTICA REVERSA (X = g2MinX+18.5 .. +24.8, Z = 15.6 .. 20.4)
            float revX = g2MinX + 21.6f;
            var rev = new GameObject("G2_Paletes_Vazios_Logistica_Reversa");
            rev.transform.SetParent(extra.transform, false);
            rev.transform.position = new Vector3(revX, 0f, 17.8f);
            BuildFloorBorder(rev.transform, "Borda_Paletes_Vazios", Vector3.zero, 6.2f, 4.6f, p.Yellow);
            for (int stack = 0; stack < 3; stack++)
            {
                float sx = -1.95f + stack * 1.95f;
                int count = stack == 1 ? 6 : 4;
                for (int k = 0; k < count; k++)
                {
                    SpawnCleanPrefab($"{WpPref}/EuroPallet.prefab", $"Palete_Vazio_{stack}_{k}", rev.transform,
                        new Vector3(sx, k * 0.155f, 0f), Quaternion.Euler(0f, (k % 2) * 2f, 0f), Vector3.one);
                }
            }
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(rev.transform, "Placa_Paletes_Vazios",
                new Vector3(0f, 3.6f, 0f), 0f, "PALETES VAZIOS & LOGÍSTICA REVERSA",
                new Color(0.08f, 0.12f, 0.18f), 3.8f, 0.52f, true, p);

            // 3) CONFERÊNCIA, TRIAGEM & EMBALAGEM + 2 ENVOLVEDORAS DE FILME STRETCH (X = g2MinX+27.5 .. +39.0, Z = 14.8 .. 20.4)
            float strX = g2MinX + 33.2f;
            var conf = new GameObject("G2_Conferencia_Triagem_Stretch");
            conf.transform.SetParent(extra.transform, false);
            conf.transform.position = new Vector3(strX, 0f, 17.6f);
            BuildFloorBorder(conf.transform, "Borda_Conferencia_Stretch", Vector3.zero, 11.4f, 5.2f, p.Blue);
            SpawnCleanPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Conf_Exp_1", conf.transform, new Vector3(-3.6f, 0f, 0.4f), Quaternion.identity, Vector3.one);
            SpawnCleanPrefab($"{WpPref}/PackingTable.prefab", "Bancada_Conf_Exp_2", conf.transform, new Vector3(-0.4f, 0f, 0.4f), Quaternion.identity, Vector3.one);
            // 2 Envolvedoras Automáticas de Filme Stretch com plataforma giratória circular + torre + rolo branco de filme!
            for (int w = 0; w < 2; w++)
            {
                float wx = 2.6f + w * 2.3f;
                var wrap = new GameObject($"Envolvedora_Stretch_{w + 1}");
                wrap.transform.SetParent(conf.transform, false);
                wrap.transform.localPosition = new Vector3(wx, 0f, 0.4f);
                Cyl("Plataforma_Giratoria", wrap.transform, new Vector3(0f, 0.06f, 0f), new Vector3(1.62f, 0.06f, 1.62f), p.DarkFrame, true);
                Box("Torre_Stretch",        wrap.transform, new Vector3(0f, 1.25f, 0.92f), new Vector3(0.32f, 2.48f, 0.34f), p.Blue, true);
                Box("Carro_Filme",          wrap.transform, new Vector3(0f, 1.05f, 0.68f), new Vector3(0.34f, 0.68f, 0.22f), p.DarkFrame, false);
                Cyl("Rolo_Filme_Branco",    wrap.transform, new Vector3(0f, 1.05f, 0.56f), new Vector3(0.22f, 0.30f, 0.22f), p.CeilingWhite, false);
                BuildLoadedPalletFull(wrap.transform, $"Palete_Em_Stretch_{w + 1}", new Vector3(0f, 0.12f, 0f), w + 1);
            }
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(conf.transform, "Placa_Conf_Triagem_Stretch",
                new Vector3(0f, 4.4f, 0f), 0f, "CONFERÊNCIA, TRIAGEM & EMBALAGEM (STRETCH)",
                new Color(0.08f, 0.36f, 0.68f), 4.8f, 0.62f, true, p);

            // 4) ÁREA DE STAGING · EXPEDIÇÃO (ROTAS A, B, C, D) — X = g2MinX+41.5 .. +52.5, Z = 14.8 .. 20.4
            float stgX = g2MinX + 47.0f;
            var stg = new GameObject("G2_Area_Staging_Expedicao_Rotas");
            stg.transform.SetParent(extra.transform, false);
            stg.transform.position = new Vector3(stgX, 0f, 17.6f);
            BuildFloorBorder(stg.transform, "Borda_Staging_Rotas", Vector3.zero, 10.8f, 5.2f, p.Yellow);
            string[] routes = { "ROTA A", "ROTA B", "ROTA C", "ROTA D" };
            for (int r = 0; r < routes.Length; r++)
            {
                float rx = -3.9f + r * 2.6f;
                Box($"Linha_Baia_{r}", stg.transform, new Vector3(rx - 1.25f, 0.016f, 0f), new Vector3(0.08f, 0.01f, 4.8f), p.Yellow, false);
                BuildLoadedPalletFull(stg.transform, $"Palete_Staging_{routes[r]}_1", new Vector3(rx, 0f, -1.0f), r);
                BuildLoadedPalletFull(stg.transform, $"Palete_Staging_{routes[r]}_2", new Vector3(rx, 0f,  1.0f), r + 2);
                IndustrialFactoryDetailsBuilder.BuildWallSign(stg.transform, $"Placa_{routes[r]}",
                    new Vector3(rx, 1.95f, 2.55f), 0f, $"{routes[r]}\nEXPEDIÇÃO", new Color(0.08f, 0.12f, 0.18f), 1.25f, 0.44f, p, 84);
            }
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(stg.transform, "Placa_Staging_Expedicao",
                new Vector3(0f, 4.4f, 0f), 0f, "ÁREA DE STAGING · EXPEDIÇÃO (ROTAS A – D)",
                new Color(0.08f, 0.12f, 0.18f), 4.6f, 0.60f, true, p);

            // 5) POSTO DE CONTROLE WMS (LOGÍSTICA) — Sala Meia-Parede Branca em L em X = g2MinX+4.5, Z = +5.2 (Corredor livre!)
            float wmsX = g2MinX + 4.8f;
            var wms = new GameObject("G2_Posto_Controle_WMS");
            wms.transform.SetParent(extra.transform, false);
            wms.transform.position = new Vector3(wmsX, 0f, 5.2f);
            Box("WMS_Piso",         wms.transform, new Vector3(0f, 0.015f, 0f),      new Vector3(5.6f, 0.02f, 4.4f), p.OfficeFloor, false);
            Box("WMS_MeiaParede_N", wms.transform, new Vector3(0f, 0.60f, -2.15f),   new Vector3(5.6f, 1.20f, 0.14f), p.OfficeWall, true);
            Box("WMS_MeiaParede_O", wms.transform, new Vector3(-2.75f, 0.60f, 0f),   new Vector3(0.14f, 1.20f, 4.4f), p.OfficeWall, true);
            Box("WMS_MeiaParede_L", wms.transform, new Vector3( 2.75f, 0.60f, -0.6f),new Vector3(0.14f, 1.20f, 3.1f), p.OfficeWall, true);
            // Bancada em L branca com 2 monitores WMS + impressora térmica de etiquetas
            Box("WMS_Mesa_N",       wms.transform, new Vector3(0f, 0.76f, -1.62f),   new Vector3(4.6f, 0.06f, 0.78f), p.OfficeWall, true);
            Box("WMS_Mesa_O",       wms.transform, new Vector3(-1.95f, 0.76f, 0.2f), new Vector3(0.78f, 0.06f, 2.8f), p.OfficeWall, true);
            for (int m = 0; m < 2; m++)
            {
                float mx = -1.1f + m * 2.1f;
                Box($"WMS_Mon_{m}",  wms.transform, new Vector3(mx, 1.08f, -1.78f), new Vector3(0.66f, 0.38f, 0.04f), p.MonitorDark, false);
                Box($"WMS_Tela_{m}", wms.transform, new Vector3(mx, 1.08f, -1.75f), new Vector3(0.60f, 0.32f, 0.02f), p.ScreenGlow, false);
            }
            Box("WMS_Impressora_Etq", wms.transform, new Vector3(1.85f, 0.90f, -1.60f), new Vector3(0.32f, 0.24f, 0.34f), p.DarkFrame, false);
            MvpFactorySceneGenerator.SpawnStyledWorker("Analista_WMS_Carlos", wms.transform,
                new Vector3(0f, 0f, -0.75f), Quaternion.Euler(0f, 180f, 0f),
                new Color(0.14f, 0.36f, 0.68f), new Color(0.95f, 0.78f, 0.12f), acIdle, false, true, false);
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(wms.transform, "Placa_Posto_WMS",
                new Vector3(0f, 2.65f, -2.15f), 180f, "POSTO DE CONTROLE WMS · LOGÍSTICA",
                new Color(0.08f, 0.36f, 0.68f), 3.4f, 0.46f, false, p);

            // 6) ÁREA DDS & KAIZEN · LOGÍSTICA (Canto Nordeste livre: X = g2MaxX-18.0, Z = -18.2)
            float dds2X = g2MaxX - 18.0f;
            var dds2 = new GameObject("G2_Area_DDS_Kaizen_Logistica");
            dds2.transform.SetParent(extra.transform, false);
            dds2.transform.position = new Vector3(dds2X, 0f, -18.0f);
            BuildFloorBorder(dds2.transform, "Borda_DDS_Logistica", Vector3.zero, 8.2f, 4.8f, p.Cyan);
            for (int q = 0; q < 2; q++)
            {
                float qx = -2.0f + q * 4.0f;
                Box($"G2_Quadro_Mold_{q}",  dds2.transform, new Vector3(qx, 1.80f, -2.25f), new Vector3(3.2f, 1.45f, 0.08f), p.Steel, true);
                Box($"G2_Quadro_Fundo_{q}", dds2.transform, new Vector3(qx, 1.80f, -2.20f), new Vector3(3.08f, 1.32f, 0.04f), p.CeilingWhite, false);
            }
            for (int t = 0; t < 2; t++)
            {
                float tx = -1.9f + t * 3.8f;
                Box($"G2_Mesa_DDS_{t}",  dds2.transform, new Vector3(tx, 0.76f, 0.6f), new Vector3(2.4f, 0.06f, 0.72f), p.DeskWood, true);
                Box($"G2_Banco_DDS_{t}", dds2.transform, new Vector3(tx, 0.44f, 1.35f), new Vector3(2.2f, 0.07f, 0.40f), p.DeskWood, true);
            }
            IndustrialFactoryDetailsBuilder.BuildOverheadSectorSign(dds2.transform, "Placa_DDS_Logistica",
                new Vector3(0f, 4.1f, 0f), 180f, "ÁREA DDS & KAIZEN · LOGÍSTICA",
                new Color(0.08f, 0.36f, 0.68f), 4.0f, 0.56f, true, p);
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

        /// <summary>
        /// Centraliza e apoia perfeitamente caixas PBR (StackingTote / PlasticBox_A / PlasticBox_B) DENTRO dos decks reais
        /// da BoltlessShelvingUnit medindo o Bounds geométrico real da prateleira e de cada caixa (ZERO item flutuando fora!).
        /// </summary>
        public static void PopulateBoltlessShelfClean(GameObject shelf, int seed)
        {
            if (shelf == null) return;
            var sRends = shelf.GetComponentsInChildren<Renderer>(false);
            if (sRends == null || sRends.Length == 0) return;

            // Mede os limites da estante no espaço local dela (independe de rotY = 0°, 90°, -90° ou 180°!)
            Quaternion origRot = shelf.transform.rotation;
            Vector3 origPos = shelf.transform.position;
            shelf.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            Bounds sb = sRends[0].bounds;
            for (int i = 1; i < sRends.Length; i++) sb.Encapsulate(sRends[i].bounds);

            float cx = sb.center.x;
            float cz = sb.center.z;
            float halfSpanX = sb.extents.x;
            // Alturas dos 3 decks intermediários da BoltlessShelvingUnit (térreo ~0.08, 1º deck ~0.503, 2º deck ~0.923, 3º deck ~1.343)
            float[] deckYs = { 0.503f, 0.923f, 1.343f };
            string[] prefabs =
            {
                $"{WpPref}/StackingTote.prefab",
                $"{UwBgPref}/PlasticBox_A.prefab",
                $"{UwBgPref}/PlasticBox_B.prefab",
                $"{WpPref}/AssembledCardboardBox.prefab"
            };

            for (int d = 0; d < deckYs.Length; d++)
            {
                float y = deckYs[d];
                for (int side = -1; side <= 1; side += 2)
                {
                    string assetPath = prefabs[(seed + d + (side > 0 ? 1 : 0)) % prefabs.Length];
                    float slotX = cx + side * Mathf.Min(0.21f, halfSpanX * 0.44f);
                    PlacePropCenteredAt(shelf.transform, assetPath, $"ShelfItem_D{d}_{(side < 0 ? "L" : "R")}",
                        new Vector3(slotX, y, cz), 0.64f);
                }
            }

            shelf.transform.SetPositionAndRotation(origPos, origRot);
        }

        public static GameObject PlacePropCenteredAt(Transform parent, string assetPath, string name, Vector3 localBottomCenter, float scale)
        {
            var pref = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (pref == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pref);
            inst.name = name;
            inst.transform.SetParent(null, false);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * scale;

            var rends = inst.GetComponentsInChildren<Renderer>(false);
            Vector3 offset = Vector3.zero;
            if (rends != null && rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                // Garante que o item cabe na profundidade da prateleira (<= 0.40 m) e na altura do vão (<= 0.36 m)
                float fit = 1.0f;
                if (b.size.x > 0.38f) fit = Mathf.Min(fit, 0.38f / b.size.x);
                if (b.size.z > 0.38f) fit = Mathf.Min(fit, 0.38f / b.size.z);
                if (b.size.y > 0.34f) fit = Mathf.Min(fit, 0.34f / b.size.y);
                if (fit < 0.99f)
                {
                    inst.transform.localScale *= fit;
                    b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                }
                offset = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            }

            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localBottomCenter + offset;
            inst.transform.localRotation = Quaternion.identity;
            return inst;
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
