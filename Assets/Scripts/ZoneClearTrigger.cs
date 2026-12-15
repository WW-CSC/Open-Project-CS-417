using UnityEngine;

public class ZoneClearTrigger : MonoBehaviour
{
    public enum ZoneName { Village, Fields, Graveyard, Church }
    public ZoneName zoneToClear;

    // Call this from a UnityEvent or another script when the zone finishes
    public void MarkZoneCleared()
    {
        if (XRSaveSystem.Instance != null)
        {
            switch (zoneToClear)
            {
                case ZoneName.Village:
                    XRSaveSystem.Instance.CurrentData.villageCleared = true;
                    break;
                case ZoneName.Fields:
                    XRSaveSystem.Instance.CurrentData.fieldsCleared = true;
                    break;
                case ZoneName.Graveyard:
                    XRSaveSystem.Instance.CurrentData.graveyardCleared = true;
                    break;
                case ZoneName.Church:
                    XRSaveSystem.Instance.CurrentData.churchCleared = true;
                    break;
            }
        }

        if (XRUnifiedMenu.Instance != null)
            XRUnifiedMenu.Instance.RefreshUI();
    }
}
