using System;
using System.Collections.Generic;

using InfinityScript;
using static InfinityScript.GSCFunctions;
using static InfectedServer.LevelClass.INFO;

namespace InfectedServer.KILLSTREAKS
{
	public class AC130 : BaseScript
	{
		private Dictionary<string, int> KillClients = new Dictionary<string, int>();
		private Dictionary<string, bool> ActiveForPlayer = new Dictionary<string, bool>();

		private static bool AC130_IS_USE = true;

		private static int Duration = 50;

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
			PlayerConnected += new Action<Entity>(player =>
			{
				ResetCounters(player);
				player.OnNotify("spawned_player", p => ResetCounters(player));
			});
		}

		private void ResetCounters(Entity player)
		{
			string hwid = player.HWID.ToLower();
			KillClients[hwid] = 0;
			ActiveForPlayer[hwid] = false;
		}

		/// <summary>One AC130 run: its notify subscriptions are dropped when it ends.</summary>
		public class Session
		{
			public bool Active = true;
			public readonly List<IDisposable> Subscriptions = new List<IDisposable>();

			public void End()
			{
				Active = false;
				foreach (IDisposable sub in Subscriptions)
					sub.Dispose();
				Subscriptions.Clear();
			}
		}

		public void StartAC130(Entity player)
		{
			if (!player.IsValidPlayer())
				return;

			Session session = new Session();

			player.TeamPlayerCardSplash("used_ac130", "ac130");
			player.SetField("old_health", player.Health);
			player.Health = 9999;
			player.IPrintLnBold("^3You are invisible for ^2" + Duration + " ^1seconds");
			player.Hide();
			player.GiveWeapon("ac130_105mm_mp");
			player.GiveWeapon("ac130_40mm_mp");
			player.GiveWeapon("ac130_25mm_mp");
			player.SwitchToWeapon("ac130_105mm_mp");

			player.SetPlayerData("ac130Ammo105mm", player.GetWeaponAmmoClip("ac130_105mm_mp"));
			player.SetPlayerData("ac130Ammo40mm", player.GetWeaponAmmoClip("ac130_40mm_mp"));
			player.SetPlayerData("ac130Ammo25mm", player.GetWeaponAmmoClip("ac130_25mm_mp"));

			player.ThermalVisionFOFOverlayOn();

			AttachPlayer(player);
			WeaponFiredThread(player, session);
			ShotFired(player, session);

			Dictionary<string, HudElem> overlay = Overlay(player);
			HudElem timer = Timer(player, Duration);

			AC130UseWaiter(player, overlay, timer, session);

			ThermalVision(player, overlay, session);
			Say(player, "^8" + player.Name + "^7: I got AC130^7!", "^9" + player.Name + "^7: I got AC130^7!");
		}

		public void ThermalVision(Entity player, Dictionary<string, HudElem> overlay, Session session)
		{
			bool inverted = false;

			player.VisionSetThermalForPlayer("ac130_enhanced_mp", 1);
			overlay["thermal_vision"].Alpha = 0.25f;
			overlay["enhanced_vision"].Alpha = 1;

			// Bind once per connection (script fields are cleared on connect): every bind makes
			// the engine send one more "switch thermal" per key press.
			if (!player.HasField("ac130_thermal_bound"))
			{
				player.NotifyOnPlayerCommand("switch thermal", "+usereload");
				player.NotifyOnPlayerCommand("switch thermal", "+activate");
				player.SetField("ac130_thermal_bound", 1);
			}

			session.Subscriptions.Add(player.OnNotify("switch thermal", p =>
			{
				if (!session.Active || !player.IsPlayer)
					return;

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
			}));
		}

		public void AC130UseWaiter(Entity player, Dictionary<string, HudElem> overlay, HudElem timer, Session session)
		{
			float dur = Duration;
			OnInterval(500, () =>
			{
				dur -= 0.5f;

				// Player left: the engine already freed their HUD and the slot is no longer a
				// client - calling AC130End (show/UnLink/Destroy) on it is a script error.
				if (!player.IsPlayer)
				{
					session.End();
					return false;
				}

				if (!player.IsAlive || dur <= 0)
				{
					session.End();
					AC130End(player, overlay, timer);
					return false;
				}

				return true;
			});
		}

