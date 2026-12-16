using System;
using UnityEngine;
using UnityEngine.XR;

public enum GestureResult { Completed, TimedOut, Cancelled }

public class TraceRecognizer : MonoBehaviour {
    [Header("Tracking References")]
    [SerializeField] private Transform rigRoot;
    [SerializeField] private Transform head;
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform rightHand;
    [SerializeField] private GestureVisualizer visualizer;
    [Header("Gesture Configuration")]
    [SerializeField] private Vector3 originOffset = new Vector3(0f, 0f, 0.25f);
    private BaseGestureDefinition definition;
    private Transform book;
    private XRNode controllerNode = XRNode.RightHand;
    private Vector3 originPosition;
    private Quaternion originRotation;
    private int checkpointIndex;
    private float elapsed;
    private float held;
    private bool entered;
    private Action<GestureResult> callback;
    public bool IsRecognizing => definition != null;
    public int CurrentCheckpoint => checkpointIndex;
    public event Action<int> OnStepCompleted;

    ////////////// Private helpers
    private void TriggerVibration(float amplitude, float duration){
        InputDevice device = InputDevices.GetDeviceAtXRNode(controllerNode);
        if (device.isValid && device.TryGetHapticCapabilities(out HapticCapabilities capabilities)) {
            if (capabilities.supportsImpulse) {
                device.SendHapticImpulse(0, amplitude, duration);
            }
        }
    }
    private Transform GetTrackedPoint(GestureTrackedPoint point, Transform currentBook) {
        switch (point) {
            case GestureTrackedPoint.LeftHand: return leftHand;
            case GestureTrackedPoint.RightHand: return rightHand;
            case GestureTrackedPoint.Head: return head;
            case GestureTrackedPoint.Book: return currentBook;
            default: return null;
        }
    }

    private bool IsValid(BaseGestureDefinition gesture, Transform currentBook) {
        if (!gesture || !rigRoot || !head || gesture.timeLimit <= 0f ||
            gesture.checkpoints == null || gesture.checkpoints.Length == 0) { return false; }
        foreach (GestureCheckpoint c in gesture.checkpoints) {
            if (c == null || c.toleranceRadius <= 0f || c.holdDuration < 0f) { return false; }
            switch (c.step) {
                case GestureStep.ReachOne:
                case GestureStep.HoldOne:
                    if (!GetTrackedPoint(c.trackedPoint, currentBook)) { return false; }
                    break;
                case GestureStep.ReachBoth:
                case GestureStep.HoldBoth:
                    if (!leftHand || !rightHand) { return false; }
                    break;
                default: return false; // Move and Trace are reserved for later
            }
        }
        return true;
    }

    private bool Within(Transform point, Vector3 target, float radius) {
        return point && point.gameObject.activeInHierarchy &&
            Vector3.Distance(point.position, GetWorldPosition(target)) <= radius;
    }

    private void Finish(GestureResult result) {
        Action<GestureResult> onComplete = callback;
        definition = null;
        book = null;
        callback = null;
        if (result == GestureResult.Completed) {
            TriggerVibration(1f, 0.5f);
        }
        if (visualizer) { visualizer.Clear(); }
        onComplete?.Invoke(result);
    }

    ////////////// Public endpoints
    public Vector3 GetWorldPosition(Vector3 localPosition) {
        return rigRoot.TransformPoint(
            originPosition +
            originRotation * (localPosition + originOffset)
        );
    }

    public bool Begin(BaseGestureDefinition gesture, Transform currentBook, Action<GestureResult> onComplete) {
        if (!isActiveAndEnabled || IsRecognizing || !IsValid(gesture, currentBook)) { return false; }
        // Capture the head position and yaw once, in rig space. Do not follow head tilt.
        originPosition = rigRoot.InverseTransformPoint(head.position);
        Vector3 forward = Vector3.ProjectOnPlane(rigRoot.InverseTransformDirection(head.forward), Vector3.up);
        if (forward.sqrMagnitude < 0.001f) { forward = Vector3.forward; }
        originRotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
        definition = gesture;
        book = currentBook;
        callback = onComplete;
        checkpointIndex = 0;
        elapsed = 0f;
        held = 0f;
        entered = false;
        if (visualizer) { visualizer.Show(this, definition); }
        return true;
    }

    public void Cancel() {
        if (IsRecognizing) { Finish(GestureResult.Cancelled); }
    }

    ////////////// MonoBehaviour specifics
    void Update() {
        if (!IsRecognizing) { return; }
        if (!rigRoot || !head) { Cancel(); return; }
        elapsed += Time.deltaTime;
        if (elapsed >= definition.timeLimit) { Finish(GestureResult.TimedOut); return; }

        GestureCheckpoint c = definition.checkpoints[checkpointIndex];
        bool both = c.step == GestureStep.ReachBoth || c.step == GestureStep.HoldBoth;
        bool hold = c.step == GestureStep.HoldOne || c.step == GestureStep.HoldBoth;
        bool inside = both ?
            Within(leftHand, c.localPosition, c.toleranceRadius) &&
            Within(rightHand, c.secondLocalPosition, c.toleranceRadius) :
            Within(GetTrackedPoint(c.trackedPoint, book), c.localPosition, c.toleranceRadius);
        // Require each checkpoint to be entered, not already occupied on activation.
        if (!entered) {
            if (!inside) { entered = true; }
            return;
        }
        if (!inside) { held = 0f; return; }
        held += Time.deltaTime;
        if (hold && held < c.holdDuration) { return; }
        int completed = checkpointIndex++;
        if (checkpointIndex < definition.checkpoints.Length) {
            TriggerVibration(0.3f, 0.2f);
        }
        held = 0f;
        entered = false;
        if (checkpointIndex >= definition.checkpoints.Length) {
            // Clear before callbacks; observers may start another gesture.
            Finish(GestureResult.Completed);
            OnStepCompleted?.Invoke(completed);
        } else {
            if (visualizer) { visualizer.SetCheckpoint(checkpointIndex); }
            OnStepCompleted?.Invoke(completed);
        }
    }

    void OnDisable() { Cancel(); }
}
