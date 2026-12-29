using System;
using System.Collections.Generic;
using UnityEngine;

namespace Oil.World
{
    /// <summary>Every model by name. Models come from Tools/Blender: most from build_assets.py and share the palette,
    /// and the realistic ones bring materials of their own.</summary>
    [CreateAssetMenu(menuName = "Oil/Art Library")]
    public class ArtLibrary : ScriptableObject
    {
        [SerializeField] private Material matt;
        [SerializeField] private Material gloss;
        [SerializeField] private Material fire;
        [SerializeField] private Material plain;
        [SerializeField] private List<GameObject> models = new List<GameObject>();

        public Material Plain => plain;
        public IReadOnlyList<GameObject> Models => models;

        public bool Has(string model) => models.Exists(m => m.name == model);

        public GameObject Spawn(string model, Transform parent)
        {
            GameObject source = models.Find(m => m.name == model);
            if (source == null) throw new ArgumentException($"No model '{model}'.");
            // The importer may put a turn on the model's root. Keep it, and let callers move a clean parent.
            var holder = new GameObject(model);
            holder.transform.SetParent(parent, false);
            GameObject made = Instantiate(source, holder.transform, false);
            made.name = "model";
            foreach (Renderer part in made.GetComponentsInChildren<Renderer>())
            {
                Material[] slots = part.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string slot = slots[i] != null ? slots[i].name : "";
                    if (slot.StartsWith("MAT_") && !slot.Contains("Palette") && !slot.Contains("Gloss")) continue;
                    slots[i] = slot.Contains("Gloss") ? gloss : model == "flame" ? fire : matt;
                }
                part.sharedMaterials = slots;
                if (model == "flame") part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return holder;
        }
    }
}
