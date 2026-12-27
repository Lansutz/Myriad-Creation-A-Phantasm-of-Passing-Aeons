using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Core;
using UnityEngine;

namespace MyriadCreation.Content.Modding
{
/// <summary>
/// 姓名格式原型目录（单一真源：StreamingAssets/Base/Language/NameFormatArchetypes.json，Mods 同名文件按 archetypeId 覆盖）。
/// 职责：加载抽象格式原型，并判断某个语言的具体 NameFormatDef 是否符合它标注的原型（Matches）。
/// 校验入口在 NameGrammar.ValidateFormat；加载期在 ContentRegistry / ContentDefinitionIndex 侧记录告警。
/// </summary>
public static class NameFormatArchetypeCatalog
{
	public const string RelativePath = "Language/NameFormatArchetypes.json";

	private const int MaxCompoundSegments = 4;

	[Serializable]
	private class NameFormatArchetypeCollection
	{
		public List<NameFormatArchetypeDef> archetypes = new List<NameFormatArchetypeDef>();
	}

	private static readonly Dictionary<string, NameFormatArchetypeDef> _byId = new Dictionary<string, NameFormatArchetypeDef>(StringComparer.Ordinal);

	private static readonly List<NameFormatArchetypeDef> _all = new List<NameFormatArchetypeDef>();

	public static bool IsLoaded { get; private set; }

	public static int Count => _all.Count;

	public static IReadOnlyList<NameFormatArchetypeDef> All => _all;

	public static void Initialize(string streamingAssetsRoot)
	{
		Reset();
		if (!string.IsNullOrEmpty(streamingAssetsRoot) && Directory.Exists(streamingAssetsRoot))
		{
			LoadFile(ContentPaths.BasePath(streamingAssetsRoot, RelativePath), false);
			LoadFile(ContentPaths.ModsPath(streamingAssetsRoot, RelativePath), true);
		}
		_all.Clear();
		_all.AddRange(_byId.Values);
		_all.Sort((a, b) => string.CompareOrdinal(a.archetypeId, b.archetypeId));
		IsLoaded = true;
		Debug.Log((object)$"[NameFormatArchetypeCatalog] 加载 {_all.Count} 个姓名格式原型");
	}

	public static void Reset()
	{
		_byId.Clear();
		_all.Clear();
		IsLoaded = false;
	}

	public static bool TryGet(string archetypeId, out NameFormatArchetypeDef def)
	{
		if (string.IsNullOrEmpty(archetypeId))
		{
			def = null;
			return false;
		}
		return _byId.TryGetValue(archetypeId, out def);
	}

	public static bool Contains(string archetypeId)
	{
		return !string.IsNullOrEmpty(archetypeId) && _byId.ContainsKey(archetypeId);
	}

