using System;
using System.Collections.Generic;
using NUnit.Framework;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.ContentHost;
using MyriadCreation.Simulation.Genetics;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;

namespace MyriadCreation.Tests.EditMode
{
	/// <summary>多基因、多等位、群体频率、物种基线与既有角色决策链的集成验证。</summary>
	public class PolygenicRaceIntegrationTests
	{
		[TearDown]
		public void TearDown()
		{
			GeneticsCatalog.ResetDefaults();
		}

		private static GenomeDef ThreeAlleleGenome(string id = "test_polygenic", string traitId = "size")
		{
			return new GenomeDef
			{
				genomeId = id,
				chromosomeCount = 1,
				loci = new List<GenomeLocusDef>
				{
					new GenomeLocusDef
					{
						locusId = "pathway",
						mutationRatePerGeneration = 0f,
						alleles = new List<AlleleDef>
						{
							Allele("decrease", -1f, 0.25f),
							Allele("reference", 0f, 0.5f),
							Allele("increase", 1f, 0.25f)
						}
					}
				}
			};

			AlleleDef Allele(string suffix, float effect, float frequency)
			{
				return new AlleleDef
				{
					alleleId = suffix,
					symbol = suffix,
					defaultFrequency = frequency,
					effects = new List<AlleleTraitEffect>
					{
						new AlleleTraitEffect { traitId = traitId, additiveEffect = effect }
					}
				};
			}
		}

		private static GenomeInstance Individual(string genomeId, int paternal, int maternal)
		{
			return new GenomeInstance
			{
				genomeId = genomeId,
				paternalAlleles = new[] { paternal },
				maternalAlleles = new[] { maternal }
			};
		}

		private static LocusAlleleFrequencies FixedProfile(string locusId, string alleleId)
		{
			return new LocusAlleleFrequencies
			{
				locusId = locusId,
				alleles = new List<AlleleFrequency>
				{
					new AlleleFrequency { alleleId = alleleId, frequency = 1f }
				}
			};
		}

		[Test]
		public void DefaultHuman_AppendsPolygenicLociWithoutMovingLegacyIndices()
		{
			GenomeDef genome = GeneticsCatalog.GetDefaultHumanGenome();

			Assert.AreEqual(48, genome.loci.Count);
			Assert.AreEqual("longevity", genome.loci[0].locusId);
			Assert.AreEqual("talent_defect", genome.loci[5].locusId);
			Assert.AreEqual("metabolism_temp", genome.loci[15].locusId);
			Assert.AreEqual("lifespan_dna_repair", genome.loci[16].locusId);
			Assert.AreEqual(3, genome.loci[16].alleles.Count);
			Assert.AreEqual("lifespan_dna_repair_reference", genome.loci[16].alleles[1].alleleId);
		}

		[Test]
		public void PopulationFrequency_FixesFoundersAndPreservesTemplate()
		{
			GenomeDef template = ThreeAlleleGenome();
			LocusAlleleFrequencies profile = FixedProfile("pathway", "increase");
			GenomeDef population = GeneticsCatalog.CloneWithAlleleFrequencies(
				template, new[] { profile });
			Random rng = new Random(19);

			for (int i = 0; i < 32; i++)
			{
				GenomeInstance founder = GeneticsEngine.CreateFounder(population, GeneticSex.Female, rng);
				Assert.AreEqual(2, founder.paternalAlleles[0]);
				Assert.AreEqual(2, founder.maternalAlleles[0]);
			}
			Assert.AreEqual(0.25f, template.loci[0].alleles[0].defaultFrequency, 1e-6f);
			Assert.AreEqual(0f, population.loci[0].alleles[0].defaultFrequency, 1e-6f,
				"未列出的等位基因在该群体中丢失");
			Assert.AreNotSame(template.loci[0].alleles[2].effects[0], population.loci[0].alleles[2].effects[0]);
		}

