using UnityEngine;

// Scene references belong to the cast, never to the shared ScriptableObject.
public readonly struct MiracleCastContext {
    public readonly Transform BookOrigin;
    public readonly Transform PlayerOrigin;
    public readonly MiracleTarget PlayerTarget;

    public MiracleCastContext(Transform bookOrigin, Transform playerOrigin, MiracleTarget playerTarget) {
        BookOrigin = bookOrigin;
        PlayerOrigin = playerOrigin;
        PlayerTarget = playerTarget;
    }
}
