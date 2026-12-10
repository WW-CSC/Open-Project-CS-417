using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Venatio
{
    /// <summary>
    /// The left controller's menu button (or M on the keyboard) shows the pause menu, placed in the
    /// world 1.4 m in front of the player just below eye level, never stuck to the face.
    /// It hides the Canvas rather than switching the object off, so the settings keep applying.
    /// </summary>
    public class MenuToggle : MonoBehaviour
    {
        public Canvas menu;
        public float distance = 1.4f;
        public float below = 0.15f;
        public InputAction button = new InputAction("Menu", InputActionType.Button, "<XRController>{LeftHand}/{MenuButton}");

        BaseRaycaster raycaster;

        void Awake()
        {
            button.AddBinding("<Keyboard>/m");
            if (menu != null) raycaster = menu.GetComponent<BaseRaycaster>();
            Show(false);
        }

        void OnEnable() { button.Enable(); }
        void OnDisable() { button.Disable(); }

        void Show(bool on)
        {
            if (menu == null) return;
            menu.enabled = on;
            if (raycaster != null) raycaster.enabled = on;
        }

        void Update()
        {
            if (menu == null || !button.WasPressedThisFrame()) return;
            bool show = !menu.enabled;
            if (show)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                    if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                    menu.transform.position = cam.transform.position + fwd * distance + Vector3.down * below;
                    menu.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
                }
            }
            Show(show);
        }
    }
}
