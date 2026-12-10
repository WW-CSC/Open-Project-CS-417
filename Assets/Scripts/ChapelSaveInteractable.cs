using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(XRSimpleInteractable))]
public class ChapelSaveInteractable : MonoBehaviour
{
    [Header("Chapel Settings")]
    [SerializeField] private string chapelId = "Chapel_01";
    [Tooltip("Optional spawn point where the player appears when loading this chapel.")]
    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private UnityEvent onChapelSaved;

    private XRSimpleInteractable interactable;

    private void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
    }

    private void Start()
    {
        // If the player just loaded a save from the main menu, move them to this chapel
        if (SaveManager.Instance != null && SaveManager.Instance.CurrentData.lastChapelId == chapelId)
        {
            MovePlayerToChapel();
        }
    }

    private void OnEnable()
    {
        interactable.selectEntered.AddListener(OnChapelSelected);
    }

    private void OnDisable()
    {
        interactable.selectEntered.RemoveListener(OnChapelSelected);
    }

    private void OnChapelSelected(SelectEnterEventArgs args)
    {
        if (SaveManager.Instance == null)
        {
            Debug.LogWarning("[ChapelSave] No SaveManager found in scene!");
            return;
        }

        string activeScene = SceneManager.GetActiveScene().name;
        SaveManager.Instance.SaveAtChapel(chapelId, activeScene);
        onChapelSaved?.Invoke();
    }

    private void MovePlayerToChapel()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        Transform target = playerSpawnPoint != null ? playerSpawnPoint : transform;
        player.transform.SetPositionAndRotation(target.position, target.rotation);
    }
}
