using System;
using System.Collections.Generic;
using MyriadCreation.Core.Data;

namespace MyriadCreation.Simulation.State
{
/// <summary>
/// 地理知识分层（D217 扩展 S19）：地图知识不再是一张笼统的“已知/未知”位图，而是按政权分别记录
/// 四类知识：Reach（到过/大致可达）、Route（道路/航线/山口）、Settlement（聚落/资源/物产）、Political（主权/归属）。
/// 旧 API MarkKnown/IsKnown/KnownCount 语义固定为 Reach，保证既有城池/AI/行军读取不变；
/// 旧存档的 bitsBase64 恢复为 Reach，新增层在 layers 中向后兼容扩展。
/// </summary>
[Serializable]
public sealed class MapKnowledge
{
	[Flags]
	public enum MapKnowledgeLayer
	{
		None = 0,
		Reach = 1,
		Route = 2,
		Settlement = 4,
		Political = 8,
		All = Reach | Route | Settlement | Political
	}

	private readonly Dictionary<int, byte[]> _bits = new Dictionary<int, byte[]>();
	private readonly Dictionary<long, byte[]> _layerBits = new Dictionary<long, byte[]>();

	private int _tileCount;

	public int TileCount => _tileCount;

	/// <summary>兼容旧读取：Reach 层位图。</summary>
	public IReadOnlyDictionary<int, byte[]> Realms => _bits;

	public void Clear()
	{
		_bits.Clear();
		_layerBits.Clear();
		_tileCount = 0;
	}

	public void EnsureCapacity(int tileCount)
	{
		if (tileCount > _tileCount) _tileCount = tileCount;
	}

	/// <summary>旧入口：标记“到过/大致可达”（Reach 层）。</summary>
	public void MarkKnown(int realmId, int tileIndex)
	{
		MarkKnown(realmId, tileIndex, MapKnowledgeLayer.Reach);
	}

	/// <summary>按知识层标记；layer 可传单个层或位组合。</summary>
	public void MarkKnown(int realmId, int tileIndex, MapKnowledgeLayer layer)
	{
		if (realmId < 0 || tileIndex < 0 || layer == MapKnowledgeLayer.None) return;
		EnsureCapacity(tileIndex + 1);
		int byteIndex = tileIndex >> 3;
		byte mask = (byte)(1 << (tileIndex & 7));
		MapKnowledgeLayer[] singleLayers = { MapKnowledgeLayer.Reach, MapKnowledgeLayer.Route, MapKnowledgeLayer.Settlement, MapKnowledgeLayer.Political };
		for (int i = 0; i < singleLayers.Length; i++)
		{
			MapKnowledgeLayer one = singleLayers[i];
			if ((layer & one) == 0) continue;
			byte[] target = one == MapKnowledgeLayer.Reach ? GetOrCreate(_bits, realmId) : GetOrCreateLayer(realmId, one);
			if (byteIndex >= target.Length) Array.Resize(ref target, byteIndex + 1);
			target[byteIndex] |= mask;
			if (one == MapKnowledgeLayer.Reach) _bits[realmId] = target;
			else _layerBits[LayerKey(realmId, one)] = target;
		}
	}

	/// <summary>旧入口：语义固定为 Reach 层。</summary>
	public bool IsKnown(int realmId, int tileIndex)
	{
		return IsKnown(realmId, tileIndex, MapKnowledgeLayer.Reach);
	}

	/// <summary>查询是否具备某层（或若干层全部）知识。</summary>
	public bool IsKnown(int realmId, int tileIndex, MapKnowledgeLayer layer)
	{
		if (realmId < 0 || tileIndex < 0 || layer == MapKnowledgeLayer.None) return false;
		MapKnowledgeLayer[] singleLayers = { MapKnowledgeLayer.Reach, MapKnowledgeLayer.Route, MapKnowledgeLayer.Settlement, MapKnowledgeLayer.Political };
		for (int i = 0; i < singleLayers.Length; i++)
		{
			MapKnowledgeLayer one = singleLayers[i];
			if ((layer & one) == 0) continue;
			byte[] bits;
			if (one == MapKnowledgeLayer.Reach)
			{
				if (!_bits.TryGetValue(realmId, out bits)) return false;
			}
			else if (!_layerBits.TryGetValue(LayerKey(realmId, one), out bits))
			{
				return false;
			}
			int byteIndex = tileIndex >> 3;
			if (byteIndex >= bits.Length || (bits[byteIndex] & (1 << (tileIndex & 7))) == 0) return false;
		}
		return true;
	}

