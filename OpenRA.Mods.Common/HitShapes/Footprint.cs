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

using System;
using System.Collections.Generic;
using System.Linq;
using OpenRA.Graphics;
using OpenRA.Mods.Common.Graphics;
using OpenRA.Mods.Common.Traits;
using OpenRA.Primitives;

namespace OpenRA.Mods.Common.HitShapes
{
	[Desc("The occupied cells of the actor's building footprint, the same cells which block projectiles with",
		"BlocksProjectiles.OccupiedFootprintOnly. Assumes a rectangular map grid.")]
	public class FootprintShape : IHitShape
	{
		const int HalfCell = 512;

		public WDist OuterRadius { get; private set; }

		// Cell centers relative to the actor's CenterPosition.
		int2[] cells = [];

		public void Initialize() { }

		public void Initialize(BuildingInfo building)
		{
			var centerOffset = new int2((building.Dimensions.X - 1) * HalfCell, (building.Dimensions.Y - 1) * HalfCell)
				+ new int2(building.LocalCenterOffset.X, building.LocalCenterOffset.Y);

			cells = building.FootprintTiles(CPos.Zero, FootprintCellType.Occupied)
				.Concat(building.FootprintTiles(CPos.Zero, FootprintCellType.OccupiedUntargetable))
				.Select(cell => new int2(cell.X * 1024, cell.Y * 1024) - centerOffset)
				.ToArray();

			if (cells.Length == 0)
				throw new YamlException("A Footprint hit shape needs a building with occupied cells.");

			OuterRadius = new WDist(cells.Max(cell => new int2(Math.Abs(cell.X) + HalfCell, Math.Abs(cell.Y) + HalfCell).Length));
		}

		public WDist DistanceFromEdge(in WVec v)
		{
			var x = v.X;
			var y = v.Y;

			return new WDist(cells.Min(cell => new WVec(
				Math.Max(Math.Abs(x - cell.X) - HalfCell, 0),
				Math.Max(Math.Abs(y - cell.Y) - HalfCell, 0), 0).HorizontalLength));
		}

		public WDist DistanceFromEdge(WPos pos, WPos origin, WRot orientation)
		{
			return DistanceFromEdge((pos - new WPos(origin.X, origin.Y, pos.Z)).Rotate(-orientation));
		}

		IEnumerable<IRenderable> IHitShape.RenderDebugOverlay(HitShape hs, WorldRenderer wr, WPos origin, WRot orientation)
		{
			var shapeColor = hs.IsTraitDisabled ? Color.LightGray : Color.Yellow;

			foreach (var cell in cells)
			{
				var verts = new[]
				{
					new WVec(cell.X - HalfCell, cell.Y - HalfCell, 0),
					new WVec(cell.X + HalfCell, cell.Y - HalfCell, 0),
					new WVec(cell.X + HalfCell, cell.Y + HalfCell, 0),
					new WVec(cell.X - HalfCell, cell.Y + HalfCell, 0),
				}.Select(v => origin + v.Rotate(orientation)).ToArray();

				yield return new PolygonAnnotationRenderable(verts, origin, 1, shapeColor);
			}

			yield return new CircleAnnotationRenderable(origin, OuterRadius, 1, hs.IsTraitDisabled ? Color.Gray : Color.LimeGreen);
		}
	}
}
