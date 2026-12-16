using UnityEngine;
using TMPro;

public class PsalterFrontCoverContent : BasePsalterContent {
    [SerializeField] private TextMeshProUGUI titleField;
    [SerializeField] private TextMeshProUGUI subtitleField;
    
    public string GetTitle() { return titleField.text; }
    public string GetSubtitle() { return subtitleField.text; }
    public void SetTitle(string new_title) {
        titleField.SetText(new_title);
    }
    public void SetSubtitle(string new_subtitle) {
        subtitleField.SetText(new_subtitle);
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        
    }

    // Update is called once per frame
    void Update() {
        
    }
}