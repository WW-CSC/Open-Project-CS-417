using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class XRZoneProgressUI : MonoBehaviour
{
    public static XRZoneProgressUI Instance { get; private set; }

    [Header("XR Input & World Space Panel")]
    public InputActionReference toggleMapAction; // Bind to XRI LeftHand/Menu or Primary/Secondary Button
    public GameObject worldSpaceBoardPanel;
    public bool toggleOnButtonPress = true;      // False if permanently visible on wrist/letter

    [Header("Zone Labels")]
    public TMP_Text villageStatusText;
    public TMP_Text fieldsStatusText;
    public TMP_Text graveyardStatusText;
    public TMP_Text churchStatusText;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnEnable()
    {
        if (toggleMapAction != null)
        {
            toggleMapAction.action.Enable();
            toggleMapAction.action.performed += OnTogglePressed;
        }
    }

    private void OnDisable()
    {
        if (toggleMapAction != null)
            toggleMapAction.action.performed -= OnTogglePressed;
    }

    private void Start() => RefreshUI();

    private void OnTogglePressed(InputAction.CallbackContext ctx)
    {
        if (toggleOnButtonPress && worldSpaceBoardPanel != null)
            worldSpaceBoardPanel.SetActive(!worldSpaceBoardPanel.activeSelf);
    }

    public void RefreshUI()
    {
        if (XRSaveSystem.Instance == null) return;
        var data = XRSaveSystem.Instance.CurrentData;

        SetLine(villageStatusText, "The Village", data.villageCleared);
        SetLine(fieldsStatusText, "The Fields", data.fieldsCleared);
        SetLine(graveyardStatusText, "The Graveyard", data.graveyardCleared);
        SetLine(churchStatusText, "Parish Church", data.churchCleared);
    }

    private void SetLine(TMP_Text label, string zoneName, bool cleared)
    {
        if (label == null) return;
        label.text = cleared ? $"[X] {zoneName} — RECONCILED" : $"[ ] {zoneName}";
        label.color = cleared ? new Color(0.85f, 0.7f, 0.2f) : Color.white;
    }
}