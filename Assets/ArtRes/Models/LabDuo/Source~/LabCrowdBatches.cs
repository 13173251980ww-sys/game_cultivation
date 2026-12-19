// LabDuo · Unity Built-in Render Pipeline · 仅示例，无运行时的自动注册。
// 在渲染前按角色准备好可见单位的世界矩阵，重复使用实例和 CommandBuffer。
using System;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class LabCrowdBatches
{
    private readonly Matrix4x4[] scratch = new Matrix4x4[1023];

    // 传入 Crowd/ 对应的 Mesh 和共享的 LabCrowd.mat。只追加指令，不清空调用者的缓冲。
    public int Record(CommandBuffer commands, Mesh card, Material crowd, Matrix4x4[] visible, int count)
    {
        if (commands == null || !card || !crowd || visible == null)
            throw new ArgumentException("Missing LabDuo draw resources");
        if (count < 0 || count > visible.Length)
            throw new ArgumentOutOfRangeException(nameof(count));
        if (!crowd.enableInstancing || !SystemInfo.supportsInstancing)
            throw new NotSupportedException("GPU instancing required");

        int calls = 0;
        for (int offset = 0; offset < count; offset += scratch.Length)
        {
            int n = Math.Min(scratch.Length, count - offset);
            Array.Copy(visible, offset, scratch, 0, n);
            commands.DrawMeshInstanced(card, 0, crowd, 0, scratch, n);
            calls++;
        }
        return calls;
    }
}
