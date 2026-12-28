using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public static class Tint
    {
        const float Glow = 0.35f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), TopColor = Shader.PropertyToID("_TopColor"), Emission = Shader.PropertyToID("_EmissionColor");
        static readonly Dictionary<(Material, Color, bool), Material> made = new Dictionary<(Material, Color, bool), Material>();
        static readonly Dictionary<Material, Material> plain = new Dictionary<Material, Material>();

        public static void Apply(Transform model, CreatureInstance creature)
        {
            var color = creature != null ? creature.tint : Color.white;
            bool shiny = creature != null && creature.Has(Trait.Shiny);
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var source = plain.TryGetValue(r.sharedMaterial, out var original) ? original : r.sharedMaterial;
                r.sharedMaterial = color == Color.white && !shiny || !source.HasProperty(TopColor) ? source : Dyed(source, color, shiny);
            }
        }

        static Material Dyed(Material source, Color color, bool shiny)
        {
            var key = (source, color, shiny);
            if (made.TryGetValue(key, out var dyed) && dyed != null) return dyed;
            dyed = new Material(source);
            var top = source.GetColor(TopColor);
            dyed.SetColor(BaseColor, source.GetColor(BaseColor) * color);
            dyed.SetColor(TopColor, (top * color).Alpha(top.a));
            if (shiny) dyed.SetColor(Emission, source.GetColor(Emission) + source.GetColor(BaseColor) * color * Glow);
            plain[dyed] = source;
            return made[key] = dyed;
        }
    }
}
