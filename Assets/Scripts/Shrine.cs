using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(XRSimpleInteractable))]
public class Shrine : MonoBehaviour
{
    [Header("Blessing Settings")]
    public Weapon targetWeapon;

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

        if (blessedVfxOnWeapon != null)
            blessedVfxOnWeapon.SetActive(false);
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
        if (targetWeapon == null) return;
        Debug.Log(targetWeapon.bonusDamage);
        targetWeapon.Bless(extraDamage);
        Debug.Log(targetWeapon.bonusDamage);
        if (targetWeapon.TryGetComponent<Blessed>(out var glowController))
        {
            glowController.EnableGlow();
        }

        if (blessedVfxOnWeapon != null)
            blessedVfxOnWeapon.SetActive(true);

        onShrineActivated?.Invoke();

        if (!string.IsNullOrEmpty(thresholdId))
            ThresholdManager.Complete(thresholdId);
        Debug.Log(targetWeapon.bonusDamage);

    }
}