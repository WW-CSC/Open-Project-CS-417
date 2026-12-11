using System.Collections.Generic;
using UnityEngine;

namespace Venatio
{
    public enum OutlineCategory { Monster, Loot, Shrine }

    /// <summary>
    /// Outline Shaders + Colorblindness Outliner + Outliner Sliders. Off by default. When the player
    /// turns outlines on in the menu, every renderer under this object gets a solid outline in its
    /// category's color (from the colorblind-safe palette if that is on).
    /// </summary>
    public class Outliner : MonoBehaviour
    {
        public OutlineCategory category = OutlineCategory.Monster;
        [Tooltip("The material made from the Venatio/Outline shader. Make one with Create > Material and pick the shader.")]
        public Material outlineTemplate;
        public float width = 0.012f;

        Material mat;
        readonly List<Renderer> rends = new List<Renderer>();
        bool applied;

        void OnEnable()
        {
            HuntSettings.Changed += Apply;
            Apply();
        }

        void OnDisable()
        {
            HuntSettings.Changed -= Apply;
            Remove();
        }

        void Apply()
        {
            if (HuntSettings.OutlinesOn && !applied) Add();
            else if (!HuntSettings.OutlinesOn && applied) Remove();
            if (mat != null)
            {
                mat.SetColor("_OutlineColor", HuntSettings.ColorFor(category));
                mat.SetFloat("_OutlineWidth", width);
            }
        }

        void Add()
        {
            if (mat == null)
            {
                if (outlineTemplate != null) mat = new Material(outlineTemplate);
                else
                {
                    var sh = Shader.Find("Venatio/Outline");
                    if (sh == null) return;
                    mat = new Material(sh);
                }
            }
            rends.Clear();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                var list = new List<Material>(r.sharedMaterials);
                if (!list.Contains(mat)) list.Add(mat);
                r.sharedMaterials = list.ToArray();
                rends.Add(r);
            }
            applied = true;
        }

        void Remove()
        {
            foreach (var r in rends)
            {
                if (r == null) continue;
                var list = new List<Material>(r.sharedMaterials);
                list.Remove(mat);
                r.sharedMaterials = list.ToArray();
            }
            rends.Clear();
            applied = false;
        }
    }
}
