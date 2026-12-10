using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
[RequireComponent(typeof(SphereCollider))]
public class ConsicrationZoneRing : MonoBehaviour
{
    [Header("Ring Appearance")]
    [SerializeField] private int segments = 64;
    [SerializeField] private float lineWidth = 0.08f;
    [SerializeField] private float groundOffset = 0.05f; // Slightly above floor to prevent z-fighting
    [SerializeField] private float emissionIntensity = 2.5f; // HDR glow intensity for Bloom

    [Header("State Colors")]
    [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.35f);
    [SerializeField] private Color playerColor = Color.yellow;
    [SerializeField] private Color mobColor = Color.red;

    private LineRenderer lineRenderer;
    private SphereCollider sphereCollider;
    private Material ringMaterial;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        sphereCollider = GetComponent<SphereCollider>();

        SetupLineRenderer();
        DrawCircle();
        SetIdleState();
    }

    private void SetupLineRenderer()
    {
        lineRenderer.useWorldSpace = false;
        lineRenderer.loop = true;
        lineRenderer.positionCount = segments;
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;

        // Create an unlit/emissive material instance so it glows in VR without affecting other objects
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        if (shader != null)
        {
            ringMaterial = new Material(shader);
            ringMaterial.color = Color.white;
            lineRenderer.sharedMaterial = ringMaterial;
        }
        else if (lineRenderer.sharedMaterial != null)
        {
            ringMaterial = new Material(lineRenderer.sharedMaterial);
            ringMaterial.color = Color.white;
            lineRenderer.sharedMaterial = ringMaterial;
        }
    }

    private void DrawCircle()
    {
        float radius = sphereCollider.radius;
        Vector3 center = sphereCollider.center;

        for (int i = 0; i < segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            float x = center.x + Mathf.Cos(angle) * radius;
            float z = center.z + Mathf.Sin(angle) * radius;

            // Place the ring near the floor (local Y = groundOffset)
            lineRenderer.SetPosition(i, new Vector3(x, groundOffset, z));
        }
    }

    public void SetPlayerState() => ApplyGlowColor(playerColor);
    public void SetMobState() => ApplyGlowColor(mobColor);
    public void SetIdleState() => ApplyGlowColor(idleColor);

    private void ApplyGlowColor(Color baseColor)
    {
        if (lineRenderer == null) return;

        // Multiplying by emissionIntensity triggers HDR glow when URP Bloom is enabled
        Color glowColor = new Color(
            baseColor.r * emissionIntensity,
            baseColor.g * emissionIntensity,
            baseColor.b * emissionIntensity,
            baseColor.a
        );

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(glowColor, 0f), new GradientColorKey(glowColor, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(baseColor.a, 0f), new GradientAlphaKey(baseColor.a, 1f) }
        );
        lineRenderer.colorGradient = gradient;
    }

    private void OnDestroy()
    {
        if (ringMaterial != null) Destroy(ringMaterial);
    }
}
