using Features.Battle.Formation;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace Features.Battle.VAT
{
    public class VATInstancedRenderer : MonoBehaviour
    {
        // 保留现有场景中 Empty 的序列化值。
        private enum RenderMode { VAT = 0, Empty = 2 }

        [Tooltip("运行时切换同一阵列的绘制方式。Empty 保留场景，仅停止绘制角色。")]
        [SerializeField] private RenderMode renderMode;

        [Header("VAT")]
        [SerializeField] private Mesh mesh;
        [SerializeField] private Material sourceMaterial;
        [SerializeField] private Shader vatShader;
        [SerializeField] private VATClipData vatData;

        [Header("角色阵列")]
        [SerializeField, Min(1)] private int count = 10000;
        [SerializeField, Min(1)] private int columns = 92;
        [Tooltip("额外生成并移除的中心站位数，不扣减实际绘制人数。")]
        [SerializeField, Min(0)] private int centerVacancies = 120;
        [Tooltip("同一行内的列间距（X 轴）。")]
        [SerializeField, Min(0.01f)] private float spacing = 2f;
        [Tooltip("行间距（Z 轴），用于补偿俯视角造成的纵向压缩。")]
        [SerializeField, Min(0.01f)] private float rowSpacing = 2.5f;
        [Tooltip("每十行、十列之间额外留出的间隔。")]
        [SerializeField, Min(0f)] private float blockGap = 0.75f;
        [Tooltip("0 表示同步播放，1 表示在整个动画周期内错开起始时间。")]
        [SerializeField, Range(0f, 1f)] private float phaseSpread = 1f;
        [SerializeField] private bool showMatrixGizmos;

        private const int BatchSize = 511;
        public float InnerRadius { get; private set; }
        public Vector2 HalfExtents { get; private set; }
        private static readonly ProfilerMarker VatMarker = new ProfilerMarker("VAT.SubmitInstances");
        private static readonly int VatFrame = Shader.PropertyToID("_VATFrame");
        private static readonly int VatPhaseParams = Shader.PropertyToID("_VATPhaseParams");
        [System.NonSerialized] private Matrix4x4[] _matrices;
        [System.NonSerialized] private Material _vatMaterial;
        [System.NonSerialized] private MaterialPropertyBlock _vatProperties;
        [System.NonSerialized] private (int, int, int, float, float, float) _layout;

        // 脚本重载后重建阵列，材质和属性块在首次绘制时初始化。
        private void OnEnable()
        {
            if (!SystemInfo.supportsInstancing)
            {
                Debug.LogError("当前设备不支持 GPU Instancing。", this);
                enabled = false;
                return;
            }

            InitMatrices();
        }

        private void InitMatrices()
        {
            _layout = (count, columns, centerVacancies, spacing, rowSpacing, blockGap);
            _matrices = BattleFormation.CreateMatrices(count, columns, centerVacancies,
                spacing, rowSpacing, blockGap);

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

            if (!mesh || !sourceMaterial || !vatShader || !vatData || !vatData.positionTexture)
            {
                Debug.LogError("请绑定网格、原始材质、VAT Shader 和包含位置纹理的 VAT 配置。", this);
                return;
            }

            Texture2D positions = vatData.positionTexture;
            if (vatData.sampleRate <= 0 || vatData.frameCount <= 0 || !vatShader.isSupported)
            {
                Debug.LogError("VAT 采样率、帧数无效或当前设备不支持 VAT Shader。", this);
                return;
            }

            if (mesh.vertexCount != vatData.vertexCount || positions.width != vatData.vertexCount ||
                positions.height != vatData.frameCount)
            {
                Debug.LogError("网格顶点数或位置纹理尺寸与 VAT 配置不符。", this);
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

            _vatMaterial.SetTexture("_VATPositionTex", positions);
            _vatMaterial.SetVector("_VATMinPosition", vatData.minPosition);
            _vatMaterial.SetVector("_VATPositionRange", vatData.positionRange);
            _vatMaterial.SetFloat("_VATFrameCount", vatData.frameCount);
            _vatMaterial.SetFloat("_VATVertexCount", vatData.vertexCount);
            _vatMaterial.SetFloat(VatFrame, 0f);

            Texture2D normals = vatData.normalTexture;
            bool useNormals = normals && normals.width == positions.width && normals.height == positions.height;
            if (useNormals)
            {
                _vatMaterial.SetTexture("_VATNormalTex", normals);
            }
            else if (normals)
            {
                Debug.LogWarning("VAT 法线纹理尺寸不匹配，已使用原始网格法线。", this);
            }

            _vatMaterial.SetFloat("_VATUseNormals", useNormals ? 1f : 0f);
        }

        private void Update()
        {
            if (renderMode == RenderMode.Empty) return;

            if (_matrices == null || _layout != (count, columns, centerVacancies, spacing, rowSpacing, blockGap))
                InitMatrices();

            if (!_vatMaterial) InitVatMaterial();
            if (!_vatMaterial || !mesh || !vatData)
            {
                enabled = false;
                return;
            }

            using (VatMarker.Auto())
            {
                // CPU 只更新共用的播放进度，每个实例在 Shader 中叠加固定相位。
                float frame = Mathf.Repeat(Time.time * vatData.sampleRate, vatData.frameCount);
                _vatMaterial.SetFloat(VatFrame, frame);
                SubmitInstances();
            }
        }

        private void SubmitInstances()
        {
            var parameters = new RenderParams(_vatMaterial)
            {
                matProps = _vatProperties,
                layer = gameObject.layer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off
            };

            for (int start = 0; start < _matrices.Length; start += BatchSize)
            {
                int size = Mathf.Min(BatchSize, _matrices.Length - start);
                _vatProperties.SetVector(VatPhaseParams, new Vector4(start, phaseSpread, 0f, 0f));
                Graphics.RenderMeshInstanced(parameters, mesh, 0, _matrices, size, start);
            }
        }

        private void OnDisable()
        {
            _vatProperties = null;
            _matrices = null;
            if (_vatMaterial) Destroy(_vatMaterial);
            _vatMaterial = null;
        }

        private void OnDrawGizmos()
        {
            if (!showMatrixGizmos || renderMode == RenderMode.Empty || _matrices == null || !isActiveAndEnabled) return;

            Color previousColor = Gizmos.color;
            Gizmos.color = Color.green;
            foreach (Matrix4x4 matrix in _matrices)
            {
                Vector3 position = matrix.GetColumn(3);
                Gizmos.DrawWireSphere(position, 0.3f);
            }
            Gizmos.color = previousColor;
        }
    }
}
