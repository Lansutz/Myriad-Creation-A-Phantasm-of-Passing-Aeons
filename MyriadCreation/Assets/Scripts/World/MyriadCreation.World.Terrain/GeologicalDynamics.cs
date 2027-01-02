using System.Collections.Generic;
using MyriadCreation.Core.Data;

namespace MyriadCreation.World.Terrain
{
    /// <summary>
    /// D263：把长期地质规则应用到地块数组（100 年一个纪元；只改 elevation01 并返回需要重算气候/群系的脏块）。
    /// 分类器 TerrainCategoryRules 每次按最新地形实时计算，因此抬升/侵蚀改变 terrainCategory 时会自动传播，
    /// 不需要缓存枚举，也不需要逐帧扫描。河流改道（RiverAvulsion）同样通过实时分类自动接入。
    /// </summary>
    public static class GeologicalDynamics
    {
        public static int ApplyEpoch(TileData[] tiles, int years, List<int> changedIndices)
        {
            if (changedIndices != null) changedIndices.Clear();
            if (tiles == null || years <= 0) return 0;
            int changed = 0;
            for (int i = 0; i < tiles.Length; i++)
            {
                ref TileData tile = ref tiles[i];
                if (!tile.exists || !tile.isLand) continue;
                float oldElevation = tile.elevation01;
                float nextElevation = GeologicalChangeRules.NextLandElevation(
                    oldElevation, tile.slopeDegree, tile.annualPrecipMm, tile.isRiver, tile.plateBoundary, years);
                if (nextElevation == oldElevation) continue;
                // 高程始终累积写入；只有达到脏块阈值才进入 changedIndices 触发气候重算。
                tile.elevation01 = nextElevation;
                if (!GeologicalChangeRules.ShouldMarkClimateDirty(oldElevation, nextElevation)) continue;
                if (changedIndices != null) changedIndices.Add(i);
                changed++;
            }
            return changed;
        }
    }
}
