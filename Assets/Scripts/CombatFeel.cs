using UnityEngine;

// Memberi bobot pada pukulan: waktu berhenti sesaat, kamera bergetar, cahaya melebar.
// Tidak mengubah kerusakan atau aturan combat apa pun.
public class CombatFeel : MonoBehaviour
{
    public static CombatFeel Instance { get; private set; }

    [SerializeField] private WickLight wickLight;

    [Header("Waktu berhenti (detik)")]
    [SerializeField] private float strikeStop = 0.03f;
    [SerializeField] private float burstStop = 0.07f;

    [Header("Getaran kamera (unit)")]
    [SerializeField] private float strikeShake = 0.05f;
    [SerializeField] private float burstShake = 0.25f;
    [SerializeField] private float shakeDuration = 0.15f;

    private Vector3 restPosition;
    private float stopTimer;
    private float slowTimer;
    private float slowScale = 1f;
    private float heldScale = 1f; // selama pemain memilih senjata
    private float shakeTimer;
    private float shakeStrength;
    private Vector2 shakePush;

    private void Awake()
    {
        Instance = this;
        restPosition = transform.localPosition;
    }

    private void OnDisable()
    {
        Time.timeScale = 1f;
        if (Instance == this) Instance = null;
    }

    public void PlayStrike()
    {
        Play(strikeStop, strikeShake);
    }

    // Pukulan dengan bobot senjatanya sendiri. push: kamera terdorong sejauh dan ke arah ini, lalu kembali.
    public void PlayWeapon(float stop, float shake, Vector2 push)
    {
        Play(stop, shake);
        shakePush = GameSave.Data.reduceFlashes ? Vector2.zero : push;
    }

    public void PlayBurst()
    {
        Play(burstStop, burstShake);
        if (wickLight != null) wickLight.Flash();
    }

    // Flash Dash: dunia melambat sesaat, dihitung dengan waktu nyata.
    public void PlayFlash(float scale, float duration)
    {
        slowScale = scale;
        slowTimer = duration;
        if (stopTimer <= 0f) Time.timeScale = RunningScale;
        if (wickLight != null) wickLight.Flash();
    }

    // Melambat sampai dilepas dengan HoldSlow(1).
    public void HoldSlow(float scale)
    {
        heldScale = scale;
        if (stopTimer <= 0f) Time.timeScale = RunningScale;
    }

    // Setelah jeda: hit stop atau gerak lambat yang belum selesai dilanjutkan.
    public void ResumeTime()
    {
        Time.timeScale = stopTimer > 0f ? 0f : RunningScale;
    }

    // Kecepatan waktu di luar hit stop: yang paling lambat dari dua sebabnya.
    private float RunningScale => Mathf.Min(heldScale, slowTimer > 0f ? slowScale : 1f);

    // Benturan dari musuh: hanya getaran, tanpa hit stop dan kilatan.
    public void PlayImpact()
    {
        Play(0f, burstShake);
    }

    private void Play(float stop, float shake)
    {
        // Durasi 0 berarti tanpa hit stop. Tanpa pengecekan ini waktu berhenti selamanya,
        // karena tidak ada timer yang menyalakannya lagi.
        if (stop > 0f)
        {
            stopTimer = stop;
            Time.timeScale = 0f;
        }

        shakeTimer = shakeDuration;
        shakePush = Vector2.zero;
        shakeStrength = GameSave.Data.reduceFlashes ? 0f : shake;
    }

    private void LateUpdate()
    {
        // Hit stop didahulukan. Setelah selesai, waktu kembali ke gerak lambat yang masih tersisa.
        if (slowTimer > 0f)
        {
            slowTimer -= Time.unscaledDeltaTime;
            if (slowTimer <= 0f && stopTimer <= 0f) Time.timeScale = RunningScale;
        }

        // unscaledDeltaTime tetap berjalan walaupun waktu game sedang dihentikan.
        if (stopTimer > 0f)
        {
            stopTimer -= Time.unscaledDeltaTime;
            if (stopTimer <= 0f) Time.timeScale = RunningScale;
        }

        Vector2 offset = Vector2.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            float left = Mathf.Max(shakeTimer, 0f) / shakeDuration;
            offset = (Random.insideUnitCircle * shakeStrength + shakePush) * left;
        }

        // Posisi lokal: getaran menumpang di atas gerakan CameraRig, tidak menimpanya.
        transform.localPosition = restPosition + (Vector3)offset;
    }
}