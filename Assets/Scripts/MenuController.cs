using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
    [Header("Main Menu Settings")]
    [SerializeField] private string defaultGameplayScene = "MainLevel";
    [SerializeField] private Button continueButton;

    [Header("Pause Menu Settings")]
    [SerializeField] private GameObject pauseMenuPanel;

    private bool isPaused = false;

    private void Start()
    {
        // Disable the "Continue / Load" button on the Main Menu if no save exists yet
        if (continueButton != null && SaveManager.Instance != null)
        {
            continueButton.interactable = SaveManager.Instance.HasSaveFile;
        }

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);
    }

    // --- Main Menu Buttons ---

    public void OnNewGameClicked()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.StartNewGame();

        SceneManager.LoadScene(defaultGameplayScene);
    }

    public void OnContinueClicked()
    {
        if (SaveManager.Instance != null && SaveManager.Instance.LoadGame())
        {
            string sceneToLoad = string.IsNullOrEmpty(SaveManager.Instance.CurrentData.lastSceneName)
                ? defaultGameplayScene
                : SaveManager.Instance.CurrentData.lastSceneName;

            SceneManager.LoadScene(sceneToLoad);
        }
    }

    // --- Pause Menu & Quit Option ---

    public void TogglePauseMenu()
    {
        isPaused = !isPaused;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(isPaused);

        Time.timeScale = isPaused ? 0f : 1f;
    }

    public void OnQuitToMainMenuClicked(string mainMenuSceneName = "MainMenu")
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void OnQuitGameClicked()
    {
        Time.timeScale = 1f;
        Debug.Log("[MenuController] Quitting application...");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
