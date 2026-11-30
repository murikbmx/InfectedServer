using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using InfinityScript;

using static InfinityScript.GSCFunctions;
using static InfectedServer.LevelClass.INFO;

namespace InfectedServer.KILLSTREAKS
{
    public class PaveLow : BaseScript
    {
        private readonly Dictionary<Entity, IDisposable> DamageSubs = new Dictionary<Entity, IDisposable>();

        public PaveLow()
        {
            ScriptEvents.On("final_heli", a => StartPavelow((Entity)a[0]));
        }

        public void StartPavelow(Entity player)
        {
            if (!CanSpawnAirVehicle())
            {
                AirSpaceTooCrowded(player);
                return;
            }

            player.SetField("old_pos", player.Origin);

            player.GiveWeapon("heli_remote_mp");
            player.SwitchToWeapon("heli_remote_mp");

            Entity heli = HeliSetup(player, player.Angles.Y);
            heli.SetMaxPitchRoll(35, 35);
            heli.SetYawSpeed(80, 80);
            heli.SetSpeed(100, 95);

            heli.SetField("owner", player);

            int MaxGoals = 1;
            Action goal = new Action(() => { });
            goal = new Action(() =>
            {
                if (MaxGoals == 0)
                    return;

                if (MaxGoals == 1)
                {
                    DamageHandler(heli);
                    HeliMove(player, heli);
                }

                MaxGoals--;
            });
            RemoteTurret(player, heli);
            SetVehGoalPos(goal, heli, new Vector3(player.Origin.X, player.Origin.Y, AIR_HEIGHT));

            player.ExplosiveBullets();
        }

        public void RemoteTurret(Entity player, Entity heli)
        {
            Entity mgTurret = SpawnTurret("misc_turret", heli.Origin, "pavelow_minigun_mp");
            mgTurret.LinkTo(heli, "tag_origin", new Vector3(310, 0, -120), heli.Angles);
            mgTurret.SetModel("weapon_minigun");
            mgTurret.HideAllParts();
            player.HideAllParts();
            mgTurret.MakeTurretOperable();

            heli.SetField("turret", mgTurret);

            player.PlayerLinkWeaponViewToDelta(mgTurret, "tag_player", 0, 180, 180, 180, 80, false);
            player.PlayerLinkedSetViewZNear(false);
            player.PlayerLinkedSetUseBaseAngleForViewClamp();
            player.RemoteControlTurret(mgTurret);

            player.PlayerLinkTo(heli, "tag_origin", 0, 180, 180, 180, 80, false);
            player.ThermalVisionFOFOverlayOn();
            ThermalVision(player);
        }

        public void ThermalVision(Entity player)
        {
            bool inverted = false;

            player.NotifyOnPlayerCommand("switch thermal", "+usereload");
            player.NotifyOnPlayerCommand("switch thermal", "+activate");

            player.OnNotify("switch thermal", p =>
            {
                if (!player.CurrentWeapon.Contains("heli_remote_mp"))
                    return;

                if (!inverted)
                    player.ThermalVisionOn();
                else
                    player.ThermalVisionOff();

                inverted = !inverted;
            });
        }

        public void SetVehGoalPos(Action action_goal, Entity heli, Vector3 endPos, bool stopAtPos = true)
        {
            if (heli.HasField("delete"))
                return;

            heli.SetVehGoalPos(endPos, stopAtPos);
            OnInterval(500, () =>
            {
                if (heli.HasField("delete"))
                    return false;

                if (heli.Origin.DistanceTo2D(endPos) <= 50)
                {
                    action_goal.Invoke();
                    return false;
                }
                return true;
            });
        }

