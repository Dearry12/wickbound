using UnityEngine;

// Memilih satu petunjuk pada satu waktu: dekat, belum pernah dilakukan, dan tidak sedang bertarung.
// Yang belum aman ditampilkan menunggu gilirannya. Permainan tidak pernah berhenti.
public class StoryGuide : MonoBehaviour
{
    [SerializeField] private LessonLog log;
    [SerializeField] private KindlerHealth player;
    [SerializeField] private Furnace furnace; // boleh kosong
    [SerializeField] private StoryHint[] hints; // yang lebih atas didahulukan

    [SerializeField] private float gap = 3f;       // jeda antara dua petunjuk
    [SerializeField] private float readTime = 2.5f; // cukup untuk membaca satu kalimat
    [SerializeField] private float heightAbovePlayer = 2.5f;

    // Musuh sedekat ini berarti sedang bertarung.
    [SerializeField] private Vector2 fightRange = new Vector2(8f, 5f);

    private KindlerWickline wickline;
    private StoryHint current;
    private float shownTime;
    private float nextTime;

    // Dibaca oleh uji.
    public StoryHint Current => current;

    private void Awake()
    {
        wickline = player.GetComponent<KindlerWickline>();
    }

    // LateUpdate: setelah semua gerakan dan serangan di frame ini terjadi.
    private void LateUpdate()
    {
        if (current != null) Continue();
        else if (Time.time >= nextTime && !KindlerInput.IsWatching) current = FindNext();

        foreach (StoryHint hint in hints)
        {
            if (PowerMoment.IsShowing || IsOver) hint.Hide(); // nama kemampuan baru tidak ditumpuk tulisan lain
            bool isShown = hint == current;
            hint.IsAside = wickline.IsOnLine;
            hint.Show(isShown, isShown && !log.IsDone(hint.Lesson)); // tombolnya hilang begitu gerakannya dilakukan
        }
    }

    // Tungku sudah menyala: tidak ada lagi yang perlu diajarkan.
    private bool IsOver => furnace != null && furnace.IsLit;

    private void Continue()
    {
        shownTime += Time.deltaTime;
        bool isRead = shownTime >= readTime;
        bool isDone = log.IsDone(current.Lesson);
        if (!isDone) current.Practice(player.transform.position);

        // Gerakannya sudah dilakukan: kalimatnya tetap ada sampai sempat terbaca.
        bool isWanted = isDone ? !isRead : current.Contains(player.transform.position);
        if (!current.HasAction && isRead) isWanted = false;
        if (isWanted && !IsInterrupted(current, isRead)) return;

        // Yang sudah sempat terbaca tidak diulang, kecuali gerakan yang harus dicoba dulu.
        if (isRead && !LessonLog.NeedsPractice(current.Lesson)) log.Finish(current.Lesson);
        current = null;
        nextTime = Time.time + gap;
    }

    private StoryHint FindNext()
    {
        foreach (StoryHint hint in hints)
        {
            if (log.IsDone(hint.Lesson) || !log.IsReady(hint.Lesson)) continue;
            if (!hint.Contains(player.transform.position) || IsInterrupted(hint, true)) continue;

            shownTime = 0f;
            log.MarkShown(hint.Lesson);
            hint.Place((Vector2)player.transform.position + Vector2.up * heightAbovePlayer);
            return hint;
        }

        return null;
    }

    private bool IsInterrupted(StoryHint hint, bool isRead)
    {
        if (!GameSave.Data.hints || player.IsDying || CarvingText.AnyVisible || PowerMoment.IsShowing || IsOver) return true;

        // Melawan boss selalu berarti bertarung, jadi cukup menunggu sampai ia tidak menyerang.
        if (hint.IsDuringBossFight) return isRead && Enemy.AnyStriking;
        return Enemy.AnyStriking || Enemy.AnyNear(player.transform.position, fightRange);
    }
}
