using UnityEngine;
using TMPro;

public class FirstLeafLayout : MonoBehaviour {
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI mainText;
    [SerializeField] private TextMeshProUGUI footerText;
    [SerializeField] private TextMeshProUGUI pageNumber;

    public void SetContent(FirstLeafContent content) {
        title.text = content.title;
        mainText.text = content.mainText;
        footerText.text = content.footerText;
    }

    public void SetPageNumber(int number) {
        pageNumber.text = number.ToString();
    }
}
