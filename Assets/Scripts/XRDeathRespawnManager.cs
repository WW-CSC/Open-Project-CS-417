using Unity.XR.CoreUtils;
using UnityEngine;

public class XRDeathRespawnManager : MonoBehaviour
{
    public static XRDeathRespawnManager Instance { get; private set; }

    [Header("XR References")]
    public XROrigin xrOrigin;
    public Transform headCamera;
    public GameObject worldSpaceDeathPanel; // Needs TrackedDeviceGraphicRaycaster component!
    public Transform currentShrineSpawn;

    [Header("Optional: Disable Locomotion on Death")]
    public Behaviour locomotionSystem; // Drag your LocomotionSystem or Move/Turn providers here

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (worldSpaceDeathPanel != null)
            worldSpaceDeathPanel.SetActive(false);
    }

    public void SetCheckpoint(Transform shrinePoint)
    {
        currentShrineSpawn = shrinePoint;
    }

    public void TriggerPlayerDeath()
    {
        if (locomotionSystem != null)
            locomotionSystem.enabled = false;

        if (worldSpaceDeathPanel != null && headCamera != null)
        {
            // Place the death board 1.5m in front of the player's headset at eye level
            Vector3 flatForward = Vector3.ProjectOnPlane(headCamera.forward, Vector3.up).normalized;
            worldSpaceDeathPanel.transform.position = headCamera.position + flatForward * 1.5f;
            worldSpaceDeathPanel.transform.rotation = Quaternion.LookRotation(flatForward);
            worldSpaceDeathPanel.SetActive(true);
        }
    }

    // Hook to the World Space UI Button (clicked via XR Ray Interactor)
    public void RespawnAtLastShrine()
    {
        if (worldSpaceDeathPanel != null)
            worldSpaceDeathPanel.SetActive(false);

        if (xrOrigin != null && currentShrineSpawn != null)
        {
            // Moves the XR Origin so the player's head lands on currentShrineSpawn
            xrOrigin.MoveCameraToWorldLocation(currentShrineSpawn.position + Vector3.up * xrOrigin.CameraInOriginSpaceHeight);
            xrOrigin.MatchOriginUpCameraForward(currentShrineSpawn.up, currentShrineSpawn.forward);
        }

        if (locomotionSystem != null)
            locomotionSystem.enabled = true;

        // TODO: Call your player's RestoreFullHealth() method here
    }
}