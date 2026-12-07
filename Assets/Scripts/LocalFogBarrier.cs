using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class LocalFogBarrier : MonoBehaviour
{
    [Header("Lift Settings")]
    [Tooltip("How long it takes for the fog to completely dissipate.")]
    public float liftDuration = 2.5f;

    [Tooltip("Optional collider blocking the player until the goal is complete.")]
    public Collider blockingCollider;

    [Header("Optional Particle Effect")]
    public ParticleSystem ambientFogParticles;

    private Material _fogMaterial;
    private bool _isLifted = false;
    private static readonly int LiftProgressID = Shader.PropertyToID("_LiftProgress");

    private void Awake()
    {
        // Instantiates a local material copy so lifting one barrier doesn't affect others
        _fogMaterial = GetComponent<Renderer>().material;
    }

    public void LiftFog()
    {
        if (_isLifted) return;
        _isLifted = true;

        if (ambientFogParticles != null)
        {
            ambientFogParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        StartCoroutine(AnimateFogLift());
    }

    private IEnumerator AnimateFogLift()
    {
        float elapsed = 0f;

        while (elapsed < liftDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / liftDuration);

            // Smooth ease-in-out curve
            float easedProgress = progress * progress * (3f - 2f * progress);
            _fogMaterial.SetFloat(LiftProgressID, easedProgress);

            // Disable physical barrier halfway through the fade
            if (blockingCollider != null && progress >= 0.5f)
            {
                blockingCollider.enabled = false;
            }

            yield return null;
        }

        _fogMaterial.SetFloat(LiftProgressID, 1f);
        gameObject.SetActive(false); // Clean up rendering cost once completely gone
    }
}