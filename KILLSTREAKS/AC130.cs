using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using InfinityScript;
using InfectedServer;
using static InfectedServer.LevelClass.INFO;
using static InfectedServer.SoundClass;

namespace InfectedServer.KILLSTREAKS
{
	public class AC130 : BaseScript
	{
		private Dictionary<string, int> KillClients = new Dictionary<string, int>();
		private Dictionary<string, bool> ActiveForPlayer = new Dictionary<string, bool>();
		/*public static int RandomInt(int value)
		{
			return Function.Call<int>("RandomInt", value);
		}*/
		private void iPrintBold(Entity player, string message)
		{
			player.Call("iprintlnbold", message);
		}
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
			OnNotify("ac130", (owner, pos) => StartAC130(owner.As<Entity>()));
			PlayerConnected += new Action<Entity>(player =>
			{
				if (KillClients.ContainsKey(player.HWID.ToLower()))
					KillClients[player.HWID.ToLower()] = 0;
				else
					KillClients.Add(player.HWID.ToLower(), 0);

				if (ActiveForPlayer.ContainsKey(player.HWID.ToLower()))
					ActiveForPlayer[player.HWID.ToLower()] = false;
				else
					ActiveForPlayer.Add(player.HWID.ToLower(), false);


				player.SpawnedPlayer += new Action(() =>
				{
					if (KillClients.ContainsKey(player.HWID.ToLower()))
						KillClients[player.HWID.ToLower()] = 0;
					else
						KillClients.Add(player.HWID.ToLower(), 0);

					if (ActiveForPlayer.ContainsKey(player.HWID.ToLower()))
						ActiveForPlayer[player.HWID.ToLower()] = false;
					else
						ActiveForPlayer.Add(player.HWID.ToLower(), false);
				});
			});
		}

		// Old IS can't unsubscribe OnNotify handlers, so every AC130 run gets its own flag;
		// handlers of finished runs check it and do nothing.
		public class Session
		{
			public bool Active = true;
		}

		public void StartAC130(Entity player)
		{
			if (!player.IsValidPlayer())
				return;

			Session session = new Session();

			player.TeamPlayerCardSplash("used_ac130", "ac130");
			player.SetField("old_health", player.Health);
			player.SetField("health", 9999);
			iPrintBold(player, "^3You are invisible for ^250 ^1seconds");
			player.Call("hide");
			//Notify("set_vest_armor", player);
			player.GiveWeapon("ac130_105mm_mp");
			player.GiveWeapon("ac130_40mm_mp");
			player.GiveWeapon("ac130_25mm_mp");
			player.SwitchToWeapon("ac130_105mm_mp");

			player.Call("SetPlayerData", "ac130Ammo105mm", player.Call<int>("GetWeaponAmmoClip", "ac130_105mm_mp"));
			player.Call("SetPlayerData", "ac130Ammo40mm", player.Call<int>("GetWeaponAmmoClip", "ac130_40mm_mp"));
			player.Call("SetPlayerData", "ac130Ammo25mm", player.Call<int>("GetWeaponAmmoClip", "ac130_25mm_mp"));

			player.Call("ThermalVisionFOFOverlayOn");
			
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

			player.Call("VisionSetThermalForPlayer", "ac130_enhanced_mp", 1);
			overlay["thermal_vision"].Alpha = 0.25f;
			overlay["enhanced_vision"].Alpha = 1;

			player.Call("notifyOnPlayerCommand", "switch thermal", "+usereload");
			player.Call("notifyOnPlayerCommand", "switch thermal", "+activate");

			player.OnNotify("switch thermal", ent =>
			{
				// Handlers from earlier AC130 runs stay registered; with them the toggle fired
				// twice from the second run on and thermal never actually switched.
				if (!session.Active || !player.IsPlayer)
					return;

				if (!player.CurrentWeapon.Contains("ac130"))
					return;

				if (!inverted)
				{
					player.Call("ThermalVisionOn");
					overlay["thermal_vision"].Alpha = 1;
					overlay["enhanced_vision"].Alpha = 0.25f;
				}
				else
				{
					player.Call("ThermalVisionOff");
					overlay["thermal_vision"].Alpha = 0.25f;
					overlay["enhanced_vision"].Alpha = 1;
				}

				inverted = !inverted;
			});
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
					session.Active = false;
					return false;
				}

