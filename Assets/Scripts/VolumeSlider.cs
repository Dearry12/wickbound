using UnityEngine;
using UnityEngine.UI;

// Volume di halaman Settings, dari 0 sampai 10. Hanya kiri dan kanan yang mengubahnya.
// Efek suara langsung berbunyi pada volume barunya. Musik memang sedang terdengar.
[RequireComponent(typeof(Slider), typeof(MenuRow))]
public class VolumeSlider : MonoBehaviour
{
    private enum Channel { Music, SoundEffects }

    [SerializeField] private Channel channel;

    private Slider slider;
    private MenuRow row;

    private float SavedVolume => channel == Channel.Music ? GameSave.Data.MusicVolume : GameSave.Data.volume;

    private void Awake()
    {
        slider = GetComponent<Slider>();
        row = GetComponent<MenuRow>();
    }

    private void OnEnable()
    {
        slider.SetValueWithoutNotify(Mathf.Round(SavedVolume * slider.maxValue));
        ShowValue();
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
            MenuSounds.Move();
        }
        else
        {
            data.musicVolume = data.MusicVolume; // berhenti mengikuti volume efek
            data.volume = volume;
            MenuSounds.SampleEffect();
        }

        GameSave.Write();
        ShowValue();
    }

    private void ShowValue()
    {
        row.Value.text = $"{slider.value / slider.maxValue * 100f:0}%";
    }
}
