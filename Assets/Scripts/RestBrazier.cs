using UnityEngine;
using UnityEngine.Rendering.Universal;

// Tungku istirahat: memulihkan Kindler dan menjadi tempatnya terbentuk lagi.
[RequireComponent(typeof(Light2D))]
public class RestBrazier : MonoBehaviour
{
    [SerializeField] private KindlerHealth target;
    [SerializeField] private float interactRange = 1.8f;

    [Header("Cahaya")]
    [SerializeField] private float litRadius = 6f;
    [SerializeField] private float litIntensity = 1f;
    [SerializeField] private float lightUpTime = 0.5f;

    private Light2D fire;
    private bool isLit;
    private float lightTimer;

    // Dibaca oleh simpanan.
    public bool IsLit => isLit;

    private bool PlayerIsNear =>
        target != null && Vector2.Distance(transform.position, target.transform.position) <= interactRange;

    private void Awake()
    {
        fire = GetComponent<Light2D>();
        SetFire(0f);
    }

    private void Update()
    {
        if (isLit && lightTimer < lightUpTime)
        {
            lightTimer += Time.deltaTime;
            SetFire(Mathf.Clamp(lightTimer / lightUpTime, 0f, 1f));
        }

        if (!PlayerIsNear || !KindlerInput.InteractPressed) return;

        isLit = true;
        target.Rest(target.transform.position);
    }

    // Sudah dinyalakan di permainan sebelumnya.
    public void RestoreLit()
    {
        isLit = true;
    }

    private void SetFire(float progress)
    {
        fire.intensity = litIntensity * progress;
        fire.pointLightOuterRadius = litRadius * progress;
    }

    // Petunjuk sementara untuk prototipe.
    private void OnGUI()
    {
        if (!PlayerIsNear) return;

        var style = new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 25 };
        var area = new Rect(Screen.width * 0.12f, Screen.height * 0.85f, Screen.width, Screen.height / 10f);
        GUI.Label(area, isLit ? "E: Beristirahat" : "E: Nyalakan", style);
    }
}
