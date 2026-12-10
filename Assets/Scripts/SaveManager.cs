using System.IO;
using UnityEngine;
using UnityEngine.Events;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    [Header("Save File Settings")]
    [SerializeField] private string saveFileName = "gamesave.json";

    public SaveData CurrentData { get; private set; } = new SaveData();

    [Header("Optional Events")]
    public UnityEvent onGameSaved;
    public UnityEvent onGameLoaded;

    private string SaveFilePath => Path.Combine(Application.persistentDataPath, saveFileName);
    public bool HasSaveFile => File.Exists(SaveFilePath);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // --- Core Save / Load / Reset ---

    public void SaveAtChapel(string chapelId, string sceneName)
    {
        CurrentData.lastChapelId = chapelId;
        CurrentData.lastSceneName = sceneName;

        string json = JsonUtility.ToJson(CurrentData, true);
        File.WriteAllText(SaveFilePath, json);

        onGameSaved?.Invoke();
        Debug.Log($"[SaveManager] Saved at chapel '{chapelId}' -> {SaveFilePath}");
    }

    public bool LoadGame()
    {
        if (!HasSaveFile)
        {
            Debug.LogWarning("[SaveManager] No save file found.");
            return false;
        }

        string json = File.ReadAllText(SaveFilePath);
        CurrentData = JsonUtility.FromJson<SaveData>(json);

        onGameLoaded?.Invoke();
        Debug.Log($"[SaveManager] Loaded save (Chapel: {CurrentData.lastChapelId}, Resources: {CurrentData.resources})");
        return true;
    }

    public void StartNewGame()
    {
        CurrentData = new SaveData();
    }

    public void DeleteSave()
    {
        if (HasSaveFile)
        {
            File.Delete(SaveFilePath);
            Debug.Log("[SaveManager] Save file deleted.");
        }
        CurrentData = new SaveData();
    }

    // --- Gameplay Progress Helpers ---

    public void AddResources(int amount)
    {
        CurrentData.resources = Mathf.Max(0, CurrentData.resources + amount);
    }

    public void MarkZoneCleared(string zoneId)
    {
        if (!string.IsNullOrEmpty(zoneId) && !CurrentData.clearedZones.Contains(zoneId))
            CurrentData.clearedZones.Add(zoneId);
    }

    public bool IsZoneCleared(string zoneId) => CurrentData.clearedZones.Contains(zoneId);

    public void CollectPage(string pageId)
    {
        if (!string.IsNullOrEmpty(pageId) && !CurrentData.collectedPages.Contains(pageId))
            CurrentData.collectedPages.Add(pageId);
    }

    public bool IsPageCollected(string pageId) => CurrentData.collectedPages.Contains(pageId);
}
