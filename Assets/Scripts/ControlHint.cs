using System;
using UnityEngine;

// Petunjuk tombol di tempat aksinya pertama kali dibutuhkan. Hilang untuk seterusnya
// setelah pemain melakukannya, dan tidak pernah menghentikan permainan.
public class ControlHint : MonoBehaviour
{
    private enum Lesson { Move, Jump, Dash, Strike, BreakKnot, EmberThrow, Wildfire }

    // Satu baris petunjuk: ikonnya mengikuti alat yang terakhir dipakai.
    [Serializable]
    private struct Row
    {
        public SpriteRenderer icon;
        public Sprite keyboardIcon;
        public Sprite gamepadIcon;
    }

    [SerializeField] private Lesson lesson;
    [SerializeField] private KindlerMovement player;
    [SerializeField] private KindlerStrike strike;
    [SerializeField] private SootKnot knot; // Hanya untuk BreakKnot
    [SerializeField] private KindlerSkills skills; // Hanya untuk EmberThrow dan Wildfire

    // Petunjuk terlihat selama Kindler berada di kotak ini.
    [SerializeField] private Vector2 areaCenter;
    [SerializeField] private Vector2 areaSize = new Vector2(8f, 6f);

    [Header("Tampilan")]
    [SerializeField] private Row[] rows;
    [SerializeField] private FadingSprites sprites;

    private bool isLearned;

    private bool TeachesSkill => lesson == Lesson.EmberThrow || lesson == Lesson.Wildfire;
    private Skill TaughtSkill => lesson == Lesson.EmberThrow ? Skill.EmberThrow : Skill.Wildfire;

    private void Start()
    {
        if (lesson == Lesson.Jump) player.Jumped += Learn;
        if (lesson == Lesson.Dash) player.Dashed += Learn;
        if (lesson == Lesson.Strike) strike.Struck += OnStruck;
        if (TeachesSkill) skills.Used += OnSkillUsed;
    }

    private void OnDestroy()
    {
        player.Jumped -= Learn;
        player.Dashed -= Learn;
        strike.Struck -= OnStruck;
        if (TeachesSkill) skills.Used -= OnSkillUsed;
    }

    private void Update()
    {
        if (lesson == Lesson.Move && Mathf.Abs(player.Velocity.x) > 1f) Learn();
        if (lesson == Lesson.BreakKnot && knot.IsBroken) Learn();

        // Petunjuk kemampuan baru muncul setelah kemampuannya didapat.
        bool isAvailable = !TeachesSkill || skills.Has(TaughtSkill);
        sprites.Fade(!isLearned && isAvailable && PlayerIsInside());
        if (!sprites.IsVisible) return;

        foreach (Row row in rows)
        {
            row.icon.sprite = KindlerInput.UsingGamepad ? row.gamepadIcon : row.keyboardIcon;
        }
    }

    private void Learn()
    {
        isLearned = true;
    }

    private void OnStruck(bool hitSomething)
    {
        Learn();
    }

    private void OnSkillUsed(Skill skill)
    {
        if (skill == TaughtSkill) Learn();
    }

    private bool PlayerIsInside()
    {
        Vector2 offset = (Vector2)player.transform.position - areaCenter;
        return Mathf.Abs(offset.x) <= areaSize.x * 0.5f && Mathf.Abs(offset.y) <= areaSize.y * 0.5f;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(areaCenter, areaSize);
    }
}
