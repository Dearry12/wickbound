using System;
using System.IO;
using UnityEngine;

// Satu tempat untuk membaca dan menulis file simpanan.
// Simpanan sebelumnya disimpan sebagai cadangan, dan dipakai kalau file utamanya rusak.
public static class GameSave
{
    private const string FileName = "progres.json";

    private static SaveData data;

    // Progres dari level lama, menunggu disalin sebelum filenya ditimpa.
    private static SaveData oldLevel;

    public static string Folder { get; set; }

    // Benar kalau permainan dimulai dari menu. Scene yang dibuka langsung dari Editor
    // tidak membaca atau mengubah progres, jadi aman untuk latihan.
    public static bool IsTracking { get; private set; }

    public static SaveData Data => data ??= Load();

    private static string FilePath => Path.Combine(Folder, FileName);
    private static string BackupPath => FilePath + ".cadangan";
    private static string TempPath => FilePath + ".baru";
    private static string OldLevelPath => FilePath + ".level-lama";

    // Nilai static tidak ikut kosong saat Play ditekan lagi di Editor, jadi dikosongkan di sini.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Clear()
    {
        Folder = Application.persistentDataPath;
        data = null;
        oldLevel = null;
        IsTracking = false;
    }

    public static void StartNew()
    {
        data = KeepSettings(Data);
        IsTracking = true;
        Write();
    }

    public static void Continue()
    {
        IsTracking = true;
    }

    public static void StopTracking()
    {
        IsTracking = false;
    }

    // Ditulis ke file baru dulu, baru menggantikan yang lama. Kalau game mati di tengah jalan,
    // simpanan lama tetap utuh.
    public static void Write()
    {
        try
        {
            Data.level = SaveData.CurrentLevel;
            Data.lessonRules = SaveData.CurrentLessonRules;
            Directory.CreateDirectory(Folder);
            KeepOldLevel();
            File.WriteAllText(TempPath, JsonUtility.ToJson(Data, true));

            if (File.Exists(FilePath)) File.Replace(TempPath, FilePath, BackupPath);
            else File.Move(TempPath, FilePath);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            // Game tetap jalan walaupun disk penuh atau folder tidak bisa ditulis.
            Debug.LogWarning($"Progres tidak tersimpan: {error.Message}");
        }
    }

    private static SaveData Load()
    {
        SaveData loaded = LoadProgress();

        // Sekali saja: tutorial yang hilang karena aturan lama ditampilkan lagi.
        if (loaded.lessonRules < SaveData.CurrentLessonRules)
        {
            foreach (Lesson lesson in LessonLog.MustBeShown) loaded.lessons.Remove(lesson.ToString());
        }

        return loaded;
    }

    private static SaveData LoadProgress()
    {
        SaveData saved = Read(FilePath) ?? Read(BackupPath) ?? new SaveData();
        if (!saved.hasProgress || saved.level == SaveData.CurrentLevel) return saved;

        oldLevel = saved;

        // Level 1 punya tungku yang sama. Kindler dilanjutkan dari tungku terakhirnya, di letaknya yang baru.
        if (saved.level == 1 && saved.litBraziers.Count > 0)
        {
            SaveData moved = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(saved));
            moved.hasOldCheckpoint = true;
            return moved;
        }

        // Yang lebih lama lagi tidak dipakai, tetapi pengaturannya tetap.
        return KeepSettings(saved);
    }

    // Permainan baru, pengaturan lama.
    private static SaveData KeepSettings(SaveData old)
    {
        return new SaveData { volume = old.volume, musicVolume = old.musicVolume, vibration = old.vibration, hints = old.hints, reduceFlashes = old.reduceFlashes };
    }

    // Dipanggil dari Write, jadi membaca simpanan saja tidak pernah membuat file.
    private static void KeepOldLevel()
    {
        if (oldLevel == null) return;

        if (!File.Exists(OldLevelPath)) File.WriteAllText(OldLevelPath, JsonUtility.ToJson(oldLevel, true));
        oldLevel = null;
    }

    // null kalau filenya tidak ada atau isinya rusak.
    private static SaveData Read(string path)
    {
        if (!File.Exists(path)) return null;

        try
        {
            SaveData result = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (result == null) return null;

            result.volume = Mathf.Clamp01(result.volume);
            result.musicVolume = Mathf.Min(result.musicVolume, 1f);
            return result;
        }
        catch (Exception error) when (error is ArgumentException || error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogWarning($"Simpanan {Path.GetFileName(path)} tidak terbaca: {error.Message}");
            return null;
        }
    }
}
