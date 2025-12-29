using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

public class PrefabJsonExporter : EditorWindow
{
    // ======================================================================
    // JSON 数据结构定义 (所有字段必须是 public)
    // ======================================================================

    [System.Serializable]
    public class Vec3
    {
        public float x;
        public float y;
        public float z;

        // 构造函数：对坐标进行四舍五入以解决高精度浮点数问题
        public Vec3(Vector3 v, int decimals = 4)
        {
            x = (float)System.Math.Round(v.x, decimals);
            y = (float)System.Math.Round(v.y, decimals);
            z = (float)System.Math.Round(v.z, decimals);
        }
    }

    [System.Serializable]
    public class ColorData
    {
        public float r;
        public float g;
        public float b;
        public float a;

        public ColorData(Color c)
        {
            r = c.r;
            g = c.g;
            b = c.b;
            a = c.a;
        }
    }

    [System.Serializable]
    public class RectData
    {
        public float x;
        public float y;
        public float w;
        public float h;

        public RectData(Rect r)
        {
            x = r.x;
            y = r.y;
            w = r.width;
            h = r.height;
        }
    }

    [System.Serializable]
    public class SpriteMetaData // 集中 Sprite 绘制所需数据
    {
        public string spriteName;
        public RectData rect;
        public Vec3 pivot;
        public float pixelsPerUnit;
        
        // 构造函数：提取 Sprite 的所有关键信息
        public SpriteMetaData(SpriteRenderer sr)
        {
            Sprite s = sr.sprite;
            spriteName = s.name;
            
            // 纹理裁剪矩形
            rect = new RectData(s.rect); 
            
            // Pivot点，已转换为 Unity 单位
            pivot = new Vec3(s.pivot / s.pixelsPerUnit); 
            
            // 像素与单位的比例
            pixelsPerUnit = s.pixelsPerUnit;
        }
    }

    [System.Serializable]
    public class NodeData
    {
        public string name;
        
        // 变换信息 (Local Position/Rotation/Scale)
        public Vec3 position;
        public Vec3 rotation;
        public Vec3 scale;
        
        // 渲染器通用信息
        public bool visible;
        public ColorData color;
        public int sortingOrder;
        public string sortingLayer;

        // Sprite 绘制信息，如果没有 SpriteRenderer，此字段将为null
        public SpriteMetaData spriteData; 

        public List<NodeData> children = new List<NodeData>();
    }

    // ======================================================================
    // 菜单项和导出逻辑
    // ======================================================================

    [MenuItem("Tools/Export/Export Selected Sprite Prefab to JSON")]
    public static void ExportPrefabToJson()
    {
        GameObject selectedObject = Selection.activeGameObject;
        
        if (selectedObject == null || !PrefabUtility.IsPartOfPrefabAsset(selectedObject))
        {
            EditorUtility.DisplayDialog("导出失败", "请在 Project 视图中选中一个 Prefab 资源。", "确定");
            return;
        }

        string assetPath = AssetDatabase.GetAssetPath(selectedObject);
        // 使用 LoadPrefabContents 避免污染场景
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(assetPath);
        
        NodeData rootNode = null;
        try
        {
            // 递归遍历并提取数据
            rootNode = ProcessTransformRecursive(prefabRoot.transform);
        }
        finally
        {
            // 确保在任何情况下都卸载内容
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }

        if (rootNode == null)
        {
            EditorUtility.DisplayDialog("导出失败", "无法处理 Prefab 内容。", "确定");
            return;
        }

        // 序列化为 JSON 字符串 (美观打印)
        string json = JsonUtility.ToJson(rootNode, true);

        // 保存到文件
        string fileName = $"{selectedObject.name}.json";
        // 导出到项目文件夹根目录
        string filePath = Path.Combine(Application.dataPath, "..", fileName);
        
        try
        {
            File.WriteAllText(filePath, json);
            EditorUtility.DisplayDialog("导出成功", $"Prefab 数据已导出到:\n{filePath}", "确定");
            Debug.Log($"Exported JSON to: {filePath}");
        }
        catch (System.Exception e)
        {
            EditorUtility.DisplayDialog("保存文件失败", $"无法保存文件: {e.Message}", "确定");
        }
    }

    /// <summary>
    /// 递归遍历 Transform 层次结构，并提取数据。
    /// </summary>
    private static NodeData ProcessTransformRecursive(Transform t)
    {
        SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
        
        // 默认值
        bool isVisible = t.gameObject.activeSelf;
        ColorData nodeColor = new ColorData(Color.white);
        int nodeSortingOrder = 0;
        string nodeSortingLayer = "Default";

        // 如果有 SpriteRenderer，使用其数据覆盖默认值
        if (sr != null)
        {
            isVisible = sr.enabled;
            nodeColor = new ColorData(sr.color);
            nodeSortingOrder = sr.sortingOrder;
            nodeSortingLayer = sr.sortingLayerName;
        }

        NodeData nodeData = new NodeData
        {
            name = t.gameObject.name,
            
            // 坐标和旋转不进行 Y 轴反转，并使用四舍五入
            position = new Vec3(t.localPosition), 
            rotation = new Vec3(t.localEulerAngles),
            scale = new Vec3(t.localScale),
            
            // 渲染信息
            visible = isVisible,
            color = nodeColor,
            sortingOrder = nodeSortingOrder,
            sortingLayer = nodeSortingLayer,
            
            // 提取完整的 Sprite 绘制信息
            spriteData = (sr != null && sr.sprite != null) ? new SpriteMetaData(sr) : null
        };

        // 递归处理所有子对象
        for (int i = 0; i < t.childCount; i++)
        {
            nodeData.children.Add(ProcessTransformRecursive(t.GetChild(i)));
        }

        return nodeData;
    }
}