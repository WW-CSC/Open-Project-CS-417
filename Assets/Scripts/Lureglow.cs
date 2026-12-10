using System.Collections;
using UnityEngine;

public class Lureglow : MonoBehaviour
{
    [Header("Glow Settings")]
    [ColorUsage(true, true)]
    public Color glowColor = new Color(1f, 0.84f, 0f); // Gold

    [Range(0f, 5f)]
    public float glowIntensity = 2f;

    [Header("Duration")]
    [Tooltip("Seconds the lure glows before turning off automatically (10-15s). Set to 0 to stay on permanently.")]
    public float glowDuration = 12f;

    [Header("Optional Lights / Flames")]
    [Tooltip("Optional point lights or candle flame GameObjects to turn on with the glow.")]
    public GameObject[] extraLightsOrVfx;

    private Material[] _materialInstances;
    private Coroutine _timerCoroutine;
    private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        _materialInstances = new Material[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            _materialInstances[i] = renderers[i].material;
        }

        StopLureGlow();
    }

    public void StartLureGlow()
    {
        if (_timerCoroutine != null)
        {
            StopCoroutine(_timerCoroutine);
            _timerCoroutine = null;
        }

        if (_materialInstances != null)
        {
            foreach (Material mat in _materialInstances)
            {
                if (mat == null) continue;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorID, glowColor * glowIntensity);
            }
        }

        SetExtraObjects(true);

        if (glowDuration > 0f)
        {
            _timerCoroutine = StartCoroutine(AutoStopAfterDelay(glowDuration));
        }
    }

    public void StopLureGlow()
    {
        if (_timerCoroutine != null)
        {
            StopCoroutine(_timerCoroutine);
            _timerCoroutine = null;
        }

        if (_materialInstances != null)
        {
            foreach (Material mat in _materialInstances)
            {
                if (mat == null) continue;
                mat.DisableKeyword("_EMISSION");
                mat.SetColor(EmissionColorID, Color.black);
            }
        }

        SetExtraObjects(false);
    }

    private void SetExtraObjects(bool active)
    {
        if (extraLightsOrVfx == null) return;

        foreach (GameObject obj in extraLightsOrVfx)
        {
            if (obj != null) obj.SetActive(active);
        }
    }

    private IEnumerator AutoStopAfterDelay(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        _timerCoroutine = null;
        StopLureGlow();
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