using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Mengubah kindler_anchors.json (satuan piksel) menjadi KindlerAnchorData (satuan unit).
// Hanya berjalan di Editor, tidak ikut masuk ke game.
public static class KindlerAnchorImporter
{
    private const string Folder = "Assets/Kindler/";
    private const string JsonPath = Folder + "kindler_anchors.json";
    private const string DataPath = Folder + "KindlerAnchors.asset";
    private const float PixelsPerUnit = 32f;

    // Di frame ini tubuh berupa genangan, jadi senjata, syal, dan api belum ada.
    private static readonly HashSet<string> PuddleFrames = new HashSet<string>
    {
        "body_form_f1", "body_form_f2", "body_form_f3",
        "body_death_f3", "body_death_f4", "body_death_f5"
    };

    [MenuItem("Wickbound/Impor Anchor Kindler")]
    public static void Import()
    {
        JObject json = JObject.Parse(File.ReadAllText(JsonPath));
        SetPivots(json, "weapon_", "weapons_", "Grip");
        SetPivots(json, "scarf_tail_", "scarf_tail_", "Base");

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
        AssetDatabase.SaveAssets();
        Debug.Log($"Anchor Kindler: {bodies.Count} frame badan dan {heads.Count} kepala diimpor.");
    }

    private static BodyAnchor ReadBody(string name, JToken value)
    {
        // "body_idle_f1" berasal dari file yang namanya diawali "body_idle_".
        string sheet = name.Substring(0, name.LastIndexOf('f'));
        Vector2 head = Pixel(value["HeadAnchor"]);
        Vector2 hand = Pixel(value["HandAnchor"]);
        JToken angle = value["weapon_angle"];

        // Kanvas badan 64 x 64 dengan pivot tengah bawah. Y di JSON dihitung dari atas.
        return new BodyAnchor
        {
            sprite = FindSprite(sheet, value["cell"]),
            head = new Vector2(head.x - 32f, 60f - head.y) / PixelsPerUnit,
            hand = new Vector2(hand.x - 31.5f, 63.5f - hand.y) / PixelsPerUnit,
            hasWeaponAngle = angle != null,
            weaponAngle = angle != null ? (float)angle : 0f,
            isPuddle = PuddleFrames.Contains(name)
        };
    }

    private static HeadAnchor ReadHead(JToken value)
    {
        Vector2 eyes = Pixel(value["EyeAnchor"]);
        Vector2 wick = Pixel(value["WickTip"]);

        // Kanvas kepala 32 x 32 dengan pivot tengah bawah.
        return new HeadAnchor
        {
            sprite = FindSprite("head_", value["cell"]),
            eyes = new Vector2(eyes.x - 16f, 31.5f - eyes.y) / PixelsPerUnit,
            wickTip = new Vector2(wick.x - 16f, 31f - wick.y) / PixelsPerUnit
        };
    }

    // Memindahkan pivot ke titik pegangan, supaya sprite menempel dan berputar di titik itu.
    private static void SetPivots(JObject json, string entryPrefix, string filePrefix, string pointName)
    {
        string path = Directory.GetFiles(Folder, filePrefix + "*.png").Single();
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var factories = new SpriteDataProviderFactories();
        factories.Init();
        ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        SpriteRect[] rects = provider.GetSpriteRects();

        foreach (JProperty entry in json.Properties().Where(item => item.Name.StartsWith(entryPrefix)))
        {
            float x = (float)entry.Value["cell"][0];
            SpriteRect rect = rects.Single(item => Mathf.Approximately(item.rect.x, x));
            Vector2 point = Pixel(entry.Value[pointName]);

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
