using System;
using System.Collections.Generic;
using System.IO;
using InfinityScript;
using InfectedServer;
using static InfectedServer.LevelClass.INFO;
using static InfectedServer.SoundClass;

namespace INF
{
    public class AntiCampINF : BaseScript
    {
        private Dictionary<string, int> KillClients = new Dictionary<string, int>();
        private Dictionary<string, bool> ActiveForPlayer = new Dictionary<string, bool>();
        private List<Entity> AnticamperList = new List<Entity>();
        private int AnticampExplosive = Function.Call<int>("loadfx", "explosions/tanker_explosion");
        public AntiCampINF()
        {
            OnNotify("anticamp_start", (player) => AfterDelay(250, () => StartAntiCamp(player.As<Entity>())));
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
        private void StartAntiCamp(Entity player)
        {
            if (AnticamperList.Contains(player))
                return;

            AnticamperList.Add(player);

            Vector3 oldPos = player.Origin;

            player.Call("iPrintLnBold", "^1Ruuuuuuuuuuuuuun!");
            PlayLeaderDialog(player, "pushforward");
            AfterDelay(7500, () =>
            {
                player.OnInterval(5000, p =>
                {
                    // Must be checked first: Origin/CurrentWeapon/iPrintLnBold on a player who
                    // left is a script error. Removing from the list lets anti-camp start again.
                    if (!player.IsPlayer || !player.IsAlive || player.GetField<string>("SessionTeam") != "allies")
                    {
                        AnticamperList.Remove(player);
                        return false;
                    }

                    Vector3 newPos = player.Origin;

                    if (player.CurrentWeapon.Contains("ac130"))
                        return true;

                    if (oldPos.DistanceTo(player.Origin) < 420)
                    {
                        player.Call("iPrintLnBold", "^1Run or die^7!");

                        PlayLeaderDialog(player, "pushforward");


                        //if (player.Health > 200)
                            //Function.Call("RadiusDamage", player.Origin, 10, 100, 100, player, "MOD_EXPLOSIVE", "bomb_site_mp");

                        //if (player.Health <= 100)
                            Function.Call("RadiusDamage", player.Origin, 10, 15, 15, player, "MOD_EXPLOSIVE", "bomb_site_mp");


                        return player.IsAlive && player.GetField<string>("SessionTeam") == "allies";
                    }

                    // Was AfterDelay(250, ...): compared against a position almost 5 s stale.
                    oldPos = newPos;

                    return true;
                });
            });
        }
        public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
        {
            try
            {
                if (weapon == "bomb_site_mp")
                {
                    double rot = new Random().Next(0, 360);
                    Entity explosionEffect = Function.Call<Entity>("spawnFx", AnticampExplosive, player.Origin + new Vector3(0, 0, 50), new Vector3(0, 0, 1), new Vector3((float)Math.Cos(rot), (float)Math.Sin(rot), 0));
                    Function.Call("triggerFx", explosionEffect);
                    // spawnFx creates an entity; it was never deleted (one more per kill).
                    AfterDelay(5000, () => explosionEffect.Call("delete"));

                    Function.Call("playSoundAtPos", player.Origin, "exp_suitcase_bomb_main");
                }
                // HWID of a non-client (world/trigger) reads client memory at a foreign index.
                if (!attacker.IsValidPlayer())
                    return;

                if (player != attacker && mod != "MOD_FALLING" && mod != "MOD_SUICIDE")
                {
                    if (KillClients.ContainsKey(attacker.HWID.ToLower()))
                    {
                        KillClients[attacker.HWID.ToLower()]++;

                        if (KillClients[attacker.HWID.ToLower()] >= 27 && !ActiveForPlayer[attacker.HWID.ToLower()])
                        {
                            StartAntiCamp(attacker);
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
    }
}