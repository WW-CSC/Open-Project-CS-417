using UnityEngine;

public class Blessed : MonoBehaviour
{
    [Header("Glow Settings")]
    [ColorUsage(true, true)]
    public Color glowColor = Color.gold;

    [Range(0f, 5f)]
    public float glowIntensity = 2f;

    private Material[] _materialInstances;
    private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        _materialInstances = new Material[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            _materialInstances[i] = renderers[i].material;
        }

        DisableGlow();
    }

    public void EnableGlow()
    {
        if (_materialInstances == null) return;

        foreach (Material mat in _materialInstances)
        {
            if (mat == null) continue;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor(EmissionColorID, glowColor * glowIntensity);
        }
    }

    public void DisableGlow()
    {
        if (_materialInstances == null) return;

        foreach (Material mat in _materialInstances)
        {
            if (mat == null) continue;
            mat.DisableKeyword("_EMISSION");
            mat.SetColor(EmissionColorID, Color.black);
        }
    }

    private void OnDestroy()
    {
        if (_materialInstances == null) return;

        foreach (Material mat in _materialInstances)
        {
            if (mat != null) Destroy(mat);
        }
    }
}