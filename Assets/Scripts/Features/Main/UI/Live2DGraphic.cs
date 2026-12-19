using System;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework.MotionFade;
using UnityEngine;
using UnityEngine.UI;

/// <summary>用于单图集、普通混合、固定绘制顺序的 Cubism 模型。直接绘制到 UGUI，不占用场景相机。</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class Live2DGraphic : MaskableGraphic
{
    [SerializeField] private CubismMoc moc;
    [SerializeField] private Texture2D atlas;
    [SerializeField] private CubismFadeMotionData idle;
    private CubismParameter[] targets;

    private CubismModel model;
    private Mesh uiMesh;
    private Vector3[] positions;
    private Color32[] colors;
    private CubismDynamicDrawableData[] drawables;
    private float elapsed;
    private float canvasAspect, units;
    private CubismParameter mouthOpen, mouthForm;
    private float responseStart, responseDuration, expression;

    public override Texture mainTexture => atlas != null ? atlas : Texture2D.whiteTexture;
    internal bool HasFrame { get; private set; }

    internal void React(int length, int delta)
    {
        responseStart = Time.unscaledTime;
        responseDuration = Mathf.Clamp(length * .11f, .72f, 2.35f);
        expression = delta < 0 ? -.4f : delta > 0 ? .85f : .36f;
    }

    internal bool TrySetModel(CubismMoc nextMoc, Texture2D nextAtlas, CubismFadeMotionData nextIdle)
    {
        if (nextMoc == null || nextAtlas == null || nextIdle == null)
            return false;
        if (moc == nextMoc && atlas == nextAtlas && idle == nextIdle)
            return true;

        // 每套服装的网格、UV 和参数对象都属于各自的模型，只保留待机动作的时间。
        if (model != null)
        {
            model.OnDynamicDrawableData -= OnModelUpdated;
            model.gameObject.SetActive(false);
            Destroy(model.gameObject);
            model = null;
        }
        ReleaseMesh();
        targets = null;
        mouthOpen = mouthForm = null;
        responseDuration = 0;
        moc = nextMoc;
        atlas = nextAtlas;
        idle = nextIdle;
        if (isActiveAndEnabled)
        {
            RefreshModel();
            SetAllDirty();
        }
        return true;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        RefreshModel();
    }

    protected override void OnDisable()
    {
        HasFrame = false;
        base.OnDisable();
    }

    private void RefreshModel()
    {
        if (!Application.isPlaying || moc == null)
            return;

        if (model == null)
        {
            model = CubismModel.InstantiateFrom(moc);
            model.transform.SetParent(transform, false);
            model.OnDynamicDrawableData += OnModelUpdated;
            if (idle != null)
            {
                var parameters = model.Parameters;
                targets = new CubismParameter[idle.ParameterIds.Length];
                for (int i = 0; i < targets.Length; i++)
                {
                    string id = idle.ParameterIds[i];
                    targets[i] = Array.Find(parameters, p => p.Id == id);
                    if (id == "ParamMouthOpenY") mouthOpen = targets[i];
                    if (id == "ParamMouthForm") mouthForm = targets[i];
                }
            }
        }

        SampleIdle();
        model.ForceUpdateNow();
    }

    private void LateUpdate()
    {
        if (model == null || idle == null || idle.MotionLength <= 0f)
            return;

        elapsed = (elapsed + Time.unscaledDeltaTime) % idle.MotionLength;
        SampleIdle();
    }

    private void SampleIdle()
    {
        if (targets == null)
            return;

        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null)
                targets[i].Value = idle.ParameterCurves[i].Evaluate(elapsed);
        }

        // 保留待机和眨眼，只叠加说话口型。语音抵达后由实际音量控制开口。
        if (mouthOpen == null || mouthForm == null) return;
        float t = Time.unscaledTime - responseStart;
        float weight = Mathf.Clamp01(Mathf.Min(t / .14f, (responseDuration - t) / .24f));
        float opening = .18f + .14f * Mathf.Sin(t * 22) + .065f * Mathf.Sin(t * 37);
        if (AIAudioPlayer.Speaking)
        {
            opening = AIAudioPlayer.MouthOpen;
            weight = 1;
        }
        mouthOpen.Value = Mathf.Lerp(mouthOpen.Value, Mathf.Max(0, opening), weight);
        mouthForm.Value = Mathf.Lerp(mouthForm.Value, expression, weight);
    }

    private void OnModelUpdated(CubismModel sender, CubismDynamicDrawableData[] data)
    {
        if (uiMesh == null)
            BuildMesh(sender);
        drawables = data;
        if (Application.isPlaying)
            SetVerticesDirty();
    }

    private void BuildMesh(CubismModel source)
    {
        var canvasInfo = source.CanvasInformation;
        canvasAspect = canvasInfo.CanvasWidth / canvasInfo.CanvasHeight;
        units = canvasInfo.PixelsPerUnit / canvasInfo.CanvasWidth;
        var parts = source.Drawables;
        int vertices = 0, indices = 0;
        var uv = new Vector2[parts.Length][];
        var triangles = new int[parts.Length][];
        for (int i = 0; i < parts.Length; i++)
        {
            uv[i] = parts[i].VertexUvs;
            triangles[i] = parts[i].Indices;
            vertices += uv[i].Length;
            indices += triangles[i].Length;
        }

        positions = new Vector3[vertices];
        colors = new Color32[vertices];
        var coords = new Vector2[vertices];
        var faces = new int[indices];
        int offset = 0, cursor = 0;
        for (int i = 0; i < parts.Length; i++)
        {
            Array.Copy(uv[i], 0, coords, offset, uv[i].Length);
            foreach (int index in triangles[i])
                faces[cursor++] = offset + index;
            offset += uv[i].Length;
        }

        uiMesh = new Mesh { name = moc.name + " UI", hideFlags = HideFlags.HideAndDontSave };
        uiMesh.MarkDynamic();
        uiMesh.vertices = positions;
        uiMesh.uv = coords;
        uiMesh.triangles = faces;
    }

    protected override void UpdateGeometry()
    {
#if UNITY_EDITOR
        // 编辑预制体时只取一帧，场景中不保存预览用的模型层级。
        if (!Application.isPlaying && moc != null && uiMesh == null)
        {
            var preview = CubismModel.InstantiateFrom(moc);
            preview.gameObject.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                preview.OnDynamicDrawableData += OnModelUpdated;
                preview.ForceUpdateNow();
            }
            finally
            {
                DestroyImmediate(preview.gameObject);
            }
        }
