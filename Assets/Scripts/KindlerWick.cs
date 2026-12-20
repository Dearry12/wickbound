using UnityEngine;

// Menghubungkan WickModel dengan Kindler di scene.
public class KindlerWick : MonoBehaviour
{
    [SerializeField] private WickTuning tuning = new WickTuning();

    public WickModel Model { get; private set; }

    private void Awake()
    {
        Model = new WickModel(tuning);
    }

    private void Update()
    {
        Model.Tick(Time.deltaTime);
    }

    // Tampilan sementara untuk memeriksa angka.
    private void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 25 };
        var area = new Rect(Screen.width * 0.12f, 20f + Screen.height / 15f, Screen.width, Screen.height / 10f);
        GUI.Label(area, $"Wick: {Mathf.RoundToInt(Model.Value)} ({Model.State})", style);
    }
}
