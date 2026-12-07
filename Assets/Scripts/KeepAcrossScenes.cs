using System.Collections.Generic;
using UnityEngine;

public class KeepAcrossScenes : MonoBehaviour
{
    [Tooltip("Unique ID for this object so returning to its original scene won't create a duplicate.")]
    public string uniqueId = "BlessedWeapon";

    private static readonly Dictionary<string, KeepAcrossScenes> _instances = new Dictionary<string, KeepAcrossScenes>();

    private void Awake()
    {
        if (_instances.TryGetValue(uniqueId, out KeepAcrossScenes existing) && existing != null)
        {
            Destroy(gameObject);
            return;
        }

        transform.SetParent(null);

        _instances[uniqueId] = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (_instances.TryGetValue(uniqueId, out KeepAcrossScenes existing) && existing == this)
        {
            _instances.Remove(uniqueId);
        }
    }
}