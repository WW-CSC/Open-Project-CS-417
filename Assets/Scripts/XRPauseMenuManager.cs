using UnityEngine;
using UnityEngine.InputSystem;

public class XRPauseMenuManager : MonoBehaviour
{
    [Header("XR Input & UI")]
    public InputActionReference menuButtonAction; // Bind to XRI LeftHand/Menu
    public Transform headCamera;
    public GameObject worldSpacePausePanel;       // Needs TrackedDeviceGraphicRaycaster
    public GameObject continueButton;
    public float spawnDistance = 1.5f;

    private bool isOpen;

    private void OnEnable()
    {
        if (menuButtonAction != null)
        {
            menuButtonAction.action.Enable();
            menuButtonAction.action.performed += ToggleMenu;
        }
    }

    private void OnDisable()
    {
        if (menuButtonAction != null)
            menuButtonAction.action.performed -= ToggleMenu;
    }

    private void Start()
    {
        if (worldSpacePausePanel != null)
            worldSpacePausePanel.SetActive(false);

        if (continueButton != null && XRSaveSystem.Instance != null)
            continueButton.SetActive(XRSaveSystem.Instance.HasSaveFile());
    }

    private void ToggleMenu(InputAction.CallbackContext ctx)
    {
        isOpen = !isOpen;
        if (worldSpacePausePanel == null) return;

        if (isOpen && headCamera != null)
        {
            Vector3 flatForward = Vector3.ProjectOnPlane(headCamera.forward, Vector3.up).normalized;
            worldSpacePausePanel.transform.position = headCamera.position + flatForward * spawnDistance;
            worldSpacePausePanel.transform.rotation = Quaternion.LookRotation(flatForward);
        }

        worldSpacePausePanel.SetActive(isOpen);
    }

    // Hook to Quit Button on World Space Canvas
    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}