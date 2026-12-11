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
using OpenRA.Mods.Common.Lint;
using OpenRA.Widgets;

namespace OpenRA.Mods.Common.Widgets.Logic.Ingame
{
	[ChromeLogicArgsHotkeys("FasterKey", "SlowerKey")]
	public class GameSpeedHotkeyLogic : ChromeLogic
	{
		[ObjectCreator.UseCtor]
		public GameSpeedHotkeyLogic(Widget widget, ModData modData, World world, Dictionary<string, MiniYaml> logicArgs)
		{
			var faster = logicArgs.TryGetValue("FasterKey", out var yaml) ? modData.Hotkeys[yaml.Value] : new HotkeyReference();
			var slower = logicArgs.TryGetValue("SlowerKey", out yaml) ? modData.Hotkeys[yaml.Value] : new HotkeyReference();

			// Slowest first.
			var speeds = modData.GetOrCreate<GameSpeeds>().Speeds.OrderByDescending(s => s.Value.Timestep).ToArray();

			widget.Get<LogicKeyListenerWidget>("PLAYER_KEYHANDLER").AddHandler(e =>
			{
				if (e.Event != KeyInputEvent.Down || world.IsReplay || world.IsGameOver)
					return false;

				var step = faster.IsActivatedBy(e) ? 1 : slower.IsActivatedBy(e) ? -1 : 0;
				if (step == 0)
					return false;

				var index = Array.FindIndex(speeds, s => s.Value == world.GameSpeed) + step;
				if (index >= 0 && index < speeds.Length)
					world.IssueOrder(Order.FromTargetString("RequestGameSpeed", speeds[index].Key, true));

				return true;
			});
		}
	}
}
