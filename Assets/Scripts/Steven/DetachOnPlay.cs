using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// For jointed moving parts (lever, frizzen, lid, cap). At start the part leaves its parent so its
    /// joint alone carries it: then it has real inertia, and a flick of the wrist swings the lever.
    /// Untick this component if the parts jitter on the headset; they will still work by fingertip.
    /// </summary>
    public class DetachOnPlay : MonoBehaviour
    {
        void Start()
        {
            transform.SetParent(null, true);
        }
    }
}
