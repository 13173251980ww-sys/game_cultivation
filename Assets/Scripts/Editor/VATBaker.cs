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
            Debug.LogError("预制体或动画剪辑未空");
            return;
        }
        
        if (frameRate <= 0)
        {
            Debug.LogError("采样率必须大于0");
            return;
        }
        #endregion

        #region 获取网格
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        SkinnedMeshRenderer fieldRenderer = null;
        SkinnedMeshRenderer[] renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (SkinnedMeshRenderer renderer in renderers)
        {
            if (renderer.name == "Field")
            {
                fieldRenderer = renderer;
            }
        }
        
        if (fieldRenderer == null)
        {
            Debug.LogError("没有找到 Field 网格");
            DestroyImmediate(instance);
            return;
        }
        #endregion
        
        #region 获取每帧的顶点信息
        //计算动画总帧数
        int sumFrames = Mathf.CeilToInt(
            animationClip.length * frameRate
        );
        
        //获取动画组件
        Animator animator = instance.GetComponentInChildren<Animator>();
        if (animator == null)
        {
            Debug.LogError("预制体中没有找到 Animator");
            DestroyImmediate(instance);
            return;
        }
        animator.enabled = false;
        
        Mesh bakedMesh = new Mesh();
        bakedMesh.name = "VAT Temporary Mesh";
        Vector3[][] frameVertices = new Vector3[sumFrames][];//所有帧的顶点容器
        
        for (int frame = 0; frame < sumFrames; frame++)
        {
            float sampleTime = (float)frame / frameRate;

            animationClip.SampleAnimation(
                instance,
                sampleTime
            );

            fieldRenderer.BakeMesh(bakedMesh);

            Vector3[] vertices = bakedMesh.vertices;

            frameVertices[frame] = vertices;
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
        int vertexCount = normalizedVertices[0].Length;
        //创建 VAT 纹理
        Texture2D vatTexture =
            new Texture2D(
                vertexCount,
                frameCount,
                TextureFormat.RGBAHalf,
                false,
                true
            );
        
        vatTexture.wrapMode = TextureWrapMode.Clamp;
        vatTexture.filterMode = FilterMode.Point;
        vatTexture.anisoLevel = 0;
        
        //创建像素数组
        Color[] pixels = new Color[vertexCount * frameCount];
        
        //将顶点写入像素
        for (int frame = 0; frame < frameCount; frame++)
        {
            Vector3[] vertices =
                normalizedVertices[frame];

            if (vertices.Length != vertexCount)
            {
                Debug.LogError(
                    $"第{frame}帧的顶点数量不一致"
                );

                DestroyImmediate(vatTexture);
                return;
            }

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
        
        vatTexture.SetPixels(pixels);
        vatTexture.Apply(false, false);
        
        vatTexture.name = prefab.name + "_" + animationClip.name + "_VAT";
        
        string folderPath =
            "Assets/ArtRes/Models/LabDuo/VAT";

        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder(
                "Assets/ArtRes/Models/LabDuo",
                "VAT"
            );
        }
        
        string assetPath =
            folderPath + "/" + vatTexture.name + ".asset";

        assetPath = AssetDatabase.GenerateUniqueAssetPath(assetPath);
        
        AssetDatabase.CreateAsset(
            vatTexture,
            assetPath
        );

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        #endregion

        #region 创建配置对象
        VATClipData config = CreateInstance<VATClipData>();
        config.positionTexture = vatTexture;
        config.minPosition = minPosition;
        config.positionRange = positionRange;
        config.frameCount = sumFrames;
        config.vertexCount = vertexCount;
        config.duration = animationClip.length;
        config.sampleRate = frameRate;
        
        //保存配置文件
        string configPath = folderPath + "/" + vatTexture.name + "_Config.asset";
        configPath = AssetDatabase.GenerateUniqueAssetPath(configPath);
        AssetDatabase.CreateAsset(config, configPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        #endregion
        
        DestroyImmediate(bakedMesh);
        DestroyImmediate(instance);
    }
}
