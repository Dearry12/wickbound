using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Mengubah kindler_anchors.json (satuan piksel) menjadi KindlerAnchorData (satuan unit).
// Hanya berjalan di Editor, tidak ikut masuk ke game.
public static class KindlerAnchorImporter
{
    private const string Folder = "Assets/Kindler/";
    private const string JsonPath = Folder + "kindler_anchors.json";
    private const string DataPath = Folder + "KindlerAnchors.asset";
    private const float PixelsPerUnit = PixelArt.Detail;

    private const int BodyCell = 128;
    private const float BodyHalf = BodyCell / 2f;

    // Satu gerakan badan: frame ke berapa saja dari lembarnya, dan pada detik ke berapa masing-masing tampil.
    private class Motion
    {
        public string Name, Sheet;
        public int First;
        public int[] Frames;
        public float[] Times;
        public float Length;
        public bool Loops;
    }

    // Tebasan: 0,03 detik ancang-ancang, lalu langsung frame kena dengan tangan terjulur, lalu ditahan.
    private static readonly Motion[] Motions =
    {
        Even("Idle", "idle", 8, 0.8f, true), Even("Walk", "walk", 10, 0.6f, true), Even("Run", "run", 10, 0.45f, true),
        Even("Fall", "fall", 4, 0.32f, true), Even("Form", "form", 10, 0.48f, false), Even("Death", "death", 10, 0.5f, false),
        new Motion { Name = "Jump", Sheet = "jump", Frames = new[] { 1, 2, 3, 4, 5 }, Times = new[] { 0f, 0.03f, 0.08f, 0.2f, 0.36f }, Length = 0.5f },
        new Motion { Name = "Land", Sheet = "land", Frames = new[] { 0, 1, 0, 2 }, Times = new[] { 0f, 0.02f, 0.09f, 0.12f }, Length = 0.14f },
        new Motion { Name = "Dash", Sheet = "dash", Frames = new[] { 0, 1, 2, 3 }, Times = new[] { 0f, 0.02f, 0.08f, 0.14f }, Length = 0.18f },
        new Motion { Name = "Hurt", Sheet = "hurt", Frames = new[] { 1, 2, 3 }, Times = new[] { 0f, 0.06f, 0.11f }, Length = 0.16f },
        new Motion { Name = "Strike1", Sheet = "strike", First = 0, Frames = new[] { 1, 2, 3, 4, 5, 6 }, Times = new[] { 0f, 0.02f, 0.03f, 0.08f, 0.14f, 0.19f }, Length = 0.25f },
        new Motion { Name = "Strike2", Sheet = "strike", First = 8, Frames = new[] { 1, 3, 4, 5, 6, 7 }, Times = new[] { 0f, 0.02f, 0.03f, 0.08f, 0.13f, 0.19f }, Length = 0.25f },
        new Motion { Name = "Strike3", Sheet = "strike", First = 16, Frames = new[] { 1, 3, 4, 5, 6, 7 }, Times = new[] { 0f, 0.02f, 0.03f, 0.08f, 0.14f, 0.2f }, Length = 0.25f }
    };

    private static Motion Even(string name, string sheet, int count, float length, bool loops)
    {
        return new Motion
        {
            Name = name, Sheet = sheet, Length = length, Loops = loops,
            Frames = Enumerable.Range(0, count).ToArray(),
            Times = Enumerable.Range(0, count).Select(i => i * length / count).ToArray()
        };
    }

