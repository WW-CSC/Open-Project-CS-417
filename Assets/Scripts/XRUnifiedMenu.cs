using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class XRUnifiedMenu : MonoBehaviour
{
    public static XRUnifiedMenu Instance { get; private set; }
    public static bool IsGamePaused { get; private set; }

    [Header("XR References")]
    public InputActionReference menuButtonAction; // Bind to XRI LeftHand/Menu
    public XROrigin xrOrigin;
    public Transform headCamera;
    public Behaviour locomotionSystem;            // Drag LocomotionSystem here
    public GameObject menuPanel;                  // World Space Canvas root
    public float spawnDistance = 1.5f;

    [Header("Scoreboard Labels (Progress Scoreboard - 1 pt)")]
    public TMP_Text villageStatusText;
    public TMP_Text fieldsStatusText;
    public TMP_Text graveyardStatusText;
    public TMP_Text churchStatusText;

    [Header("Action Buttons")]
    public Button resumeButton;
    public Button respawnButton;                  // Restart Option - 1 pt
    public Button loadSaveButton;                 // Inter-session Saves - 3 pts
    public Button quitButton;                     // Quit Option - 1 pt

    [Header("Death State Banner")]
    public GameObject mortuusEsBanner;            // Shown only when opened via player death
    public Transform currentShrineSpawn;

    private bool isDead;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnEnable()
    {
        if (menuButtonAction != null)
        {
            menuButtonAction.action.Enable();
            menuButtonAction.action.performed += OnMenuButtonPressed;
        }
    }

    private void OnDisable()
    {
        if (menuButtonAction != null)
            menuButtonAction.action.performed -= OnMenuButtonPressed;
    }

    private void Start()
    {
        IsGamePaused = false;
        isDead = false;

        if (menuPanel != null) menuPanel.SetActive(false);
        if (mortuusEsBanner != null) mortuusEsBanner.SetActive(false);

        if (resumeButton != null) resumeButton.onClick.AddListener(CloseMenu);
        if (respawnButton != null) respawnButton.onClick.AddListener(RespawnAtLastShrine);
        if (loadSaveButton != null) loadSaveButton.onClick.AddListener(LoadSavedRun);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
    }

    private void OnMenuButtonPressed(InputAction.CallbackContext ctx)
    {
        if (isDead) return; // Prevent closing the menu while dead until they Respawn or Load
        if (IsGamePaused) CloseMenu();
        else OpenMenu(deathMode: false);
    }

    public void OpenMenu(bool deathMode = false)
    {
        isDead = deathMode;
        IsGamePaused = true;

        if (locomotionSystem != null)
            locomotionSystem.enabled = false;

        RefreshUI();

        if (mortuusEsBanner != null)
            mortuusEsBanner.SetActive(deathMode);

        // Hide "Resume" when dead so player must click "Respawn at Shrine" or "Load Save"
        if (resumeButton != null)
            resumeButton.gameObject.SetActive(!deathMode);

        if (menuPanel != null && headCamera != null)
        {
            Vector3 flatForward = Vector3.ProjectOnPlane(headCamera.forward, Vector3.up).normalized;
            menuPanel.transform.position = headCamera.position + flatForward * spawnDistance;
            menuPanel.transform.rotation = Quaternion.LookRotation(flatForward);
            menuPanel.SetActive(true);
        }
    }

    public void CloseMenu()
    {
        isDead = false;
        IsGamePaused = false;

        if (menuPanel != null)
            menuPanel.SetActive(false);

        if (locomotionSystem != null)
            locomotionSystem.enabled = true;
    }

    public void RefreshUI()
    {
        if (XRSaveSystem.Instance != null)
        {
            var data = XRSaveSystem.Instance.CurrentData;
            SetLine(villageStatusText, "The Village", data.villageCleared);
            SetLine(fieldsStatusText, "The Fields", data.fieldsCleared);
            SetLine(graveyardStatusText, "The Graveyard", data.graveyardCleared);
            SetLine(churchStatusText, "Parish Church", data.churchCleared);

            if (loadSaveButton != null)
                loadSaveButton.interactable = XRSaveSystem.Instance.HasSaveFile();
        }
    }

    private void SetLine(TMP_Text label, string zoneName, bool cleared)
    {
        if (label == null) return;
        label.text = cleared ? $"[X] {zoneName} — RECONCILED" : $"[ ] {zoneName}";
        label.color = cleared ? new Color(0.85f, 0.7f, 0.2f) : Color.white;
    }

    public void SetCheckpoint(Transform shrinePoint)
    {
        currentShrineSpawn = shrinePoint;
    }

    // Call this when player Health <= 0
    public void TriggerPlayerDeath()
    {
        OpenMenu(deathMode: true);
    }

    public void RespawnAtLastShrine()
    {
        if (xrOrigin != null && currentShrineSpawn != null)
        {
            xrOrigin.MoveCameraToWorldLocation(
                currentShrineSpawn.position + Vector3.up * xrOrigin.CameraInOriginSpaceHeight
            );
            xrOrigin.MatchOriginUpCameraForward(currentShrineSpawn.up, currentShrineSpawn.forward);
        }

        // TODO: Call your player script's RestoreFullHealth() method here
        CloseMenu();
    }

    public void LoadSavedRun()
    {
        CloseMenu();
        if (XRSaveSystem.Instance != null)
            XRSaveSystem.Instance.LoadSavedGame();
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}