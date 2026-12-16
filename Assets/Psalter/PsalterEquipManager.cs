using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class PsalterEquipManager : MonoBehaviour {
    [Header("Psalter")]
    [SerializeField] private Psalter psalter;
    [SerializeField] private XRGrabInteractable grabInteractable;
    [SerializeField] private GameObject pokeTarget;

    [Header("Equipment Slots")]
    [SerializeField] private Transform waistSlot;
    [SerializeField] private Transform handSlot;
    [SerializeField] private XRBaseInteractor leftGrabInteractor;

    [Header("Equipment Configuration")]
    [SerializeField] private float returnRadius = 0.15f;
    [SerializeField] private float armRadius = 0.25f;

    public bool IsEquipped { get; private set; }

    private bool returnArmed = false;
    private bool equipRequested = false;
    private bool waitingForHandExit = false;

    ////////////// Private helpers

    private float GetHandDistance() {
        return Vector3.Distance(
            handSlot.position,
            waistSlot.position
        );
    }

    private void SnapToSlot(Transform slot) {
        psalter.transform.SetParent(slot, true);

        psalter.transform.localPosition = Vector3.zero;
        psalter.transform.localRotation = Quaternion.identity;
    }

    private void Equip() {
        if (IsEquipped) { return; }

        if (leftGrabInteractor.hasSelection ||
            leftGrabInteractor.isPerformingManualInteraction) {
            return;
        }

        // no more pokes once equipped
        pokeTarget.SetActive(false);

        //XR Grab Interactable controls the book
        psalter.transform.SetParent(null, true);

        leftGrabInteractor.StartManualInteraction(
            (IXRSelectInteractable)grabInteractable
        );

        // Verify that the XR selection succeeded
        if (!grabInteractable.interactorsSelecting
                .Contains(leftGrabInteractor)) {
            if (leftGrabInteractor
                    .isPerformingManualInteraction) {
                leftGrabInteractor.EndManualInteraction();
            }

            SnapToSlot(waistSlot);
            pokeTarget.SetActive(true);
            return;
        }

        IsEquipped = true;
        returnArmed = false;

        psalter.SetEquipped(true);
    }

    private void Unequip() {
        if (!IsEquipped) { return; }

        // Disable inputs, animations, and active effects
        psalter.SetEquipped(false);

        // Release the XR Grab Interactable
        if (leftGrabInteractor.isPerformingManualInteraction) { leftGrabInteractor.EndManualInteraction(); }

        SnapToSlot(waistSlot);

        IsEquipped = false;
        returnArmed = false;

        // Require the hand to leave before another poke
        waitingForHandExit = true;
        pokeTarget.SetActive(false);
    }

    ////////////// Public endpoints
    public void RequestEquip() {
        if (IsEquipped || waitingForHandExit) { return; }

        equipRequested = true;
    }

    ////////////// MonoBehaviour specifics

    void Start() {
        IsEquipped = false;

        psalter.SetEquipped(false);
        SnapToSlot(waistSlot);

        leftGrabInteractor.attachTransform = handSlot;

        pokeTarget.SetActive(true);
    }

    void LateUpdate() {
        // Process outside the original XR selection callback
        if (equipRequested) {
            equipRequested = false;
            Equip();
            return;
        }

        float distance = GetHandDistance();

        if (IsEquipped) {
            if (!grabInteractable.interactorsSelecting.Contains(leftGrabInteractor)) {
                Unequip();
                return;
            }
            if (distance >= armRadius) {
                returnArmed = true;
            }
            if (returnArmed && distance <= returnRadius) {
                Unequip();
            }
        } else if (waitingForHandExit) {
            if (distance >= armRadius) {
                waitingForHandExit = false;
                pokeTarget.SetActive(true);
            }
        }
    }
    
    // Prevents this error: "An Interactor received a Select Exit event for an Interactable that it was not selecting."
    void OnApplicationQuit() {
        enabled = false;
    }
}
