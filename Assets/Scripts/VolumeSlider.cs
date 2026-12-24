using UnityEngine;
using UnityEngine.UI;

// Baris volume di menu utama dan menu pause. Slider bernilai 0 sampai 10.
[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour
{
    [SerializeField] private Text label;

    private Slider slider;

    private void Awake()
    {
        slider = GetComponent<Slider>();
    }

    private void OnEnable()
    {
        slider.SetValueWithoutNotify(Mathf.Round(GameSave.Data.volume * slider.maxValue));
        ShowLabel();
        slider.onValueChanged.AddListener(OnChanged);
    }

    private void OnDisable()
    {
        slider.onValueChanged.RemoveListener(OnChanged);
    }

    private void OnChanged(float value)
    {
        GameSave.Data.volume = value / slider.maxValue;
        AudioListener.volume = GameSave.Data.volume;
        GameSave.Write();
        ShowLabel();
    }

    private void ShowLabel()
    {
        label.text = $"VOLUME {slider.value / slider.maxValue * 100f:0}%";
    }
}