		[Test]
		public void InvalidPopulationFrequency_DoesNotInventUniformAlleles()
		{
			GenomeDef template = ThreeAlleleGenome();
			var invalid = new LocusAlleleFrequencies
			{
				locusId = "pathway",
				alleles = new List<AlleleFrequency>
				{
					new AlleleFrequency { alleleId = "unknown", frequency = 1f }
				}
			};

			GenomeDef population = GeneticsCatalog.CloneWithAlleleFrequencies(template, new[] { invalid });

			for (int i = 0; i < 3; i++)
			{
				Assert.AreEqual(template.loci[0].alleles[i].defaultFrequency,
					population.loci[0].alleles[i].defaultFrequency, 1e-6f);
			}
		}

		[Test]
		public void NormalizeTrait_UsesTheoreticalBoundsInsteadOfLocusCount()
		{
			GenomeDef genome = ThreeAlleleGenome();
			PhenotypeResult low = GeneticsEngine.ComputePhenotype(genome, Individual(genome.genomeId, 0, 0));
			PhenotypeResult mid = GeneticsEngine.ComputePhenotype(genome, Individual(genome.genomeId, 1, 1));
			PhenotypeResult high = GeneticsEngine.ComputePhenotype(genome, Individual(genome.genomeId, 2, 2));

			Assert.AreEqual(-1f, GeneticsEngine.NormalizeTrait(genome, low, "size"), 1e-6f);
			Assert.AreEqual(0f, GeneticsEngine.NormalizeTrait(genome, mid, "size"), 1e-6f);
			Assert.AreEqual(1f, GeneticsEngine.NormalizeTrait(genome, high, "size"), 1e-6f);
		}

		[Test]
		public void EnvironmentalSensitivity_UsesAlleleDoseAndChangesSignWithEnvironment()
		{
			GenomeDef genome = ThreeAlleleGenome();
			genome.loci[0].alleles[2].effects[0].additiveEffect = 0f;
			genome.loci[0].alleles[2].effects[0].environmentalSensitivity = 0.5f;
			PhenotypeEnvironment rich = PhenotypeEnvironment.Neutral;
			rich.nutrition01 = 1f;
			PhenotypeEnvironment poor = PhenotypeEnvironment.Neutral;
			poor.nutrition01 = 0f;

			float heterozygous = GeneticsEngine.ComputePhenotype(genome,
				Individual(genome.genomeId, 1, 2), rich).GetTrait("size");
			float homozygous = GeneticsEngine.ComputePhenotype(genome,
				Individual(genome.genomeId, 2, 2), rich).GetTrait("size");
			float deprived = GeneticsEngine.ComputePhenotype(genome,
				Individual(genome.genomeId, 2, 2), poor).GetTrait("size");

			Assert.AreEqual(0.5f, heterozygous, 1e-6f);
			Assert.AreEqual(heterozygous * 2f, homozygous, 1e-6f);
			Assert.AreEqual(-homozygous, deprived, 1e-6f);
		}

		[Test]
		public void LegacySixteenLocusGenome_KeepsIndicesAndAddsReferenceAlleles()
		{
			int[] paternal = new int[16];
			int[] maternal = new int[16];
			for (int i = 0; i < 16; i++)
			{
				paternal[i] = i % 2;
				maternal[i] = 1 - i % 2;
			}
			GenomeInstance legacy = new GenomeInstance
			{
				genomeId = GeneticsCatalog.DefaultGenomeId,
				genomeVersion = 2,
				paternalAlleles = paternal,
				maternalAlleles = maternal
			};

			GenomeInstance upgraded = GenomeMigration.Upgrade(legacy);

			Assert.AreEqual(48, upgraded.paternalAlleles.Length);
			Assert.AreEqual(3, upgraded.genomeVersion);
			for (int i = 0; i < 16; i++)
			{
				Assert.AreEqual(paternal[i], upgraded.paternalAlleles[i]);
				Assert.AreEqual(maternal[i], upgraded.maternalAlleles[i]);
			}
			for (int i = 16; i < 48; i++)
			{
				Assert.AreEqual(1, upgraded.paternalAlleles[i], "新复合位点使用 reference 等位");
				Assert.AreEqual(1, upgraded.maternalAlleles[i]);
			}
		}

