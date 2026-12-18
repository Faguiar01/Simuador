using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PraxisVirtual.Editor
{
    /// <summary>
    /// Gerador leve de malhas 3D extrudadas com perfil aerodinâmico real (Salvas como .asset em Assets/_Project/Meshes/Vehicles/)
    /// para carros executivos, caminhões rodoviários (cabine + defletor aerodinâmico) e carrinho elétrico esportivo tipo golfe!
    /// Usa cache em memória + limpeza única no início da geração (NUNCA apaga assets compartilhados no meio do loop -> ZERO veículos transparentes!).
    /// </summary>
    public static class VehicleMeshFactory
    {
        private const string MeshDir = "Assets/_Project/Meshes/Vehicles";
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        /// <summary>
        /// Limpa o cache e recria a pasta UMA única vez no início de GenerateRealisticFactoryScene().
        /// </summary>
        public static void ResetVehicleMeshesForGeneration()
        {
            Cache.Clear();
            if (AssetDatabase.IsValidFolder(MeshDir))
            {
                AssetDatabase.DeleteAsset(MeshDir);
            }
            EnsureFolder();
        }

        public static Mesh GetSedanBodyMesh()
        {
            Vector2[] profile =
            {
                new Vector2(-2.22f, 0.28f),
                new Vector2(-2.26f, 0.62f),
                new Vector2(-2.14f, 0.88f),
                new Vector2(-1.42f, 0.94f),
                new Vector2(-0.88f, 1.40f),
                new Vector2( 0.42f, 1.41f),
                new Vector2( 1.06f, 0.95f),
                new Vector2( 2.04f, 0.84f),
                new Vector2( 2.24f, 0.56f),
                new Vector2( 2.18f, 0.26f)
            };
            return LoadOrCreateExtrudedX("Mesh_Sedan_Body", profile, 1.82f);
        }

        public static Mesh GetSedanGlassMesh()
        {
            Vector2[] profile =
            {
                new Vector2(-1.34f, 0.94f),
                new Vector2(-0.84f, 1.36f),
                new Vector2( 0.38f, 1.37f),
                new Vector2( 0.98f, 0.95f)
            };
            return LoadOrCreateExtrudedX("Mesh_Sedan_Glass", profile, 1.66f);
        }

        public static Mesh GetSuvBodyMesh()
        {
            Vector2[] profile =
            {
                new Vector2(-2.24f, 0.34f),
                new Vector2(-2.28f, 0.72f),
                new Vector2(-2.12f, 1.46f),
                new Vector2(-1.82f, 1.66f),
                new Vector2( 0.52f, 1.66f),
                new Vector2( 1.16f, 1.12f),
                new Vector2( 2.10f, 1.02f),
                new Vector2( 2.26f, 0.66f),
                new Vector2( 2.18f, 0.34f)
            };
            return LoadOrCreateExtrudedX("Mesh_Suv_Body", profile, 1.92f);
        }

        public static Mesh GetSuvGlassMesh()
        {
            Vector2[] profile =
            {
                new Vector2(-2.06f, 1.08f),
                new Vector2(-1.76f, 1.60f),
                new Vector2( 0.46f, 1.60f),
                new Vector2( 1.08f, 1.12f)
            };
            return LoadOrCreateExtrudedX("Mesh_Suv_Glass", profile, 1.76f);
        }

        public static Mesh GetTruckCabMesh()
        {
            Vector2[] profile =
            {
                new Vector2(-1.20f, 0.88f),
                new Vector2(-1.20f, 3.16f),
                new Vector2( 0.86f, 3.16f),
                new Vector2( 1.18f, 2.86f),
                new Vector2( 1.32f, 1.92f),
                new Vector2( 1.36f, 0.94f),
                new Vector2( 1.24f, 0.72f),
                new Vector2(-1.12f, 0.72f)
            };
            return LoadOrCreateExtrudedZ("Mesh_TruckCab_Aero", profile, 2.46f);
        }

        public static Mesh GetTruckWindDeflectorMesh()
        {
            Vector2[] profile =
            {
                new Vector2(-1.15f, 3.15f),
                new Vector2(-1.15f, 3.74f),
                new Vector2(-0.55f, 3.70f),
                new Vector2( 0.15f, 3.46f),
                new Vector2( 0.72f, 3.15f)
            };
            return LoadOrCreateExtrudedZ("Mesh_TruckDeflector", profile, 2.34f);
        }

        public static Mesh GetGolfCartNoseMesh()
        {
            // Capô esportivo curvo estilo bugue/golf cart moderno (foto referência: frente inclinada, para-lamas salientes e queixo afilado!)
            Vector2[] profile =
            {
                new Vector2( 0.34f, 0.44f), // base painel
                new Vector2( 0.34f, 1.00f), // topo painel
                new Vector2( 0.56f, 1.02f), // curva capô superior
                new Vector2( 1.10f, 0.94f), // linha faróis
                new Vector2( 1.34f, 0.78f), // nariz esportivo
                new Vector2( 1.38f, 0.56f), // grade frontal
                new Vector2( 1.24f, 0.40f)  // queixo inferior
            };
            return LoadOrCreateExtrudedX("Mesh_GolfCart_Nose", profile, 1.18f);
        }

        public static Mesh GetGolfCartRearBodyMesh()
        {
            Vector2[] profile =
            {
                new Vector2(-1.28f, 0.42f),
                new Vector2(-1.34f, 0.76f),
                new Vector2(-1.16f, 0.94f),
                new Vector2(-0.18f, 0.92f),
                new Vector2(-0.12f, 0.42f)
            };
            return LoadOrCreateExtrudedX("Mesh_GolfCart_Rear", profile, 1.20f);
        }

        public static Mesh GetGolfCartCanopyMesh()
        {
            // Teto capota esportiva abaulada (curva aerodinâmica na frente e atrás — não uma placa quadrada!)
            Vector2[] profile =
            {
                new Vector2(-1.18f, 1.94f),
                new Vector2(-1.12f, 2.02f),
                new Vector2(-0.80f, 2.06f),
                new Vector2( 0.48f, 2.05f),
                new Vector2( 0.78f, 1.99f),
                new Vector2( 0.84f, 1.93f)
            };
            return LoadOrCreateExtrudedX("Mesh_GolfCart_Canopy", profile, 1.26f);
        }

        private static Mesh LoadOrCreateExtrudedX(string assetName, Vector2[] zyProfile, float widthX)
        {
            if (Cache.TryGetValue(assetName, out Mesh cached) && cached != null) return cached;
            EnsureFolder();
            string path = $"{MeshDir}/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                Cache[assetName] = existing;
                return existing;
            }
            Mesh m = BuildExtrudedMesh(zyProfile, widthX, extrudeAlongX: true);
            m.name = assetName;
            AssetDatabase.CreateAsset(m, path);
            Cache[assetName] = m;
            return m;
        }

        private static Mesh LoadOrCreateExtrudedZ(string assetName, Vector2[] xyProfile, float widthZ)
        {
            if (Cache.TryGetValue(assetName, out Mesh cached) && cached != null) return cached;
            EnsureFolder();
            string path = $"{MeshDir}/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                Cache[assetName] = existing;
                return existing;
            }
            Mesh m = BuildExtrudedMesh(xyProfile, widthZ, extrudeAlongX: false);
            m.name = assetName;
            AssetDatabase.CreateAsset(m, path);
            Cache[assetName] = m;
            return m;
        }

        private static Mesh BuildExtrudedMesh(Vector2[] pts, float thickness, bool extrudeAlongX)
        {
            int n = pts.Length;
            float half = thickness * 0.5f;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            Vector2 center2 = Vector2.zero;
            for (int i = 0; i < n; i++) center2 += pts[i];
            center2 /= n;

            float signedArea = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % n];
                signedArea += (a.x * b.y - b.x * a.y);
            }
            bool ccw = signedArea > 0f;

            Vector3 To3D(Vector2 p2, float d)
            {
                return extrudeAlongX ? new Vector3(d, p2.y, p2.x) : new Vector3(p2.x, p2.y, d);
            }

            void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector3 expectedOutDir)
            {
                Vector3 nrm = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(nrm, expectedOutDir) < 0f)
                {
                    Vector3 tmp = b; b = c; c = tmp;
                }
                int idx = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0.5f, 1f));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }

            Vector3 posCapDir = extrudeAlongX ? Vector3.right : Vector3.forward;
            Vector3 negCapDir = -posCapDir;

            Vector3 cPos = To3D(center2, half);
            Vector3 cNeg = To3D(center2, -half);
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = pts[i];
                Vector2 p1 = pts[(i + 1) % n];
                AddTri(cPos, To3D(p0, half),  To3D(p1, half),  posCapDir);
                AddTri(cNeg, To3D(p1, -half), To3D(p0, -half), negCapDir);

                Vector2 edge = p1 - p0;
                Vector2 out2 = ccw ? new Vector2(edge.y, -edge.x) : new Vector2(-edge.y, edge.x);
                Vector3 out3 = extrudeAlongX ? new Vector3(0f, out2.y, out2.x) : new Vector3(out2.x, out2.y, 0f);

                Vector3 a0 = To3D(p0, -half);
                Vector3 a1 = To3D(p0,  half);
                Vector3 b1 = To3D(p1,  half);
                Vector3 b0 = To3D(p1, -half);
                AddTri(a0, a1, b1, out3);
                AddTri(a0, b1, b0, out3);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static GameObject SpawnMeshPart(string name, Transform parent, Mesh mesh, Vector3 localPos,
            Material mat, bool addBoxCollider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            if (addBoxCollider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = mesh.bounds.center;
                bc.size = mesh.bounds.size;
            }
            return go;
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Meshes"))
                AssetDatabase.CreateFolder("Assets/_Project", "Meshes");
            if (!AssetDatabase.IsValidFolder(MeshDir))
                AssetDatabase.CreateFolder("Assets/_Project/Meshes", "Vehicles");
        }
    }
}
