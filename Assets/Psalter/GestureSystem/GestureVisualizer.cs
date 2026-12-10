using System.Collections.Generic;
using UnityEngine;

public class GestureVisualizer : MonoBehaviour {
    [SerializeField] private LineRenderer referencePath;
    [SerializeField] private GameObject checkpointPrefab;
    private TraceRecognizer recognizer;
    private BaseGestureDefinition definition;
    private readonly List<GameObject> markers = new List<GameObject>();
    private int currentCheckpoint;

    ////////////// Private helpers
    private void Refresh() {
        if (!definition || !recognizer) { return; }
        int markerIndex = 0;
        bool singlePath = true;
        GestureTrackedPoint first = definition.checkpoints[0].trackedPoint;
        for (int i = 0; i < definition.checkpoints.Length; i++) {
            GestureCheckpoint c = definition.checkpoints[i];
            bool both = c.step == GestureStep.ReachBoth || c.step == GestureStep.HoldBoth;
            if (both || c.trackedPoint != first) { singlePath = false; }
            if (markers.Count == 0) { continue; }
            PlaceMarker(markers[markerIndex++], c.localPosition, i == currentCheckpoint);
            if (both) { PlaceMarker(markers[markerIndex++], c.secondLocalPosition, i == currentCheckpoint); }
        }
        if (referencePath) {
            referencePath.useWorldSpace = true;
            int count = singlePath ? definition.checkpoints.Length - currentCheckpoint : 0;
            referencePath.enabled = count > 1;
            referencePath.positionCount = count;
            for (int i = 0; i < count; i++) {
                referencePath.SetPosition(i, recognizer.GetWorldPosition(definition.checkpoints[currentCheckpoint + i].localPosition));
            }
        }
    }

    private void PlaceMarker(GameObject marker, Vector3 position, bool active) {
        if (!marker) { return; }
        marker.transform.position = recognizer.GetWorldPosition(position);
        marker.SetActive(active);
    }

    ////////////// Public endpoints

    public void Show(TraceRecognizer source, BaseGestureDefinition gesture) {
        Clear();
        recognizer = source;
        definition = gesture;
        currentCheckpoint = 0;
        if (checkpointPrefab) {
            foreach (GestureCheckpoint c in gesture.checkpoints) {
                markers.Add(Instantiate(checkpointPrefab, transform));
                if (c.step == GestureStep.ReachBoth || c.step == GestureStep.HoldBoth) {
                    markers.Add(Instantiate(checkpointPrefab, transform));
                }
            }
        }
        Refresh();
    }

    public void SetCheckpoint(int index) {
        currentCheckpoint = index;
        Refresh();
    }

    public void Clear() {
        definition = null;
        recognizer = null;
        foreach (GameObject marker in markers) {
            if (marker) { marker.SetActive(false); Destroy(marker); }
        }
        markers.Clear();
        if (referencePath) { referencePath.positionCount = 0; referencePath.enabled = false; }
    }
    
    ////////////// MonoBehaviour specifics
    void LateUpdate() { Refresh(); }
    void OnDisable() { Clear(); }
}