		[Test]
		public void SpeciesPhysiology_RequiresOptInAndNeverFallsBackToHumanForUnknownSpecies()
		{
			RaceData race = new RaceData
			{
				speciesId = GeneticsCatalog.DefaultSpeciesId,
				inheritSpeciesPhysiology = false,
				lifespanBaseYears = 66f,
				reproductionRate = 0.7f,
				physicalStrength = 0.9f
			};
			SpeciesPhysiology.ApplyToRace(race);
			Assert.AreEqual(66f, race.lifespanBaseYears, 1e-6f);

			race.inheritSpeciesPhysiology = true;
			SpeciesPhysiology.ApplyToRace(race);
			Assert.AreEqual(75f, race.lifespanBaseYears, 1e-6f);
			Assert.AreEqual(1f, race.reproductionRate, 1e-6f);
			Assert.AreEqual(1f, race.physicalStrength, 1e-6f);

			race.speciesId = "species_missing";
			race.lifespanBaseYears = 61f;
			SpeciesPhysiology.ApplyToRace(race);
			Assert.AreEqual(61f, race.lifespanBaseYears, 1e-6f);
		}

		[Test]
		public void RaceDto_RoundTripsMultiAlleleFrequenciesWithoutSharingMutableLists()
		{
			RaceData race = new RaceData
			{
				raceId = 0,
				inheritSpeciesPhysiology = true,
				populationAlleleFrequencies = new List<LocusAlleleFrequencies>
				{
					FixedProfile("pathway", "increase")
				}
			};

			RaceDTO dto = RaceDTO.FromRaceData(race);
			race.populationAlleleFrequencies[0].alleles[0].frequency = 0.1f;
			RaceData restored = dto.ToRaceData();

			Assert.IsTrue(restored.inheritSpeciesPhysiology);
			Assert.AreEqual(1f, dto.populationAlleleFrequencies[0].alleles[0].frequency, 1e-6f);
			Assert.AreEqual("pathway", restored.populationAlleleFrequencies[0].locusId);
			Assert.AreEqual("increase", restored.populationAlleleFrequencies[0].alleles[0].alleleId);
			Assert.AreNotSame(dto.populationAlleleFrequencies[0].alleles[0],
				restored.populationAlleleFrequencies[0].alleles[0]);
		}

		[Test]
		public void AbilitySummaries_UseEffectiveStatsForExistingRuleAndCommandConsumers()
		{
			CharacterData character = new CharacterData
			{
				prowess = 50f, social = 50f, military = 50f,
				management = 50f, conspiracy = 50f, scholarship = 50f,
				traits = new List<PersonalityTrait>
				{
					new PersonalityTrait
					{
						martialMod = 4f, diplomacyMod = 2f, warfareMod = 20f,
						stewardshipMod = 10f, intrigueMod = -5f, learningMod = 5f
					}
				}
			};

			Assert.AreEqual(56f, character.CalculateOverallAbility(), 1e-4f);
			Assert.AreEqual(54.1f, character.CalculateRuleAbility(), 1e-4f);
			Assert.AreEqual(62.8f, character.CalculateCommandAbility(), 1e-4f);
		}

