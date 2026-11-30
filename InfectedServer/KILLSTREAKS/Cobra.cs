using System;
using System.Collections.Generic;
using System.Linq;
using InfinityScript;
using System.Text;

using static InfinityScript.GSCFunctions;
using static InfectedServer.LevelClass.INFO;

namespace InfectedServer.KILLSTREAKS
{
    public class Cobra : BaseScript
    {
        private readonly Dictionary<Entity, IDisposable> DamageSubs = new Dictionary<Entity, IDisposable>();

        public Cobra()
        {
            ScriptEvents.On("cobra", a => CallCobra((Entity)a[0], (Vector3)a[1]));
        }
        public void CallCobra(Entity self, Vector3 goalPos)
        {
            if (!CanSpawnAirVehicle())
            {
                AirSpaceTooCrowded(self);
                return;
            }

            float yaw = RandomFloat(360);
            Vector3 startPos = GetPathStart(goalPos, yaw);
            Vector3 endPos = new Vector3(goalPos.X, goalPos.Y, AIR_HEIGHT);

            Entity cobra = COBRA_SETUP(self, startPos, new Vector3(0, yaw, 0));
            cobra.SetField("owner", self);
            DamageHandler(cobra);

            int MaxGoals = 1;

            Action goal = new Action(() => { });

            goal = new Action(() =>
            {
                if (cobra.HasField("delete"))
                    return;

                if (MaxGoals == 1)
                {
                    if (!cobra.HasField("dropped"))
                    {
                        cobra.SetField("dropped", 1);
                        ScriptEvents.Raise("run_crate", cobra.GetField<Entity>("owner"), endPos, new Vector3(), "com_deploy_ballistic_vest_friend_world", "helicopter", false);
                    }

                    AfterDelay(1500, () => SetVehGoalPos(goal, cobra, GetPathEnd(endPos, yaw - 90)));
                }
                if (MaxGoals == 0)
                {
                    DestroyCobra(cobra, false);
                    return;
                }

                MaxGoals--;
            });

            SetVehGoalPos(goal, cobra, endPos);
        }
        public Entity COBRA_SETUP(Entity self, Vector3 startPos, Vector3 forward)
        {
            Entity cobra = SpawnHelicopter(self, startPos, forward, "cobra_mp", "vehicle_mi24p_hind_mp");
            cobra.ClearFields("owner", "dropped", "delete");
            cobra.SetMaxPitchRoll(45, 85);
            cobra.SetYawSpeed(120, 80);
            cobra.SetSpeed(130, 125);

            VEHICLES.Add(cobra);

            return cobra;
        }
        public void DamageHandler(Entity cobra)
        {
            cobra.SetCanDamage(true);
            cobra.Health = 1000; // keep it from dying anywhere in code
            cobra.MaxHealth = 1000; // this is the health we'll check

            DamageSubs[cobra] = cobra.OnNotify("damage", p =>
            {
                if (cobra.HasField("delete"))
                    return;

                Entity attacker = p[1].As<Entity>();
                string weapon = (string)p[9];

                ScriptEvents.Raise("damage_feedback", attacker, "damage_feedback");

                if (weapon.Contains("stinger"))
                    DestroyCobra(cobra, true);
            });
        }
        public void DestroyCobra(Entity cobra, bool isExplosive)
        {
            if (isExplosive)
            {
                double rot = new Random().Next(0, 360);
                Entity explosionEffect = SpawnFX(LoadFX("explosions/tanker_explosion"), cobra.Origin, new Vector3(0, 0, 1), new Vector3((float)Math.Cos(rot), (float)Math.Sin(rot), 0));
                TriggerFX(explosionEffect);
                PlaySoundAtPos(cobra.Origin, "exp_suitcase_bomb_main");
            }

            if (!cobra.HasField("dropped"))
            {
                cobra.SetField("dropped", 1);
                ScriptEvents.Raise("run_crate", cobra.GetField<Entity>("owner"), cobra.Origin, new Vector3(), "com_deploy_ballistic_vest_friend_world", "helicopter", false);
            }
            VEHICLES.Remove(cobra);
            cobra.SetField("delete", 1);

            if (DamageSubs.TryGetValue(cobra, out IDisposable sub))
            {
                sub.Dispose();
                DamageSubs.Remove(cobra);
            }

            cobra.Delete();
        }
        public void SetVehGoalPos(Action action_goal, Entity cobra, Vector3 endPos, bool stopAtPos = true)
        {
            if (cobra.HasField("delete"))
                return;

            cobra.SetVehGoalPos(endPos, stopAtPos);
            OnInterval(500, () =>
            {
                if (cobra.HasField("delete"))
                    return false;

                if (cobra.Origin.DistanceTo2D(endPos) <= 50)
                {
                    action_goal.Invoke();
                    return false;
                }
                return true;
            });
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
