using UnityEngine;

[CreateAssetMenu(
    fileName = "VATClipData",
    menuName = "Battle/VAT Clip Data"
    )]
public class VATClipData : ScriptableObject
{
    public Texture2D positionTexture;
    public Texture2D normalTexture;
    
    public Vector3 minPosition;
    public Vector3 positionRange;
    
    public int frameCount;//帧数
    public int vertexCount;//网格顶点数

    public float duration;//动画持续时间
    public float sampleRate;//采样率
}
