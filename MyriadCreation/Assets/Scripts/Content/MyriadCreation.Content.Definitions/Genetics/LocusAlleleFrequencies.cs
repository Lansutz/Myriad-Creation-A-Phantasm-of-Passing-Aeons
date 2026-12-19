using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyriadCreation.Content.Definitions
{
/// <summary>一个具名等位基因在特定群体中的频率；频率只用于创始人采样，不改写个体基因组。</summary>
[Serializable]
public class AlleleFrequency
{
	public string alleleId = "";

	[Range(0f, 1f)]
	public float frequency;
}

/// <summary>
/// 群体在某个基因座上的完整多等位频率分布。未提供该条目时使用基因组默认频率；
/// 提供后，未列出的等位基因频率为 0，从而也能表达固定与丢失。
/// </summary>
[Serializable]
public class LocusAlleleFrequencies
{
	public string locusId = "";

	public List<AlleleFrequency> alleles = new List<AlleleFrequency>();
}
}
