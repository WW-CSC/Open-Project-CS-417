using System;
using UnityEngine;

public enum GestureStep {
    ReachOne,
    ReachBoth,
    HoldOne,
    HoldBoth,
    Move,
    Trace
}

public enum GestureTrackedPoint { LeftHand, RightHand, Head, Book }

[Serializable]
public class GestureCheckpoint {
    public GestureStep step;
    public GestureTrackedPoint trackedPoint = GestureTrackedPoint.RightHand;
    public Vector3 localPosition;
    public Vector3 secondLocalPosition;
    [Min(0.01f)] public float toleranceRadius = 0.12f;
    [Min(0f)] public float holdDuration = 0.3f;
}

[CreateAssetMenu(fileName = "NewGesture", menuName = "TheHunt/GestureDefinition")]
public class BaseGestureDefinition : ScriptableObject {
    public string gestureName;
    [Min(0.1f)] public float timeLimit = 3f;
    public GestureCheckpoint[] checkpoints = Array.Empty<GestureCheckpoint>();
}
