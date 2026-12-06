using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// Rest-frame Skybox: the sky turns with the XR Origin, so the blood moon stays fixed to the real
    /// room during snap turns and dashes. Needs a skybox material with a Rotation property
    /// (Skybox/Panoramic, Skybox/Cubemap or Skybox/6 Sided; not Skybox/Procedural).
    /// Works on a copy, so the material asset on disk is never changed.
    /// </summary>
    public class RestFrameSkybox : MonoBehaviour
    {
        [Tooltip("The XR Origin. Defaults to this object.")]
        public Transform origin;
        public float extraRotation = 0f;
        [Tooltip("Flip if the moon drifts the wrong way when you snap turn.")]
        public bool invert;

        Material sky;
        float startYaw;

        void Start()
        {
            if (origin == null) origin = transform;
            if (RenderSettings.skybox == null || !RenderSettings.skybox.HasProperty("_Rotation"))
            {
                Debug.LogWarning("RestFrameSkybox: the skybox material has no Rotation. Use Skybox/Panoramic or Skybox/Cubemap.");
                enabled = false;
                return;
            }
            sky = new Material(RenderSettings.skybox);
            RenderSettings.skybox = sky;
            startYaw = origin.eulerAngles.y;
        }

        void LateUpdate()
        {
            float yaw = Mathf.DeltaAngle(startYaw, origin.eulerAngles.y);
            if (invert) yaw = -yaw;
            sky.SetFloat("_Rotation", Mathf.Repeat(extraRotation + yaw, 360f));
        }
    }
}
