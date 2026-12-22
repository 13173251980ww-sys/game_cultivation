using Features.Battle.ECS.Components;
using Features.Battle.ECS.Systems;
using Features.Battle.Formation;
using Unity.Entities;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace Features.Battle.VAT
{
    public class VATInstancedRenderer : MonoBehaviour
    {
        [Header("VAT")] [SerializeField] private Mesh mesh;
        [SerializeField] private Material sourceMaterial;
        [SerializeField] private Shader vatShader;
        [SerializeField] private VATClipData vatData;
        [SerializeField] private VATClipData hitData;
        [SerializeField] private VATClipData defeatData;

        public EnemyAnimationDurations AnimationDurations => new EnemyAnimationDurations
        {
            Idle = vatData.duration,
            Hit = hitData.duration,
            Defeat = defeatData.duration
        };

        [Header("角色阵列")] [SerializeField, Min(1)]
        private int count = 10000;

        [SerializeField, Min(1)] private int columns = 92;

        [Tooltip("额外生成并移除的中心站位数，不扣减实际绘制人数。")] [SerializeField, Min(0)]
        private int centerVacancies = 120;

        [Tooltip("同一行内的列间距（X 轴）。")] [SerializeField, Min(0.01f)]
        private float spacing = 1.4f;

        [Tooltip("行间距（Z 轴），用于补偿俯视角造成的纵向压缩。")] [SerializeField, Min(0.01f)]
        private float rowSpacing = 1.65f;

        [Tooltip("每十行、十列之间额外留出的间隔。")] [SerializeField, Min(0f)]
        private float blockGap = 0.4f;

        [Tooltip("0 表示同步播放，1 表示在整个动画周期内错开起始时间。")] [SerializeField, Range(0f, 1f)]
        private float phaseSpread = 1f;

        private const int BatchSize = 511;
        public float InnerRadius { get; private set; }
        public Vector2 HalfExtents { get; private set; }
        private static readonly ProfilerMarker VatMarker = new ProfilerMarker("VAT.SubmitInstances");
        private static readonly int VatFrame = Shader.PropertyToID("_VATFrame");
        private static readonly int VatPhaseParams = Shader.PropertyToID("_VATPhaseParams");
        private static readonly int VatAnimation = Shader.PropertyToID("_VATAnimation");
        private readonly Vector4[] _batchAnimations = new Vector4[BatchSize];
        [System.NonSerialized] private Matrix4x4[] _matrices;
        [System.NonSerialized] private Material _vatMaterial;
        [System.NonSerialized] private MaterialPropertyBlock _vatProperties;
        private readonly Matrix4x4[] _batchMatrices = new Matrix4x4[BatchSize];
        private int wave;

        public int InstanceCount => _matrices?.Length ?? 0;

        public Vector3 GetInstancePosition(int index)
        {
            return _matrices[index].GetColumn(3);
        }
        
        // 脚本重载后重建阵列，材质和属性块在首次绘制时初始化。
        private void OnEnable()
        {
            if (!SystemInfo.supportsInstancing)
            {
                Debug.LogError("当前设备不支持 GPU Instancing。", this);
                enabled = false;
                return;
            }

            if (!mesh || !ValidClip(vatData) || !ValidClip(hitData) || !ValidClip(defeatData))
            {
                Debug.LogError("请检查待机、受击和死亡 VAT 配置的时长、顶点数及纹理尺寸。", this);
                enabled = false;
                return;
            }

            if (wave != 0) SetWave(wave);
        }

        private bool ValidClip(VATClipData clip)
        {
            return clip && clip.vertexCount == mesh.vertexCount && clip.frameCount > 0 &&
                   clip.duration > 0 && clip.sampleRate > 0 &&
                   clip.positionTexture && clip.positionTexture.width == clip.vertexCount &&
                   clip.positionTexture.height == clip.frameCount &&
                   (!clip.normalTexture || (clip.normalTexture.width == clip.vertexCount &&
                                            clip.normalTexture.height == clip.frameCount));
        }

        public void SetWave(int number)
        {
            wave = number;
            _matrices = wave switch
            {
                1 => new[] { Matrix4x4.TRS(new Vector3(1.08f, 0f, 0f),
                    Quaternion.Euler(0f, 56f, 0f), Vector3.one) },
                2 => BattleFormation.CreateMatrices(213, 15, 27, 1.26f, 1.44f, 0f),
                _ => BattleFormation.CreateMatrices(count, columns, centerVacancies, spacing, rowSpacing, blockGap)
            };

            // 仅在重排时计算，移动边界与全景镜头共用实际站位。
            float nearestSquared = float.PositiveInfinity;
            HalfExtents = Vector2.zero;
            foreach (var matrix in _matrices)
            {
                var offset = new Vector2(Mathf.Abs(matrix.m03), Mathf.Abs(matrix.m23));
                nearestSquared = Mathf.Min(nearestSquared, offset.sqrMagnitude);
                HalfExtents = Vector2.Max(HalfExtents, offset);
            }

            InnerRadius = Mathf.Sqrt(nearestSquared);
        }

        private void InitVatMaterial()
        {
            // 旧的场景快照可能还没有序列化 vatShader 引用。
            if (!vatShader) vatShader = Shader.Find("Battle/Lab Figure VAT");

            if (!sourceMaterial || !vatShader || !vatShader.isSupported)
            {
                Debug.LogError("请绑定原始材质和当前设备支持的 VAT Shader。", this);
                return;
            }

            // 所有实例共用一份运行时材质，保留原始材质的调色板和颜色。
            _vatProperties = new MaterialPropertyBlock();
            _vatMaterial = new Material(sourceMaterial)
            {
                name = "VAT Instanced Material",
                shader = vatShader,
                enableInstancing = true
            };

            _vatMaterial.SetFloat("_VATVertexCount", vatData.vertexCount);
            BindClip("_VAT", vatData);
            BindClip("_VATHit", hitData);
            BindClip("_VATDefeat", defeatData);
        }

        private void BindClip(string prefix, VATClipData clip)
        {
            _vatMaterial.SetTexture(prefix + "PositionTex", clip.positionTexture);
            _vatMaterial.SetTexture(prefix + "NormalTex", clip.normalTexture);
            _vatMaterial.SetVector(prefix + "MinPosition", clip.minPosition);
            _vatMaterial.SetVector(prefix + "PositionRange", clip.positionRange);
            _vatMaterial.SetVector(prefix + "Timing", new Vector4(
                clip.frameCount, clip.sampleRate, clip.duration, clip.normalTexture ? 1f : 0f));
        }

        private void LateUpdate()
        {
            if (_matrices == null) return;

            if (!_vatMaterial) InitVatMaterial();
            if (!_vatMaterial || !mesh || !vatData)
            {
                enabled = false;
                return;
            }

            using (VatMarker.Auto())
            {
                var world = World.DefaultGameObjectInjectionWorld;
                var animations = world != null && world.IsCreated
                    ? world.GetExistingSystemManaged<EnemyAnimationSyncSystem>()?.AnimationData
                    : null;
                if (animations == null || animations.Length != _matrices.Length)
                {
                    // ECS 尚未就绪时沿用全局待机进度。
                    _vatMaterial.SetFloat(VatFrame, Mathf.Repeat(Time.time * vatData.sampleRate, vatData.frameCount));
                    animations = null;
                }
                SubmitInstances(animations);
            }
        }

        private void SubmitInstances(Vector4[] animations)
        {
            var parameters = new RenderParams(_vatMaterial)
            {
                matProps = _vatProperties,
                layer = gameObject.layer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off
            };

            // 消散完的实例不再提交。压紧后仍使用原始 ID 计算待机相位。
            if (animations == null) _vatProperties.Clear();
            int size = 0;
            for (int i = 0; i < _matrices.Length; i++)
            {
                if (animations != null)
                {
                    Vector4 anim = animations[i];
                    if (anim.x == (float)EnemyAnimationState.Defeat && anim.y >= defeatData.duration)
                        continue;
                    _batchAnimations[size] = anim;
                }
                _batchMatrices[size++] = _matrices[i];
                if (size < BatchSize) continue;
                DrawBatch(parameters, size, animations != null, i + 1 - size);
                size = 0;
            }
            if (size > 0) DrawBatch(parameters, size, animations != null, _matrices.Length - size);
        }

        private void DrawBatch(RenderParams parameters, int size, bool hasData, int start)
        {
            if (hasData) _vatProperties.SetVectorArray(VatAnimation, _batchAnimations);
            _vatProperties.SetVector(VatPhaseParams, new Vector4(start, phaseSpread, hasData ? 1f : 0f, 0f));
            Graphics.RenderMeshInstanced(parameters, mesh, 0, _batchMatrices, size);
        }

        private void OnDisable()
        {
            _vatProperties = null;
            _matrices = null;
            if (_vatMaterial) Destroy(_vatMaterial);
            _vatMaterial = null;
        }
    }
}
