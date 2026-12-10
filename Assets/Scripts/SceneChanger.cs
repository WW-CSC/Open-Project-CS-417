using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class SceneChanger : MonoBehaviour
{
    [Tooltip("Exact name of the scene to load (must be added in File > Build Settings).")]
    public string nextSceneName;

    [Header("Tag Filter")]
    [Tooltip("If true, only an object with Required Tag triggers the scene change. If false, any object triggers it.")]
    public bool requireTag = true;

    [Tooltip("Tag needed to trigger the transition (e.g. 'Key' when walking through with the key in hand).")]
    public string requiredTag = "Key";

    private bool _isLoading = false;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    public void LoadNextScene()
    {
        if (_isLoading || string.IsNullOrEmpty(nextSceneName)) return;
        _isLoading = true;

        SceneManager.LoadScene(nextSceneName);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_isLoading) return;

        if (!requireTag || HasRequiredTag(other))
        {
            LoadNextScene();
        }
    }

    private bool HasRequiredTag(Collider other)
    {
        if (string.IsNullOrEmpty(requiredTag)) return true;

        if (other.CompareTag(requiredTag)) return true;
        if (other.transform.root.CompareTag(requiredTag)) return true;

        Transform current = other.transform.parent;
        while (current != null)
        {
            if (current.CompareTag(requiredTag)) return true;
            current = current.parent;
        }

        return false;
    }
}