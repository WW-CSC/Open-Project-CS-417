using UnityEngine;

public class GateOpen : MonoBehaviour
{
    private Animator anime;
    private bool isOpen = false;
    private bool isLocked = false;
    private bool hasLevelStarted = false;
    void Start()
    {
        anime = GetComponent<Animator>();
    }

    public void ToggleGate()
    {
        if (isLocked) return;

        isOpen = !isOpen;

        if (isOpen)
        {
            anime.ResetTrigger("Close");
            anime.SetTrigger("Open");
        }
        else
        {
            anime.ResetTrigger("Open");
            anime.SetTrigger("Close");
        }
    }


    public void StartLevelAndLock()
    {
        if (hasLevelStarted) return; 

        hasLevelStarted = true;
        isLocked = true;

        isOpen = false;
        anime.SetTrigger("Close");
    }

    public void CompleteLevelAndUnlock()
    {
        isLocked = false;
    }
}
