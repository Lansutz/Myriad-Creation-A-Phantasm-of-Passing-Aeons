using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.State;
using UnityEngine;

namespace MyriadCreation.Simulation.Genetics
{
/// <summary>
/// 物种生理内容到既有群体字段的适配。只搬寿命、繁殖率和体型等可观察量，
/// 不从体型臆造智力、文化或道德属性；是否继承由种族内容显式决定。
/// </summary>
public static class SpeciesPhysiology
{
	public static void ApplyToRace(RaceData race)
	{
		if (race == null || !race.inheritSpeciesPhysiology) return;
		if (!GeneticsCatalog.TryGetSpecies(race.speciesId, out SpeciesDef species) || species == null) return;
		race.lifespanBaseYears = Mathf.Max(1f, species.lifespanYears);
		race.reproductionRate = Mathf.Clamp(species.reproductionRate, 0f, 3f);
		race.physicalStrength = Mathf.Clamp(species.bodySize, 0.1f, 3f);
	}
}
}
