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
