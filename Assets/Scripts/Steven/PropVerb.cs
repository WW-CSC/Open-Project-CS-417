using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Venatio
{
    /// <summary>
    /// Prop Verb Content. A button that does something only while this prop is held.
    ///  - Trigger: the controller trigger (XRI "activate"), e.g. fire the pistol, uncork the flask.
    ///  - Button: any Input System binding, e.g. A/X to half-cock.
    /// </summary>
    public class PropVerb : MonoBehaviour
    {
        public enum Source { Trigger, Button }

        public string verbName = "Use";
        public Source source = Source.Trigger;
        [Tooltip("Defaults to the XRGrabInteractable on this object or a parent.")]
        public XRGrabInteractable prop;
        public InputAction button = new InputAction("Button", InputActionType.Button, "<XRController>/{PrimaryButton}");

        public Feedback fx;
        public UnityEvent onUse = new UnityEvent();
        public UnityEvent onRelease = new UnityEvent();

        public event Action Used;
        public event Action Released;

        public bool IsDown { get; private set; }

        void Awake()
        {
            if (prop == null) prop = GetComponentInParent<XRGrabInteractable>();
        }

        void OnEnable()
        {
            if (source == Source.Trigger && prop != null)
            {
                prop.activated.AddListener(OnActivated);
                prop.deactivated.AddListener(OnDeactivated);
            }
            if (source == Source.Button) button.Enable();
        }

        void OnDisable()
        {
            if (prop != null)
            {
                prop.activated.RemoveListener(OnActivated);
                prop.deactivated.RemoveListener(OnDeactivated);
            }
            button.Disable();
        }

        void OnActivated(ActivateEventArgs args) { Use(); }

        void OnDeactivated(DeactivateEventArgs args) { Release(); }

        void Update()
        {
            if (source != Source.Button || prop == null) return;
            if (!prop.isSelected) { if (IsDown) Release(); return; }
            if (button.WasPressedThisFrame()) Use();
            else if (IsDown && button.WasReleasedThisFrame()) Release();
        }

        public void Use()
        {
            IsDown = true;
            Feedback.PlayIf(fx);
            Used?.Invoke();
            onUse.Invoke();
        }

        void Release()
        {
            IsDown = false;
            Released?.Invoke();
            onRelease.Invoke();
        }
    }
}
