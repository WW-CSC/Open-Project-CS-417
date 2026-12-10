using UnityEngine;

// public enum MiracleGesture {
//     SignOfTheCross,
//     RaiseBook,
//     Orans,
//     Circle,
//     DownwardStrike,
//     Genuflection
// }

[CreateAssetMenu(fileName = "NewMiracle", menuName = "TheHunt/MiracleDefinition")]
public class BaseMiracleDefinition : ScriptableObject {
    [Header("Identification")]
    public string id;
    public string miracleName;

    [Header("Scripture")]
    public string rubric;
    public int psalmNumber;
    public int verseNumber;

    [TextArea(3, 8)]
    public string vulgate;

    [TextArea(3, 8)]
    public string translation;

    [Header("Appearance")]
    public Sprite graphic;

    [Header("Casting")]
    // public MiracleGesture gesture;
    public BaseGestureDefinition gestureDefinition;
    public BaseMiracleEffect effect; // Component on the root of an effect prefab

    // [Header("Upgrade")]
    // [TextArea(3, 8)]
    // public string upgradeVerse;

    // [TextArea(3, 8)]
    // public string upgradeDescription;
}