using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using InfinityScript;

using static InfectedServer.LevelClass.INFO;
using static InfectedServer.SoundClass;

namespace InfectedServer.KILLSTREAKS
{
	public class RemoteMissile : BaseScript
	{
		private Dictionary<string, int> KillClients = new Dictionary<string, int>();
		private Dictionary<string, bool> ActiveForPlayer = new Dictionary<string, bool>();
		public static Entity UAV_MODEL;
		private static int Duration = 15;

		public RemoteMissile()
		{
			Call("precacheShader", "ac130_overlay_105mm");

			OnNotify("spawn_uav", () => SpawnUAV());

			OnNotify("remote_mortar", (player) => RideUAV(player.As<Entity>()));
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

		public void SpawnUAV()
		{
			// Maps without "uavrig_script_model": InitializateLevel leaves UAV null.
			if (UAV == null)
				return;

			UAV_MODEL = Function.Call<Entity>("spawn", "script_model", UAV.Call<Vector3>("getTagOrigin", "tag_origin"));
			UAV_MODEL.Call("setModel", "vehicle_predator_b");

			double zOffset = 6300;
			double angle = 0;
			double radiusOffset = 6100;
			double xOffset = (double)Math.Cos(angle) * radiusOffset;
			double yOffset = (double)Math.Sin(angle) * radiusOffset;
			Vector3 angleVector = Function.Call<Vector3>("vectorNormalize", new Vector3((float)xOffset, (float)yOffset, (float)zOffset));
			angleVector = (angleVector * 6100);

			UAV_MODEL.Call("linkTo", UAV, "tag_origin", angleVector, new Vector3(0, (float)angle - 90, 10));
		}

		public void RideUAV(Entity player)
		{
			if (!player.IsValidPlayer())
				return;

			if (UAV_MODEL == null)
			{
				Log.Error("[INFECTED] Predator: no UAV on this map (uavrig_script_model missing)");
				return;
			}

			player.TeamPlayerCardSplash("used_remote_mortar", "remote_mortar");

			player.Call("ThermalVisionFOFOverlayOn");
			player.Call("ThermalVisionOn");

			AttachPlayer(player);
			Overlay(player);
			ShotFiredDarkScreenOverlay(player);

			UAVShotingWaiter(player);
			//player.Call("hide");
			//iPrintBold(player, "^3You are invisible for ^215 ^1seconds");
			Say(player, "^8" + player.Name + "^7: I got Predator^7!", "^9" + player.Name + "^7: I got Predator^7!");
		}

		public void AttachPlayer(Entity player)
		{
			player.Call("PlayerLinkWeaponviewToDelta", UAV_MODEL, "tag_player", 1.0f, 40, 40, 25, 40);
			AfterDelay(250, () =>
			{
				if (player.IsPlayer)
					player.Call("SetPlayerAngles", Function.Call<Vector3>("vectorToAngles", UAV.Origin - player.Call<Vector3>("GetEye")));
			});
		}

		public void Overlay(Entity player)
		{
			HudElem overlay = HudElem.NewClientHudElem(player);
			overlay.X = 0;
			overlay.Y = 0;
			overlay.AlignX = "left";
			overlay.AlignY = "top";
			overlay.HorzAlign = "fullscreen";
			overlay.VertAlign = "fullscreen";
			overlay.SetShader("ac130_overlay_105mm", 640, 480);
			overlay.Sort = -10;
			overlay.Archived = true;

			player.SetField("overlay_uav_ac130_105mm", new Parameter(overlay));
		}

		public void UAVShotingWaiter(Entity player)
		{
			player.Call("DisableOffhandWeapons");
			player.Call("DisableWeaponSwitch");

			OnInterval(100, () =>
			{
				// Player left: the engine freed their HUD, nothing to clean up - and any
				// player method on the empty slot is a script error.
				if (!player.IsPlayer)
					return false;

				// Died before firing: used to leave them linked to the UAV with the overlay,
				// thermal and disabled weapons.
				if (!player.IsAlive)
				{
					player.GetField<HudElem>("overlay_uav_ac130_105mm").Call("destroy");
					player.Call("unlink");
					player.Call("ThermalVisionFOFOverlayOff");
					player.Call("ThermalVisionOff");
					player.Call("EnableOffhandWeapons");
					player.Call("EnableWeaponSwitch");
					return false;
				}

				if (player.Call<int>("attackbuttonpressed") == 1)
				{
					ShotFiredDarkScreenOverlay(player);

					// The end point was just the direction * 15000 (a point near the map origin),
					// so the missile flew towards the world origin, not where the player aimed.
					Vector3 start = UAV_MODEL.Origin - new Vector3(0, 0, 25);
					Entity missile = Call<Entity>("magicBullet",
						"remotemissile_projectile_mp",
						start,
						start + Call<Vector3>("anglestoforward", player.Call<Vector3>("getplayerangles")) * 15000,
						player);

					MissileEyes(player, missile);

					player.GetField<HudElem>("overlay_uav_ac130_105mm").Call("destroy");
					return false;
				}
				return true;
			});
		}

		public void MissileEyes(Entity player, Entity rocket)
		{
			player.Call("unlink");

			player.Call("VisionSetMissileCamForPlayer", "black_bw", 0);

			if (!player.IsPlayer)
				return;

			player.Call("CameraLinkTo", rocket, "tag_origin");
			player.Call("ControlsLinkTo", rocket);

			// A local flag, not rocket.SetField("delete"): the old IS keeps entity objects (and
			// their fields) per entity number, so a later rocket reusing this number would see
			// "delete" already set and never give the player their controls back.
			bool handled = false;

			rocket.OnNotify("death", ent =>
			{
				if (handled)
					return;

				handled = true;

				if (!player.IsPlayer)
					return;

				player.Call("ControlsUnlink");
				//player.Call("FreezeControls", true);
				StaticEffect(player, 500);

				AfterDelay(500, () =>
				{
					if (!player.IsPlayer)
						return;

					//player.Call("show");
					//player.Call("FreezeControls", false);
					player.Call("ThermalVisionFOFOverlayOff");
					player.Call("ThermalVisionOff");
					player.Call("CameraUnlink");
					StopUsingRemote(player);

					player.Call("EnableOffhandWeapons");
					player.Call("EnableWeaponSwitch");
					player.Call("EnableWeapons");

					player.TakeWeapon(GetKillstreakWeapon("predator_missile"));
					player.SwitchToWeapon(player.GetField<string>("lastDroppableWeapon"));
				});

			});

		}

		private void StaticEffect(Entity player, int duration)
		{
			if (!player.IsPlayer)
				return;

			HudElem staticBG = HudElem.NewClientHudElem(player);
			staticBG.HorzAlign = "Fullscreen";
			staticBG.VertAlign = "Fullscreen";
			staticBG.SetShader("white", 640, 480);
			staticBG.Archived = true;
			staticBG.Sort = 10;

			HudElem staticFG = HudElem.NewClientHudElem(player);
			staticFG.HorzAlign = "Fullscreen";
			staticFG.VertAlign = "Fullscreen";
			staticFG.SetShader("ac130_overlay_grain", 640, 480);
			staticFG.Archived = true;
			staticFG.Sort = 20;
			AfterDelay(duration, () =>
			{
				// Client HUD is freed by the engine when the player leaves.
				if (!player.IsPlayer)
					return;

				staticFG.Call("Destroy");
				staticBG.Call("Destroy");
			});

			return;
		}

		public void ShotFiredDarkScreenOverlay(Entity player)
		{
			HudElem darkScreenOverlay = HudElem.NewClientHudElem(player);
			darkScreenOverlay.X = 0;
			darkScreenOverlay.Y = 0;
			darkScreenOverlay.AlignX = "left";
			darkScreenOverlay.AlignY = "top";
			darkScreenOverlay.HorzAlign = "fullscreen";
			darkScreenOverlay.VertAlign = "fullscreen";
			darkScreenOverlay.SetShader("black", 640, 480);
			darkScreenOverlay.Sort = -10;
			darkScreenOverlay.Alpha = 1;

			AfterDelay(1000, () =>
			{
				if (!player.IsPlayer)
					return;

				darkScreenOverlay.Call("fadeOverTime", 1f);
				darkScreenOverlay.Alpha = 0;
				AfterDelay(500, () =>
				{
					if (player.IsPlayer)
						darkScreenOverlay.Call("destroy");
				});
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
					if (KillClients.ContainsKey(attacker.HWID.ToLower()))
					{
						KillClients[attacker.HWID.ToLower()]++;

						if (KillClients[attacker.HWID.ToLower()] >= 15 && !ActiveForPlayer[attacker.HWID.ToLower()])
						{
							Notify("predator_missile", attacker);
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