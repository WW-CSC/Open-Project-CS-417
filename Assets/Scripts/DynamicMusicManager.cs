using System.Collections;
using UnityEngine;

public class DynamicMusicManager : MonoBehaviour
{
    public static DynamicMusicManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource explorationSource;
    public AudioSource combatSource;
    public AudioSource sfxSource;

    [Header("Clips")]
    public AudioClip explorationDrone;
    public AudioClip hordeCombatMusic;
    public AudioClip victoryBellsClip;

    [Header("Settings")]
    public float fadeDuration = 1.5f;
    [Range(0f, 1f)] public float maxVolume = 0.7f;

    private Coroutine fadeRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        explorationSource.clip = explorationDrone;
        explorationSource.loop = true;
        explorationSource.volume = maxVolume;
        explorationSource.Play();

        combatSource.clip = hordeCombatMusic;
        combatSource.loop = true;
        combatSource.volume = 0f;
        combatSource.Play();
    }

    // Call this when a horde starts
    public void StartHordeMusic()
    {
        SwitchTrack(toCombat: true);
    }

    // Call this when a horde is cleared
    public void EndHordeWithVictoryBells()
    {
        if (victoryBellsClip != null && sfxSource != null)
            sfxSource.PlayOneShot(victoryBellsClip);

        SwitchTrack(toCombat: false);
    }

    private void SwitchTrack(bool toCombat)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Crossfade(toCombat));
    }

    private IEnumerator Crossfade(bool toCombat)
    {
        float startExp = explorationSource.volume;
        float startCom = combatSource.volume;
        float targetExp = toCombat ? 0f : maxVolume;
        float targetCom = toCombat ? maxVolume : 0f;

        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float ratio = t / fadeDuration;
            explorationSource.volume = Mathf.Lerp(startExp, targetExp, ratio);
            combatSource.volume = Mathf.Lerp(startCom, targetCom, ratio);
            yield return null;
        }

        explorationSource.volume = targetExp;
        combatSource.volume = targetCom;
    }
}