#endif
        if (drawables == null || uiMesh == null)
            return;

        var rect = rectTransform.rect;
        float scale = Mathf.Min(rect.width, rect.height * canvasAspect) * units;
        Vector3 center = rect.center;
        Color32 tint = color;
        int cursor = 0;
        foreach (var part in drawables)
        {
            tint.a = (byte)Mathf.RoundToInt(255f * color.a * part.Opacity);
            foreach (var vertex in part.VertexPositions)
            {
                positions[cursor] = center + vertex * scale;
                colors[cursor++] = tint;
            }
        }

        uiMesh.vertices = positions;
        uiMesh.colors32 = colors;
        uiMesh.RecalculateBounds();
        canvasRenderer.SetMesh(uiMesh);
        HasFrame = scale > 0 && cursor > 0 && atlas != null;
    }

    private void ReleaseMesh()
    {
        HasFrame = false;
        if (uiMesh != null)
        {
            if (Application.isPlaying) Destroy(uiMesh);
            else DestroyImmediate(uiMesh);
            uiMesh = null;
        }
        drawables = null;
        positions = null;
        colors = null;
    }

    protected override void OnDestroy()
    {
        if (model != null)
            model.OnDynamicDrawableData -= OnModelUpdated;
        ReleaseMesh();
        base.OnDestroy();
    }
}

