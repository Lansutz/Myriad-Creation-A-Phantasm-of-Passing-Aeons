using System;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Simulation.Genetics
{
[Serializable]
public struct PhenotypeEnvironment
{
	public float nutrition01;

	public float stress01;

	public float temperatureC;

	/// <summary>显式标记全零但真实的环境；default(struct) 仍按中性环境兼容旧调用方。</summary>
	public bool isSpecified;

	public static PhenotypeEnvironment Neutral => new PhenotypeEnvironment
	{
		nutrition01 = 0.5f,
		stress01 = 0.5f,
		temperatureC = 20f,
		isSpecified = true
	};
}
}