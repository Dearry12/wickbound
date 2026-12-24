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
}
