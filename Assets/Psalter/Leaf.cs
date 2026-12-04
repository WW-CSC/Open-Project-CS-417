using UnityEngine;
using TMPro;

public class Leaf : MonoBehaviour {
    private Canvas frontCanvas;
    private Canvas backCanvas;
    private bool initialized = false;
    private GameObject frontLayoutPrefab;
    private GameObject backLayoutPrefab;

    public LeafContentBase? frontContent {get; private set; }
    public LeafContentBase? backContent {get; private set; }
    public GameObject leafInfoLayoutPrefab;
    public GameObject leafGraphicLayoutPrefab;
    public GameObject firstLeafLayoutPrefab;

    private void Initialize() {
        if (initialized) { return; }
        initialized = false;

        for (int i = 0; i < transform.childCount; i++) {
            GameObject child = transform.GetChild(i).gameObject;
            if (child.name == "LeafContentRoot") {
                frontCanvas = child.transform.Find("FrontCanvas").GetComponent<Canvas>();
                backCanvas = child.transform.Find("BackCanvas").GetComponent<Canvas>();
                if (frontCanvas == null || backCanvas == null) {
                    Debug.LogError("Leaf: Missing front or back canvas", this);
                    return;
                }
                break;
            }
        }
        frontContent = null;
        backContent = null;
        initialized = true;
        
    }

    private void ApplyContent(Canvas canvas, LeafContentBase? content) {
        // Remove anything previously instantiated
        foreach (Transform child in canvas.transform) {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        switch (content) {
            case LeafInfoContent info: {
                GameObject inst = Instantiate(leafInfoLayoutPrefab, canvas.transform);
                if (canvas == frontCanvas) { frontLayoutPrefab = inst; } else {backLayoutPrefab = inst; }
                LeafInfoLayout r = inst.GetComponent<LeafInfoLayout>();
                r.SetContent(info);
                break;
            }

            case LeafGraphicContent graphic: {
                GameObject inst = Instantiate(leafGraphicLayoutPrefab, canvas.transform);
                if (canvas == frontCanvas) { frontLayoutPrefab = inst; } else {backLayoutPrefab = inst; }
                LeafGraphicLayout r = inst.GetComponent<LeafGraphicLayout>();
                r.SetContent(graphic);
                break;
            }
                
            case FirstLeafContent firstLeaf: {
                GameObject inst = Instantiate(firstLeafLayoutPrefab, canvas.transform);
                if (canvas == frontCanvas) { frontLayoutPrefab = inst; } else {backLayoutPrefab = inst; }
                FirstLeafLayout r = inst.GetComponent<FirstLeafLayout>();
                r.SetContent(firstLeaf);
                break;
            }

            case null: {
                break;
            }
                

            default: { throw new System.NotSupportedException($"Unsupported content: {content.GetType()}"); }
        }
    }

    private void SetPageNumber(LeafContentBase? content, GameObject layout_prefab, int page_num) {
        if (content == null) { return; }
        switch (content) {
            case LeafInfoContent info: {
                layout_prefab.GetComponent<LeafInfoLayout>().SetPageNumber(page_num);
                break;
            }

            case LeafGraphicContent graphic: {
                layout_prefab.GetComponent<LeafGraphicLayout>().SetPageNumber(page_num);
                break;
            }
                
            case FirstLeafContent firstLeaf: {
                layout_prefab.GetComponent<FirstLeafLayout>().SetPageNumber(page_num);
                break;
            }

            default: { throw new System.NotSupportedException($"Unsupported content: {content.GetType()}"); }
        }
    }

    public void SetFrontContent(LeafContentBase? content) { frontContent = content; ApplyContent(frontCanvas, content); }
    public void SetBackContent(LeafContentBase? content) { backContent = content; ApplyContent(backCanvas, content); }
    public void SetFrontPageNumber(int page_num) { SetPageNumber(frontContent, frontLayoutPrefab, page_num); }
    public void SetBackPageNumber(int page_num) { SetPageNumber(backContent, backLayoutPrefab, page_num); }
    
    void Awake() { Initialize(); }

    // Update is called once per frame
    void Update() {}
}
