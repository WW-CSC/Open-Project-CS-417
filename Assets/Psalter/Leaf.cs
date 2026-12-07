using UnityEngine;
using TMPro;

public class Leaf : MonoBehaviour {
    private Canvas frontCanvas;
    private Canvas backCanvas;
    private bool initialized = false;
    // These names match the references already serialized in LeafPrefab.
    [SerializeField] private GameObject leafInfoLayoutPrefab;
    [SerializeField] private GameObject leafGraphicLayoutPrefab;
    private GameObject? frontLayoutInstance = null;
    private GameObject? backLayoutInstance = null;

    public bool HasMiracleLayouts() {
        return leafInfoLayoutPrefab && leafInfoLayoutPrefab.GetComponent<PsalterLeafMiracleInfo>() &&
               leafGraphicLayoutPrefab && leafGraphicLayoutPrefab.GetComponent<PsalterLeafMiracleGraphic>();
    }

    private void Initialize() {
        if (initialized) { return; }
        initialized = false;

        for (int i = 0; i < transform.childCount; i++) {
            GameObject child = transform.GetChild(i).gameObject;
            if (child.name == "LeafContentRoot") {
                frontCanvas = child.transform.Find("FrontCanvas")?.GetComponent<Canvas>();
                backCanvas = child.transform.Find("BackCanvas")?.GetComponent<Canvas>();
                if (frontCanvas == null || backCanvas == null) {
                    Debug.LogError("Leaf: Missing front or back canvas", this);
                    return;
                }
                break;
            }
        }
        if (frontCanvas == null || backCanvas == null) {
            Debug.LogError("Leaf: Missing LeafContentRoot or its canvases", this);
            return;
        }
        initialized = true;
    }
    private BasePsalterLeafContent? GetContent(GameObject? p) {
        if (p) { return p.GetComponent<BasePsalterLeafContent>(); }
        return null;
    }
    public BasePsalterLeafContent? GetFrontContent() {
        return GetContent(frontLayoutInstance);
    }
    public BasePsalterLeafContent? GetBackContent() {
        return GetContent(backLayoutInstance);
    }
    // Instantiate a layout on one face, not on the leaf's transform.
    private T? SetContent<T>(GameObject prefab, Canvas canvas, ref GameObject? instance)
        where T : BasePsalterLeafContent {
        if (!initialized || !prefab || !prefab.GetComponent<T>()) {
            Debug.LogError("Leaf: Missing canvas or invalid layout prefab", this);
            return null;
        }
        if (instance) {
            instance.SetActive(false);
            Destroy(instance);
        }
        instance = Instantiate(prefab, canvas.transform, false);
        return instance.GetComponent<T>();
    }

    public PsalterLeafMiracleInfo? SetFrontMiracleInfo(BaseMiracleDefinition m) {
        Initialize();
        PsalterLeafMiracleInfo? info = SetContent<PsalterLeafMiracleInfo>(
            leafInfoLayoutPrefab, frontCanvas, ref frontLayoutInstance);
        if (info) { info.SetMiracle(m); }
        return info;
    }

    public PsalterLeafMiracleGraphic? SetBackMiracleGraphic(Sprite graphic) {
        Initialize();
        PsalterLeafMiracleGraphic? content = SetContent<PsalterLeafMiracleGraphic>(
            leafGraphicLayoutPrefab, backCanvas, ref backLayoutInstance);
        if (content) { content.SetGraphic(graphic); }
        return content;
    }

    void Awake() { Initialize(); }

    // Update is called once per frame
    void Update() {}
}
