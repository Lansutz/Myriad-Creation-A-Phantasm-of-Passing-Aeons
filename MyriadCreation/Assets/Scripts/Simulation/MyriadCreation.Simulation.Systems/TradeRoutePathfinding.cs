using System;
using System.Collections.Generic;
using MyriadCreation.Core.Data;
using MyriadCreation.Simulation.State;
using MyriadCreation.World.Hydrology;
using UnityEngine;

namespace MyriadCreation.Simulation.Systems
{
/// <summary>
/// 既有区域商路共用的地块寻路。陆路使用真实地形成本，水路复用通航定义；
/// 返回路径包含起讫区域中心，供路线效率、商队移动和旧档修复共同消费。
/// </summary>
public static class TradeRoutePathfinding
{
	private static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
	private static readonly int[] DY = { 0, 0, 1, -1, 1, -1, 1, -1 };

	public static bool TryFindPath(TileData[] tiles, int mapWidth, int fromTile, int toTile,
		out List<int> path, out TransportMode transportMode)
	{
		path = null;
		transportMode = TransportMode.Land;
		if (!ValidMap(tiles, mapWidth) || !IsLandPassable(tiles, fromTile)
			|| !IsLandPassable(tiles, toTile)) return false;
		if (fromTile == toTile)
		{
			path = new List<int> { fromTile };
			return true;
		}

		// 保持既有 ClassifyRoute 的水运优先语义，但现在必须给出真实连续节点。
		if (TryFindWaterPath(tiles, mapWidth, fromTile, toTile, out path, out transportMode))
			return true;
		transportMode = TransportMode.Land;
		return TryFindLandPath(tiles, mapWidth, fromTile, toTile, out path);
	}

	/// <summary>检查现有路线仍具有正确端点、连续节点和与运输方式一致的可通行性。</summary>
	public static bool IsUsablePath(TileData[] tiles, int mapWidth, TradeRoute route,
		int fromTile, int toTile)
	{
		if (!ValidMap(tiles, mapWidth) || route?.nodeTileIndices == null
			|| route.nodeTileIndices.Count == 0 || !IsLandPassable(tiles, fromTile)
			|| !IsLandPassable(tiles, toTile)) return false;
		List<int> nodes = route.nodeTileIndices;
		if (nodes[0] != fromTile || nodes[nodes.Count - 1] != toTile) return false;
		for (int i = 0; i < nodes.Count; i++)
		{
			int node = nodes[i];
			bool passable = route.transportMode == TransportMode.Land
				? IsLandPassable(tiles, node)
				: (i == 0 || i == nodes.Count - 1
					? IsLandPassable(tiles, node) : IsBoatPassable(tiles, node));
			if (!passable) return false;
			if (i > 0 && !AreAdjacent(mapWidth, tiles.Length, nodes[i - 1], node,
				route.transportMode == TransportMode.Land)) return false;
		}
		return true;
	}

	/// <summary>逐段核算真实路径成本；陆路读取地形／道路，水路按实际连续航行步数累计。</summary>
	public static bool TryCalculatePathCost(TileData[] tiles, int mapWidth, IReadOnlyList<int> path,
		TransportMode transportMode, out float cost)
	{
		cost = 0f;
		if (!ValidMap(tiles, mapWidth) || path == null || path.Count == 0
			|| (transportMode != TransportMode.Land && transportMode != TransportMode.River
				&& transportMode != TransportMode.Sea)
			|| !IsLandPassable(tiles, path[0]) || !IsLandPassable(tiles, path[path.Count - 1])) return false;
		if (path.Count == 1) return true;
		for (int i = 0; i < path.Count; i++)
		{
			int node = path[i];
			bool passable = transportMode == TransportMode.Land
				? IsLandPassable(tiles, node)
				: (i == 0 || i == path.Count - 1 ? IsLandPassable(tiles, node) : IsBoatPassable(tiles, node));
			if (!passable) return false;
			if (i == 0) continue;
			if (!TryDirection(mapWidth, tiles.Length, path[i - 1], node,
				transportMode == TransportMode.Land, out int direction)) return false;
			float step = 1f;
			if (transportMode == TransportMode.Land)
			{
				if (direction >= 4 && !DiagonalCornerOpen(tiles, mapWidth, path[i - 1], direction)) return false;
				step = direction >= 4 ? 1.4142135f : 1f;
				float terrainCost = BarrierSystem.CalculateBaseMovementCost(tiles[node]);
				if (!IsFinitePositive(terrainCost)) return false;
				step *= terrainCost;
			}
			cost += step;
			if (!IsFinitePositive(cost)) return false;
		}
		return true;
	}

