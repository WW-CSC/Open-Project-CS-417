using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Venatio;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(XRSimpleInteractable))]
public class Shrine : MonoBehaviour
{
    [Header("Blessing Settings")]
    ResourceManager rm;

    [Tooltip("How much extra damage the blessing adds.")]
    public float extraDamage = 15f;

    [Tooltip("Threshold ID to complete when the weapon is blessed if first time.")]
    public string thresholdId = "1";

    [Header("Optional Feedback")]
    public GameObject blessedVfxOnWeapon;
    public UnityEvent onShrineActivated;

    private XRSimpleInteractable interactable;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = false;
        interactable = GetComponent<XRSimpleInteractable>();
    }

    private void OnEnable()
    {
        interactable.selectEntered.AddListener(OnShrineClicked);
    }

    private void OnDisable()
    {
        interactable.selectEntered.RemoveListener(OnShrineClicked);
    }

    private void OnShrineClicked(SelectEnterEventArgs args)
    {
        XRUnifiedMenu.Instance.SetCheckpoint(transform);
        // XRSaveSystem.Instance.SaveAtCheckpoint(xrOrigin, spareChargers, holyWater, hasIronKey);
        var resources = ResourceManager.Find();
        resources.Add(Res.HolyWater, resources.Max(Res.HolyWater));
        Debug.Log("Clicked");
        if (!string.IsNullOrEmpty(thresholdId))
            ThresholdManager.Complete(thresholdId);

    }
}