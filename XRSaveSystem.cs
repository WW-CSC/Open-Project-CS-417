using System.IO;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable]
public class XRGameSaveData
{
    public string sceneName;
    public float posX, posY, posZ;
    public int spareChargers;
    public int holyWater;
    public bool hasIronKey;
    public bool villageCleared;
    public bool fieldsCleared;
    public bool graveyardCleared;
    public bool churchCleared;
}

public class XRSaveSystem : MonoBehaviour
{
    public static XRSaveSystem Instance { get; private set; }
    public XRGameSaveData CurrentData = new XRGameSaveData();

    private string SavePath => Path.Combine(Application.persistentDataPath, "horde_sanctuary_xr_save.json");

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // Call when praying at a Shrine or Chapel (e.g., via XR Simple Interactable OnSelectEntered)
    public void SaveAtCheckpoint(XROrigin xrOrigin, int chargers, int water, bool ironKey)
    {
        Vector3 headWorldPos = xrOrigin.Camera.transform.position;
        CurrentData.sceneName = SceneManager.GetActiveScene().name;
        CurrentData.posX = headWorldPos.x;
        CurrentData.posY = xrOrigin.transform.position.y;
        CurrentData.posZ = headWorldPos.z;
        CurrentData.spareChargers = chargers;
        CurrentData.holyWater = water;
        CurrentData.hasIronKey = ironKey;

        File.WriteAllText(SavePath, JsonUtility.ToJson(CurrentData, true));
        Debug.Log("XR Save written to: " + SavePath);
    }

    // Hook to "Continue / Load Save" button on your World Space Main Menu or Pause Menu
    public void LoadSavedGame()
    {
        if (!HasSaveFile()) return;

        CurrentData = JsonUtility.FromJson<XRGameSaveData>(File.ReadAllText(SavePath));
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.LoadScene(CurrentData.sceneName);
    }

    public bool HasSaveFile() => File.Exists(SavePath);

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        XROrigin xrOrigin = FindFirstObjectByType<XROrigin>();
        if (xrOrigin != null)
        {
            Vector3 targetPos = new Vector3(
                CurrentData.posX,
                CurrentData.posY + xrOrigin.CameraInOriginSpaceHeight,
                CurrentData.posZ
            );
            xrOrigin.MoveCameraToWorldLocation(targetPos);
        }

        if (XRZoneProgressUI.Instance != null)
            XRZoneProgressUI.Instance.RefreshUI();
    }
}
