using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using InfinityScript;

using static InfinityScript.GSCFunctions;
using static InfectedServer.LevelClass.INFO;

namespace InfectedServer
{
    public static class LevelClass
    {
        public static void InitializateLevel()
        {
            // Don't carry vehicles counted on a previous map over to this one.
            VEHICLES.Clear();

            for (int id = 0; id < 2048; id++)
            {
                Entity ent = Entity.GetEntity(id);
                string targetName = ent.TargetName;

                if (targetName == "heli_start")
                    HELI_START_NODES.Add(ent);

                if (targetName == "heli_loop_start")
                    HELI_LOOP_NODES.Add(ent);

                if (targetName == "minimap_corner")
                    MinimapOrigins.Add(ent);

                if (targetName == "ac130rig_script_model")
                    AC130_LEVEL = ent;

                if (targetName == "vehicle_ac130_coop")
                    AC130_MODEL_LEVEL = ent;

                if (targetName == "uavrig_script_model")
                    UAV = ent;
            }

            AC130_MODEL_LEVEL.Show();
        }


        public static class INFO
        {
            public static List<Entity> Turrets = new List<Entity>();

            public static Entity UAV;

            public static Entity AC130_LEVEL;
            public static Entity AC130_MODEL_LEVEL;

            public static int MOAB_INDEX = GetKillstreakIndex("nuke");

            public static List<Entity> VEHICLES = new List<Entity>();
            public static List<Entity> TURRETS = new List<Entity>();

            public static List<Entity> CRATES = new List<Entity>();

            public static List<Entity> HELI_START_NODES = new List<Entity>();
            public static List<Entity> HELI_LOOP_NODES = new List<Entity>();

            public static int MAX_CRATE_COUNT_ON_LEVEL = 8;

            // The engine shuts the server down when more than 8 helicopters (SpawnHelicopter) exist.
            public static int MAX_VEHICLE_COUNT_ON_LEVEL = 8;

            public static bool CanSpawnAirVehicle()
            {
                return VEHICLES.Count < MAX_VEHICLE_COUNT_ON_LEVEL;
            }

            public static void AirSpaceTooCrowded(Entity player)
            {
                if (player != null && player.IsPlayer)
                    player.IPrintLnBold("^1Air space too crowded!");
            }

            public static int MAX_TURRET_COUNT_ON_LEVEL = 32;

            public static float AIR_HEIGHT = GetEnt("airstrikeheight", "targetname").Origin.Z;

            public static float GET_Z_ORIGIN()
            {
                if (VEHICLES.Count == 0)
                    return AIR_HEIGHT;

                return VEHICLES.Last().Origin.Z + 256;
            }

            public static List<Entity> MinimapOrigins = new List<Entity>();

            public static string GetHintText(string streakName)
            {
                switch (streakName)
                {
                    case "airdrop_assault":
                        return "Press and hold ^3[{+activate}] ^7for ^5Marksman";
                    case "airdrop_juggernaut":
                        return "Press and hold ^3[{+activate}] ^7for ^5Juggernaut";
                    case "helicopter":
                        return "Press and hold ^3[{+activate}] ^7for ^5Scavenger";
                    case "deployable_vest":
                        return "Press and hold ^3[{+activate}] ^7for ^5Blast Shield";
                    default:
                        return "^1STREAK NOT FOUND!";
                }
            }

            public static Vector3 FindBoxCenter(Vector3 mins, Vector3 maxs)
            {
                Vector3 center = new Vector3(0, 0, 0);
                center = maxs - mins;
                center = new Vector3(center.X / 2, center.Y / 2, center.Z / 2) + mins;
                return center;
            }


            public static string GetCrateIcon(string streakName)
            {
                switch (streakName)
                {
                    case "airdrop_assault":
                        return "specialty_carepackage_crate";
                    case "helicopter":
                        return "waypoint_ammo_friendly";
                    default:
                        return GetKillstreakCrateIcon(streakName);
                }
            }
            public static string GetKillstreakWeapon(string streakName)
            { return TableLookup("mp/killstreakTable.csv", 1, streakName, 12); }

            public static string GetKillstreakCrateIcon(string streakName)
            { return TableLookup("mp/killstreakTable.csv", 1, streakName, 15); }

            public static string GetKillstreakEarnSound(string streakName)
            { return TableLookup("mp/killstreakTable.csv", 1, streakName, 8); }


            public static string GetKillstreakFriendlySound(string streakName)
            { return System.Text.RegularExpressions.Regex.Replace(GetKillstreakEarnSound(streakName), "achieve", "use"); }

            public static string GetKillstreakSound(string streakName)
            { return TableLookup("mp/killstreakTable.csv", 1, streakName, 7); }

            public static int GetKillstreakIndex(String streakName)
            { return TableLookupRowNum("mp/killstreakTable.csv", 1, streakName) - 1; }

            public static string GetKillstreakEnemySound(String streakName)
            { return System.Text.RegularExpressions.Regex.Replace(GetKillstreakEarnSound(streakName), "achieve", "enemy"); }

            public static string GetKillstreakDpadIcon(String streakName)
            { return TableLookup("mp/killstreakTable.csv", 1, streakName, 16); }

            public static string GetTeamVoicePrefix(String teamRef)
            { return TableLookup("mp/factionTable.csv", 0, teamRef, 7); }

            public static void SetUsingRemote(Entity self)
            {
                self.DisableOffhandWeapons();
                self.Notify("using_remote");
            }

            public static void StopUsingRemote(Entity self)
            {
                self.FreezeControls(false);
                self.EnableOffhandWeapons();
                self.Notify("stopped_using_remote");
            }
        }
    }
}
