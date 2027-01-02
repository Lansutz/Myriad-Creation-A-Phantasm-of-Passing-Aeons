using System;
using MyriadCreation.Core.Enums;
using UnityEngine;

namespace MyriadCreation.World.Biome
{
[Serializable]
public class BiomeDef
{
	public int biomeId;

	public string name = "";

	public string color = "#808080";

	public float movementCost = 1.5f;

	public float habitability = 50f;

	public float fertilityMultiplier = 1f;

	public string category = "C";

	public bool isOcean;

	/// <summary>D263：地形类别 int（GameEnums.TerrainCategory，0..8；-1=使用代码兜底映射）。Mod 可在 Biomes.json 覆盖。</summary>
	public int terrainCategory = -1;

	public string icon = "";

	public int iconDensity;

	public GameEnums.BiomeType BiomeType => (GameEnums.BiomeType)biomeId;

	public Color ParseColor()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		Color result;
		if (ColorUtility.TryParseHtmlString(color, out result))
		{
			return result;
		}
		return Color.gray;
	}
}
}
