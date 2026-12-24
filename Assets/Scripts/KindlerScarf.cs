using UnityEngine;

// Dipasang di KindlerVisual. Ekor syal menempel di bahu belakang dan berkibar sesuai gerak.
public class KindlerScarf : MonoBehaviour
{
    private const float FlutterSpeed = 0.1f;

    [SerializeField] private SpriteRenderer tail;
    // Bahu belakang, dihitung dari titik kepala. Tidak ada di JSON, jadi diatur di sini.
    [SerializeField] private Vector2 offsetFromHead = new Vector2(-0.203125f, 0.046875f);

    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] moveFrames;
    [SerializeField] private Sprite dashFrame;
    [SerializeField] private float idleFps = 3f;
    [SerializeField] private float moveFps = 11f;

    private KindlerRig rig;
    private KindlerAnimator pose;
    private KindlerMovement movement;

    private void Awake()
    {
        rig = GetComponent<KindlerRig>();
        pose = GetComponent<KindlerAnimator>();
        movement = GetComponentInParent<KindlerMovement>();
    }

    private void LateUpdate()
    {
        BodyAnchor anchor = rig.Current;
        if (anchor == null) return;

        tail.transform.localPosition = anchor.head + offsetFromHead;
        tail.sprite = anchor.isPuddle ? null : ChooseFrame();
    }

    private Sprite ChooseFrame()
    {
        if (pose.Pose == KindlerPose.Dash) return dashFrame;

        bool moving = movement.Velocity.magnitude > FlutterSpeed;
        return moving ? Frame(moveFrames, moveFps) : Frame(idleFrames, idleFps);
    }

    private static Sprite Frame(Sprite[] frames, float fps)
    {
        return frames[(int)(Time.time * fps) % frames.Length];
    }
}