		[Test]
		public void CharacterPhenotypeCache_ReusesEnvironmentAndInvalidatesWhenStressChanges()
		{
			GenomeDef genome = ThreeAlleleGenome("test_cached");
			genome.loci[0].alleles[2].effects[0].additiveEffect = 0f;
			genome.loci[0].alleles[2].effects[0].environmentalSensitivity = 1f;
			GeneticsCatalog.RegisterGenome(genome);
			CharacterData character = new CharacterData
			{
				genome = Individual(genome.genomeId, 2, 2),
				stress = 50f
			};

			PhenotypeResult neutral = character.GetCachedPhenotype();
			PhenotypeResult same = character.GetCachedPhenotype();
			character.stress = 100f;
			PhenotypeResult stressed = character.GetCachedPhenotype();

			Assert.AreSame(neutral, same);
			Assert.AreNotSame(neutral, stressed);
			Assert.AreEqual(0f, neutral.GetTrait("size"), 1e-6f);
			Assert.AreEqual(-2f, stressed.GetTrait("size"), 1e-6f);
		}

		[Test]
		public void CharacterFounderFallback_UsesRacePopulationFrequency()
		{
			GenomeDef genome = ThreeAlleleGenome("test_founder");
			GeneticsCatalog.RegisterGenome(genome);
			RaceData race = new RaceData
			{
				genomeId = genome.genomeId,
				populationAlleleFrequencies = new List<LocusAlleleFrequencies>
				{
					FixedProfile("pathway", "increase")
				}
			};
			CharacterData character = new CharacterData { characterId = 23, age = 30 };

			GenomeInstance founder = character.GetGenome(race);

			Assert.AreEqual(2, founder.paternalAlleles[0]);
			Assert.AreEqual(2, founder.maternalAlleles[0]);
		}

		[Test]
		public void BaseContent_LoadsDefaultHumanRaceAndMultiAlleleProfiles()
		{
			ContentRegistry.Initialize();

			Assert.IsTrue(ContentRegistry.Races.TryGetValue(0, out RaceData human));
			Assert.AreEqual(GeneticsCatalog.DefaultGenomeId, human.genomeId);
			Assert.IsTrue(human.inheritSpeciesPhysiology);
			Assert.GreaterOrEqual(human.populationAlleleFrequencies.Count, 4);
			Assert.AreEqual(3, human.populationAlleleFrequencies[0].alleles.Count);
		}

		[Test]
		public void GenomeExpressionAndAppearance_AreInitializedForNewCharacters()
		{
			GenomeDef genome = GeneticsCatalog.GetDefaultHumanGenome();
			GenomeInstance individual = GeneticsEngine.CreateFounder(genome, GeneticSex.Female, new Random(7));
			CharacterData character = new CharacterData
			{
				characterId = 91,
				genome = individual
			};

			DnaExpression expression = DnaSystem.ComputeExpression(individual, new RaceData());
			PhenotypeAppearance appearance = character.RefreshAppearance(new RaceData());

			Assert.IsNotNull(expression.appearanceTag);
			Assert.IsNotEmpty(expression.appearanceTag);
			Assert.Greater(appearance.skinColor.a, 0f);
			Assert.Greater(appearance.heightScale, 0f);
		}

		[Test]
		public void LegacyDnaExpression_IsDeterministicAndUsesGenomePipeline()
		{
			DnaData legacy = new DnaData();
			foreach (DnaLocus locus in DnaSystem.ActiveLoci)
			{
				legacy.SetLocus(locus, new LocusPair(Allele.Dominant, Allele.Recessive));
			}
			RaceData race = new RaceData();

			DnaExpression first = DnaSystem.ComputeExpression(legacy, race);
			DnaExpression second = DnaSystem.ComputeExpression(legacy, race);

			Assert.AreEqual(first.longevityOffsetYears, second.longevityOffsetYears, 1e-6f);
			Assert.AreEqual(first.intelligenceOffset, second.intelligenceOffset, 1e-6f);
			Assert.AreEqual(first.martialOffset, second.martialOffset, 1e-6f);
			Assert.AreEqual(first.resistanceOffset, second.resistanceOffset, 1e-6f);
			Assert.AreEqual(first.appearanceTag, second.appearanceTag);
		}
	}
}
