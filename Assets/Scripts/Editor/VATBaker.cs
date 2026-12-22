using UnityEditor;
using UnityEngine;

public class VATBaker : EditorWindow
{
    private GameObject prefab;
    private AnimationClip animationClip;
    private int frameRate = 20;
    
    [MenuItem("Tools/VAT Baker")]
    public static void ShowWindow()
    {
        GetWindow<VATBaker>("VAT Baker");
    }
    
    private void OnGUI()
    {
        prefab = (GameObject)EditorGUILayout.ObjectField(
            "角色预制体",
            prefab,
            typeof(GameObject),
            false
        );

        animationClip = (AnimationClip)EditorGUILayout.ObjectField(
            "动画剪辑",
            animationClip,
            typeof(AnimationClip),
            false
        );
        
        frameRate = EditorGUILayout.IntField("采样率", frameRate);
        
        if (GUILayout.Button("烘焙动画"))
        {
            Bake();
        }
    }
    
    private void Bake()
    {
        #region 检验是否非法
        if (prefab == null || animationClip == null)
        {
            Debug.LogError("预制体或动画剪辑为空");
            return;
        }
        
        if (frameRate <= 0 || animationClip.length <= 0)
        {
            Debug.LogError("采样率和动画时长必须大于0");
            return;
        }
        #endregion

        GameObject instance = Instantiate(prefab);
        instance.hideFlags = HideFlags.HideAndDontSave;
        Mesh bakedMesh = new Mesh { name = "VAT Temporary Mesh" };
        try
        {
            BakeClip(instance, bakedMesh);
        }
        finally
        {
            DestroyImmediate(bakedMesh);
            DestroyImmediate(instance);
        }
    }

