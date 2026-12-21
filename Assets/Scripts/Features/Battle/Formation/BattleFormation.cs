using System;
using UnityEngine;

namespace Features.Battle.Formation
{
    public static class BattleFormation
    {
        private const int BlockSize = 10;

        // 在 XZ 平面上排阵。先预留额外站位，再从中心挖空，保证最终人数不变。
        public static Matrix4x4[] CreateMatrices(int count, int columns, int centerVacancies,
            float spacing, float rowSpacing, float blockGap)
        {
            int total = checked(count + centerVacancies);
            int rows = (total - 1) / columns + 1;
            var positions = new Vector3[total];
            for (int i = 0; i < total; i++)
            {
                int row = i / columns;
                int rowCount = Mathf.Min(columns, total - row * columns);
                float x = AxisOffset(i % columns, rowCount, spacing, blockGap);
                float z = AxisOffset(row, rows, rowSpacing, blockGap);
                positions[i] = new Vector3(x, 0f, z);
            }

            if (centerVacancies > 0)
                ClearCenter(positions, centerVacancies);

            var matrices = new Matrix4x4[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 position = positions[i];
                // 冈部模型的正面是本地 -Z，所以将 +Z 指向阵外。
                Quaternion facing = position == Vector3.zero
                    ? Quaternion.identity
                    : Quaternion.LookRotation(position);
                matrices[i] = Matrix4x4.TRS(position, facing, Vector3.one);
            }
            return matrices;
        }

        private static float AxisOffset(int index, int length, float spacing, float blockGap)
        {
            // 从中心向两侧分组，保证两边的通道完全对称。
            float offset = index - (length - 1) * 0.5f;
            float gaps = Mathf.Floor(Mathf.Abs(offset) / BlockSize);
            if (length % 2 == 0) gaps += 0.5f;
            return offset * spacing + Mathf.Sign(offset) * gaps * blockGap;
        }

        private static void ClearCenter(Vector3[] positions, int vacancies)
        {
            // 按实际距离排序，等距时用原始索引确定次序。
            var nearest = new (float distanceSquared, int index)[positions.Length];
            for (int i = 0; i < positions.Length; i++)
                nearest[i] = (positions[i].sqrMagnitude, i);
            Array.Sort(nearest);

            var removed = new bool[positions.Length];
            for (int i = 0; i < vacancies; i++)
                removed[nearest[i].index] = true;

            // 保留行优先顺序，让相邻实例仍分在相邻的渲染批次。
            int write = 0;
            for (int i = 0; i < positions.Length; i++)
                if (!removed[i]) positions[write++] = positions[i];
        }
    }
}
