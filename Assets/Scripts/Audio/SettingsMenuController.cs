using UnityEngine;
using UnityEngine.UI; // Necessário para Sliders e Buttons
using UnityEngine.Audio; // Necessário para o AudioMixer

public class SettingsMenuController : MonoBehaviour
{
    [Header("Componentes da UI")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Button closeButton;
    // Opcional: o botão de abrir, se quiser controlar por aqui
    // [SerializeField] private Button openButton;

    [Header("Mixer de Áudio")]
    [SerializeField] private AudioMixer mainMixer;

    private void Start()
    {
        // Garante que o painel comece fechado
        settingsPanel.SetActive(false);

        // Carrega as configurações de volume salvas e configura os sliders
        LoadVolumeSettings();

        // Adiciona os "listeners" para quando o valor dos sliders mudar
        musicSlider.onValueChanged.AddListener(SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(SetSFXVolume);

        // Adiciona o listener para o botão de fechar
        closeButton.onClick.AddListener(ToggleSettingsPanel);
    }

    private void LoadVolumeSettings()
    {
        // Carrega o volume salvo (o padrão é 1, ou seja, 100%)
        float musicVolume = PlayerPrefs.GetFloat("MusicVolume", 1f);
        float sfxVolume = PlayerPrefs.GetFloat("SFXVolume", 1f);

        // Define a posição inicial dos sliders
        musicSlider.value = musicVolume;
        sfxSlider.value = sfxVolume;

        // Define o volume no mixer
        SetMusicVolume(musicVolume);
        SetSFXVolume(sfxVolume);
    }

    public void SetMusicVolume(float volume)
    {
        Debug.Log($"Função SetMusicVolume foi chamada! Novo valor do slider: {volume}");
        // O mixer usa decibéis (dB), uma escala logarítmica.
        // Um valor de 0 no slider (silêncio) corresponde a -80dB.
        mainMixer.SetFloat("MusicVolume", volume);

        // Salva a preferência do jogador
        PlayerPrefs.SetFloat("MusicVolume", volume);
    }

    public void SetSFXVolume(float volume)
    {
        Debug.Log($"Função SetSFXVolume foi chamada! Novo valor do slider: {volume}");
        mainMixer.SetFloat("SFXVolume", volume);
        PlayerPrefs.SetFloat("SFXVolume", volume);
    }

    /// <summary>
    /// Mostra ou esconde o painel de configurações.
    /// </summary>
    public void ToggleSettingsPanel()
    {
        // Inverte o estado atual do painel (se está ativo, desativa, e vice-versa)
        settingsPanel.SetActive(!settingsPanel.activeSelf);
    }
}