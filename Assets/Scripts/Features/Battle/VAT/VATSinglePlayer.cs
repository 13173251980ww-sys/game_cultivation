using UnityEngine;

namespace Features.Battle.VAT
{
    public class VATSinglePlayer : MonoBehaviour
    {
        [SerializeField]
        private GameObject sourcePrefab;
        [SerializeField]
        private VATClipData vatData;
        private GameObject _instance;
        private SkinnedMeshRenderer _fieldRenderer;
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Material _vatMaterial;
        
        private void Start()
        {
            if (sourcePrefab == null)
            {
                Debug.LogError("没有指定角色预制体");
                return;
            }

            if (vatData == null)
            {
                Debug.LogError("没有指定 VAT 配置");
                return;
            }

            _instance =
                Instantiate(
                    sourcePrefab,
                    transform
                );

            Debug.Log(
                $"已生成 VAT 测试角色：{_instance.name}"
            );

            SkinnedMeshRenderer[] renderers = _instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);

            foreach (SkinnedMeshRenderer renderer in renderers)
            {
                Debug.Log($"发现网格：{renderer.name}");

                if (renderer.name == "Field")
                {
                    _fieldRenderer = renderer;
                }
            }

            if (_fieldRenderer == null)
            {
                Debug.LogError("没有找到 Field 网格", this);
                return;
            }

            if (_fieldRenderer.sharedMesh == null)
            {
                Debug.LogError("Field 没有绑定 Mesh", this);
                return;
            }

            Debug.Log(
                $"Field 顶点数：{_fieldRenderer.sharedMesh.vertexCount}"
            );

            GameObject fieldObject = _fieldRenderer.gameObject;

            _meshFilter = fieldObject.GetComponent<MeshFilter>();
            if (_meshFilter == null)
            {
                _meshFilter = fieldObject.AddComponent<MeshFilter>();
            }

            _meshRenderer = fieldObject.GetComponent<MeshRenderer>();
            if (_meshRenderer == null)
            {
                _meshRenderer = fieldObject.AddComponent<MeshRenderer>();
            }

            _meshFilter.sharedMesh = _fieldRenderer.sharedMesh;

            // VAT 材质还未设置，先保持 MeshRenderer 关闭，避免空材质警告。
            _meshRenderer.enabled = false;

            Debug.Log(
                $"已准备 MeshFilter 和 MeshRenderer：{fieldObject.name}",
                this
            );

            Shader vatShader =
                Shader.Find("Battle/Lab Figure VAT");

            if (vatShader == null)
            {
                Debug.LogError("没有找到 VAT Shader", this);
                return;
            }

            _vatMaterial =
                new Material(vatShader)
                {
                    name = "VAT Preview Material"
                };

            Material sourceMaterial =
                _fieldRenderer.sharedMaterial;

            if (sourceMaterial != null)
            {
                if (sourceMaterial.HasProperty("_MainTex"))
                {
                    _vatMaterial.SetTexture(
                        "_MainTex",
                        sourceMaterial.GetTexture("_MainTex")
                    );
                }

                if (sourceMaterial.HasProperty("_Color"))
                {
                    _vatMaterial.SetColor(
                        "_Color",
                        sourceMaterial.GetColor("_Color")
                    );
                }

                if (sourceMaterial.HasProperty("_Hit"))
                {
                    _vatMaterial.SetFloat(
                        "_Hit",
                        sourceMaterial.GetFloat("_Hit")
                    );
                }

                if (sourceMaterial.HasProperty("_Dissolve"))
                {
                    _vatMaterial.SetFloat(
                        "_Dissolve",
                        sourceMaterial.GetFloat("_Dissolve")
                    );
                }
            }

            _vatMaterial.SetTexture(
                "_VATPositionTex",
                vatData.positionTexture
            );

            _vatMaterial.SetVector(
                "_VATMinPosition",
                vatData.minPosition
            );

            _vatMaterial.SetVector(
                "_VATPositionRange",
                vatData.positionRange
            );

            _vatMaterial.SetFloat(
                "_VATFrame",
                0f
            );

            _vatMaterial.SetFloat(
                "_VATFrameCount",
                vatData.frameCount
            );

            _vatMaterial.SetFloat(
                "_VATVertexCount",
                vatData.vertexCount
            );

            foreach (SkinnedMeshRenderer renderer in renderers)
            {
                renderer.enabled = false;
            }

            _meshRenderer.sharedMaterial =
                _vatMaterial;

            _meshRenderer.enabled = true;

            Debug.Log("VAT材质已设置，当前显示第0帧", this);
        }

        private void Update()
        {
            if (_vatMaterial == null || vatData == null)
            {
                return;
            }

            if (vatData.frameCount <= 0 || vatData.sampleRate <= 0)
            {
                return;
            }

            float frame =
                Mathf.Floor(Time.time * vatData.sampleRate);

            frame =
                Mathf.Repeat(frame, vatData.frameCount);

            _vatMaterial.SetFloat(
                "_VATFrame",
                frame
            );
        }

        private void OnDestroy()
        {
            if (_vatMaterial != null)
            {
                Destroy(_vatMaterial);
            }

            if (_instance != null)
            {
                Destroy(_instance);
            }
        }
    }
}
