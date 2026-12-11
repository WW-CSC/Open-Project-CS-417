using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class ThresholdDef
{
    public string id;

    [Tooltip("Shown on the goal panel while this is the active objective.")]
    [TextArea] public string goalText;

    [Header("Unlock Reveal Card (Optional)")]
    public string revealTitle;
    [TextArea] public string revealText;

    [Header("World Changes on Clear")]
    [Tooltip("Objects kept hidden until this threshold clears (e.g. Horde Spawner, Iron Key, Parish Church).")]
    public GameObject[] revealObjects;

    [Tooltip("Objects disabled when this threshold clears (e.g. Fog Wall, Locked Gate).")]
    public GameObject[] hideObjects;

    public UnityEvent onCleared;

    [NonSerialized] public bool cleared;
}

[DefaultExecutionOrder(-100)]
public class ThresholdManager : MonoBehaviour
{
    public static ThresholdManager Instance { get; private set; }

    [Header("Sequential Thresholds (1 -> 5)")]
    public List<ThresholdDef> thresholds = new List<ThresholdDef>();

    [Header("Unlock Reveal Card")]
    public GameObject revealCard;
    public TMP_Text revealTitleLabel;
    public TMP_Text revealBodyLabel;
    public float revealSeconds = 4f;

    [Header("Current Objective UI")]
    public GameObject goalPanel;
    public TMP_Text goalLabel;

    private int currentIndex = 0;
    private readonly Queue<ThresholdDef> revealQueue = new Queue<ThresholdDef>();
    private bool revealing;

    public ThresholdDef CurrentThreshold =>
        currentIndex < thresholds.Count ? thresholds[currentIndex] : null;

    private void Awake()
    {
        Instance = this;

        foreach (var t in thresholds)
        {
            t.cleared = false;
            foreach (var go in t.revealObjects)
                if (go != null) go.SetActive(false);
        }

        if (revealCard != null) revealCard.SetActive(false);
        UpdateGoalUI();
    }

    // ---------- Triggering Thresholds ----------

    /// <summary>
    /// Completes the threshold matching 'id' ONLY if it is the current active step.
    /// Safe to wire directly into UnityEvents (e.g., WellController.onWellRestored).
    /// </summary>
    public void CompleteThreshold(string id)
    {
        if (currentIndex >= thresholds.Count) return;

        ThresholdDef active = thresholds[currentIndex];
        if (!string.Equals(active.id, id, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogWarning($"Ignored threshold '{id}' because current active threshold is '{active.id}'.");
            return;
        }

        active.cleared = true;
        currentIndex++;
        revealQueue.Enqueue(active);

        if (!revealing)
            StartCoroutine(RunReveals());
    }

    /// <summary>
    /// Static helper so any script can complete a step without needing a reference.
    /// </summary>
    public static void Complete(string id)
    {
        if (Instance != null) Instance.CompleteThreshold(id);
    }

    public bool IsCleared(string id)
    {
        var t = thresholds.Find(x => string.Equals(x.id, id, StringComparison.OrdinalIgnoreCase));
        return t != null && t.cleared;
    }

    // ---------- Reveal & Goal Flow ----------

    private IEnumerator RunReveals()
    {
        revealing = true;

        while (revealQueue.Count > 0)
        {
            ThresholdDef t = revealQueue.Dequeue();

            // 1. Show reveal card if text is provided
            if (revealCard != null && !string.IsNullOrEmpty(t.revealText))
            {
                if (goalPanel != null) goalPanel.SetActive(false);
                if (revealTitleLabel != null) revealTitleLabel.text = t.revealTitle;
                if (revealBodyLabel != null) revealBodyLabel.text = t.revealText;

                revealCard.SetActive(true);
                yield return new WaitForSeconds(revealSeconds);
                revealCard.SetActive(false);
            }

            // 2. Apply world state changes (reveal new content, hide barriers)
            foreach (var go in t.revealObjects)
                if (go != null) go.SetActive(true);

            foreach (var go in t.hideObjects)
                if (go != null) go.SetActive(false);

            t.onCleared?.Invoke();

            // 3. Update objective panel to the next step
            UpdateGoalUI();
        }

        revealing = false;
    }

    private void UpdateGoalUI()
    {
        if (goalLabel == null) return;

        ThresholdDef next = CurrentThreshold;
        if (next != null)
        {
            goalLabel.text = next.goalText;
            if (goalPanel != null) goalPanel.SetActive(!string.IsNullOrEmpty(next.goalText));
        }
        else
        {
            goalLabel.text = "All goals complete!";
            if (goalPanel != null) goalPanel.SetActive(false);
        }
    }
}