	/// <summary>某具体格式是否符合指定原型：域名、角色序列、必填性、重复上限、后缀许可与来源形状逐槽核对。</summary>
	public static bool Matches(NameFormatArchetypeDef archetype, NameFormatDef format)
	{
		if (archetype == null || format == null)
		{
			return false;
		}
		if (!string.Equals(archetype.scope, format.scope, StringComparison.Ordinal))
		{
			return false;
		}
		if (archetype.slots == null || format.slots == null || archetype.slots.Count != format.slots.Count)
		{
			return false;
		}
		for (int i = 0; i < archetype.slots.Count; i++)
		{
			NameFormatArchetypeSlotDef expected = archetype.slots[i];
			NameSlotDef actual = format.slots[i];
			if (expected == null || actual == null)
			{
				return false;
			}
			if (!string.Equals(expected.role, actual.role, StringComparison.Ordinal))
			{
				return false;
			}
			if (expected.required && !actual.required)
			{
				return false;
			}
			if (actual.maxCount < 1 || actual.maxCount > Math.Max(1, expected.maxCount))
			{
				return false;
			}
			if (!string.IsNullOrEmpty(actual.suffix) && !expected.suffixAllowed)
			{
				return false;
			}
			if (!SourceConforms(expected, actual.source))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>按 archetypeId 查原型后核对；原型不存在 = 不符合。</summary>
	public static bool Matches(string archetypeId, NameFormatDef format)
	{
		NameFormatArchetypeDef archetype;
		return TryGet(archetypeId, out archetype) && Matches(archetype, format);
	}

	/// <summary>列出该格式符合的全部原型 id（一个格式可以同时落进多个更宽的原型，也可能一个都不落）。</summary>
	public static List<string> FindMatching(NameFormatDef format)
	{
		List<string> matches = new List<string>();
		if (format == null)
		{
			return matches;
		}
		for (int i = 0; i < _all.Count; i++)
		{
			if (Matches(_all[i], format))
			{
				matches.Add(_all[i].archetypeId);
			}
		}
		return matches;
	}

	private static bool SourceConforms(NameFormatArchetypeSlotDef slot, string source)
	{
		if (string.IsNullOrEmpty(source))
		{
			return false;
		}
		int colon = source.IndexOf(':');
		if (colon <= 0 || colon >= source.Length - 1)
		{
			return false;
		}
		string kind = source.Substring(0, colon);
		string arg = source.Substring(colon + 1);
		if (kind == "compound")
		{
			return CompoundConforms(slot, arg);
		}
		if (!Contains(slot.sourceKinds, kind))
		{
			return false;
		}
		if (kind == "pool" && slot.poolNames != null && slot.poolNames.Count > 0 && !Contains(slot.poolNames, arg))
		{
			return false;
		}
		if (kind == "kin" && slot.kinArgs != null && slot.kinArgs.Count > 0 && !Contains(slot.kinArgs, arg))
		{
			return false;
		}
		if (kind == "lexicon")
		{
			if (Contains(slot.forbiddenConcepts, arg))
			{
				return false;
			}
			if (HasRequiredConcepts(slot) && !Contains(slot.requiredConcepts, arg))
			{
				return false;
			}
			return true;
		}
		if (kind == "office" || kind == "nature")
		{
			// D209：神职/神格语素在语义上属于「神性语素」：受 divine 的 required/forbidden 约束
			if (Contains(slot.forbiddenConcepts, arg) || Contains(slot.forbiddenConcepts, "society.belief.divine"))
			{
				return false;
			}
			return !HasRequiredConcepts(slot)
				|| Contains(slot.requiredConcepts, arg)
				|| Contains(slot.requiredConcepts, "society.belief.divine");
		}
		if (HasRequiredConcepts(slot))
		{
			// 必需语义词只能由 lexicon / office / nature 段满足
			return false;
		}
		return true;
	}

	private static bool CompoundConforms(NameFormatArchetypeSlotDef slot, string arg)
	{
		if (slot.compoundSegmentKinds == null || slot.compoundSegmentKinds.Count == 0)
		{
			return false;
		}
		string[] parts = arg.Split('+');
		int min = Math.Max(1, slot.compoundMinSegments);
		int max = slot.compoundMaxSegments <= 0 ? MaxCompoundSegments : Math.Min(slot.compoundMaxSegments, MaxCompoundSegments);
		if (parts.Length < min || parts.Length > max)
		{
			return false;
		}
		bool requiredSatisfied = !HasRequiredConcepts(slot);
		for (int i = 0; i < parts.Length; i++)
		{
			string part = parts[i];
			int colon = part.IndexOf(':');
			if (colon <= 0 || colon >= part.Length - 1)
			{
				return false;
			}
			string kind = part.Substring(0, colon);
			string value = part.Substring(colon + 1);
			if (kind == "compound")
			{
				return false;
			}
			if (!Contains(slot.compoundSegmentKinds, kind))
			{
				return false;
			}
			if (kind == "lexicon")
			{
				if (Contains(slot.forbiddenConcepts, value))
				{
					return false;
				}
				if (Contains(slot.requiredConcepts, value))
				{
					requiredSatisfied = true;
				}
			}
			else if (kind == "office" || kind == "nature")
			{
				// D209：office:/nature: 在格式原型中等价于神性语素
				if (Contains(slot.forbiddenConcepts, value) || Contains(slot.forbiddenConcepts, "society.belief.divine"))
				{
					return false;
				}
				if (Contains(slot.requiredConcepts, value) || Contains(slot.requiredConcepts, "society.belief.divine"))
				{
					requiredSatisfied = true;
				}
			}
		}
		return requiredSatisfied;
	}

	private static bool HasRequiredConcepts(NameFormatArchetypeSlotDef slot)
	{
		return slot.requiredConcepts != null && slot.requiredConcepts.Count > 0;
	}

	private static bool Contains(List<string> list, string value)
	{
		return list != null && list.Contains(value);
	}

	private static void LoadFile(string path, bool isMod)
	{
		if (!File.Exists(path))
		{
			return;
		}
		try
		{
			NameFormatArchetypeCollection collection = JsonUtility.FromJson<NameFormatArchetypeCollection>(File.ReadAllText(path));
			if (collection?.archetypes == null)
			{
				return;
			}
			foreach (NameFormatArchetypeDef archetype in collection.archetypes)
			{
				if (archetype == null || string.IsNullOrEmpty(archetype.archetypeId))
				{
					continue;
				}
				if (isMod && _byId.ContainsKey(archetype.archetypeId))
				{
					Debug.LogWarning((object)("[NameFormatArchetypeCatalog] Mod 覆盖原型 " + archetype.archetypeId + " :: " + path));
				}
				_byId[archetype.archetypeId] = archetype;
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[NameFormatArchetypeCatalog] 读取失败 " + path + " :: " + ex.Message));
		}
	}
}
}