    private void BakeClip(GameObject instance, Mesh bakedMesh)
    {
        #region 获取网格
        SkinnedMeshRenderer fieldRenderer = null;
        SkinnedMeshRenderer[] renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (SkinnedMeshRenderer renderer in renderers)
        {
            if (renderer.name == "Field")
            {
                fieldRenderer = renderer;
            }
        }
        
        if (fieldRenderer == null || fieldRenderer.sharedMesh == null)
        {
            Debug.LogError("没有找到 Field 网格");
            return;
        }
        #endregion
        
        #region 获取每帧的顶点信息
        // 循环动画在末尾接回首帧，非循环动画额外保存结束姿势。
        int intervalCount = Mathf.CeilToInt(animationClip.length * frameRate);
        int sumFrames = animationClip.isLooping ? intervalCount : intervalCount + 1;
        
        //获取动画组件
        Animator animator = instance.GetComponentInChildren<Animator>();
        if (animator == null)
        {
            Debug.LogError("预制体中没有找到 Animator");
            return;
        }
        animator.enabled = false;
        
        int vertexCount = fieldRenderer.sharedMesh.vertexCount;
        Vector3[][] frameVertices = new Vector3[sumFrames][];//所有帧的顶点容器
        Color[] normalPixels = new Color[vertexCount * sumFrames];
        
        for (int frame = 0; frame < sumFrames; frame++)
        {
            float sampleTime = frame == intervalCount ? animationClip.length : (float)frame / frameRate;

            animationClip.SampleAnimation(
                instance,
                sampleTime
            );

            fieldRenderer.BakeMesh(bakedMesh);

            Vector3[] normals = bakedMesh.normals;
            if (bakedMesh.vertexCount != vertexCount || normals.Length != vertexCount)
            {
                Debug.LogError($"第{frame}帧的顶点或法线数量与 Field 网格不一致");
                return;
            }
            frameVertices[frame] = bakedMesh.vertices;

            // 法线和位置共用同一行、同一列。单位法线各分量从 [-1,1] 映射到 [0,1]。
            for (int vertex = 0; vertex < vertexCount; vertex++)
            {
                Vector3 n = normals[vertex].normalized;
                if (n == Vector3.zero)
                {
                    Debug.LogError($"第{frame}帧的顶点{vertex}缺少有效法线");
                    return;
                }

                normalPixels[frame * vertexCount + vertex] = new Color(
                    n.x * 0.5f + 0.5f,
                    n.y * 0.5f + 0.5f,
                    n.z * 0.5f + 0.5f,
                    1f
                );
            }
        }
        #endregion

        #region 归一化网格顶点
        Vector3 minPosition = new Vector3(
            float.PositiveInfinity,
            float.PositiveInfinity,
            float.PositiveInfinity
        );

        Vector3 maxPosition = new Vector3(
            float.NegativeInfinity,
            float.NegativeInfinity,
            float.NegativeInfinity
        );
        
        for (int frame = 0; frame < frameVertices.Length; frame++)
        {
            Vector3[] vertices = frameVertices[frame];

            for (int vertex = 0; vertex < vertices.Length; vertex++)
            {
                Vector3 position = vertices[vertex];

                minPosition = Vector3.Min(
                    minPosition,
                    position
                );

                maxPosition = Vector3.Max(
                    maxPosition,
                    position
                );
            }
        }
        
        //计算范围大小
        Vector3 positionRange = maxPosition - minPosition;
        positionRange.x = Mathf.Max(positionRange.x, 0.000001f);
        positionRange.y = Mathf.Max(positionRange.y, 0.000001f);
        positionRange.z = Mathf.Max(positionRange.z, 0.000001f);
        
        Vector3[][] normalizedVertices = new Vector3[frameVertices.Length][];//归一化后的顶点数组
        for (int frame = 0; frame < frameVertices.Length; frame++)
        {
            Vector3[] sourceVertices = frameVertices[frame];

            Vector3[] targetVertices = new Vector3[sourceVertices.Length];

            for (int vertex = 0; vertex < sourceVertices.Length; vertex++)
            {
                Vector3 position = sourceVertices[vertex];

                Vector3 normalized =
                    new Vector3(
                        (position.x - minPosition.x) / positionRange.x,
                        (position.y - minPosition.y) / positionRange.y,
                        (position.z - minPosition.z) / positionRange.z
                    );

                targetVertices[vertex] = normalized;
            }

            normalizedVertices[frame] = targetVertices;
        }
        #endregion

        #region 将顶点信息作为像素颜色写到纹理中
        int frameCount = normalizedVertices.Length;
        
        //创建像素数组
        Color[] pixels = new Color[vertexCount * frameCount];
        
        //将顶点写入像素
        for (int frame = 0; frame < frameCount; frame++)
        {
            Vector3[] vertices =
                normalizedVertices[frame];

            for (int vertex = 0; vertex < vertexCount; vertex++)
            {
                Vector3 position =
                    vertices[vertex];

                int pixelIndex =
                    frame * vertexCount + vertex;

                pixels[pixelIndex] =
                    new Color(
                        position.x,
                        position.y,
                        position.z,
                        1f
                    );
            }
        }
        
        string folderPath =
            "Assets/ArtRes/Models/LabDuo/VAT";

        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder(
                "Assets/ArtRes/Models/LabDuo",
                "VAT"
            );
        }
        
        string basePath = folderPath + "/" + prefab.name + "_" + animationClip.name + "_VAT";
        Texture2D vatTexture = SaveTexture(basePath + ".asset", vertexCount, frameCount, pixels);
        Texture2D normalTexture = SaveTexture(basePath + "_Normal.asset", vertexCount, frameCount, normalPixels);
        #endregion

        #region 创建配置对象
        VATClipData config = CreateInstance<VATClipData>();
        config.positionTexture = vatTexture;
        config.normalTexture = normalTexture;
        config.minPosition = minPosition;
        config.positionRange = positionRange;
        config.frameCount = sumFrames;
        config.vertexCount = vertexCount;
        config.duration = animationClip.length;
        config.sampleRate = frameRate;
        
        //保存配置文件
        string configPath = AssetDatabase.GenerateUniqueAssetPath(basePath + "_Config.asset");
        AssetDatabase.CreateAsset(config, configPath);
        Debug.Log($"VAT 位置和法线已烘焙，尺寸 {vertexCount} × {frameCount}，配置 {configPath}", config);
        #endregion
    }

    private static Texture2D SaveTexture(string path, int width, int height, Color[] pixels)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point,
            anisoLevel = 0
        };
        texture.SetPixels(pixels);
        texture.Apply(false, false);
        AssetDatabase.CreateAsset(texture, AssetDatabase.GenerateUniqueAssetPath(path));
        return texture;
    }
}
