using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    public AudioClip buttonClip;
    public AudioClip dismissalClip;
    public AudioClip diceClip;
    public AudioClip winClip;

    private AudioSource audioSource;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    public void PlayButton() => PlaySound(buttonClip);
    public void PlayDismissal() => PlaySound(dismissalClip);
    public void PlayDice() => PlaySound(diceClip);
    public void PlayWin() => PlaySound(winClip);

    void PlaySound(AudioClip clip)
    {
        if (clip != null)
            audioSource.PlayOneShot(clip);
    }
}
