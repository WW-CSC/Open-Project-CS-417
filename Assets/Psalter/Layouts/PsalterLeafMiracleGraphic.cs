using UnityEngine;
using UnityEngine.UI;
public class PsalterLeafMiracleGraphic : BasePsalterLeafContent {
    [SerializeField] private Image graphicField;

    public Sprite GetGraphic() { return graphicField.sprite; }
    public void SetGraphic(Sprite s) {
        graphicField.sprite = s;
        graphicField.preserveAspect = true;
        graphicField.enabled = s != null;
        LayoutElement layout = graphicField.GetComponent<LayoutElement>();
        if (!layout) { layout = graphicField.gameObject.AddComponent<LayoutElement>(); }
        layout.minHeight = 0f;
        layout.preferredHeight = 0f;
        layout.flexibleHeight = 1f;
    }
}