using System.Collections.Generic;

namespace MyriadCreation.World.Biome
{
public static class BiomeRegistry
{
	public static readonly Dictionary<int, BiomeDef> Overrides = new Dictionary<int, BiomeDef>();

	public static bool TryGet(int id, out BiomeDef def)
	{
		return Overrides.TryGetValue(id, out def);
	}

	/// <summary>D263：读取内容表声明的地形类别 int；未加载/未配置返回 -1（由 TerrainCategoryRules 兜底映射）。</summary>
	public static int GetTerrainCategory(int biomeId)
	{
		if (Overrides.TryGetValue(biomeId, out BiomeDef def) && def != null)
		{
			return def.terrainCategory;
		}
		return -1;
	}
}
}