    [MenuItem("Wickbound/Impor Anchor Kindler")]
    public static void Import()
    {
        JObject json = JObject.Parse(File.ReadAllText(JsonPath));
        foreach (string path in Directory.GetFiles(Folder, "body_*.png")) SliceBody(path);
        SetPivots(json, "weapon_", "weapons_", "Grip");
        SetPivots(json, "scarf_tail_", "scarf_tail_", "Base");
        SetPivots(json, "eyes_", "eyes_", "pivot");
        SetPivots(json, "head_", "head_", null);
        foreach (string path in Directory.GetFiles(Folder, "fx_fire_*.png")) SliceFire(path);

        var bodies = new List<BodyAnchor>();
        var heads = new List<HeadAnchor>();

        foreach (JProperty entry in json.Properties())
        {
            if (entry.Name.StartsWith("body_")) bodies.Add(ReadBody(entry.Name, entry.Value));
            else if (entry.Name.StartsWith("head_")) heads.Add(ReadHead(entry.Value));
        }

        // Aset lama diisi ulang, bukan dibuat baru, supaya referensi di scene tidak putus.
        var data = AssetDatabase.LoadAssetAtPath<KindlerAnchorData>(DataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<KindlerAnchorData>();
            AssetDatabase.CreateAsset(data, DataPath);
        }

        data.bodies = bodies.ToArray();
        data.heads = heads.ToArray();
        EditorUtility.SetDirty(data);
        foreach (Motion motion in Motions) SaveMotion(motion);
        AssetDatabase.SaveAssets();
        Debug.Log($"Anchor Kindler: {bodies.Count} frame badan dan {heads.Count} kepala diimpor.");
    }

    private static BodyAnchor ReadBody(string name, JToken value)
    {
        // "body_idle_f1" berasal dari file yang namanya diawali "body_idle_".
        string sheet = name.Substring(0, name.LastIndexOf('f'));
        Vector2 head = Pixel(value["HeadAnchor"]);
        Vector2 hand = Pixel(value["HandAnchor"]);
        Vector2 off = Pixel(value["OffAnchor"]);
        JToken angle = value["weapon_angle"];

        // Kanvas badan 128 x 128 dengan pivot tengah bawah. Y di JSON dihitung dari atas.
        return new BodyAnchor
        {
            sprite = FindSprite(sheet, value["cell"]),
            head = new Vector2(head.x - BodyHalf, BodyCell - 8f - head.y) / PixelsPerUnit,
            hand = Center(hand),
            offHand = Center(off),
            hasWeaponAngle = angle != null,
            weaponAngle = angle != null ? (float)angle : 0f,
            headAngle = value["head_angle"] != null ? (float)value["head_angle"] : 0f,
            isPuddle = value["puddle"] != null
        };
    }

    // Tengah piksel, dihitung dari pivot tengah bawah.
    private static Vector2 Center(Vector2 pixel)
    {
        return new Vector2(pixel.x + 0.5f - BodyHalf, BodyCell - 0.5f - pixel.y) / PixelsPerUnit;
    }

