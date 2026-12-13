using System.Collections.Generic;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Aplica textura PBR natural de cor de cabelo (Preto/Castanho/Loiro/Ruivo/Grisalho) direto sobre Worker_Head
    /// e proporção corporal ajustada em NPCs (ZERO peruca plástica flutuando!).
    /// </summary>
    public sealed class NpcAppearanceStyler : MonoBehaviour
    {
        public bool isFemale = true;
        public bool wearingHelmet = false;
        public string hairToneName = "Castanho";
        public Color hairColor = new Color(0.20f, 0.13f, 0.08f);
        public Color skinTint = Color.white;

        private readonly List<Material> _mats = new List<Material>();

        private void Start()
        {
            if (isFemale)
                transform.localScale = new Vector3(0.92f, 0.94f, 0.93f);

            string tone = string.IsNullOrEmpty(hairToneName) ? "Castanho" : hairToneName;
            Texture2D headHairTex = Resources.Load<Texture2D>($"Textures/EPI/Worker_Head_{tone}");

            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var shared = r.sharedMaterials;
                bool isHead = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] != null && shared[i].name.ToLowerInvariant().Contains("head"))
                    {
                        isHead = true;
                        break;
                    }
                }
                if (!isHead) continue;

                var inst = r.materials;
                for (int i = 0; i < inst.Length; i++)
                {
                    if (inst[i] == null || !inst[i].name.ToLowerInvariant().Contains("head")) continue;
                    if (headHairTex != null)
                    {
                        if (inst[i].HasProperty("_BaseMap")) inst[i].SetTexture("_BaseMap", headHairTex);
                        if (inst[i].HasProperty("_MainTex")) inst[i].SetTexture("_MainTex", headHairTex);
                    }
                    if (skinTint != Color.white)
                    {
                        if (inst[i].HasProperty("_BaseColor")) inst[i].SetColor("_BaseColor", skinTint);
                        if (inst[i].HasProperty("_Color")) inst[i].SetColor("_Color", skinTint);
                    }
                    _mats.Add(inst[i]);
                }
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _mats.Count; i++)
                if (_mats[i] != null) Destroy(_mats[i]);
            _mats.Clear();
        }
    }
}