	public MapKnowledgeLayer GetKnownLayers(int realmId, int tileIndex)
	{
		MapKnowledgeLayer mask = MapKnowledgeLayer.None;
		MapKnowledgeLayer[] singleLayers = { MapKnowledgeLayer.Reach, MapKnowledgeLayer.Route, MapKnowledgeLayer.Settlement, MapKnowledgeLayer.Political };
		for (int i = 0; i < singleLayers.Length; i++)
		{
			if (IsKnown(realmId, tileIndex, singleLayers[i])) mask |= singleLayers[i];
		}
		return mask;
	}

	/// <summary>以 center 为圆心、切比雪夫半径 radius 揭示（斥候/行军视野用方形网格近似）；默认只揭示 Reach。</summary>
	public void RevealRadius(int realmId, int centerTile, int radius, int width, int height, MapKnowledgeLayer layer = MapKnowledgeLayer.Reach)
	{
		if (realmId < 0 || centerTile < 0 || width <= 0 || height <= 0) return;
		int cx = centerTile % width;
		int cy = centerTile / width;
		if (cy >= height) return;
		int r = Math.Max(0, radius);
		for (int y = Math.Max(0, cy - r); y <= Math.Min(height - 1, cy + r); y++)
		{
			for (int x = Math.Max(0, cx - r); x <= Math.Min(width - 1, cx + r); x++)
			{
				MarkKnown(realmId, y * width + x, layer);
			}
		}
	}

	/// <summary>政权对自己拥有的地块天然已知（Reach/Settlement/Political），并揭示一圈邻地 Reach。</summary>
	public void SeedOwnership(TileData[] tiles, int width, int height)
	{
		if (tiles == null || width <= 0 || height <= 0) return;
		for (int i = 0; i < tiles.Length; i++)
		{
			if (!tiles[i].exists) continue;
			int owner = tiles[i].ownerRealmId;
			if (owner < 0) continue;
			MarkKnown(owner, i, MapKnowledgeLayer.Reach | MapKnowledgeLayer.Settlement | MapKnowledgeLayer.Political);
			RevealRadius(owner, i, 1, width, height);
		}
	}

	public int KnownCount(int realmId)
	{
		return KnownCount(realmId, MapKnowledgeLayer.Reach);
	}

	public int KnownCount(int realmId, MapKnowledgeLayer layer)
	{
		byte[] bits;
		if (layer == MapKnowledgeLayer.Reach)
		{
			if (!_bits.TryGetValue(realmId, out bits)) return 0;
		}
		else if (!_layerBits.TryGetValue(LayerKey(realmId, layer), out bits))
		{
			return 0;
		}
		int count = 0;
		for (int i = 0; i < bits.Length; i++)
		{
			byte b = bits[i];
			while (b != 0)
			{
				count += b & 1;
				b >>= 1;
			}
		}
		return count;
	}

