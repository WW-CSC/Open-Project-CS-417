using UnityEngine;
using TMPro;

public abstract class BasePsalterLeafContent : BasePsalterContent {
    [SerializeField] private TextMeshProUGUI pageNumberField;
    private int pageNumber;
    public int GetPageNumber() { return pageNumber; }
    public void SetPageNumber(int n) { pageNumber = n; pageNumberField.SetText($"{n}"); }
}