using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(XRSimpleInteractable))]
public class ConsicrationObject : MonoBehaviour
{
    [Header("Well Value Settings")]
    [SerializeField] private float currentValue = 0f;
    [SerializeField] private float maxValue = 100f;
    [SerializeField] private float drainPerMobPerSecond = 8f;
    [SerializeField] private float increaseRate = 15f;
    [SerializeField] private bool stayActiveAfterMax = false;

    [Header("Events (Optional)")]
    public UnityEvent<float> onValueChanged;
    public UnityEvent onWellActivated;
    public UnityEvent onWellDepleted;
    public UnityEvent onWellRestored;
    public string thresholdId = "1";

    private HashSet<Collider> mobsInZone = new HashSet<Collider>();
    private HashSet<Collider> playerCollidersInZone = new HashSet<Collider>();
    private XRSimpleInteractable interactable;
    private bool isActivated = false;
    private bool isCompleted = false;
    [SerializeField] private ConsicrationZoneRing zoneRing;

    public float CurrentValue => currentValue;
    public float NormalizedValue => currentValue / maxValue;
    public int MobCount => mobsInZone.Count;
    public bool IsClear => mobsInZone.Count == 0;
    public bool IsPlayerInZone => playerCollidersInZone.Count > 0;
    public bool IsActivated => isActivated;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = false;
        interactable = GetComponent<XRSimpleInteractable>();
        currentValue = Mathf.Clamp(currentValue, 0f, maxValue);
    }

    private void OnEnable()
    {
        interactable.selectEntered.AddListener(OnObjectSelected);
    }

    private void OnDisable()
    {
        interactable.selectEntered.RemoveListener(OnObjectSelected);
    }

    private void Update()
    {
        CleanUpDestroyedEntities();
        UpdateObjectValue();
       
    }

    private void OnObjectSelected(SelectEnterEventArgs args)
    {
        if (isActivated) return;

        isActivated = true;
        onWellActivated?.Invoke();
        Debug.Log("selected in XR and activated!");
    }

    private void UpdateObjectValue()
    {
        if (!isActivated || isCompleted) return;

        float previousValue = currentValue;

        if (!IsClear)
        {
            // Mobs are in the zone: value goes down (scales with mob count)
            if (zoneRing != null) zoneRing.SetMobState();
            float totalDrain = drainPerMobPerSecond * mobsInZone.Count * Time.deltaTime;
            currentValue -= totalDrain;

            if (currentValue <= 0f)
            {
                currentValue = 0f;
                if (previousValue > 0f) onWellDepleted?.Invoke();
            }
        }
        else if (IsPlayerInZone)
        {
            // No mobs AND player is inside the zone: value goes up
            currentValue += increaseRate * Time.deltaTime;
            if (zoneRing != null) zoneRing.SetPlayerState();

            if (currentValue >= maxValue)
            {
                currentValue = maxValue;
                if (!stayActiveAfterMax) isCompleted = true;
                if (previousValue < maxValue)
                {
                    onWellRestored?.Invoke();
                    if (!string.IsNullOrEmpty(thresholdId))
                        ThresholdManager.Complete(thresholdId);
                }
            }
        }
        else
        {
            if (zoneRing != null) zoneRing.SetIdleState();
        }
        // If neither mobs nor the player are in the zone, the value stays paused

        if (!Mathf.Approximately(previousValue, currentValue))
        {
            onValueChanged?.Invoke(NormalizedValue);
        }
        Debug.Log(currentValue);
    }

    public void RegisterMob(Collider mob) => mobsInZone.Add(mob);
    public void UnregisterMob(Collider mob) => mobsInZone.Remove(mob);

    public void RegisterPlayer(Collider player) => playerCollidersInZone.Add(player);
    public void UnregisterPlayer(Collider player) => playerCollidersInZone.Remove(player);

    private void CleanUpDestroyedEntities()
    {
        mobsInZone.RemoveWhere(mob => mob == null || !mob.gameObject.activeInHierarchy);
        playerCollidersInZone.RemoveWhere(p => p == null || !p.gameObject.activeInHierarchy);
    }
}