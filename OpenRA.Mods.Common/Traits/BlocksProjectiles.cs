#region Copyright & License Information
/*
 * Copyright (c) The OpenRA Developers and Contributors
 * This file is part of OpenRA, which is free software. It is made
 * available to you under the terms of the GNU General Public License
 * as published by the Free Software Foundation, either version 3 of
 * the License, or (at your option) any later version. For more
 * information, see COPYING.
 */
#endregion

using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using OpenRA.Traits;

namespace OpenRA.Mods.Common.Traits
{
	[Desc("This actor blocks bullets and missiles with 'Blockable' property.")]
	public class BlocksProjectilesInfo : ConditionalTraitInfo, IBlocksProjectilesInfo
	{
		public readonly WDist Height = WDist.FromCells(1);

		[Desc("Determines what projectiles to block based on their allegiance to the wall owner.")]
		public readonly PlayerRelationship ValidRelationships = PlayerRelationship.Ally | PlayerRelationship.Neutral | PlayerRelationship.Enemy;

		[Desc("Only the fully occupied cells of the building footprint block, instead of the whole hit shape. ",
			"Passable parts of a building, like a yard, let projectiles through.")]
		public readonly bool OccupiedFootprintOnly = false;

		public override object Create(ActorInitializer init) { return new BlocksProjectiles(this); }
	}

	public class BlocksProjectiles : ConditionalTrait<BlocksProjectilesInfo>, IBlocksProjectiles
	{
		// Footprints never change: the occupied cells of a building type are worked out once.
		static readonly ConditionalWeakTable<BuildingInfo, HashSet<CVec>> OccupiedOffsets = [];

		public BlocksProjectiles(BlocksProjectilesInfo info)
			: base(info) { }

		WDist IBlocksProjectiles.BlockingHeight => Info.Height;

		PlayerRelationship IBlocksProjectiles.ValidRelationships { get { return Info.ValidRelationships; } }

		public static bool AnyBlockingActorAt(World world, WPos pos)
		{
			var dat = world.Map.DistanceAboveTerrain(pos);

			return world.ActorMap.GetActorsAt(world.Map.CellContaining(pos))
				.Any(a => a.TraitsImplementing<IBlocksProjectiles>()
					.Where(t => t.BlockingHeight > dat)
					.Any(Exts.IsTraitEnabled));
		}

		// The ignored actor is the one firing: a blocking building, like a defense tower, never blocks its own shots.
		public static bool AnyBlockingActorsBetween(World world, Player owner, WPos start, WPos end, WDist width, out WPos hit, Actor ignoredActor = null)
		{
			return AnyBlockingActorsBetween(world, owner, start, end, width, out hit, out _, ignoredActor);
		}

		public static bool AnyBlockingActorsBetween(
			World world, Player owner, WPos start, WPos end, WDist width, out WPos hit, out Actor blocker, Actor ignoredActor = null)
		{
			foreach (var a in world.FindBlockingActorsOnLine(start, end, width))
			{
				if (a == ignoredActor)
					continue;

				if (BlocksLine(a, owner, start, end, out hit))
				{
					blocker = a;
					return true;
				}
			}

			hit = WPos.Zero;
			blocker = null;
			return false;
		}

		/// <summary>Whether a blocking actor found on the line between start and end stops a projectile of the owner.</summary>
		public static bool BlocksLine(Actor blocker, Player owner, WPos start, WPos end, out WPos hit)
		{
			hit = WPos.Zero;

			var blockers = blocker.TraitsImplementing<IBlocksProjectiles>()
				.Where(Exts.IsTraitEnabled).Where(t => t.ValidRelationships.HasRelationship(blocker.Owner.RelationshipWith(owner)))
				.ToList();

			if (blockers.Count == 0)
				return false;

			var map = blocker.World.Map;
			var length = (end - start).Length;
			var building = blocker.Info.TraitInfoOrDefault<BuildingInfo>();

			if (building != null && blockers.OfType<BlocksProjectiles>().Any(t => t.Info.OccupiedFootprintOnly))
			{
				var location = blocker.Trait<Building>().TopLeft;
				var occupied = OccupiedOffsets.GetValue(building, info => info.FootprintTiles(CPos.Zero, FootprintCellType.Occupied)
					.Concat(info.FootprintTiles(CPos.Zero, FootprintCellType.OccupiedUntargetable))
					.Select(cell => cell - CPos.Zero)
					.ToHashSet());

				// Walk the line in steps well below a cell, so no occupied cell is skipped.
				for (var travelled = 0; travelled < length; travelled += 128)
				{
					var pos = start + (end - start) * travelled / length;

					if (!occupied.Contains(map.CellContaining(pos) - location))
						continue;

					var height = map.DistanceAboveTerrain(pos);

					if (!blockers.Any(t => t.BlockingHeight > height))
						continue;

					hit = pos;
					return true;
				}

				return false;
			}

			var hitPos = start.MinimumPointLineProjection(end, blocker.CenterPosition);
			var dat = map.DistanceAboveTerrain(hitPos);
			if ((hitPos - start).Length < length && blockers.Any(t => t.BlockingHeight > dat))
			{
				hit = hitPos;
				return true;
			}

			return false;
		}
	}
}
