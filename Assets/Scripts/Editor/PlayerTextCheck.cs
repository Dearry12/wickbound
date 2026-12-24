using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Memastikan semua teks pemain berbahasa Inggris dan hurufnya ada di font.
// Berjalan otomatis sebelum build: kalau ada yang salah, build dihentikan.
public class PlayerTextCheck : IPreprocessBuildWithReport
{
    private const string IndonesianWords =
        "yang|tidak|dan|dari|dengan|untuk|semua|tekan|mulai|lanjutkan|lanjut|keluar|jeda|bara|lilin|gerak|lompat|istirahat|nyalakan|" +
        "menyala|kembali|hapus|progres|selagi|dekat|jelaga|lempar|bakar|naik|terang|bekal|pulang|perlu|lagi|terbuang|aku|mau|spasi|" +
        "suara|musik|getaran|pengaturan|batal|musuh|cahaya|senjata|api|baru|tahan|serang";

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        List<string> problems = Find();
        if (problems.Count > 0) throw new BuildFailedException("Teks pemain bermasalah:\n" + string.Join("\n", problems));
    }

    [MenuItem("Wickbound/Periksa Teks Pemain")]
    public static void Check()
    {
        List<string> problems = Find();
        if (problems.Count == 0) Debug.Log("Teks pemain: semuanya bahasa Inggris dan hurufnya lengkap.");
        else Debug.LogError(string.Join("\n", problems));
    }

    public static List<string> Find()
    {
        var problems = new List<string>();

        foreach (TextId id in Enum.GetValues(typeof(TextId)))
        {
            string text;
            try { text = GameText.Get(id); }
            catch (KeyNotFoundException) { problems.Add($"{id}: belum punya teks"); continue; }

            CheckLanguage(id.ToString(), text, problems);
            foreach (char letter in text.Where(letter => !PixelText.HasLetter(letter)).Distinct()) problems.Add($"{id}: huruf '{letter}' tidak ada di font");
        }

        // Teks yang tertulis langsung di scene atau prefab.
        foreach (string path in Directory.GetFiles("Assets", "*.*", SearchOption.AllDirectories))
        {
            if (!path.EndsWith(".unity") && !path.EndsWith(".prefab")) continue;
            foreach (Match match in Regex.Matches(File.ReadAllText(path), @"m_Text: (.+)")) CheckLanguage(path, match.Groups[1].Value, problems);
        }

        return problems;
    }

    private static void CheckLanguage(string source, string text, List<string> problems)
    {
        foreach (Match match in Regex.Matches(text, $@"\b({IndonesianWords})\b", RegexOptions.IgnoreCase))
        {
            problems.Add($"{source}: kata \"{match.Value}\" di \"{text}\"");
        }
    }
}
