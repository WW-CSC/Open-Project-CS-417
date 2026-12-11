using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Venatio
{
    /// <summary>
    /// Makes Justin's Psalter a thing the Father carries: it hangs at the left hip (HolsterPin),
    /// opens when it is held up in front of the face, closes when lowered or let go,
    /// and turns pages with the trigger of the hand holding it (Y = back a page).
    ///
    /// Justin's own open/close/page buttons are replaced by keyboard keys (O, C, period, comma)
    /// so they cannot clash with the pistol's A, B and X. The pages below are added at start.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PsalterBridge : MonoBehaviour
    {
        [Serializable]
        public class Page
        {
            public string title;
            public string subtitle;
            [TextArea(3, 8)] public string mainText;
            public string footerText;
        }

        public Psalter psalter;
        public XRGrabInteractable grab;

        [Header("Opening")]
        public bool openWhenRaised = true;
        [Tooltip("Book closer than this to the eyes while held = open.")]
        public float raiseDistance = 0.55f;
        public float openTime = 0.4f;
        public float pageTime = 0.35f;
        public Feedback fxOpen;
        public Feedback fxPage;
        public UnityEvent onOpened = new UnityEvent();

        [Header("Buttons (only while held)")]
        public InputAction nextPage = new InputAction("Psalter Next", InputActionType.Button);
        public InputAction previousPage = new InputAction("Psalter Previous", InputActionType.Button);
        [Tooltip("Replace Justin's open/close/page bindings with keyboard keys.")]
        public bool overrideJustinBindings = true;

        [Header("Contents")]
        public string coverTitle = "Psalterium";
        public string coverSubtitle = "Officium Prunae";
        public List<Page> pages = new List<Page>
        {
            new Page { title = "Psalmus XC", subtitle = "Qui habitat",
                mainText = "Scuto circumdabit te veritas eius:\nnon timebis a timore nocturno,\na sagitta volante in die.",
                footerText = "His truth shall compass thee with a shield. Load at the Virgin first." },
            new Page { title = "De pulvere et glande", subtitle = "Of powder and ball",
                mainText = "The wood to the butt, the brass to the muzzle.\nOpen the lid. Seat the spout. Tip it.\nTurn the cap. Seat the tube.\nRaise the muzzle, stroke the guard, fire.",
                footerText = "Bless the shot with the salt, not the salt with the shot." },
            new Page { title = "De aqua benedicta", subtitle = "Of holy water",
                mainText = "Salt into the well. Turn the windlass.\nDip the brass in the bucket.\nThe water does not stir for a charger already blessed.",
                footerText = "I did it the other way once. And now I am ink." },
        };

        public bool IsHeld => grab != null && grab.isSelected;
        public bool IsOpen => psalter != null && psalter.isOpen;

        Transform head;
        float busyUntil;
        bool Busy => Time.time < busyUntil;
        InputActionAsset keyboardAsset;

        void Reset()
        {
            nextPage = new InputAction("Psalter Next", InputActionType.Button);
            nextPage.AddBinding("<XRController>{LeftHand}/{TriggerButton}");
            nextPage.AddBinding("<XRController>{RightHand}/{TriggerButton}");
            previousPage = new InputAction("Psalter Previous", InputActionType.Button);
            previousPage.AddBinding("<XRController>{LeftHand}/{SecondaryButton}");
        }

        void Awake()
        {
            if (psalter == null) psalter = GetComponentInChildren<Psalter>(true);
            if (grab == null) grab = GetComponent<XRGrabInteractable>();
            if (nextPage.bindings.Count == 0)
            {
                nextPage.AddBinding("<XRController>{LeftHand}/{TriggerButton}");
                nextPage.AddBinding("<XRController>{RightHand}/{TriggerButton}");
            }
            if (previousPage.bindings.Count == 0) previousPage.AddBinding("<XRController>{LeftHand}/{SecondaryButton}");
            if (psalter != null) PatchJustinActions();
        }

        void PatchJustinActions()
        {
            bool missing = psalter.openAction == null || psalter.closeAction == null ||
                           psalter.nextPageAction == null || psalter.previousPageAction == null;
            if (!missing && !overrideJustinBindings) return;

            keyboardAsset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = keyboardAsset.AddActionMap("Psalter Keyboard");
            var open = map.AddAction("Open", InputActionType.Button, "<Keyboard>/o");
            var close = map.AddAction("Close", InputActionType.Button, "<Keyboard>/c");
            var next = map.AddAction("Next", InputActionType.Button, "<Keyboard>/period");
            var prev = map.AddAction("Previous", InputActionType.Button, "<Keyboard>/comma");
            psalter.openAction = InputActionReference.Create(open);
            psalter.closeAction = InputActionReference.Create(close);
            psalter.nextPageAction = InputActionReference.Create(next);
            psalter.previousPageAction = InputActionReference.Create(prev);
        }

        void Start()
        {
            if (psalter == null) { Debug.LogWarning("PsalterBridge: no Psalter found in children.", this); enabled = false; return; }
            psalter.SetFrontCover(coverTitle, coverSubtitle);
            // try
            // {
            //     psalter.SetFrontCover(coverTitle, coverSubtitle);
            //     // foreach (var p in pages)
            //     // {
            //     //     var front = new LeafInfoContent { title = p.title, subtitle = p.subtitle, mainText = p.mainText, footerText = p.footerText };
            //     //     var back = new LeafInfoContent { title = "", subtitle = "", mainText = "", footerText = "" };
            //     //     psalter.CreateLeaf(front, back);
            //     // }
            // }
            // catch (Exception e)
            // {
            //     Debug.LogWarning("PsalterBridge: could not add pages: " + e.Message, this);
            // }
        }

        void OnEnable()
        {
            nextPage.Enable();
            previousPage.Enable();
            nextPage.performed += OnNext;
            previousPage.performed += OnPrevious;
        }

        void OnDisable()
        {
            nextPage.performed -= OnNext;
            previousPage.performed -= OnPrevious;
            nextPage.Disable();
            previousPage.Disable();
        }

        void Update()
        {
            if (psalter == null || Busy) return;
            if (head == null && Camera.main != null) head = Camera.main.transform;

            bool wantOpen = IsHeld && (!openWhenRaised ||
                            (head != null && Vector3.Distance(transform.position, head.position) < raiseDistance));

            if (wantOpen && !psalter.isOpen) Open();
            else if (!IsHeld && psalter.isOpen) Close();
        }

        public void Open()
        {
            busyUntil = Time.time + openTime + 0.3f;
            Feedback.PlayIf(fxOpen);
            psalter.Open(openTime, () =>
            {
                busyUntil = 0f;
                onOpened.Invoke();
            });
        }

        public void Close()
        {
            busyUntil = Time.time + openTime + 0.3f;
            psalter.Close(openTime, () => { busyUntil = 0f; });
        }

        void OnNext(InputAction.CallbackContext c)
        {
            if (!IsHeld || !IsOpen) return;
            Feedback.PlayIf(fxPage);
            psalter.NextPage(pageTime, () => { });
        }

        void OnPrevious(InputAction.CallbackContext c)
        {
            if (!IsHeld || !IsOpen) return;
            Feedback.PlayIf(fxPage);
            psalter.PreviousPage(pageTime, () => { });
        }
    }
}
