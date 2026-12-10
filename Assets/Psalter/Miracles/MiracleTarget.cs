using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Implement these Interfaces on existing gameplay components
public interface IMiracleHealth {
    void ApplyHealthDelta(float delta);
}
public interface IMiracleFides {
    // Must check and deduct in one operation; false must not change the balance.
    bool TrySpendFides(float amount);
}
public interface IMiracleKnockback {
    void ApplyKnockback(Vector3 impulse);
}

// One receiver per logical entity
public class MiracleTarget : MonoBehaviour {
    public string targetId;
    public bool isPlayer;
    [Header("Optional explicit adapters (otherwise found on this object)")]
    [SerializeField] private MonoBehaviour healthReceiver;
    [SerializeField] private MonoBehaviour fidesReceiver;
    [SerializeField] private MonoBehaviour knockbackReceiver;
    [SerializeField] private Rigidbody body;
    [Header("State changes (optional Inspector listeners)")]
    public UnityEvent<bool> pinnedChanged = new UnityEvent<bool>();
    public UnityEvent<bool> holyLightChanged = new UnityEvent<bool>();
    public UnityEvent<bool> fleeHolyLightChanged = new UnityEvent<bool>();

    private readonly HashSet<BaseMiracleEffect> pins = new HashSet<BaseMiracleEffect>();
    private readonly HashSet<BaseMiracleEffect> lights = new HashSet<BaseMiracleEffect>();
    private readonly HashSet<BaseMiracleEffect> fleeLights = new HashSet<BaseMiracleEffect>();

    public bool IsPinned => pins.Count > 0;
    public bool IsInHolyLight => lights.Count > 0;
    public bool ShouldFleeHolyLight => fleeLights.Count > 0;
    public Transform HolyLightSource {
        get {
            foreach (BaseMiracleEffect source in fleeLights) { if (source) { return source.transform; } }
            foreach (BaseMiracleEffect source in lights) { if (source) { return source.transform; } }
            return null;
        }
    }

    private MonoBehaviour[] localReceivers;

    private void Awake() {
        localReceivers = GetComponents<MonoBehaviour>();
        if (!body) { body = GetComponent<Rigidbody>(); }
    }

    private T FindReceiver<T>(MonoBehaviour assigned) where T : class {
        if (assigned) { return assigned as T; }
        if (localReceivers == null) { localReceivers = GetComponents<MonoBehaviour>(); }
        foreach (MonoBehaviour component in localReceivers) {
            if (component && component is T receiver) { return receiver; }
        }
        return null;
    }

    public bool ApplyHealthDelta(float delta) {
        IMiracleHealth health = FindReceiver<IMiracleHealth>(healthReceiver);
        if (health == null) { return false; }
        health.ApplyHealthDelta(delta);
        return true;
    }

    // Check all prerequisites before spending. Health adapters must handle the heal.
    public bool TryHeal(float amount, float cost) {
        IMiracleHealth health = FindReceiver<IMiracleHealth>(healthReceiver);
        IMiracleFides fides = FindReceiver<IMiracleFides>(fidesReceiver);
        if (health == null || amount <= 0f || cost < 0f) { return false; }
        if (cost > 0f && (fides == null || !fides.TrySpendFides(cost))) { return false; }
        health.ApplyHealthDelta(amount);
        return true;
    }

    public bool ApplyKnockback(Vector3 impulse) {
        IMiracleKnockback movement = FindReceiver<IMiracleKnockback>(knockbackReceiver);
        if (movement != null) { movement.ApplyKnockback(impulse); return true; }
        Rigidbody rb = body ? body : GetComponent<Rigidbody>();
        if (!rb || rb.isKinematic) { return false; }
        rb.AddForce(impulse, ForceMode.Impulse);
        return true;
    }

    public void SetPinned(BaseMiracleEffect source, bool active) {
        bool before = IsPinned;
        if (active) { pins.Add(source); } else { pins.Remove(source); }
        if (before != IsPinned) { pinnedChanged.Invoke(IsPinned); }
    }

    public void SetHolyLight(BaseMiracleEffect source, bool active, bool flee) {
        bool before = IsInHolyLight;
        bool beforeFlee = ShouldFleeHolyLight;
        if (active) { lights.Add(source); } else { lights.Remove(source); }
        if (active && flee) { fleeLights.Add(source); } else { fleeLights.Remove(source); }
        if (before != IsInHolyLight) { holyLightChanged.Invoke(IsInHolyLight); }
        if (beforeFlee != ShouldFleeHolyLight) { fleeHolyLightChanged.Invoke(ShouldFleeHolyLight); }
    }

    private void OnDisable() {
        bool wasPinned = IsPinned, wasLit = IsInHolyLight, wasFleeing = ShouldFleeHolyLight;
        pins.Clear(); lights.Clear(); fleeLights.Clear();
        if (wasPinned) { pinnedChanged.Invoke(false); }
        if (wasLit) { holyLightChanged.Invoke(false); }
        if (wasFleeing) { fleeHolyLightChanged.Invoke(false); }
    }
}
