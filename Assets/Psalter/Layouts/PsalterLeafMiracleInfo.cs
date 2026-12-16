#nullable enable annotations
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class PsalterLeafMiracleInfo : BasePsalterLeafContent {
    [SerializeField] private TextMeshProUGUI titleField;
    [SerializeField] private TextMeshProUGUI subtitleField;
    [SerializeField] private TextMeshProUGUI mainTextField;
    [SerializeField] private TextMeshProUGUI footerTextField;
    public BaseMiracleDefinition? Miracle { get; private set; }
    public PsalterLeafMiracleGraphic? PairedGraphic { get; private set; }

    public void SetPairedGraphic(PsalterLeafMiracleGraphic graphic) {
        PairedGraphic = graphic;
    }

    public void SetMiracle(BaseMiracleDefinition m) {
        Miracle = m;
        PairedGraphic = null;
        SetTitle($"{FormatPsalmNumber(m.psalmNumber)} <size=70%>v.{m.verseNumber}</size>");
        SetSubtitle(m.rubric);
        SetMainText(m.vulgate);
        // upgrade slot unused in the MVP; show the translation for now
        SetFooterText(m.translation);

        // Keep the text inside existing groups. The footer also contains the page number
        FitText(mainTextField, 22f, 36f);
        FitText(footerTextField, 12f, 22f);
    }

    private static void FitText(TextMeshProUGUI field, float min, float max) {
        LayoutElement layout = field.GetComponent<LayoutElement>();
        if (!layout) { layout = field.gameObject.AddComponent<LayoutElement>(); }
        layout.minHeight = 0f;
        layout.preferredHeight = 0f;
        layout.flexibleHeight = 1f;
        field.fontSizeMin = min;
        field.fontSizeMax = max;
        field.enableAutoSizing = true;
    }

    private static string FormatPsalmNumber(int number) {
        if (number < 1 || number > 150) { return number.ToString(); }
        int[] values = { 100, 90, 50, 40, 10, 9, 5, 4, 1 };
        string[] symbols = { "c", "xc", "l", "xl", "x", "ix", "v", "iv", "i" };
        string result = "";
        for (int i = 0; i < values.Length; i++) {
            while (number >= values[i]) {
                result += symbols[i];
                number -= values[i];
            }
        }
        // Match the scribal final j in the art reference (cxviij, lxvij)
        if (result.EndsWith("i")) { result = result.Substring(0, result.Length - 1) + "j"; }
        return result;
    }

    public string GetMainText() { return mainTextField.text; }
    public string GetTitle() { return titleField.text; }
    public string GetSubtitle() { return subtitleField.text; }
    public string GetFooterText() { return footerTextField.text; }
    public void SetTitle(string new_title) {
        titleField.SetText(new_title);
    }
    public void SetSubtitle(string new_subtitle) {
        subtitleField.SetText(new_subtitle);
    }
    public void SetMainText(string s) { mainTextField.SetText(s); }
    public void SetFooterText(string s) { footerTextField.SetText(s); }
}