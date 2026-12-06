using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// A name tag that hitbox verbs and sockets look for ("Hand", "ChargerSpout", "BallTube",
    /// "Bayonet", "HolyWater", "Rosary"...). Also measures how fast it is moving.
    /// </summary>
    public class VerbKey : MonoBehaviour
    {
        public string key = "Hand";

        public Vector3 Velocity { get; private set; }

        Vector3 lastPos;
        bool hasLast;

        void Update()
        {
            Vector3 p = transform.position;
            if (hasLast && Time.deltaTime > 0f)
                Velocity = Vector3.Lerp(Velocity, (p - lastPos) / Time.deltaTime, 0.5f);
            lastPos = p;
            hasLast = true;
        }
    }
}