				if (!player.IsAlive || dur <= 0)
				{
					session.Active = false;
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
			player.Call("show");

			foreach (var over in overlay.Values)
				over.Call("Destroy");

			timer.Call("Destroy");
			player.Call("UnLink");
			player.Call("ThermalVisionOff");
			player.Call("ThermalVisionFOFOverlayOff");
			player.Call("setBlurForPlayer", 0, 0);

			player.TakeWeapon("ac130_105mm_mp");
			player.TakeWeapon("ac130_40mm_mp");
			player.TakeWeapon("ac130_25mm_mp");
			player.SwitchToWeapon(player.GetField<string>("lastDroppableWeapon"));
			//Notify("set_vest_armor", player);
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

			player.Call("PlayerLinkWeaponviewToDelta", AC130_LEVEL, "tag_player", 1.0f, 35, 35, 35, 35);
			player.Call("SetPlayerAngles", AC130_LEVEL.Call<Vector3>("GetTagAngles", "tag_player"));
		}

		public void WeaponFiredThread(Entity player, Session session)
		{
			// Was a script-wide OnNotify: any player's shot reloaded the AC130 gunner's weapon,
			// and one more handler was added per AC130 run.
			player.OnNotify("weapon_fired", (ent, weaponName) =>
			{
				if (!session.Active)
					return;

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
							if (AC130_MODEL_LEVEL != null)
								Function.Call("earthquake", .2f, 1, AC130_MODEL_LEVEL.Origin, 1000);
							player.Call("SetPlayerData", "ac130Ammo105mm", player.Call<int>("GetWeaponAmmoClip", weapon));
							//PlayDialog(player);
							break;
						case "ac130_40mm_mp":
							if (AC130_MODEL_LEVEL != null)
								Function.Call("earthquake", .1f, .5f, AC130_MODEL_LEVEL.Origin, 1000);
							player.Call("SetPlayerData", "ac130Ammo40mm", player.Call<int>("GetWeaponAmmoClip", weapon));
							break;
						case "ac130_25mm_mp":
							player.Call("SetPlayerData", "ac130Ammo25mm", player.Call<int>("GetWeaponAmmoClip", weapon));
							break;
					}

					WeaponReload(player, weapon);
				}
				else
					return;
			});
		}
		/*public void PlayDialog(Entity self, string reason = "fire")
		{
			string[] Dialogs =
			{
			"ac130_plt_gottahurt",
			"ac130_fco_iseepieces",
			"ac130_fco_oopsiedaisy",
			"ac130_fco_goodkill",
			"ac130_fco_yougothim",
			"ac130_fco_yougothim2",
			"ac130_fco_thatsahit",
			"ac130_fco_directhit",
			"ac130_fco_rightontarget",
			"ac130_fco_okyougothim",
			"ac130_fco_within2feet",
			"ac130_fco_nice",
			"ac130_fco_directhits",
			"ac130_fco_iseepieces",
			"ac130_fco_goodkill",
			"ac130_fco_yougothim",
			"ac130_fco_yougothim2",
			"ac130_fco_thatsahit",
			"ac130_fco_directhit",
			"ac130_fco_rightontarget",
			"ac130_fco_okyougothim",
			"ac130_fco_moreenemy",
			"ac130_fco_getthatguy",
			"ac130_fco_guymovin",
			"ac130_fco_getperson",
			"ac130_fco_guyrunnin",
			"ac130_fco_gotarunner",
			"ac130_fco_backonthose",
			"ac130_fco_gonnagethim",
			"ac130_fco_personnelthere",
			"ac130_fco_nailthoseguys",
			"ac130_fco_lightemup",
			"ac130_fco_takehimout",
			"ac130_plt_yeahcleared",
			"ac130_plt_copysmoke",
			"ac130_fco_rightthere",
			"ac130_fco_tracking",
			"ac130_fco_movingagain",
			"ac130_fco_doveonground",
			"ac130_fco_knockedwind",
			"ac130_fco_downstillmoving",
			"ac130_fco_gettinbackup",
			"ac130_fco_yepstillmoving",
			"ac130_fco_stillmoving"
			};

			int i = RandomInt(Dialogs.Length);

			if (reason == "fire")
				PlayLeaderDialogAC130(self, "ac130_gnr_shot1");
			else if (reason == "random")
				PlayLeaderDialogAC130(self, Dialogs[i]);
		}*/
		public void ShotFired(Entity player, Session session)
		{
			OnNotify("projectile_impact", (weaponName, position, radius) =>
			{
				if (!session.Active)
					return;

				if (!AC130_IS_USE)
					return;

				if (!player.IsPlayer)
					return;

				if (!player.IsAlive)
					return;

				string weapName = weaponName.As<string>();

				if (weapName.Contains("105"))
					Function.Call("earthquake", 0.5f, 1, position, 3500);

				if (weapName.Contains("40"))
					Function.Call("earthquake", 0.2f, .5f, position, 2000);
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

				player.Call("SetWeaponAmmoClip", weapon, 99999);

				switch (weapon)
				{
					case "ac130_105mm_mp":
						player.Call("SetPlayerData", "ac130Ammo105mm", player.Call<int>("GetWeaponAmmoClip", weapon));
						break;
					case "ac130_40mm_mp":
						player.Call("SetPlayerData", "ac130Ammo40mm", player.Call<int>("GetWeaponAmmoClip", weapon));
						break;
					case "ac130_25mm_mp":
						player.Call("SetPlayerData", "ac130Ammo25mm", player.Call<int>("GetWeaponAmmoClip", weapon));
						break;
				}
			});
		}
		public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
		{
			try
			{
				//if (weapon.Contains("ac130"))
					//PlayDialog(attacker, "random");
				// HWID of a non-client (world/trigger) reads client memory at a foreign index.
				if (!attacker.IsValidPlayer())
					return;

				if (player != attacker && mod != "MOD_FALLING" && mod != "MOD_SUICIDE")
				{
					if (KillClients.ContainsKey(attacker.HWID.ToLower()))
					{
						KillClients[attacker.HWID.ToLower()]++;

						if (KillClients[attacker.HWID.ToLower()] >= 45 && !ActiveForPlayer[attacker.HWID.ToLower()])
						{
							Notify("Incoming_ac130", attacker);
							ActiveForPlayer[attacker.HWID.ToLower()] = true;
						}
					}
					else
					{
						KillClients.Add(attacker.HWID.ToLower(), 0);
					}
				}
			}

			catch (Exception e)
			{
				//UL.ServerPrint("ERROR AntiCamp[OnPlayerKilled.Message]: " + e.Message);
			}

		}
		public Dictionary<string, HudElem> Overlay(Entity player)
		{
			Dictionary<string, HudElem> overlay = new Dictionary<string, HudElem>()
			{
				["thermal_vision"] = HudElem.NewClientHudElem(player),
				["enhanced_vision"] = HudElem.NewClientHudElem(player)
			};

			overlay["thermal_vision"].X = 200;
			overlay["thermal_vision"].Y = 0;
			overlay["thermal_vision"].AlignX = "left";
			overlay["thermal_vision"].AlignY = "top";
			overlay["thermal_vision"].HorzAlign = "left";
			overlay["thermal_vision"].VertAlign = "top";
			overlay["thermal_vision"].FontScale = 2.5f;
			overlay["thermal_vision"].SetText("FLIR");
			overlay["thermal_vision"].Alpha = 1;

			overlay["enhanced_vision"].X = -200;
			overlay["enhanced_vision"].Y = 0;
			overlay["enhanced_vision"].AlignX = "right";
			overlay["enhanced_vision"].AlignY = "top";
			overlay["enhanced_vision"].HorzAlign = "right";
			overlay["enhanced_vision"].VertAlign = "top";
			overlay["enhanced_vision"].FontScale = 2.5f;
			overlay["enhanced_vision"].SetText("OPT");
			overlay["enhanced_vision"].Alpha = 1;

			player.Call("setBlurForPlayer", 1.2f, 0);

			return overlay;
		}

		public HudElem Timer(Entity player, int duration)
		{
			HudElem timer = HudElem.NewClientHudElem(player);
			timer.X = -100;
			timer.Y = 0;
			timer.AlignX = "right";
			timer.AlignY = "bottom";
			timer.HorzAlign = "right_adjustable";
			timer.VertAlign = "bottom_adjustable";
			timer.FontScale = 2.5f;
			timer.Call("SetTimer", duration);
			timer.Alpha = 1;
			return timer;
		}
		public void Say(Entity self, string messageFriendly, string messageEnemy)
		{
			for (int i = 0; i < 18; i++)
			{
				if (Entity.GetEntity(i).IsPlayer)
				{
					if (Entity.GetEntity(i).GetField<string>("SessionTeam") == self.GetField<string>("SessionTeam"))
						Utilities.RawSayTo(Entity.GetEntity(i), messageFriendly);
					else
						Utilities.RawSayTo(Entity.GetEntity(i), messageEnemy);
				}
				// was "else break": everyone after the first empty slot got no message
			}
		}
	}
}

