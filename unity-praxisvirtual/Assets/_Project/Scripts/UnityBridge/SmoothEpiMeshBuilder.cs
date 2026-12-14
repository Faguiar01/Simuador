using System.Collections.Generic;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Construtor de malhas 3D curvas e suavizadas (high-poly com normais contínuas, ZERO cubos/cilindros primitivos)
    /// para os acessórios faciais/auditivos NR-06:
    /// - Óculos Policarbonato Wrap-Around (lente curva cilíndrica + aro slim + hastes anatômicas)
    /// - Protetor Auricular Concha (conchas elipsoidais ergonômicas + arco semicircular contínuo rente à cabeça)
    /// - Respirador Semifacial PFF2 (concha moldada anatômica + válvula chanfrada + tiras curvas)
    /// </summary>
    public static class SmoothEpiMeshBuilder
    {
        /// <summary>
        /// Constrói um visor curvo wrap-around (arco cilíndrico com espessura real e recorte nasal suave).
        /// </summary>
        public static Mesh BuildWrapGlassesLensMesh(float radius, float halfAngleDeg, float height, float thickness, int segs = 28)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();

            float halfRad = halfAngleDeg * Mathf.Deg2Rad;
            float rOut = radius + thickness * 0.5f;
            float rIn  = radius - thickness * 0.5f;
            float hh   = height * 0.5f;

            // Gera anéis frontais e traseiros com recorte nasal anatômico no centro (angle ~ 0)
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float a = Mathf.Lerp(-halfRad, halfRad, t);
                float sinA = Mathf.Sin(a);
                float cosA = Mathf.Cos(a);

                // Recorte nasal suave embaixo do centro e leve afunilamento nas laterais
                float centerBell = Mathf.Exp(-Mathf.Pow(a / 0.24f, 2f));
                float bottomY = -hh + centerBell * (height * 0.42f);
                float topY    =  hh - Mathf.Abs(t - 0.5f) * (height * 0.14f);

                // 0: outTop, 1: outBot, 2: inTop, 3: inBot
                verts.Add(new Vector3(sinA * rOut, topY,    cosA * rOut - radius));
                verts.Add(new Vector3(sinA * rOut, bottomY, cosA * rOut - radius));
                verts.Add(new Vector3(sinA * rIn,  topY,    cosA * rIn  - radius));
                verts.Add(new Vector3(sinA * rIn,  bottomY, cosA * rIn  - radius));
            }

            for (int i = 0; i < segs; i++)
            {
                int b = i * 4;
                int n = (i + 1) * 4;
                // Face externa
                AddQuad(tris, b + 0, n + 0, n + 1, b + 1);
                // Face interna
                AddQuad(tris, n + 2, b + 2, b + 3, n + 3);
                // Borda superior
                AddQuad(tris, b + 2, n + 2, n + 0, b + 0);
                // Borda inferior
                AddQuad(tris, b + 1, n + 1, n + 3, b + 3);
            }
            // Tampas laterais
            AddQuad(tris, 2, 0, 1, 3);
            int last = segs * 4;
            AddQuad(tris, last + 0, last + 2, last + 3, last + 1);

            return FinalizeMesh("Smooth_WrapGlasses_Lens", verts, tris);
        }

        /// <summary>
        /// Constrói um tubo suave varrido ao longo de uma lista de pontos 3D (usado para o arco curvo do abafador,
        /// aro superior dos óculos, hastes laterais e tiras elásticas do respirador).
        /// </summary>
        public static Mesh BuildCurvedTubeMesh(string meshName, Vector3[] spine, float radiusX, float radiusY, int radialSegs = 12)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            if (spine == null || spine.Length < 2) return new Mesh();

            for (int i = 0; i < spine.Length; i++)
            {
                Vector3 fwd;
                if (i == 0) fwd = (spine[1] - spine[0]).normalized;
                else if (i == spine.Length - 1) fwd = (spine[i] - spine[i - 1]).normalized;
                else fwd = (spine[i + 1] - spine[i - 1]).normalized;
                if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.forward;

                Vector3 refUp = Mathf.Abs(Vector3.Dot(fwd, Vector3.forward)) > 0.92f ? Vector3.up : Vector3.forward;
                Vector3 side = Vector3.Cross(refUp, fwd).normalized;
                Vector3 up   = Vector3.Cross(fwd, side).normalized;

                for (int j = 0; j <= radialSegs; j++)
                {
                    float ang = (j / (float)radialSegs) * Mathf.PI * 2f;
                    Vector3 offset = side * (Mathf.Cos(ang) * radiusX) + up * (Mathf.Sin(ang) * radiusY);
                    verts.Add(spine[i] + offset);
                }
            }

            int ring = radialSegs + 1;
            for (int i = 0; i < spine.Length - 1; i++)
            {
                int rowA = i * ring;
                int rowB = (i + 1) * ring;
                for (int j = 0; j < radialSegs; j++)
                {
                    AddQuad(tris, rowA + j, rowA + j + 1, rowB + j + 1, rowB + j);
                }
            }

            return FinalizeMesh(meshName, verts, tris);
        }

        /// <summary>
        /// Constrói uma concha ergonômica elipsoidal suave (protetor auricular 3D arredondado — ZERO cilindro!).
        /// </summary>
        public static Mesh BuildEllipsoidShellMesh(string meshName, float rx, float ry, float rz, int uSegs = 22, int vSegs = 14)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int v = 0; v <= vSegs; v++)
            {
                float phi = (v / (float)vSegs) * Mathf.PI;
                float sinP = Mathf.Sin(phi);
                float cosP = Mathf.Cos(phi);
                for (int u = 0; u <= uSegs; u++)
                {
                    float theta = (u / (float)uSegs) * Mathf.PI * 2f;
                    float x = rx * sinP * Mathf.Cos(theta);
                    float y = ry * cosP;
                    float z = rz * sinP * Mathf.Sin(theta);
                    verts.Add(new Vector3(x, y, z));
                }
            }

            int stride = uSegs + 1;
            for (int v = 0; v < vSegs; v++)
            {
                for (int u = 0; u < uSegs; u++)
                {
                    int a = v * stride + u;
                    int b = a + 1;
                    int c = (v + 1) * stride + u;
                    int d = c + 1;
                    // Winding CCW olhando de FORA (normais apontando para fora — corrige backface culling!)
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            return FinalizeMesh(meshName, verts, tris);
        }

        /// <summary>
        /// Constrói uma concha anatômica moldada de Respirador PFF2 (cúpula oval suave abraçando nariz e queixo).
        /// </summary>
        public static Mesh BuildRespiratorCupMesh(float halfW, float halfH, float depth, int uSegs = 22, int vSegs = 14)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int v = 0; v <= vSegs; v++)
            {
                float tv = v / (float)vSegs; // 0 = borda traseira encostada no rosto, 1 = ponta frontal
                float phi = tv * (Mathf.PI * 0.5f);
                float ringR = Mathf.Cos(phi);
                float zOut  = Mathf.Sin(phi) * depth;

                for (int u = 0; u <= uSegs; u++)
                {
                    float theta = (u / (float)uSegs) * Mathf.PI * 2f;
                    float cosT = Mathf.Cos(theta);
                    float sinT = Mathf.Sin(theta);
                    // Formato anatômico: levemente mais estreito na ponte do nariz (sinT > 0) e acolhedor no queixo (sinT < 0)
                    float noseTaper = sinT > 0f ? (1f - 0.16f * sinT) : 1f;
                    float x = cosT * halfW * ringR * noseTaper;
                    float y = sinT * halfH * ringR;
                    // Curva suave na borda traseira para abraçar as bochechas
                    float cheekWrap = -Mathf.Abs(cosT) * 0.016f * (1f - tv);
                    verts.Add(new Vector3(x, y, zOut + cheekWrap));
                }
            }

            int stride = uSegs + 1;
            for (int v = 0; v < vSegs; v++)
            {
                for (int u = 0; u < uSegs; u++)
                {
                    int a = v * stride + u;
                    int b = a + 1;
                    int c = (v + 1) * stride + u;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            return FinalizeMesh("Smooth_Respirator_PFF2", verts, tris);
        }

        /// <summary>
        /// Constrói uma calota anatômica suave de cabelo abraçando o topo, laterais e nuca do crânio (ZERO cubos/esferas soltas!).
        /// </summary>
        public static Mesh BuildHairCapMesh(float rx, float ry, float rz, bool isFemale, int uSegs = 26, int vSegs = 14)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float maxPhi = isFemale ? (Mathf.PI * 0.66f) : (Mathf.PI * 0.54f);

            for (int v = 0; v <= vSegs; v++)
            {
                float tv = v / (float)vSegs;
                float phi = tv * maxPhi;
                float sinP = Mathf.Sin(phi);
                float cosP = Mathf.Cos(phi);

                for (int u = 0; u <= uSegs; u++)
                {
                    float theta = (u / (float)uSegs) * Mathf.PI * 2f;
                    float sinT = Mathf.Sin(theta); // +1 = frente (+Z rosto), -1 = nuca (-Z)
                    float cosT = Mathf.Cos(theta); // ±1 = laterais (±X orelhas)

                    // Recorte frontal da testa (+Z) deixando o rosto limpo, cobrindo 100% o topo, laterais e nuca!
                    float frontCut = sinT > 0.30f ? Mathf.Pow((sinT - 0.30f) / 0.70f, 1.5f) : 0f;
                    float backDrop = sinT < 0f ? (-sinT * (isFemale ? 0.048f : 0.025f) * tv) : 0f;
                    // Sutil ondulação orgânica de mechas (quebra aparência de plástico liso!)
                    float strandWave = 1f + 0.014f * Mathf.Sin(theta * 14f) * sinP;
                    float volume = (isFemale ? 1.10f : 1.07f) * strandWave;

                    float x = rx * volume * sinP * cosT;
                    float y = ry * volume * cosP + frontCut * (ry * 0.44f * tv) - backDrop;
                    float z = rz * volume * sinP * sinT - (sinT > 0f ? frontCut * 0.018f * tv : 0f);
                    verts.Add(new Vector3(x, y, z));
                }
            }

            int stride = uSegs + 1;
            for (int v = 0; v < vSegs; v++)
            {
                for (int u = 0; u < uSegs; u++)
                {
                    int a = v * stride + u;
                    int b = a + 1;
                    int c = (v + 1) * stride + u;
                    int d = c + 1;
                    // Winding voltado para FORA (sem face invertida!)
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            return FinalizeMesh(isFemale ? "Smooth_HairCap_Female" : "Smooth_HairCap_Male", verts, tris);
        }

        /// <summary>
        /// Constrói uma malha de revolução suave (Lathe) para objetos cilíndricos reais (garrafão 20L de bebedouro, bacia sanitária, ducha, etc.).
        /// profile = lista de (raio, alturaY) de baixo para cima!
        /// </summary>
        public static Mesh BuildLatheMesh(string meshName, Vector2[] profile, int radialSegs = 28)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            if (profile == null || profile.Length < 2) return new Mesh();

            for (int v = 0; v < profile.Length; v++)
            {
                float r = profile[v].x;
                float y = profile[v].y;
                for (int u = 0; u <= radialSegs; u++)
                {
                    float ang = (u / (float)radialSegs) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r));
                }
            }

            int stride = radialSegs + 1;
            for (int v = 0; v < profile.Length - 1; v++)
            {
                for (int u = 0; u < radialSegs; u++)
                {
                    int a = v * stride + u;
                    int b = a + 1;
                    int c = (v + 1) * stride + u;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            return FinalizeMesh(meshName, verts, tris);
        }

        /// <summary>
        /// Assento ergonômico anatômico com borda frontal arredondada ("borda cascata" NR-17 — ZERO cubo!).
        /// </summary>
        public static Mesh BuildErgonomicSeatMesh(float width = 0.48f, float depth = 0.46f, float thickness = 0.068f)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            int xSegs = 12;
            int zSegs = 12;
            float hw = width * 0.5f;
            float hd = depth * 0.5f;

            // Superfície superior e inferior fechadas com contornos arredondados
            for (int layer = 0; layer < 2; layer++)
            {
                bool isTop = layer == 0;
                for (int iz = 0; iz <= zSegs; iz++)
                {
                    float vz = (iz / (float)zSegs) * 2f - 1f; // -1 trás, +1 frente (joelhos)
                    for (int ix = 0; ix <= xSegs; ix++)
                    {
                        float vx = (ix / (float)xSegs) * 2f - 1f;
                        float edgeDist = Mathf.Sqrt(Mathf.Pow(Mathf.Abs(vx), 3.2f) + Mathf.Pow(Mathf.Abs(vz), 3.2f));
                        float roundFactor = Mathf.Clamp01(1f - Mathf.Max(0f, edgeDist - 0.72f) / 0.34f);
                        float x = vx * hw * (0.94f + 0.06f * roundFactor);
                        float z = vz * hd * (0.94f + 0.06f * roundFactor);

                        // Borda cascata suave na frente (+Z) + leve concavidade anatômica no centro
                        float waterfall = vz > 0.55f ? -Mathf.Pow((vz - 0.55f) / 0.45f, 2f) * 0.032f : 0f;
                        float scoop = isTop ? (-0.012f * (1f - vx * vx) * (1f - vz * vz)) : 0f;
                        float halfT = (thickness * 0.5f) * Mathf.Lerp(0.32f, 1.0f, Mathf.Sqrt(roundFactor));
                        float y = (isTop ? halfT : -halfT) + waterfall + scoop;
                        verts.Add(new Vector3(x, y, z));
                    }
                }
            }

            int stride = xSegs + 1;
            int layerSize = (xSegs + 1) * (zSegs + 1);
            for (int iz = 0; iz < zSegs; iz++)
            {
                for (int ix = 0; ix < xSegs; ix++)
                {
                    int a = iz * stride + ix;
                    int b = a + 1;
                    int c = (iz + 1) * stride + ix;
                    int d = c + 1;
                    // Topo (+Y)
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                    // Base (-Y)
                    int a2 = layerSize + a, b2 = layerSize + b, c2 = layerSize + c, d2 = layerSize + d;
                    tris.Add(a2); tris.Add(b2); tris.Add(c2);
                    tris.Add(b2); tris.Add(d2); tris.Add(c2);
                }
            }

            // Costura das 4 bordas laterais
            for (int ix = 0; ix < xSegs; ix++)
            {
                AddQuad(tris, ix, ix + 1, layerSize + ix + 1, layerSize + ix);
                int bk = zSegs * stride + ix;
                AddQuad(tris, bk + 1, bk, layerSize + bk, layerSize + bk + 1);
            }
            for (int iz = 0; iz < zSegs; iz++)
            {
                int l0 = iz * stride, l1 = (iz + 1) * stride;
                AddQuad(tris, l1, l0, layerSize + l0, layerSize + l1);
                int r0 = l0 + xSegs, r1 = l1 + xSegs;
                AddQuad(tris, r0, r1, layerSize + r1, layerSize + r0);
            }

            return FinalizeMesh("Smooth_Ergonomic_Seat", verts, tris);
        }

        /// <summary>
        /// Encosto ergonômico curvo com apoio lombar em S e contorno envolvente (tela mesh NR-17).
        /// </summary>
        public static Mesh BuildErgonomicBackrestMesh(bool highBack = false)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float height = highBack ? 0.62f : 0.54f;
            float width = 0.45f;
            float thickness = 0.038f;
            int uSegs = 12;
            int vSegs = 14;

            for (int layer = 0; layer < 2; layer++)
            {
                bool isFront = layer == 0;
                for (int iv = 0; iv <= vSegs; iv++)
                {
                    float tv = iv / (float)vSegs; // 0 baixo -> 1 topo
                    float taper = 1f - 0.14f * Mathf.Pow(tv, 1.4f);
                    // Curva ergonômica lombar em "S" (avança na lombar tv~0.28, recua suavemente no topo)
                    float lumbarZ = Mathf.Sin(tv * Mathf.PI) * 0.038f - tv * 0.045f;
                    for (int iu = 0; iu <= uSegs; iu++)
                    {
                        float vu = (iu / (float)uSegs) * 2f - 1f;
                        float x = vu * (width * 0.5f) * taper;
                        // Abraço lateral ergonômico suave
                        float wrapZ = vu * vu * 0.042f;
                        float edgeFade = Mathf.Clamp01(1f - Mathf.Max(0f, Mathf.Abs(vu) - 0.80f) / 0.25f);
                        float halfT = (thickness * 0.5f) * Mathf.Lerp(0.45f, 1f, edgeFade);
                        float y = tv * height - Mathf.Pow(Mathf.Abs(vu), 3f) * 0.015f;
                        float z = lumbarZ + wrapZ + (isFront ? halfT : -halfT);
                        verts.Add(new Vector3(x, y, z));
                    }
                }
            }

            int stride = uSegs + 1;
            int layerSize = (uSegs + 1) * (vSegs + 1);
            for (int iv = 0; iv < vSegs; iv++)
            {
                for (int iu = 0; iu < uSegs; iu++)
                {
                    int a = iv * stride + iu;
                    int b = a + 1;
                    int c = (iv + 1) * stride + iu;
                    int d = c + 1;
                    // Frente (+Z)
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                    // Costas (-Z)
                    int a2 = layerSize + a, b2 = layerSize + b, c2 = layerSize + c, d2 = layerSize + d;
                    tris.Add(a2); tris.Add(c2); tris.Add(b2);
                    tris.Add(b2); tris.Add(c2); tris.Add(d2);
                }
            }
            for (int iu = 0; iu < uSegs; iu++)
            {
                AddQuad(tris, iu + 1, iu, layerSize + iu, layerSize + iu + 1);
                int top = vSegs * stride + iu;
                AddQuad(tris, top, top + 1, layerSize + top + 1, layerSize + top);
            }
            for (int iv = 0; iv < vSegs; iv++)
            {
                int l0 = iv * stride, l1 = (iv + 1) * stride;
                AddQuad(tris, l0, l1, layerSize + l1, layerSize + l0);
                int r0 = l0 + uSegs, r1 = l1 + uSegs;
                AddQuad(tris, r1, r0, layerSize + r0, layerSize + r1);
            }

            return FinalizeMesh(highBack ? "Smooth_Ergonomic_Back_High" : "Smooth_Ergonomic_Back", verts, tris);
        }

        /// <summary>
        /// Apoio de cabeça curvo para cadeira executiva do professor.
        /// </summary>
        public static Mesh BuildChairHeadrestMesh()
        {
            return BuildErgonomicSeatMesh(0.28f, 0.14f, 0.045f);
        }

        /// <summary>
        /// Base estrela giratória de 5 hastes afiladas para cadeira ergonômica real.
        /// </summary>
        public static Mesh BuildChairFiveStarBaseMesh(float radius = 0.285f)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            const int legs = 5;

            for (int l = 0; l < legs; l++)
            {
                float ang = (l / (float)legs) * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 perp = new Vector3(-dir.z, 0f, dir.x);

                int baseIdx = verts.Count;
                float[] ts = { 0.03f, radius };
                float[] ys = { 0.036f, 0.004f };
                float[] ws = { 0.028f, 0.017f };
                float[] hs = { 0.022f, 0.014f };

                for (int s = 0; s < 2; s++)
                {
                    Vector3 c = dir * ts[s] + Vector3.up * ys[s];
                    verts.Add(c - perp * ws[s] - Vector3.up * hs[s]); // 0
                    verts.Add(c + perp * ws[s] - Vector3.up * hs[s]); // 1
                    verts.Add(c + perp * ws[s] + Vector3.up * hs[s]); // 2
                    verts.Add(c - perp * ws[s] + Vector3.up * hs[s]); // 3
                }

                // 4 faces laterais + tampa da ponta
                AddQuad(tris, baseIdx + 0, baseIdx + 4, baseIdx + 5, baseIdx + 1);
                AddQuad(tris, baseIdx + 1, baseIdx + 5, baseIdx + 6, baseIdx + 2);
                AddQuad(tris, baseIdx + 2, baseIdx + 6, baseIdx + 7, baseIdx + 3);
                AddQuad(tris, baseIdx + 3, baseIdx + 7, baseIdx + 4, baseIdx + 0);
                AddQuad(tris, baseIdx + 4, baseIdx + 7, baseIdx + 6, baseIdx + 5);
            }

            return FinalizeMesh("Smooth_Chair_5StarBase", verts, tris);
        }

        private static void AddQuad(List<int> tris, int a, int b, int c, int d)
        {
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(a); tris.Add(c); tris.Add(d);
        }

        private static Mesh FinalizeMesh(string name, List<Vector3> verts, List<int> tris)
        {
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
