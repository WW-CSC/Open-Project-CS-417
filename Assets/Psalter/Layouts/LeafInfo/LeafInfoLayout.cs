using UnityEngine;
using TMPro;

public class LeafInfoLayout : MonoBehaviour {
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI subtitle;
    [SerializeField] private TextMeshProUGUI mainText;
    [SerializeField] private TextMeshProUGUI footerText;
    [SerializeField] private TextMeshProUGUI pageNumber;

    public void SetContent(LeafInfoContent content) {
        title.text = content.title;
        subtitle.text = content.subtitle;
        mainText.text = content.mainText;
        footerText.text = content.footerText;
    }

    public void SetPageNumber(int number) {
        pageNumber.text = number.ToString();
    }
}
