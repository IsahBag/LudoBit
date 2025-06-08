using UnityEngine;
using UnityEngine.Audio;

// Adicionamos este atributo para garantir que os componentes AudioSource
// sejam criados automaticamente quando você adicionar este script a um GameObject.
[RequireComponent(typeof(AudioSource), typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
    // --- Singleton Pattern ---
    // O padrão Singleton garante que exista apenas uma instância do SoundManager no jogo
    // e fornece um ponto de acesso global (SoundManager.Instance).
    public static SoundManager Instance { get; private set; }

    // --- Audio Sources ---
    // Teremos duas fontes de áudio: uma para a música (que pode estar em loop)
    // e outra para os efeitos sonoros (que são curtos e podem se sobrepor).
    private AudioSource musicSource;
    private AudioSource sfxSource;

    [Header("Mixer")]
    [SerializeField] private AudioMixer mainMixer;

    [SerializeField] private AudioMixerGroup musicMixerGroup;
    [SerializeField] private AudioMixerGroup sfxMixerGroup;
    // --- Audio Clips ---
    // Usamos [SerializeField] para que você possa arrastar e soltar
    // os seus arquivos de áudio diretamente no Inspector da Unity.

    [Header("Música de Fundo")]
    [SerializeField] private AudioClip musicaDeFundo;

    [Header("Efeitos Sonoros (SFX)")]
    [SerializeField] private AudioClip somDeRolagemDoDado;
    [SerializeField] private AudioClip somDeCaptura;
    [SerializeField] private AudioClip somDeVitoria;


    private void Awake()
    {
        // --- Implementação do Singleton ---
        if (Instance == null)
        {
            // Se não houver nenhuma instância, esta se torna a instância principal.
            Instance = this;
            // E não será destruída ao carregar uma nova cena.
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            // Se uma instância já existir, esta é duplicada e deve ser destruída.
            Destroy(gameObject);
            return;
        }

        // --- Configuração dos AudioSources ---
        AudioSource[] sources = GetComponents<AudioSource>();
        musicSource = sources[0];
        sfxSource = sources[1];

        // ATRIBUA A SAÍDA DE CADA SOURCE PARA SEU GRUPO NO MIXER
        musicSource.outputAudioMixerGroup = musicMixerGroup;
        sfxSource.outputAudioMixerGroup = sfxMixerGroup;
    }

    private void Start()
    {
        // Inicia a música de fundo assim que o jogo começa
        PlayMusicaDeFundo();
    }

    // --- Métodos Públicos para Tocar os Sons ---

    /// <summary>
    /// Toca a música de fundo definida no Inspector.
    /// </summary>
    public void PlayMusicaDeFundo()
    {
        if (musicaDeFundo == null)
        {
            Debug.LogWarning("SoundManager: Nenhuma música de fundo (musicaDeFundo) foi definida no Inspector.");
            return;
        }

        // Evita reiniciar a música se ela já estiver tocando
        if (musicSource.clip == musicaDeFundo && musicSource.isPlaying)
        {
            return;
        }

        musicSource.clip = musicaDeFundo;
        musicSource.loop = true;
        musicSource.Play();
    }

    /// <summary>
    /// Toca o som de rolagem do dado.
    /// </summary>
    public void PlaySomDeRolagemDoDado()
    {
        PlaySfx(somDeRolagemDoDado);
    }

    /// <summary>
    /// Toca o som de captura de peão.
    /// </summary>
    public void PlaySomDeCaptura()
    {
        PlaySfx(somDeCaptura);
    }

    /// <summary>
    /// Toca o som de vitória.
    /// </summary>
    public void PlaySomDeVitoria()
    {
        PlaySfx(somDeVitoria);
    }

    // --- Método Auxiliar Privado ---

    /// <summary>
    /// Toca um clipe de efeito sonoro uma única vez.
    /// </summary>
    /// <param name="clip">O clipe de áudio a ser tocado.</param>
    private void PlaySfx(AudioClip clip)
    {
        if (clip == null)
        {
            // Usamos nameof(clip) para obter o nome da variável no log, o que ajuda a debugar.
            Debug.LogWarning($"SoundManager: O clipe de áudio para o efeito sonoro não foi definido no Inspector.");
            return;
        }

        sfxSource.PlayOneShot(clip);
    }
}