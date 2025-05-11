using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    public AudioClip diceClip;
    public AudioClip captureClip;
    public AudioClip winClip;
    public AudioClip backgroundMusic;

    private AudioSource audioSource;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        audioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
        audioSource.loop = true;
        audioSource.clip = backgroundMusic;
        audioSource.Play();
    }

    public void PlayDice() => PlaySound(diceClip);
    public void PlayCapture() => PlaySound(captureClip);
    public void PlayWin() => PlaySound(winClip);

    void PlaySound(AudioClip clip)
    {
        if (clip != null)
            audioSource.PlayOneShot(clip);
    }

    public void ToggleMute()
    {
        audioSource.mute = !audioSource.mute;
    }
}
