using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;

public class ExportNaniNovelSpritesJSON : EditorWindow
{
    [MenuItem("Tools/Export NaniNovel Sprites JSON")]
    public static void ShowWindow()
    {
        GetWindow<ExportNaniNovelSpritesJSON>("Export NaniNovel Sprites JSON");
    }

    private GameObject targetPrefab;
    private string spriteExportFolder = "ExportedSprites";

    private void OnGUI()
    {
        targetPrefab = (GameObject)EditorGUILayout.ObjectField("Prefab", targetPrefab, typeof(GameObject), false);
        spriteExportFolder = EditorGUILayout.TextField("Sprite Export Folder", spriteExportFolder);

        if (targetPrefab != null && GUILayout.Button("Export JSON + Sprites"))
        {
            ExportPrefab(targetPrefab);
        }
    }

    void ExportPrefab(GameObject prefab)
    {
        if (!Directory.Exists(spriteExportFolder))
            Directory.CreateDirectory(spriteExportFolder);

        PrefabNode rootNode = Traverse(prefab.transform, spriteExportFolder);

        string json = JsonUtility.ToJson(rootNode, true);

        string path = EditorUtility.SaveFilePanel("Save JSON", "", prefab.name + "_sprites.json", "json");
        if (!string.IsNullOrEmpty(path))
        {
            File.WriteAllText(path, json);
            Debug.Log("JSON + Sprite export completed: " + path);
        }
    }

    PrefabNode Traverse(Transform t, string exportFolder)
    {
        PrefabNode node = new PrefabNode
        {
            name = t.name,
            position = t.localPosition,
            rotation = t.localRotation.eulerAngles,
            scale = t.localScale,
            visible = t.gameObject.activeSelf,
            spriteName = "",
            color = Color.white,
            sortingOrder = 0,
            sortingLayer = "Default",
            children = new List<PrefabNode>()
        };

        SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            node.spriteName = sr.sprite.name;
            node.color = sr.color;
            node.sortingOrder = sr.sortingOrder;
            node.sortingLayer = sr.sortingLayerName;

            // 导出 PNG
            Texture2D tex = ExtractSpriteTexture(sr.sprite);
            if (tex != null)
            {
                string path = Path.Combine(exportFolder, sr.sprite.name + ".png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
        }

        foreach (Transform child in t)
        {
            node.children.Add(Traverse(child, exportFolder));
        }

        return node;
    }

    Texture2D ExtractSpriteTexture(Sprite sprite)
    {
        try
        {
            Rect rect = sprite.rect;
            Texture2D tex = sprite.texture;
            Texture2D newTex = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, false);
            Color[] pixels = tex.GetPixels((int)rect.x, (int)rect.y, (int)rect.width, (int)rect.height);
            newTex.SetPixels(pixels);
            newTex.Apply();
            return newTex;
        }
        catch
        {
            Debug.LogWarning("Failed to extract sprite texture: " + sprite.name);
            return null;
        }
    }

    [System.Serializable]
    public class PrefabNode
    {
        public string name;
        public Vector3 position;
        public Vector3 rotation;
        public Vector3 scale;
        public bool visible;
        public string spriteName;
        public Color color;
        public int sortingOrder;
        public string sortingLayer;
        public List<PrefabNode> children;
    }
}
