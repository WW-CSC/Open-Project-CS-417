using System.Collections;
using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// A target that stands in for Wyatt's monsters until his are in the scene. Flashes red when hit
    /// with plain lead, gold when blessed, falls at zero Health and stands up again.
    /// </summary>
    public class TestDummy : MonoBehaviour, IHittable
    {
        public float maxHealth = 6f;
        public float respawnSeconds = 3f;
        public Renderer body;
        public float Health { get; private set; }

        Color baseColor;
        Coroutine flashing;

        void Start()
        {
            Health = maxHealth;
            if (body == null) body = GetComponentInChildren<Renderer>();
            if (body != null) baseColor = body.material.color;
        }

        public void TakeHit(float amount, bool blessed)
        {
            if (Health <= 0f) return;
            Health -= amount;
            Debug.Log($"{name} took {amount} ({(blessed ? "blessed" : "plain")}), Health {Health}");
            if (flashing != null) StopCoroutine(flashing);
            flashing = StartCoroutine(Flash(blessed ? new Color(1f, 0.8f, 0.2f) : new Color(0.8f, 0.1f, 0.05f)));
            if (Health <= 0f) StartCoroutine(Die());
        }

        IEnumerator Flash(Color c)
        {
            if (body == null) yield break;
            body.material.color = c;
            yield return new WaitForSeconds(0.12f);
            body.material.color = baseColor;
        }

        IEnumerator Die()
        {
            Quaternion up = transform.rotation;
            Quaternion down = up * Quaternion.Euler(85f, 0f, 0f);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 3f)
            {
                transform.rotation = Quaternion.Slerp(up, down, t);
                yield return null;
            }
            yield return new WaitForSeconds(respawnSeconds);
            transform.rotation = up;
            Health = maxHealth;
        }
    }
}
