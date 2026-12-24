using UnityEngine;
using UnityEngine.UI;

// Baris volume di halaman Settings. Slider bernilai 0 sampai 10.
[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour
{
    private enum Channel { Music, SoundEffects }

    [SerializeField] private Channel channel;
    [SerializeField] private Text label;

    private Slider slider;

    private float SavedVolume => channel == Channel.Music ? GameSave.Data.MusicVolume : GameSave.Data.volume;

    private void Awake()
    {
        slider = GetComponent<Slider>();
    }

    private void OnEnable()
    {
        slider.SetValueWithoutNotify(Mathf.Round(SavedVolume * slider.maxValue));
        ShowLabel();
        slider.onValueChanged.AddListener(OnChanged);
    }

    private void OnDisable()
    {
        slider.onValueChanged.RemoveListener(OnChanged);
    }

    private void OnChanged(float value)
    {
        float volume = value / slider.maxValue;
        SaveData data = GameSave.Data;

        if (channel == Channel.Music)
        {
            data.musicVolume = volume;
        }
        else
        {
            data.musicVolume = data.MusicVolume; // berhenti mengikuti volume efek
            data.volume = volume;
        }

        GameSave.Write();
        ShowLabel();
    }

    private void ShowLabel()
    {
        TextId title = channel == Channel.Music ? TextId.Music : TextId.SoundEffects;
        label.text = $"{GameText.Get(title)} {slider.value / slider.maxValue * 100f:0}%";
    }
}
