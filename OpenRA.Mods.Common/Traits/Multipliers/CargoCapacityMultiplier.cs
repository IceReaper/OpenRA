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

namespace OpenRA.Mods.Common.Traits
{
	[Desc("Modifies the maximum weight the cargo of this actor holds.")]
	public class CargoCapacityMultiplierInfo : ConditionalTraitInfo
	{
		[FieldLoader.Require]
		[Desc("Percentage modifier to apply.")]
		public readonly int Modifier = 100;

		public override object Create(ActorInitializer init) { return new CargoCapacityMultiplier(this); }
	}

	public class CargoCapacityMultiplier : ConditionalTrait<CargoCapacityMultiplierInfo>, ICargoCapacityModifier
	{
		public CargoCapacityMultiplier(CargoCapacityMultiplierInfo info)
			: base(info) { }

		int ICargoCapacityModifier.GetCargoCapacityModifier() { return IsTraitDisabled ? 100 : Info.Modifier; }
	}
}
