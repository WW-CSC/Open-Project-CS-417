using UnityEngine;
using TMPro;

public class FrontCoverLayout : MonoBehaviour {
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI subtitle;

    public void SetContent(FrontCoverContent content) {
        title.text = content.title;
        subtitle.text = content.subtitle;
    }
}