    // Memotong satu lembar badan menjadi kotak 128 x 128 dengan pivot tengah bawah.
    private static void SliceBody(string path)
    {
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 8192; // lembar tebasan selebar 24 frame

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        SpriteRect[] old = provider.GetSpriteRects();

        importer.GetSourceTextureWidthAndHeight(out int width, out _);
        var rects = new SpriteRect[width / BodyCell];
        for (int i = 0; i < rects.Length; i++)
        {
            string name = $"{Path.GetFileNameWithoutExtension(path)}_{i}";
            SpriteRect same = old.FirstOrDefault(item => item.name == name);
            rects[i] = new SpriteRect
            {
                name = name,
                rect = new Rect(i * BodyCell, 0, BodyCell, BodyCell),
                alignment = SpriteAlignment.BottomCenter,
                pivot = new Vector2(0.5f, 0f),
                spriteID = same != null ? same.spriteID : GUID.Generate() // nomor lama dipakai lagi, supaya referensinya tidak putus
            };
        }

        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
            .SetNameFileIdPairs(rects.Select(item => new SpriteNameFileIdPair(item.name, item.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
    }

    // Mengisi ulang klip yang sudah ada. State baru ditambahkan ke controller kalau belum ada.
    private static void SaveMotion(Motion motion)
    {
        string sheet = Directory.GetFiles(Folder, $"body_{motion.Sheet}_*.png").Single();
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(sheet).OfType<Sprite>().OrderBy(sprite => sprite.rect.x).ToArray();

        List<ObjectReferenceKeyframe> keys = motion.Frames
            .Select((frame, i) => new ObjectReferenceKeyframe { time = motion.Times[i], value = sprites[motion.First + frame] }).ToList();
        keys.Add(new ObjectReferenceKeyframe { time = motion.Length - 0.01f, value = keys[keys.Count - 1].value });

        string path = $"{Folder}Kindler_{motion.Name}.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.frameRate = 100f;
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = motion.Loops;
        settings.stopTime = motion.Length;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "KindlerVisual.controller");
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        if (machine.states.All(state => state.state.name != clip.name)) machine.AddState(clip.name).motion = clip;
    }

    private static HeadAnchor ReadHead(JToken value)
    {
        Vector2 eyes = Pixel(value["EyeAnchor"]);
        Vector2 wick = Pixel(value["WickTip"]);

        // Kanvas kepala 64 x 64 dengan pivot tengah bawah.
        return new HeadAnchor
        {
            sprite = FindSprite("head_", value["cell"]),
            eyes = new Vector2(eyes.x + 0.5f - 32f, 63.5f - eyes.y) / PixelsPerUnit,
            wickTip = new Vector2(wick.x + 0.5f - 32f, 62f - wick.y) / PixelsPerUnit
        };
    }

    // Kotak potongannya mengikuti "cell" di JSON. Nomor spritenya tetap, supaya referensi di scene tidak putus.
    // Memindahkan pivot ke titik pegangan, supaya sprite menempel dan berputar di titik itu.
    private static void SetPivots(JObject json, string entryPrefix, string filePrefix, string pointName)
    {
        string path = Directory.GetFiles(Folder, filePrefix + "*.png").Single();
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.spritePixelsPerUnit = PixelsPerUnit;
        var factories = new SpriteDataProviderFactories();
        factories.Init();
        ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        SpriteRect[] rects = provider.GetSpriteRects().OrderBy(item => item.rect.x).ToArray();
        JProperty[] entries = json.Properties().Where(item => item.Name.StartsWith(entryPrefix))
            .OrderBy(item => (float)item.Value["cell"][0]).ToArray();
        if (rects.Length != entries.Length) throw new InvalidDataException($"{path}: {rects.Length} potongan, {entries.Length} di JSON");

        for (int i = 0; i < entries.Length; i++)
        {
            JToken cell = entries[i].Value["cell"];
            SpriteRect rect = rects[i];
            rect.rect = new Rect((float)cell[0], 0f, (float)cell[2], (float)cell[3]);
            if (pointName == null) continue; // pivotnya sudah benar, di tengah bawah

            Vector2 point = Pixel(entries[i].Value[pointName]);

            // Tengah piksel (+0,5), dan Y dibalik karena JSON menghitung dari atas.
            rect.alignment = SpriteAlignment.Custom;
            rect.pivot = new Vector2(
                (point.x + 0.5f) / rect.rect.width,
                (rect.rect.height - point.y - 0.5f) / rect.rect.height);
        }

        provider.SetSpriteRects(rects);
        provider.Apply();
        importer.SaveAndReimport();
    }

    // Lembar api selalu 4 x 2 potongan, jadi kotaknya cukup dihitung dari ukuran gambarnya.
    private static void SliceFire(string path)
    {
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.spritePixelsPerUnit = PixelsPerUnit;
        var factories = new SpriteDataProviderFactories();
        factories.Init();
        ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        SpriteRect[] rects = provider.GetSpriteRects().OrderByDescending(item => item.rect.y).ThenBy(item => item.rect.x).ToArray();
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);

        for (int i = 0; i < rects.Length; i++)
        {
            rects[i].rect = new Rect(i % 4 * width / 4, i < 4 ? height / 2 : 0, width / 4, height / 2);
        }

        provider.SetSpriteRects(rects);
        provider.Apply();
        importer.SaveAndReimport();
    }

    // Mencari potongan sprite yang letaknya sama dengan "cell" di JSON.
    private static Sprite FindSprite(string filePrefix, JToken cell)
    {
        string path = Directory.GetFiles(Folder, filePrefix + "*.png").Single();
        float x = (float)cell[0];

        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .Single(sprite => Mathf.Approximately(sprite.rect.x, x));
    }

    private static Vector2 Pixel(JToken pair)
    {
        return new Vector2((float)pair[0], (float)pair[1]);
    }
}