	public List<RealmKnowledgeSaveData> Capture()
	{
		List<RealmKnowledgeSaveData> result = new List<RealmKnowledgeSaveData>(_bits.Count);
		foreach (KeyValuePair<int, byte[]> pair in _bits)
		{
			RealmKnowledgeSaveData entry = new RealmKnowledgeSaveData
			{
				realmId = pair.Key,
				bitsBase64 = pair.Value == null || pair.Value.Length == 0 ? "" : Convert.ToBase64String(pair.Value)
			};
			// 分层数据按政权归并到 layers；旧读法只看 bitsBase64（Reach）。
			MapKnowledgeLayer[] layers = { MapKnowledgeLayer.Route, MapKnowledgeLayer.Settlement, MapKnowledgeLayer.Political };
			for (int i = 0; i < layers.Length; i++)
			{
				if (_layerBits.TryGetValue(LayerKey(pair.Key, layers[i]), out byte[] layerBits) && layerBits != null && layerBits.Length > 0)
				{
					entry.layers.Add(new MapKnowledgeLayerSaveData
					{
						layer = (int)layers[i],
						bitsBase64 = Convert.ToBase64String(layerBits)
					});
				}
			}
			result.Add(entry);
		}
		// 理论上某政权只会写非 Reach 层而没有 Reach；也一并捕获，避免丢知识。
		foreach (KeyValuePair<long, byte[]> pair in _layerBits)
		{
			int realmId = (int)(pair.Key >> 32);
			if (_bits.ContainsKey(realmId)) continue;
			MapKnowledgeLayer layer = (MapKnowledgeLayer)(int)(pair.Key & 0xFFFFFFFF);
			if (pair.Value == null || pair.Value.Length == 0) continue;
			RealmKnowledgeSaveData entry = new RealmKnowledgeSaveData { realmId = realmId, bitsBase64 = "" };
			entry.layers.Add(new MapKnowledgeLayerSaveData { layer = (int)layer, bitsBase64 = Convert.ToBase64String(pair.Value) });
			result.Add(entry);
		}
		return result;
	}

	public void Restore(IEnumerable<RealmKnowledgeSaveData> data, int tileCount)
	{
		Clear();
		EnsureCapacity(tileCount);
		if (data == null) return;
		foreach (RealmKnowledgeSaveData item in data)
		{
			if (item == null || item.realmId < 0) continue;
			if (!string.IsNullOrEmpty(item.bitsBase64))
			{
				try
				{
					_bits[item.realmId] = Convert.FromBase64String(item.bitsBase64);
				}
				catch (FormatException)
				{
					// 坏档段：该政权退回“全未知”，不让整档读失败。
				}
			}
			if (item.layers == null) continue;
			for (int i = 0; i < item.layers.Count; i++)
			{
				MapKnowledgeLayerSaveData layerEntry = item.layers[i];
				if (layerEntry == null || string.IsNullOrEmpty(layerEntry.bitsBase64)) continue;
				MapKnowledgeLayer layer = (MapKnowledgeLayer)layerEntry.layer;
				if (layer == MapKnowledgeLayer.Reach)
				{
					try { _bits[item.realmId] = Convert.FromBase64String(layerEntry.bitsBase64); }
					catch (FormatException) { }
					continue;
				}
				if (layer != MapKnowledgeLayer.Route && layer != MapKnowledgeLayer.Settlement && layer != MapKnowledgeLayer.Political) continue;
				try { _layerBits[LayerKey(item.realmId, layer)] = Convert.FromBase64String(layerEntry.bitsBase64); }
				catch (FormatException) { }
			}
		}
	}

	private byte[] GetOrCreate(Dictionary<int, byte[]> table, int realmId)
	{
		if (table.TryGetValue(realmId, out byte[] bits)) return bits;
		bits = new byte[Math.Max(1, (_tileCount + 7) / 8)];
		table[realmId] = bits;
		return bits;
	}

	private byte[] GetOrCreateLayer(int realmId, MapKnowledgeLayer layer)
	{
		long key = LayerKey(realmId, layer);
		if (_layerBits.TryGetValue(key, out byte[] bits)) return bits;
		bits = new byte[Math.Max(1, (_tileCount + 7) / 8)];
		_layerBits[key] = bits;
		return bits;
	}

	private static long LayerKey(int realmId, MapKnowledgeLayer layer)
	{
		return ((long)realmId << 32) | (uint)(int)layer;
	}
}

[Serializable]
public sealed class RealmKnowledgeSaveData
{
	public int realmId;
	public string bitsBase64;
	/// <summary>D217 分层扩展；旧档无此段 → 仅恢复 bitsBase64 为 Reach。</summary>
	public List<MapKnowledgeLayerSaveData> layers = new List<MapKnowledgeLayerSaveData>();
}

[Serializable]
public sealed class MapKnowledgeLayerSaveData
{
	public int layer;
	public string bitsBase64;
}
}