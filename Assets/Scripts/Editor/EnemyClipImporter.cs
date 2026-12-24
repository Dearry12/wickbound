using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Memotong lembar hasil Tools/Karakter/buat_karakter.py dan menyusunnya menjadi EnemyClips.
// Hanya berjalan di Editor. Jalankan lagi setiap kali modelnya dirender ulang.
public static class EnemyClipImporter
{
    private const string Folder = "Assets/Enemies/Sprites/";
    private const string DataFolder = "Assets/Enemies/";
    private const float PixelsPerUnit = 32f;

    // Bentuk JSON-nya, sama dengan yang ditulis buat_karakter.py.
    [Serializable]
    private class CharacterJson
    {
        public string name;
        public int cellX, cellY, footX, footY;
        public ClipJson[] clips;
    }

    [Serializable]
    private class ClipJson
    {
        public string name;
        public int frames;
        public bool loop;
        public float seconds, stride;
        public Vector2[] hands;
    }

    [MenuItem("Wickbound/Impor Gambar Musuh")]
    public static void Import()
    {
        foreach (string path in Directory.GetFiles(Folder, "*.json"))
        {
            var character = JsonUtility.FromJson<CharacterJson>(File.ReadAllText(path));
            foreach (ClipJson clip in character.clips) Slice(character, clip);

            // Yang hanya satu gambar diam (tudung, patung) dipakai langsung sebagai sprite.
            if (character.clips.Length > 1) SaveClips(character);
        }

        AssetDatabase.SaveAssets();
    }

    private static string SheetPath(CharacterJson character, ClipJson clip) => $"{Folder}{character.name}_{clip.name}.png";

    private static void Slice(CharacterJson character, ClipJson clip)
    {
        string path = SheetPath(character, clip);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 4096;

        // Kotak penuh, supaya ukuran gambar tudung tepat sama dengan hitbox-nya.
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        SpriteRect[] old = provider.GetSpriteRects();

        // Tudung ditempatkan di tengah gambarnya, yang lain di titik pijak.
        bool isHood = character.name == "tudung";
        var pivot = isHood ? new Vector2(0.5f, 0.5f)
            : new Vector2((float)character.footX / character.cellX, (float)character.footY / character.cellY);

        var rects = new SpriteRect[clip.frames];
        for (int i = 0; i < clip.frames; i++)
        {
            string name = $"{character.name}_{clip.name}_{i}";
            SpriteRect same = old.FirstOrDefault(item => item.name == name);
            rects[i] = new SpriteRect
            {
                name = name,
                rect = new Rect(i * character.cellX, 0, character.cellX, character.cellY),
                alignment = SpriteAlignment.Custom,
                pivot = pivot,
                spriteID = same != null ? same.spriteID : GUID.Generate() // ID lama dipertahankan
            };
        }

        provider.SetSpriteRects(rects);
        var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        names.SetNameFileIdPairs(rects.Select(item => new SpriteNameFileIdPair(item.name, item.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
    }

    private static void SaveClips(CharacterJson character)
    {
        string path = $"{DataFolder}{character.name}.asset";
        var data = AssetDatabase.LoadAssetAtPath<EnemyClips>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<EnemyClips>();
            AssetDatabase.CreateAsset(data, path);
        }

        data.Clips.Clear();
        foreach (ClipJson clip in character.clips)
        {
            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(SheetPath(character, clip)).OfType<Sprite>()
                .OrderBy(sprite => sprite.rect.x).ToArray();

            data.Clips.Add(new EnemyClip
            {
                name = clip.name, frames = frames, seconds = clip.seconds, loop = clip.loop, stride = clip.stride, hands = clip.hands
            });
        }

        EditorUtility.SetDirty(data);
    }
}
