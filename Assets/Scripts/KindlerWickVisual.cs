using System;
using UnityEngine;
using Random = UnityEngine.Random;

// Dipasang di KindlerVisual. Menerjemahkan Wick menjadi kepala, mata, dan api.
// Hanya membaca, tidak pernah mengubah Wick.
public class KindlerWickVisual : MonoBehaviour
{
    // Urutannya sama dengan daftar kepala di KindlerAnchorData.
    private enum Look { Blazing, Steady, Fading, Empty }

    private const int FlameFrames = 4;
    private const float LeanSpeed = 0.1f;

    [SerializeField] private KindlerAnchorData data;
    [SerializeField] private SpriteRenderer head;
    [SerializeField] private SpriteRenderer eyes;
    [SerializeField] private SpriteRenderer flame;

    [Header("Mata")]
    [SerializeField] private Sprite eyesNormal;
    [SerializeField] private Sprite eyesHalf;
    [SerializeField] private Sprite eyesClosed;
    [SerializeField] private Sprite eyesHurt;
    [SerializeField] private Sprite eyesFocus;
    [SerializeField] private Sprite eyesDim;
    [SerializeField] private float blinkDuration = 0.15f;
    [SerializeField] private Vector2 blinkEvery = new Vector2(3f, 5f);

    // Tiap daftar berisi 8 frame: 4 tegak, lalu 4 condong ke belakang.
    [Header("Api")]
    [SerializeField] private Sprite[] flameBlazing;
    [SerializeField] private Sprite[] flameSteady;
    [SerializeField] private Sprite[] flameFading;
    [SerializeField] private float flameFps = 10f;

    // Kepala berganti varian. Isinya letak sumbu yang baru.
    public event Action<Vector2> HeadChanged;

    private KindlerRig rig;
    private KindlerAnimator pose;
    private KindlerMovement movement;
    private KindlerHealth health;
    private KindlerWick wick;
    private float blinkTimer;
    private Look shownLook;

    private void Awake()
    {
        rig = GetComponent<KindlerRig>();
        pose = GetComponent<KindlerAnimator>();
        movement = GetComponentInParent<KindlerMovement>();
        health = GetComponentInParent<KindlerHealth>();
        wick = GetComponentInParent<KindlerWick>();
        blinkTimer = blinkEvery.x;
    }

    private void LateUpdate()
    {
        Look look = ChooseLook();
        HeadAnchor anchor = data.heads[(int)look];

        // Kepala memendek dari atas, jadi mata dan sumbu ikut turun.
        head.sprite = anchor.sprite;
        eyes.transform.localPosition = anchor.eyes;
        flame.transform.localPosition = anchor.wickTip;

        eyes.sprite = ChooseEyes(look);
        flame.sprite = ChooseFlame(look);

        if (look == shownLook) return;
        shownLook = look;
        HeadChanged?.Invoke(flame.transform.position);
    }

    private Look ChooseLook()
    {
        // Saat padam atau masih berupa genangan, sumbunya belum menyala.
        bool isPuddle = rig.Current != null && rig.Current.isPuddle;
        if (health.IsDying || isPuddle || wick.Model.Value <= 0f) return Look.Empty;

        switch (wick.Model.State)
        {
            case WickState.Blazing: return Look.Blazing;
            case WickState.Fading: return Look.Fading;
            default: return Look.Steady;
        }
    }

    private Sprite ChooseEyes(Look look)
    {
        if (pose.Pose == KindlerPose.Hurt) return eyesHurt;
        if (look == Look.Empty) return eyesClosed;
        if (look == Look.Fading) return eyesDim;
        if (pose.Pose == KindlerPose.Strike) return eyesFocus;
        return pose.Pose == KindlerPose.Idle ? Blink() : eyesNormal;
    }

    // Kedip acak saat diam: setengah, tertutup, setengah.
    private Sprite Blink()
    {
        blinkTimer -= Time.deltaTime;
        if (blinkTimer > blinkDuration) return eyesNormal;

        if (blinkTimer <= 0f)
        {
            blinkTimer = Random.Range(blinkEvery.x, blinkEvery.y);
            return eyesNormal;
        }

        float progress = blinkTimer / blinkDuration;
        return progress > 0.33f && progress < 0.67f ? eyesClosed : eyesHalf;
    }

    // null = tidak ada api. Renderer tidak dimatikan, karena enabled-nya milik Furnace.
    private Sprite ChooseFlame(Look look)
    {
        Sprite[] frames;
        switch (look)
        {
            case Look.Blazing: frames = flameBlazing; break;
            case Look.Steady: frames = flameSteady; break;
            case Look.Fading: frames = flameFading; break;
            default: return null;
        }

        int frame = (int)(Time.time * flameFps) % FlameFrames;
        bool leaning = Mathf.Abs(movement.Velocity.x) > LeanSpeed;
        return frames[leaning ? frame + FlameFrames : frame];
    }
}
