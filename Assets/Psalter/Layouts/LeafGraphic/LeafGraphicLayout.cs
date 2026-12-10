using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LeafGraphicLayout : MonoBehaviour {
    [SerializeField] private Image image;
    [SerializeField] private TextMeshProUGUI pageNumber;
    public void SetContent(LeafGraphicContent content) {
        image.sprite = content.image;
    }
    public void SetPageNumber(int number) {
        pageNumber.text = number.ToString();
    }
}
