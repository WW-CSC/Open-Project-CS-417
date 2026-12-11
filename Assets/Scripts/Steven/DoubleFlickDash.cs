using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

namespace Venatio
{
    /// <summary>
    /// Constant Velocity Motion Scheme: flick the left stick twice to one side and the player dashes
    /// 2.5 m that way at a constant speed. The comfort vignette narrows during the dash.
    /// The time allowed between flicks is the "Dash timing" tolerance slider.
    /// </summary>
    public class DoubleFlickDash : MonoBehaviour, ITunnelingVignetteProvider
    {
        public XROrigin origin;
        public TunnelingVignetteController vignette;
        public InputAction stick = new InputAction("Dash Stick", InputActionType.Value, "<XRController>{LeftHand}/{Primary2DAxis}");
        public float distance = 2.5f;
        public float speed = 9f;
        public float flickThreshold = 0.8f;
        public float releaseThreshold = 0.3f;
        public Feedback fxDash;

        // null = use the controller's default parameters, which the Vignette slider sets.
        public VignetteParameters vignetteParameters => null;

        public bool Dashing { get; private set; }

        bool armed = true;
        int lastSign;
        float lastFlick = -10f;

        void Awake()
        {
            if (origin == null) origin = FindAnyObjectByType<XROrigin>();
            if (vignette == null) vignette = FindAnyObjectByType<TunnelingVignetteController>();
        }

        void OnEnable() { stick.Enable(); }
        void OnDisable() { stick.Disable(); }

        void Update()
        {
            if (Dashing || origin == null) return;
            float x = stick.ReadValue<Vector2>().x;

            if (armed && Mathf.Abs(x) > flickThreshold)
            {
                armed = false;
                int s = x > 0f ? 1 : -1;
                if (s == lastSign && Time.time - lastFlick <= HuntSettings.DashWindow)
                {
                    lastSign = 0;
                    StartCoroutine(Dash(s));
                }
                else
                {
                    lastSign = s;
                    lastFlick = Time.time;
                }
            }
            else if (!armed && Mathf.Abs(x) < releaseThreshold)
            {
                armed = true;
            }
        }

        IEnumerator Dash(int sign)
        {
            Dashing = true;
            Transform cam = origin.Camera.transform;
            Vector3 dir = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized * sign;
            var cc = origin.GetComponent<CharacterController>();
            if (vignette != null) vignette.BeginTunnelingVignette(this);
            Feedback.PlayIf(fxDash);

            float moved = 0f;
            while (moved < distance)
            {
                float step = Mathf.Min(speed * Time.deltaTime, distance - moved);
                if (cc != null && cc.enabled) cc.Move(dir * step);
                else origin.transform.position += dir * step;
                moved += step;
                yield return null;
            }

            if (vignette != null) vignette.EndTunnelingVignette(this);
            Dashing = false;
        }
    }
}
