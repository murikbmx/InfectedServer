using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using InfinityScript;
using static InfinityScript.GSCFunctions;
using static InfectedServer.LevelClass.INFO;
using static InfectedServer.SoundClass;

namespace InfectedServer.KILLSTREAKS
{
	public class AC130 : BaseScript
	{
		private static bool AC130_IS_USE = true;

		private static int Duration = 45;

		public Dictionary<string, int> WeaponReloadTime = new Dictionary<string, int>()
		{
			//in milliseconds
			["ac130_25mm_mp"] = 1500,
			["ac130_40mm_mp"] = 3000,
			["ac130_105mm_mp"] = 5000
		};

		public AC130()
		{
			ScriptEvents.On("ac130", a => StartAC130((Entity)a[0]));
		}

		public void StartAC130(Entity player)
		{
			player.TeamPlayerCardSplash("used_ac130", "ac130");

			player.GiveWeapon("ac130_105mm_mp");
			player.GiveWeapon("ac130_40mm_mp");
			player.GiveWeapon("ac130_25mm_mp");
			player.SwitchToWeapon("ac130_105mm_mp");

			player.SetPlayerData("ac130Ammo105mm", player.GetWeaponAmmoClip("ac130_105mm_mp"));
			player.SetPlayerData("ac130Ammo40mm", player.GetWeaponAmmoClip("ac130_40mm_mp"));
			player.SetPlayerData("ac130Ammo25mm", player.GetWeaponAmmoClip("ac130_25mm_mp"));

			player.ThermalVisionFOFOverlayOn();

			AttachPlayer(player);
			WeaponFiredThread(player);
			ShotFired(player);

			Dictionary<string, HudElem> overlay = Overlay(player);
			HudElem timer = Timer(player, Duration);

			AC130UseWaiter(player, overlay, timer);

			ThermalVision(player, overlay);
		}

		public void ThermalVision(Entity player, Dictionary<string, HudElem> overlay)
		{
			bool inverted = false;

			player.VisionSetThermalForPlayer("ac130_enhanced_mp", 1);
			overlay["thermal_vision"].Alpha = 0.25f;
			overlay["enhanced_vision"].Alpha = 1;

			player.NotifyOnPlayerCommand("switch thermal", "+usereload");
			player.NotifyOnPlayerCommand("switch thermal", "+activate");

			player.OnNotify("switch thermal", p =>
			{
				if (!player.CurrentWeapon.Contains("ac130"))
					return;

				if (!inverted)
				{
					player.ThermalVisionOn();
					overlay["thermal_vision"].Alpha = 1;
					overlay["enhanced_vision"].Alpha = 0.25f;
				}
				else
				{
					player.ThermalVisionOff();
					overlay["thermal_vision"].Alpha = 0.25f;
					overlay["enhanced_vision"].Alpha = 1;
				}

				inverted = !inverted;
			});
		}

		public void AC130UseWaiter(Entity player, Dictionary<string, HudElem> overlay, HudElem timer)
		{
			float dur = Duration;
			OnInterval(500, () =>
			{
				dur -= 0.5f;

				if (!player.IsAlive)
				{
					AC130End(player, overlay, timer);
					return false;
				}

				if(dur == 0)
				{
					AC130End(player, overlay, timer);
					return false;
				}

				return player.IsPlayer;
			});
		}

		public void AC130End(Entity player, Dictionary<string, HudElem> overlay, HudElem timer)
		{
			foreach (var over in overlay.Values)
				over.Destroy();

			timer.Destroy();

			player.Unlink();
			player.ThermalVisionOff();
			player.ThermalVisionFOFOverlayOff();
			player.SetBlurForPlayer(0, 0);

			player.TakeWeapon("ac130_105mm_mp");
			player.TakeWeapon("ac130_40mm_mp");
			player.TakeWeapon("ac130_25mm_mp");
			player.SwitchToWeapon(player.GetField<string>("lastDroppableWeapon"));
		}

		public void AttachPlayer(Entity player)
		{
			if (!AC130_IS_USE)
				return;

			if (!player.IsPlayer)
				return;

			if (!player.IsAlive)
				return;

			player.PlayerLinkWeaponViewToDelta(AC130_LEVEL, "tag_player", 1.0f, 35, 35, 35, 35);
			player.SetPlayerAngles(AC130_LEVEL.GetTagAngles("tag_player"));
		}

