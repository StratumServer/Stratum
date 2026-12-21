using System;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace Vintagestory.Server;

// Shared eye-to-hitbox reach math. One place so block reach, entity-interaction reach, and (later)
// combat reach all measure the same way: shortest distance from the player's eye to the target's
// axis-aligned box, compared against PickingRange + a slack for lag. Nothing should be interactable
// beyond that.
internal static class StratumReach
{
	public static FastVec3d EyePos(ServerPlayer player)
	{
		return player.Entity.Pos.XYZFast.Add(player.Entity.LocalEyePos);
	}

	public static double MaxReach(ServerPlayer player, double slack)
	{
		return Math.Max(0.0, player.WorldData.PickingRange) + Math.Max(0.0, slack);
	}

	// Shortest distance from the eye to the block's unit cell AABB.
	public static double BlockDistance(ServerPlayer player, BlockPos pos)
	{
		FastVec3d eyes = EyePos(player);
		double nearestX = Clamp(eyes.X, pos.X, pos.X + 1);
		double nearestY = Clamp(eyes.Y, pos.InternalY, pos.InternalY + 1);
		double nearestZ = Clamp(eyes.Z, pos.Z, pos.Z + 1);
		double dx = eyes.X - nearestX;
		double dy = eyes.Y - nearestY;
		double dz = eyes.Z - nearestZ;
		return Math.Sqrt(dx * dx + dy * dy + dz * dz);
	}

	// Shortest distance from the eye to the entity's selection hitbox (falls back to the entity
	// centre if it has no selection box), or to its interaction boxes when those are nearer.
	public static double EntityDistance(ServerPlayer player, Entity target)
	{
		FastVec3d eyes = EyePos(player);
		double hull = InteractionBoxDistance(target, eyes.X, eyes.Y, eyes.Z);
		if (target.SelectionBox == null)
		{
			double dx = eyes.X - target.Pos.X;
			double dy = eyes.Y - target.Pos.Y;
			double dz = eyes.Z - target.Pos.Z;
			return Math.Min(hull, Math.Sqrt(dx * dx + dy * dy + dz * dz));
		}

		Cuboidd box = target.SelectionBox.ToDouble().Translate(target.Pos.X, target.Pos.Y, target.Pos.Z);
		return Math.Min(hull, box.ShortestDistanceFrom(eyes.X, eyes.Y, eyes.Z));
	}

	// Shortest distance from a point to the boxes an IStratumInteractionBoxes behavior lists, or
	// infinity when the entity has none. A boat's selection box is a small cube at its middle
	// (3 x 1.2 x 3 on the vanilla sailboat and on modded longboats), so without this a player at
	// the helm or a seat near either end is out of reach of the boat they are standing in.
	public static double InteractionBoxDistance(Entity target, double x, double y, double z)
	{
		double best = double.PositiveInfinity;
		var behaviors = target?.SidedProperties?.Behaviors;
		if (behaviors == null) return best;
		for (int i = 0; i < behaviors.Count; i++)
		{
			if (behaviors[i] is not IStratumInteractionBoxes source) continue;
			Cuboidd[] boxes = source.StratumInteractionBoxes();
			if (boxes == null) continue;
			for (int j = 0; j < boxes.Length; j++)
			{
				Cuboidd box = boxes[j].Translate(target.Pos.X, target.Pos.Y, target.Pos.Z);
				best = Math.Min(best, box.ShortestDistanceFrom(x, y, z));
			}
		}
		return best;
	}

	private static double Clamp(double value, double min, double max)
	{
		if (value < min) return min;
		if (value > max) return max;
		return value;
	}
}
