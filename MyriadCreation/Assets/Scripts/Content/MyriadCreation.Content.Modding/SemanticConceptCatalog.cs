using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Core;
using UnityEngine;

namespace MyriadCreation.Content.Modding
{
/// <summary>
/// 语义概念目录（单一真源：StreamingAssets/Base/Language/SemanticConcepts.json，Mods 同名文件按 conceptId 覆盖）。
/// 语义场层级 + 命名空间白名单都在这里，供语言词库、姓名语法与内容校验读取。
/// </summary>
public static class SemanticConceptCatalog
{
	public const string RelativePath = "Language/SemanticConcepts.json";

	[Serializable]
	private class SemanticConceptCollection
	{
		public List<SemanticConceptDef> concepts = new List<SemanticConceptDef>();
	}

	private static readonly Dictionary<string, SemanticConceptDef> _byId = new Dictionary<string, SemanticConceptDef>(StringComparer.Ordinal);

	private static readonly List<SemanticConceptDef> _all = new List<SemanticConceptDef>();

	private static readonly Dictionary<string, List<SemanticConceptDef>> _children = new Dictionary<string, List<SemanticConceptDef>>(StringComparer.Ordinal);

	private static readonly Dictionary<string, List<SemanticConceptDef>> _byScope = new Dictionary<string, List<SemanticConceptDef>>(StringComparer.Ordinal);

	public static bool IsLoaded { get; private set; }

	public static int Count => _all.Count;

	public static IReadOnlyList<SemanticConceptDef> All => _all;

	public static void Initialize(string streamingAssetsRoot)
	{
		Reset();
		if (!string.IsNullOrEmpty(streamingAssetsRoot) && Directory.Exists(streamingAssetsRoot))
		{
			LoadFile(ContentPaths.BasePath(streamingAssetsRoot, RelativePath));
			LoadFile(ContentPaths.ModsPath(streamingAssetsRoot, RelativePath));
		}
		RebuildIndex();
		IsLoaded = true;
		Debug.Log((object)$"[SemanticConceptCatalog] 加载 {_all.Count} 个语义概念（可命名 {_byScope.Count} 个命名域）");
	}

	public static void Reset()
	{
		_byId.Clear();
		_all.Clear();
		_children.Clear();
		_byScope.Clear();
		IsLoaded = false;
	}

	public static bool TryGet(string conceptId, out SemanticConceptDef def)
	{
		if (string.IsNullOrEmpty(conceptId))
		{
			def = null;
			return false;
		}
		return _byId.TryGetValue(conceptId, out def);
	}

	public static bool Contains(string conceptId)
	{
		return !string.IsNullOrEmpty(conceptId) && _byId.ContainsKey(conceptId);
	}

	/// <summary>某个命名域（person/dynasty/settlement/polity/goods）的可命名概念；无结果时返回空表而非 null。</summary>
	public static List<SemanticConceptDef> GetByScope(string scope)
	{
		if (!string.IsNullOrEmpty(scope) && _byScope.TryGetValue(scope, out var list))
		{
			return list;
		}
		return new List<SemanticConceptDef>();
	}

	public static List<SemanticConceptDef> GetChildren(string parentId)
	{
		string key = parentId ?? string.Empty;
		if (_children.TryGetValue(key, out var list))
		{
			return list;
		}
		return new List<SemanticConceptDef>();
	}

	/// <summary>该概念是否进入命名空间（声明了 nameScopes 且有模拟锚点）。</summary>
	public static bool IsNameable(string conceptId)
	{
		return TryGet(conceptId, out var def) && def.IsNameable && def.HasAnchor;
	}

	private static void LoadFile(string path)
	{
		if (!File.Exists(path))
		{
			return;
		}
		try
		{
			SemanticConceptCollection collection = JsonUtility.FromJson<SemanticConceptCollection>(File.ReadAllText(path));
			if (collection?.concepts == null)
			{
				return;
			}
			foreach (SemanticConceptDef concept in collection.concepts)
			{
				if (concept == null || string.IsNullOrEmpty(concept.conceptId))
				{
					continue;
				}
				_byId[concept.conceptId] = concept;
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[SemanticConceptCatalog] 读取失败 " + path + " :: " + ex.Message));
		}
	}

	private static void RebuildIndex()
	{
		_all.Clear();
		_children.Clear();
		_byScope.Clear();
		_all.AddRange(_byId.Values);
		_all.Sort((a, b) => string.CompareOrdinal(a.conceptId, b.conceptId));
		foreach (SemanticConceptDef concept in _all)
		{
			string parent = concept.parentId ?? string.Empty;
			if (!_children.TryGetValue(parent, out var siblings))
			{
				siblings = new List<SemanticConceptDef>();
				_children[parent] = siblings;
			}
			siblings.Add(concept);
			if (concept.nameScopes == null)
			{
				continue;
			}
			foreach (string scope in concept.nameScopes)
			{
				if (string.IsNullOrEmpty(scope))
				{
					continue;
				}
				if (!_byScope.TryGetValue(scope, out var scoped))
				{
					scoped = new List<SemanticConceptDef>();
					_byScope[scope] = scoped;
				}
				if (!scoped.Contains(concept))
				{
					scoped.Add(concept);
				}
			}
		}
	}
}
}