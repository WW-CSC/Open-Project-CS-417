using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Venatio
{
    /// <summary>
    /// Tilt Verb Content. Fires once when an object is tilted, turned or slid far enough, and
    /// re-arms when it comes back.
    ///  - WorldTilt: an axis of this object points within triggerValue degrees of worldDirection
    ///    (pouring a bottle: mouth axis toward the ground; raising the muzzle: barrel toward the sky).
    ///  - JointAngle: this object has turned triggerValue degrees from where it started, relative
    ///    to its parent (lever, frizzen, magazine cap, windlass crank).
    ///  - Slide: this object has slid triggerValue metres from where it started (butt-plate lid).
    /// </summary>
    public class TiltVerb : MonoBehaviour
    {
        public enum Mode { WorldTilt, JointAngle, Slide }

        public string verbName = "Tilt";
        public Mode mode = Mode.WorldTilt;
        [Tooltip("WorldTilt: the axis that points (e.g. 0,1,0 for a bottle's mouth). JointAngle: the hinge axis. Slide: the slide direction.")]
        public Vector3 localAxis = Vector3.up;
        [Tooltip("WorldTilt only.")]
        public Vector3 worldDirection = Vector3.down;
        [Tooltip("WorldTilt: fires when the angle drops to this. JointAngle: degrees turned. Slide: metres slid.")]
        public float triggerValue = 70f;
        [Tooltip("Re-arms past this value.")]
        public float resetValue = 100f;

        [Tooltip("JointAngle and Slide: what the part turns or slides against. Defaults to its parent at start, so the part may be unparented at runtime.")]
        public Transform reference;

        [Tooltip("Optional: only fires while this is held.")]
        public XRGrabInteractable requireHeld;

        public Feedback fx;
        public Feedback fxReset;
        public UnityEvent onTilt = new UnityEvent();
        public UnityEvent onReset = new UnityEvent();

        public event Action Tilted;
        public event Action Untilted;

        public bool IsTilted { get; private set; }
        public float Current { get; private set; }

        Quaternion startRot;
        Vector3 startPos;

        void Awake()
        {
            if (reference == null) reference = transform.parent;
            startRot = RelRot();
            startPos = RelPos();
        }

        Quaternion RelRot()
        {
            return reference != null ? Quaternion.Inverse(reference.rotation) * transform.rotation : transform.rotation;
        }

        Vector3 RelPos()
        {
            return reference != null ? reference.InverseTransformPoint(transform.position) : transform.position;
        }

        void Update()
        {
            Current = Measure();
            bool over = mode == Mode.WorldTilt ? Current <= triggerValue : Current >= triggerValue;
            bool back = mode == Mode.WorldTilt ? Current >= resetValue : Current <= resetValue;

            if (!IsTilted && over)
            {
                if (requireHeld != null && !requireHeld.isSelected) return;
                IsTilted = true;
                Feedback.PlayIf(fx);
                Tilted?.Invoke();
                onTilt.Invoke();
            }
            else if (IsTilted && back)
            {
                IsTilted = false;
                Feedback.PlayIf(fxReset);
                Untilted?.Invoke();
                onReset.Invoke();
            }
        }

        float Measure()
        {
            switch (mode)
            {
                case Mode.WorldTilt:
                    return Vector3.Angle(transform.TransformDirection(localAxis), worldDirection);
                case Mode.JointAngle:
                {
                    Quaternion d = Quaternion.Inverse(startRot) * RelRot();
                    d.ToAngleAxis(out float a, out Vector3 _);
                    if (a > 180f) a = 360f - a;
                    return Mathf.Abs(a);
                }
                default:
                    return Mathf.Abs(Vector3.Dot(RelPos() - startPos, localAxis.normalized));
            }
        }

        /// <summary>Tolerance slider: the lever stroke angle.</summary>
        public void SetTrigger(float value)
        {
            float gap = resetValue - triggerValue;
            triggerValue = value;
            resetValue = value + gap;
        }
    }
}