		public void AC130End(Entity player, Dictionary<string, HudElem> overlay, HudElem timer)
		{
			// Restore the player first: if anything below fails they must not stay
			// invisible with 9999 health.
			player.Health = player.GetField<int>("old_health");
			player.Show();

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
			player.SwitchToWeapon(player.GetFieldOr("lastDroppableWeapon", string.Empty));
		}

		public void AttachPlayer(Entity player)
		{
			if (!AC130_IS_USE)
				return;

			if (!player.IsPlayer)
				return;

			if (!player.IsAlive)
				return;

			// Maps without the ac130 rig (InitializateLevel didn't find it).
			if (AC130_LEVEL == null)
				return;

			player.PlayerLinkWeaponViewToDelta(AC130_LEVEL, "tag_player", 1.0f, 35, 35, 35, 35);
			player.SetPlayerAngles(AC130_LEVEL.GetTagAngles("tag_player"));
		}

		public void WeaponFiredThread(Entity player, Session session)
		{
			// Only this player's shots (was a script-wide handler once).
			session.Subscriptions.Add(player.OnNotify("weapon_fired", p =>
			{
				if (!session.Active)
					return;

				if (!AC130_IS_USE)
					return;

				if (!player.IsPlayer)
					return;

				if (!player.IsAlive)
					return;

				string weapon = player.CurrentWeapon;

				if (!weapon.Contains("ac130"))
					return;

				switch (weapon)
				{
					case "ac130_105mm_mp":
						if (AC130_MODEL_LEVEL != null)
							Earthquake(.2f, 1, AC130_MODEL_LEVEL.Origin, 1000);
						player.SetPlayerData("ac130Ammo105mm", player.GetWeaponAmmoClip(weapon));
						break;
					case "ac130_40mm_mp":
						if (AC130_MODEL_LEVEL != null)
							Earthquake(.1f, .5f, AC130_MODEL_LEVEL.Origin, 1000);
						player.SetPlayerData("ac130Ammo40mm", player.GetWeaponAmmoClip(weapon));
						break;
					case "ac130_25mm_mp":
						player.SetPlayerData("ac130Ammo25mm", player.GetWeaponAmmoClip(weapon));
						break;
				}

				WeaponReload(player, weapon);
			}));
		}

		public void ShotFired(Entity player, Session session)
		{
			// IS 1.0 script-wide OnNotify: "projectile_impact" from any entity.
			session.Subscriptions.Add(GameNotify.On("projectile_impact", (ent, p) =>
			{
				if (!session.Active)
					return;

				if (!AC130_IS_USE)
					return;

				if (!player.IsPlayer)
					return;

				if (!player.IsAlive)
					return;

				if (p.Length < 2)
					return;

				string weapName = (string)p[0];
				Vector3 position = p[1].As<Vector3>();

				if (weapName.Contains("105"))
					Earthquake(0.5f, 1, position, 3500);

				if (weapName.Contains("40"))
					Earthquake(0.2f, .5f, position, 2000);
			}));
		}

		public void WeaponReload(Entity player, string weapon)
		{
			if (!WeaponReloadTime.TryGetValue(weapon, out int reloadTime))
				return;

			AfterDelay(reloadTime, () =>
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

		public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
		{
			try
			{
				// HWID of a non-client (world/trigger) reads client memory at a foreign index.
				if (!attacker.IsValidPlayer())
					return;

				if (player != attacker && mod != "MOD_FALLING" && mod != "MOD_SUICIDE")
				{
					string hwid = attacker.HWID.ToLower();
					if (KillClients.ContainsKey(hwid))
					{
						KillClients[hwid]++;

						if (KillClients[hwid] >= 45 && !ActiveForPlayer[hwid])
						{
							ScriptEvents.Raise("Incoming_ac130", attacker);
							ActiveForPlayer[hwid] = true;
						}
					}
					else
					{
						KillClients.Add(hwid, 0);
						ActiveForPlayer[hwid] = false;
					}
				}
			}
			catch (Exception e)
			{
				InfinityScript.Log.Error("[INFECTED] AC130.OnPlayerKilled: " + e);
			}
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

		public void Say(Entity self, string messageFriendly, string messageEnemy)
		{
			foreach (Entity player in Players)
			{
				if (!player.IsPlayer)
					continue;

				if (player.SessionTeam == self.SessionTeam)
					Utilities.RawSayTo(player, messageFriendly);
				else
					Utilities.RawSayTo(player, messageEnemy);
			}
		}
	}
}