        public void HeliMove(Entity player, Entity heli)
        {
            bool forward_move = false;
            bool back_move = false;

            bool right_move = false;
            bool left_move = false;

            player.NotifyOnPlayerCommand("forward_press", "+forward");
            player.NotifyOnPlayerCommand("forward_unpress", "-forward");

            player.NotifyOnPlayerCommand("back_press", "+back");
            player.NotifyOnPlayerCommand("back_unpress", "-back");

            player.NotifyOnPlayerCommand("moveleft_press", "+moveleft");
            player.NotifyOnPlayerCommand("moveleft_unpress", "-moveleft");

            player.NotifyOnPlayerCommand("moveright_press", "+moveright");
            player.NotifyOnPlayerCommand("moveright_unpress", "-moveright");

            player.OnNotify("forward_press", p => forward_move = true);
            player.OnNotify("forward_unpress", p => forward_move = false);

            player.OnNotify("back_press", p => back_move = true);
            player.OnNotify("back_unpress", p => back_move = false);

            player.OnNotify("moveleft_press", p => left_move = true);
            player.OnNotify("moveleft_unpress", p => left_move = false);

            player.OnNotify("moveright_press", p => right_move = true);
            player.OnNotify("moveright_unpress", p => right_move = false);



            Vector3 lbAngles;
            Vector3 origin;
            Vector3 forward;

            OnInterval(100, () =>
            {

                if (!(forward_move || back_move || right_move || left_move))
                    return true;

                lbAngles = heli.Angles;
                origin = heli.Origin;
                forward = AnglesToForward(lbAngles);


                if (forward_move)
                    heli.SetVehGoalPos(new Vector3((origin + forward * 256).X, (origin + forward * 256).Y, heli.Origin.Z), true);

                if (back_move)
                    heli.SetVehGoalPos(new Vector3((origin + forward * -256).X, (origin + forward * -256).Y, heli.Origin.Z), true);

                if (left_move)
                    heli.SetGoalYaw(heli.Angles.Y + 25);

                if (right_move)
                    heli.SetGoalYaw(heli.Angles.Y - 25);

                return true;
            });
        }

        public void DamageHandler(Entity heli)
        {
            heli.SetCanDamage(true);
            heli.Health = 1000; // keep it from dying anywhere in code
            heli.MaxHealth = 1000; // this is the health we'll check

            DamageSubs[heli] = heli.OnNotify("damage", p =>
            {
                if (heli.HasField("delete"))
                    return;

                Entity attacker = p[1].As<Entity>();
                string weapon = (string)p[9];

                ScriptEvents.Raise("damage_feedback", attacker, "damage_feedback");

                if (weapon.Contains("stinger"))
                    DestroyPavelow(heli, true);
            });
        }

        public void DestroyPavelow(Entity heli, bool isExplosive)
        {
            if (isExplosive)
            {
                double rot = new Random().Next(0, 360);
                Entity explosionEffect = SpawnFX(LoadFX("explosions/tanker_explosion"), heli.Origin, new Vector3(0, 0, 1), new Vector3((float)Math.Cos(rot), (float)Math.Sin(rot), 0));
                TriggerFX(explosionEffect);
                PlaySoundAtPos(heli.Origin, "exp_suitcase_bomb_main");
            }

            Entity owner = heli.GetField<Entity>("owner");

            if (owner.IsPlayer)
            {
                owner.RadiusDamage(owner.Origin, 10, 10000, 10000, owner, "MOD_EXPLOSIVE", "stinger_mp");
                owner.ThermalVisionFOFOverlayOff();
                owner.ThermalVisionOff();
            }

            VEHICLES.Remove(heli);
            heli.SetField("delete", 1);

            if (DamageSubs.TryGetValue(heli, out IDisposable sub))
            {
                sub.Dispose();
                DamageSubs.Remove(heli);
            }

            heli.GetField<Entity>("turret").Delete();
            heli.Delete();
        }

        public Entity HeliSetup(Entity owner, float yaw)
        {
            Entity heli = SpawnHelicopter(owner, GetPathStart(owner.Origin, yaw), new Vector3(0, yaw, 0), "pavelow_mp", "vehicle_pavelow");
            heli.ClearFields("owner", "turret", "delete");
            VEHICLES.Add(heli);
            return heli;
        }

        public Vector3 GetPathStart(Vector3 coord, float yaw)
        {
            int pathRandomness = 100;
            int lbHalfDistance = 15000;

            Vector3 direction = new Vector3(0, yaw, 0);

            Vector3 startPoint = coord + (AnglesToForward(direction) * (-1 * lbHalfDistance));
            startPoint += new Vector3((RandomFloat(2) - 1) * pathRandomness, (RandomFloat(2) - 1) * pathRandomness, AIR_HEIGHT);

            startPoint.Z = AIR_HEIGHT;

            return startPoint;
        }

        public Vector3 GetPathEnd(Vector3 coord, float yaw)
        {
            int pathRandomness = 100;
            int lbHalfDistance = 15000;

            Vector3 direction = new Vector3(0, yaw, 0);

            Vector3 endPoint = coord + (AnglesToForward(direction) * (lbHalfDistance));
            endPoint += new Vector3((RandomFloat(2) - 1) * pathRandomness, (RandomFloat(2) - 1) * pathRandomness, AIR_HEIGHT);

            endPoint.Z = AIR_HEIGHT;

            return endPoint;
        }
    }
}
