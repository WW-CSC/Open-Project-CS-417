using UnityEngine;

public abstract class BaseMiracleEffect : MonoBehaviour {
    [SerializeField] public BaseMiracleEffectDefinition definition;
    [SerializeField] public GameObject effectSpawnRef;

    protected MiracleCastContext Context { get; private set; }
    public bool IsRunning { get; private set; }
    private bool castAttempted;
    private float elapsed;
    private float duration;
    private bool timed;

    protected virtual Transform GetAnchor(MiracleCastContext context) => context.BookOrigin;
    protected virtual bool FollowAnchor => true;
    protected virtual Vector3 LocalOffset => Vector3.zero;
    protected virtual bool HasLifetime => true;
    protected virtual bool ValidateDefinition() => definition && definition.effectDuration >= 0f;

    // Each instance is single-use. Returns false before consuming/replacing another effect.
    public bool Cast(MiracleCastContext context) {
        if (castAttempted || !isActiveAndEnabled) { return false; }
        castAttempted = true;
        Context = context;
        Transform anchor = GetAnchor(context);
        if (!ValidateDefinition() || !anchor || !anchor.gameObject.activeInHierarchy) {
            Debug.LogWarning($"{name}: Invalid miracle definition or cast anchor.", this);
            return false;
        }

        transform.SetPositionAndRotation(anchor.position + anchor.rotation * LocalOffset, anchor.rotation);
        if (FollowAnchor) { transform.SetParent(anchor, true); }
        duration = definition.effectDuration;
        timed = HasLifetime;
        IsRunning = true;
        if (definition.effectPrefab) {
            // A visual prefab must not itself be another miracle runtime prefab.
            if (definition.effectPrefab.GetComponentInChildren<BaseMiracleEffect>(true)) {
                Debug.LogWarning($"{name}: effectPrefab must contain visuals only.", this);
            } else {
                Transform spawn = effectSpawnRef ? effectSpawnRef.transform : transform;
                Instantiate(definition.effectPrefab, spawn, false);
            }
        }
        if (!OnCast()) {
            EndEffect();
            return false;
        }
        if (IsRunning && timed && duration == 0f) { EndEffect(); }
        return true;
    }

    protected abstract bool OnCast();
    protected virtual void OnTick(float deltaTime) { }
    protected virtual void OnEffectEnded() { }

    protected virtual void Update() {
        if (!IsRunning) { return; }
        float dt = timed ? Mathf.Min(Time.deltaTime, duration - elapsed) : Time.deltaTime;
        if (dt > 0f) {
            elapsed += dt;
            OnTick(dt);
        }
        if (IsRunning && timed && elapsed >= duration) { EndEffect(); }
    }

    // Cleanup is synchronous, including temporary AI flags and hidden writing.
    public void EndEffect() {
        StopEffect();
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void StopEffect() {
        if (!IsRunning) { return; }
        IsRunning = false;
        OnEffectEnded();
    }

    protected virtual void OnDisable() {
        // Disabled effects cannot be resumed or leave status flags behind.
        if (!IsRunning) { return; }
        StopEffect();
        Destroy(gameObject);
    }
}