	private static bool TryFindLandPath(TileData[] tiles, int width, int start, int end,
		out List<int> path)
	{
		path = null;
		var frontier = new PriorityQueue<int, float>();
		var cameFrom = new Dictionary<int, int>();
		var costs = new Dictionary<int, float> { [start] = 0f };
		var closed = new HashSet<int>();
		frontier.Enqueue(start, Heuristic(width, start, end));
		int iterations = 0;
		int maxIterations = Math.Max(16, tiles.Length * 8);
		while (frontier.Count > 0 && iterations++ < maxIterations)
		{
			int current = frontier.Dequeue();
			if (!closed.Add(current)) continue;
			if (current == end)
			{
				path = Reconstruct(cameFrom, start, end);
				return true;
			}
			for (int direction = 0; direction < 8; direction++)
			{
				if (!TryNeighbor(width, tiles.Length, current, direction, out int next)) continue;
				if (closed.Contains(next) || !IsLandPassable(tiles, next)) continue;
				if (direction >= 4 && !DiagonalCornerOpen(tiles, width, current, direction)) continue;
				float step = direction >= 4 ? 1.4142135f : 1f;
				float terrainCost = BarrierSystem.CalculateBaseMovementCost(tiles[next]);
				if (!IsFinitePositive(terrainCost)) continue;
				float nextCost = costs[current] + step * terrainCost;
				if (!IsFinitePositive(nextCost)) continue;
				if (costs.TryGetValue(next, out float previous) && nextCost >= previous) continue;
				cameFrom[next] = current;
				costs[next] = nextCost;
				frontier.Enqueue(next, nextCost + Heuristic(width, next, end));
			}
		}
		return false;
	}

	private static bool TryFindWaterPath(TileData[] tiles, int width, int start, int end,
		out List<int> path, out TransportMode mode)
	{
		path = null;
		mode = TransportMode.Land;
		var targets = new HashSet<int>();
		for (int direction = 0; direction < 4; direction++)
			if (TryNeighbor(width, tiles.Length, end, direction, out int target)
				&& IsBoatPassable(tiles, target)) targets.Add(target);
		if (targets.Count == 0) return false;

		var queue = new Queue<int>();
		var previous = new Dictionary<int, int>();
		var visited = new HashSet<int>();
		for (int direction = 0; direction < 4; direction++)
		{
			if (!TryNeighbor(width, tiles.Length, start, direction, out int first)
				|| !IsBoatPassable(tiles, first) || !visited.Add(first)) continue;
			previous[first] = -1;
			queue.Enqueue(first);
		}
		while (queue.Count > 0)
		{
			int current = queue.Dequeue();
			if (targets.Contains(current))
			{
				var water = new List<int>();
				for (int node = current; node >= 0; node = previous[node]) water.Add(node);
				water.Reverse();
				path = new List<int>(water.Count + 2) { start };
				path.AddRange(water);
				path.Add(end);
				mode = TransportMode.River;
				for (int i = 0; i < water.Count; i++)
				{
					if (RiverNavigability.Classify(tiles[water[i]]) == WaterBodyKind.River) continue;
					mode = TransportMode.Sea;
					break;
				}
				return true;
			}
			for (int direction = 0; direction < 4; direction++)
			{
				if (!TryNeighbor(width, tiles.Length, current, direction, out int next)
					|| !IsBoatPassable(tiles, next) || !visited.Add(next)) continue;
				previous[next] = current;
				queue.Enqueue(next);
			}
		}
		return false;
	}

	private static bool DiagonalCornerOpen(TileData[] tiles, int width, int current, int direction)
	{
		int x = current % width;
		int y = current / width;
		// 两个正交侧格必须真实存在且可通行，避免斜穿不可通行地形的夹角。
		int horizontal = y * width + x + DX[direction];
		int vertical = (y + DY[direction]) * width + x;
		return IsLandPassable(tiles, horizontal) && IsLandPassable(tiles, vertical);
	}

	private static List<int> Reconstruct(Dictionary<int, int> cameFrom, int start, int end)
	{
		var path = new List<int>();
		int current = end;
		while (current != start)
		{
			path.Add(current);
			if (!cameFrom.TryGetValue(current, out current)) return null;
		}
		path.Add(start);
		path.Reverse();
		return path;
	}

	private static float Heuristic(int width, int from, int to)
	{
		int dx = Math.Abs(from % width - to % width);
		int dy = Math.Abs(from / width - to / width);
		// BarrierSystem 的最小地形成本为 0.3，保证启发式不高估真实剩余成本。
		return 0.3f * (Math.Max(dx, dy) + 0.4142135f * Math.Min(dx, dy));
	}

	private static bool AreAdjacent(int width, int length, int from, int to, bool diagonal)
		=> TryDirection(width, length, from, to, diagonal, out _);

	private static bool TryDirection(int width, int length, int from, int to, bool diagonal, out int direction)
	{
		direction = -1;
		if (from == to) return false;
		for (int candidate = 0; candidate < (diagonal ? 8 : 4); candidate++)
		{
			if (!TryNeighbor(width, length, from, candidate, out int next) || next != to) continue;
			direction = candidate;
			return true;
		}
		return false;
	}

	private static bool TryNeighbor(int width, int length, int tile, int direction, out int next)
	{
		next = -1;
		int x = tile % width;
		int y = tile / width;
		int nx = x + DX[direction];
		int ny = y + DY[direction];
		if (nx < 0 || nx >= width || ny < 0) return false;
		int index = ny * width + nx;
		if (index < 0 || index >= length) return false;
		next = index;
		return true;
	}

	private static bool ValidMap(TileData[] tiles, int width)
		=> tiles != null && tiles.Length > 0 && width > 0;

	private static bool IsLandPassable(TileData[] tiles, int index)
		=> index >= 0 && index < tiles.Length && tiles[index].exists
			&& tiles[index].isLand && tiles[index].passable;

	private static bool IsBoatPassable(TileData[] tiles, int index)
		=> index >= 0 && index < tiles.Length && RiverNavigability.IsBoatPassable(tiles[index]);

	private static bool IsFinitePositive(float value)
		=> !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f;
}
}
