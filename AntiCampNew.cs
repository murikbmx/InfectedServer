using System;
using System.Collections.Generic;
using InfinityScript;
using InfectedServer;
using static InfinityScript.GSCFunctions;
using static InfectedServer.SoundClass;

namespace INF
{
    public class AntiCampINF : BaseScript
    {
        private Dictionary<string, int> KillClients = new Dictionary<string, int>();
        private Dictionary<string, bool> ActiveForPlayer = new Dictionary<string, bool>();
        private List<Entity> AnticamperList = new List<Entity>();
        private int AnticampExplosive = LoadFX("explosions/tanker_explosion");

        public AntiCampINF()
        {
            ScriptEvents.On("anticamp_start", a => AfterDelay(250, () => StartAntiCamp((Entity)a[0])));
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

        private void StartAntiCamp(Entity player)
        {
            if (AnticamperList.Contains(player))
                return;

            AnticamperList.Add(player);

            Vector3 oldPos = player.Origin;

            player.IPrintLnBold("^1Ruuuuuuuuuuuuuun!");
            PlayLeaderDialog(player, "pushforward");
            AfterDelay(7500, () =>
            {
                OnInterval(5000, () =>
                {
                    // Must be checked first: Origin/CurrentWeapon/iPrintLnBold on a player who
                    // left is a script error. Removing from the list lets anti-camp start again.
                    if (!player.IsPlayer || !player.IsAlive || player.SessionTeam != "allies")
                    {
                        AnticamperList.Remove(player);
                        return false;
                    }

                    Vector3 newPos = player.Origin;

                    if (player.CurrentWeapon.Contains("ac130"))
                        return true;

                    if (oldPos.DistanceTo(player.Origin) < 420)
                    {
                        player.IPrintLnBold("^1Run or die^7!");

                        PlayLeaderDialog(player, "pushforward");

                        // Marks the blast so OnPlayerKilled recognises the death even if the
                        // engine doesn't report "bomb_site_mp" as the weapon.
                        player.SetField("anticamp_blast_time", GetTime());
                        player.RadiusDamage(player.Origin, 10, 15, 15, player, "MOD_EXPLOSIVE", "bomb_site_mp");

                        if (player.IsAlive && player.SessionTeam == "allies")
                            return true;

                        AnticamperList.Remove(player);
                        return false;
                    }

                    // Was AfterDelay(250, ...): compared against a position almost 5 s stale.
                    oldPos = newPos;

                    return true;
                });
            });
        }

        private static bool KilledByAntiCamp(Entity player, string weapon)
        {
            if (weapon == "bomb_site_mp")
                return true;

            return player.HasField("anticamp_blast_time") && GetTime() - player.GetField<int>("anticamp_blast_time") < 1000;
        }

        public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
        {
            try
            {
                if (player.IsValidPlayer() && KilledByAntiCamp(player, weapon))
                {
                    player.ClearField("anticamp_blast_time");

                    double rot = new Random().Next(0, 360);
                    Entity explosionEffect = SpawnFX(AnticampExplosive, player.Origin + new Vector3(0, 0, 50), new Vector3(0, 0, 1), new Vector3((float)Math.Cos(rot), (float)Math.Sin(rot), 0));
                    TriggerFX(explosionEffect);
                    // spawnFx creates an entity; it was never deleted (one more per kill).
                    AfterDelay(5000, () => explosionEffect.Delete());

                    PlaySoundAtPos(player.Origin, "exp_suitcase_bomb_main");
                }
                // HWID of a non-client (world/trigger) reads client memory at a foreign index.
                if (!attacker.IsValidPlayer())
                    return;

                if (player != attacker && mod != "MOD_FALLING" && mod != "MOD_SUICIDE")
                {
                    string hwid = attacker.HWID.ToLower();
                    if (KillClients.ContainsKey(hwid))
                    {
                        KillClients[hwid]++;

                        if (KillClients[hwid] >= 27 && !ActiveForPlayer[hwid])
                        {
                            StartAntiCamp(attacker);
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
                InfinityScript.Log.Error("[INFECTED] AntiCamp.OnPlayerKilled: " + e);
            }
        }
    }
}
