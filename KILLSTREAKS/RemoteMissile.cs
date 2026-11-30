using System;
using System.Collections.Generic;
using InfinityScript;

using static InfinityScript.GSCFunctions;
using static InfectedServer.LevelClass.INFO;

namespace InfectedServer.KILLSTREAKS
{
	public class RemoteMissile : BaseScript
	{
		private Dictionary<string, int> KillClients = new Dictionary<string, int>();
		private Dictionary<string, bool> ActiveForPlayer = new Dictionary<string, bool>();
		public static Entity UAV_MODEL;

		public RemoteMissile()
		{
			PreCacheShader("ac130_overlay_105mm");

			ScriptEvents.On("spawn_uav", a => SpawnUAV());

			ScriptEvents.On("remote_mortar", a => RideUAV((Entity)a[0]));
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

		public void SpawnUAV()
		{
			// Maps without "uavrig_script_model": InitializateLevel leaves UAV null.
			if (UAV == null)
				return;

			UAV_MODEL = Spawn("script_model", UAV.GetTagOrigin("tag_origin"));
			UAV_MODEL.SetModel("vehicle_predator_b");

			double zOffset = 6300;
			double angle = 0;
			double radiusOffset = 6100;
			double xOffset = Math.Cos(angle) * radiusOffset;
			double yOffset = Math.Sin(angle) * radiusOffset;
			Vector3 angleVector = VectorNormalize(new Vector3((float)xOffset, (float)yOffset, (float)zOffset));
			angleVector = (angleVector * 6100);

			UAV_MODEL.LinkTo(UAV, "tag_origin", angleVector, new Vector3(0, (float)angle - 90, 10));
		}

		public void RideUAV(Entity player)
		{
			if (!player.IsValidPlayer())
				return;

			if (UAV_MODEL == null)
			{
				InfinityScript.Log.Error("[INFECTED] Predator: no UAV on this map (uavrig_script_model missing)");
				return;
			}

			player.TeamPlayerCardSplash("used_remote_mortar", "remote_mortar");

			player.ThermalVisionFOFOverlayOn();
			player.ThermalVisionOn();

			AttachPlayer(player);
			Overlay(player);
			ShotFiredDarkScreenOverlay(player);

			UAVShotingWaiter(player);
			Say(player, "^8" + player.Name + "^7: I got Predator^7!", "^9" + player.Name + "^7: I got Predator^7!");
		}

		public void AttachPlayer(Entity player)
		{
			player.PlayerLinkWeaponViewToDelta(UAV_MODEL, "tag_player", 1.0f, 40, 40, 25, 40);
			AfterDelay(250, () =>
			{
				if (player.IsPlayer)
					player.SetPlayerAngles(VectorToAngles(UAV.Origin - player.GetEye()));
			});
		}

		public void Overlay(Entity player)
		{
			HudElem overlay = NewClientHudElem(player);
			overlay.X = 0;
			overlay.Y = 0;
			overlay.AlignX = HudElem.XAlignments.Left;
			overlay.AlignY = HudElem.YAlignments.Top;
			overlay.HorzAlign = HudElem.HorzAlignments.Fullscreen;
			overlay.VertAlign = HudElem.VertAlignments.Fullscreen;
			overlay.SetShader("ac130_overlay_105mm", 640, 480);
			overlay.Sort = -10;
			overlay.Archived = true;

			player.SetField("overlay_uav_ac130_105mm", new Parameter(overlay));
		}

		public void UAVShotingWaiter(Entity player)
		{
			player.DisableOffhandWeapons();
			player.DisableWeaponSwitch();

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
					player.GetField<HudElem>("overlay_uav_ac130_105mm").Destroy();
					player.Unlink();
					player.ThermalVisionFOFOverlayOff();
					player.ThermalVisionOff();
					player.EnableOffhandWeapons();
					player.EnableWeaponSwitch();
					return false;
				}

				if (player.AttackButtonPressed())
				{
					ShotFiredDarkScreenOverlay(player);

					// The end point was just the direction * 15000 (a point near the map origin),
					// so the missile flew towards the world origin, not where the player aimed.
					Vector3 start = UAV_MODEL.Origin - new Vector3(0, 0, 25);
					Entity missile = MagicBullet(
						"remotemissile_projectile_mp",
						start,
						start + AnglesToForward(player.GetPlayerAngles()) * 15000,
						player);

					MissileEyes(player, missile);

					player.GetField<HudElem>("overlay_uav_ac130_105mm").Destroy();
					return false;
				}
				return true;
			});
		}

		public void MissileEyes(Entity player, Entity rocket)
		{
			player.Unlink();

			player.VisionSetMissileCamForPlayer("black_bw", 0);

			if (!player.IsPlayer)
				return;

			player.CameraLinkTo(rocket, "tag_origin");
			player.ControlsLinkTo(rocket);

			// A local subscription, not rocket.SetField("delete"): entity objects (and their
			// fields) are kept per entity number, so a later rocket reusing this number would see
			// "delete" already set and never give the player their controls back.
			IDisposable deathSub = null;
			deathSub = rocket.OnNotify("death", p =>
			{
				deathSub.Dispose();

				if (!player.IsPlayer)
					return;

				player.ControlsUnlink();
				StaticEffect(player, 500);

				AfterDelay(500, () =>
				{
					if (!player.IsPlayer)
						return;

					player.ThermalVisionFOFOverlayOff();
					player.ThermalVisionOff();
					player.CameraUnlink();
					StopUsingRemote(player);

					player.EnableOffhandWeapons();
					player.EnableWeaponSwitch();
					player.EnableWeapons();

					player.TakeWeapon(GetKillstreakWeapon("predator_missile"));
					player.SwitchToWeapon(player.GetFieldOr("lastDroppableWeapon", string.Empty));
				});
			});
		}

		private void StaticEffect(Entity player, int duration)
		{
			if (!player.IsPlayer)
				return;

			HudElem staticBG = NewClientHudElem(player);
			staticBG.HorzAlign = HudElem.HorzAlignments.Fullscreen;
			staticBG.VertAlign = HudElem.VertAlignments.Fullscreen;
			staticBG.SetShader("white", 640, 480);
			staticBG.Archived = true;
			staticBG.Sort = 10;

			HudElem staticFG = NewClientHudElem(player);
			staticFG.HorzAlign = HudElem.HorzAlignments.Fullscreen;
			staticFG.VertAlign = HudElem.VertAlignments.Fullscreen;
			staticFG.SetShader("ac130_overlay_grain", 640, 480);
			staticFG.Archived = true;
			staticFG.Sort = 20;
			AfterDelay(duration, () =>
			{
				// Client HUD is freed by the engine when the player leaves.
				if (!player.IsPlayer)
					return;

				staticFG.Destroy();
				staticBG.Destroy();
			});
		}

		public void ShotFiredDarkScreenOverlay(Entity player)
		{
			HudElem darkScreenOverlay = NewClientHudElem(player);
			darkScreenOverlay.X = 0;
			darkScreenOverlay.Y = 0;
			darkScreenOverlay.AlignX = HudElem.XAlignments.Left;
			darkScreenOverlay.AlignY = HudElem.YAlignments.Top;
			darkScreenOverlay.HorzAlign = HudElem.HorzAlignments.Fullscreen;
			darkScreenOverlay.VertAlign = HudElem.VertAlignments.Fullscreen;
			darkScreenOverlay.SetShader("black", 640, 480);
			darkScreenOverlay.Sort = -10;
			darkScreenOverlay.Alpha = 1;

			AfterDelay(1000, () =>
			{
				if (!player.IsPlayer)
					return;

				darkScreenOverlay.FadeOverTime(1f);
				darkScreenOverlay.Alpha = 0;
				AfterDelay(500, () =>
				{
					if (player.IsPlayer)
						darkScreenOverlay.Destroy();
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
					string hwid = attacker.HWID.ToLower();
					if (KillClients.ContainsKey(hwid))
					{
						KillClients[hwid]++;

						if (KillClients[hwid] >= 15 && !ActiveForPlayer[hwid])
						{
							ScriptEvents.Raise("predator_missile", attacker);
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
				InfinityScript.Log.Error("[INFECTED] RemoteMissile.OnPlayerKilled: " + e);
			}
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
