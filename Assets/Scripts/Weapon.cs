using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
public class Weapon : MonoBehaviour
{
    [Header("Stats")]
    public float damage = 10f;
    public float projectileSpeed = 25f;
    public float fireInterval = 0.5f;
    public float cooldown;
    [Header("Blessing")]
    public bool isBlessed = false;
    public float bonusDamage = 0f;

    [Header("Ammo")]
    public string ammoResource = "Bullets";
    public int ammoPerShot = 1;


    [Header("References")]
    public Projectile projectilePrefab;
    public Transform muzzle;
    public TMP_Text messageLabel;
    private string thresholdId = "1";

    Collider[] myColliders;

    void Awake()
    {
        myColliders = GetComponentsInChildren<Collider>();
        GetComponent<XRGrabInteractable>().activated.AddListener(_ => Fire());
        if (messageLabel != null) messageLabel.text = "";
    }

    void Update()
    {
        if (cooldown > 0f) cooldown -= Time.deltaTime;
    }

    public void Bless(float extraDamage)
    {
        if (isBlessed) return;

        isBlessed = true;
        bonusDamage = extraDamage;
    }

    public void Fire()
    {
        
        if (cooldown > 0f || projectilePrefab == null || muzzle == null) return;
        cooldown = fireInterval;

        //PlayerResources pr = PlayerResources.Instance;
        //if (pr != null && !pr.Spend(ammoResource, ammoPerShot))
        //{
         //   ShowMessage(outOfAmmoMessage);
       //     return;
        //}

        Projectile p = Instantiate(projectilePrefab, muzzle.position, muzzle.rotation);
        p.damage = damage;

        Collider pc = p.GetComponent<Collider>();
        foreach (Collider c in myColliders) Physics.IgnoreCollision(pc, c);

        p.GetComponent<Rigidbody>().AddForce(muzzle.forward * projectileSpeed, ForceMode.VelocityChange);
        if(!string.IsNullOrEmpty(thresholdId))
            ThresholdManager.Complete(thresholdId);
    }

    void ShowMessage(string msg)
    {
        if (messageLabel == null) { Debug.Log(msg); return; }
        StopAllCoroutines();
        StartCoroutine(MessageRoutine(msg));
    }

    IEnumerator MessageRoutine(string msg)
    {
        messageLabel.text = msg;
        yield return new WaitForSeconds(2.5f);
        messageLabel.text = "";
    }

    [ContextMenu("Test: Fire")]
    void TestFire() => Fire();
}
