using UnityEngine;

namespace Venatio
{
    /// <summary>Tells the hit rules which monster this is. Put it on the monster's root.</summary>
    public class MonsterKind : MonoBehaviour
    {
        public Monster kind = Monster.Husk;
    }
}
