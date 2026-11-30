using System;
using System.Collections.Generic;
using System.Linq;
using InfinityScript;
using System.Text;

using static InfinityScript.GSCFunctions;
using static InfectedServer.LevelClass.INFO;

namespace InfectedServer.KILLSTREAKS
{
    public class Harrier : BaseScript
    {
        private readonly Dictionary<Entity, IDisposable> DamageSubs = new Dictionary<Entity, IDisposable>();

        public Harrier()
        {
            ScriptEvents.On("harrier", a => CallHarrier((Entity)a[0], (Vector3)a[1]));
        }
        public void CallHarrier(Entity self, Vector3 goalPos)
        {
            if (!CanSpawnAirVehicle())
            {
                AirSpaceTooCrowded(self);
                return;
            }

            float yaw = RandomFloat(360);
            Vector3 endPos = new Vector3(goalPos.X, goalPos.Y, AIR_HEIGHT);

            Entity harrier = HARRIER_SETUP(self, GetPathStart(goalPos, yaw), new Vector3(0, yaw, 0));
            harrier.SetField("owner", self);

            DamageHandler(harrier);

            int MaxGoals = 1;

            Action goal = new Action(() => { });

            goal = new Action(() =>
            {
                if (harrier.HasField("delete"))
                    return;

                if (MaxGoals == 1)
                {
                    if (!harrier.HasField("dropped"))
                    {
                        harrier.SetField("dropped", 1);
                        ScriptEvents.Raise("run_crate", harrier.GetField<Entity>("owner"), harrier.Origin, new Vector3(0, 0, 0), "com_plasticcase_friendly", "airdrop_assault", true);
                    }

                    AfterDelay(1500, () => SetVehGoalPos(goal, harrier, GetPathEnd(endPos, yaw)));

                }

                if (MaxGoals == 0)
                {
                    DestroyHarrier(harrier, false);
                    return;
                }

                MaxGoals--;
            });

            SetVehGoalPos(goal, harrier, endPos);
        }
        public Entity HARRIER_SETUP(Entity self, Vector3 startPos, Vector3 forward)
        {
            Entity harrier = SpawnHelicopter(self, startPos, forward, "harrier_mp", "vehicle_av8b_harrier_jet_opfor_mp");
            harrier.ClearFields("owner", "dropped", "delete");
            harrier.SetHoverParams(50, 100, 50);
            harrier.SetTurningAbility(.05f);
            harrier.SetYawSpeed(250, 250, 250, .5f);
            harrier.SetSpeed(250, 175);
            harrier.SetMaxPitchRoll(0, 0);
            VEHICLES.Add(harrier);
            return harrier;
        }
        public void DamageHandler(Entity harrier)
        {
            harrier.SetCanDamage(true);
            harrier.Health = 1500; // keep it from dying anywhere in code
            harrier.MaxHealth = 1500; // this is the health we'll check

            DamageSubs[harrier] = harrier.OnNotify("damage", p =>
            {
                if (harrier.HasField("delete"))
                    return;

                Entity attacker = p[1].As<Entity>();
                string weapon = (string)p[9];

                ScriptEvents.Raise("damage_feedback", attacker, "damage_feedback");

                if (weapon.Contains("stinger"))
                    DestroyHarrier(harrier, true);

                ScriptEvents.Raise("damage_feedback", attacker, "damage_feedback");
            });
        }
        public void DestroyHarrier(Entity harrier, bool isExplosive)
        {
            if (isExplosive)
            {
                double rot = new Random().Next(0, 360);
                Entity explosionEffect = SpawnFX(LoadFX("explosions/tanker_explosion"), harrier.Origin, new Vector3(0, 0, 1), new Vector3((float)Math.Cos(rot), (float)Math.Sin(rot), 0));
                TriggerFX(explosionEffect);
                PlaySoundAtPos(harrier.Origin, "exp_suitcase_bomb_main");
            }

            if (!harrier.HasField("dropped"))
            {
                harrier.SetField("dropped", 1);
                ScriptEvents.Raise("run_crate", harrier.GetField<Entity>("owner"), harrier.Origin, new Vector3(0, 0, 0), "com_plasticcase_friendly", "airdrop_assault", true);
            }

            VEHICLES.Remove(harrier);
            harrier.SetField("delete", 1);

            if (DamageSubs.TryGetValue(harrier, out IDisposable sub))
            {
                sub.Dispose();
                DamageSubs.Remove(harrier);
            }

            harrier.Delete();
        }
        public void SetVehGoalPos(Action action_goal, Entity harrier, Vector3 endPos, bool stopAtPos = true)
        {
            if (harrier.HasField("delete"))
                return;

            harrier.SetVehGoalPos(endPos, stopAtPos);
            OnInterval(500, () =>
            {
                if (harrier.HasField("delete"))
                    return false;

                if (harrier.Origin.DistanceTo2D(endPos) <= 50)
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
