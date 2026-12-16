using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// One place for "find every X in the scene", so the call matches whichever Unity 6 version opens
    /// the project. Unity 6.5 deprecated the overloads that take a sort mode.
    /// </summary>
    public static class SceneFind
    {
        public static T[] All<T>(bool includeInactive = false) where T : Object
        {
#if UNITY_6000_5_OR_NEWER
            return Object.FindObjectsByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude);
#else
            return Object.FindObjectsByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#endif
        }
    }
}