		public void WeaponFiredThread(Entity player)
		{
			GameNotify.On("weapon_fired", (ent, p) =>
			{
				if (!AC130_IS_USE)
					return;

				if (!player.IsPlayer)
					return;

				if (!player.IsAlive)
					return;

				if (player.CurrentWeapon.Contains("ac130"))
				{
					string weapon = player.CurrentWeapon;

					switch (weapon)
					{
						case "ac130_105mm_mp":
							Earthquake(.2f, 1, AC130_MODEL_LEVEL.Origin, 1000);
							player.SetPlayerData("ac130Ammo105mm", player.GetWeaponAmmoClip(weapon));
							break;
						case "ac130_40mm_mp":
							Earthquake(.1f, .5f, AC130_MODEL_LEVEL.Origin, 1000);
							player.SetPlayerData("ac130Ammo40mm", player.GetWeaponAmmoClip(weapon));
							break;
						case "ac130_25mm_mp":
							player.SetPlayerData("ac130Ammo25mm", player.GetWeaponAmmoClip(weapon));
							break;
					}

					WeaponReload(player, weapon);
				}
				else
					return;
			});
		}

		public void ShotFired(Entity player)
		{
			GameNotify.On("projectile_impact", (ent, p) =>
			{
				if (!AC130_IS_USE)
					return;

				if (!player.IsPlayer)
					return;

				if (!player.IsAlive)
					return;

				string weapName = (string)p[0];
				Vector3 position = p[1].As<Vector3>();

				if (weapName.Contains("105"))
					Earthquake(0.5f, 1, position, 3500);

				if (weapName.Contains("40"))
					Earthquake(0.2f, .5f, position, 2000);
			});
		}

		public void WeaponReload(Entity player, string weapon)
		{
			AfterDelay(WeaponReloadTime[weapon], () =>
			{
				if (!AC130_IS_USE)
					return;

				if (!player.IsPlayer)
					return;

				if (!player.IsAlive)
					return;

				player.SetWeaponAmmoClip(weapon, 99999);

				switch (weapon)
				{
					case "ac130_105mm_mp":
						player.SetPlayerData("ac130Ammo105mm", player.GetWeaponAmmoClip(weapon));
						break;
					case "ac130_40mm_mp":
						player.SetPlayerData("ac130Ammo40mm", player.GetWeaponAmmoClip(weapon));
						break;
					case "ac130_25mm_mp":
						player.SetPlayerData("ac130Ammo25mm", player.GetWeaponAmmoClip(weapon));
						break;
				}
			});
		}

		public Dictionary<string, HudElem> Overlay(Entity player)
		{
			Dictionary<string, HudElem> overlay = new Dictionary<string, HudElem>()
			{
				["thermal_vision"] = NewClientHudElem(player),
				["enhanced_vision"] = NewClientHudElem(player)
			};

			overlay["thermal_vision"].X = 200;
			overlay["thermal_vision"].Y = 0;
			overlay["thermal_vision"].AlignX = HudElem.XAlignments.Left;
			overlay["thermal_vision"].AlignY = HudElem.YAlignments.Top;
			overlay["thermal_vision"].HorzAlign = HudElem.HorzAlignments.Left;
			overlay["thermal_vision"].VertAlign = HudElem.VertAlignments.Top;
			overlay["thermal_vision"].FontScale = 2.5f;
			overlay["thermal_vision"].SetText("FLIR");
			overlay["thermal_vision"].Alpha = 1;

			overlay["enhanced_vision"].X = -200;
			overlay["enhanced_vision"].Y = 0;
			overlay["enhanced_vision"].AlignX = HudElem.XAlignments.Right;
			overlay["enhanced_vision"].AlignY = HudElem.YAlignments.Top;
			overlay["enhanced_vision"].HorzAlign = HudElem.HorzAlignments.Right;
			overlay["enhanced_vision"].VertAlign = HudElem.VertAlignments.Top;
			overlay["enhanced_vision"].FontScale = 2.5f;
			overlay["enhanced_vision"].SetText("OPT");
			overlay["enhanced_vision"].Alpha = 1;

			player.SetBlurForPlayer(1.2f, 0);

			return overlay;
		}

		public HudElem Timer(Entity player, int duration)
		{
			HudElem timer = NewClientHudElem(player);
			timer.X = -100;
			timer.Y = 0;
			timer.AlignX = HudElem.XAlignments.Right;
			timer.AlignY = HudElem.YAlignments.Bottom;
			timer.HorzAlign = HudElem.HorzAlignments.Right_Adjustable;
			timer.VertAlign = HudElem.VertAlignments.Bottom_Adjustable;
			timer.FontScale = 2.5f;
			timer.SetTimer(duration);
			timer.Alpha = 1;
			return timer;
		}
	}
}
