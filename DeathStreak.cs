using System;
using System.Collections.Generic;
using InfinityScript;
using InfectedServer;
using static InfectedServer.LevelClass.INFO;

namespace INF
{
    public class DeathStreak : BaseScript
    {
        public DeathStreak()
        {
            PlayerConnected += new Action<Entity>(entity =>
            {
                int conn = entity.NewConnection("DeathStreak");
                entity.SpawnedPlayer += () =>
                {
                    // Handlers of previous players in this slot stay registered.
                    if (entity.IsSameConnection("DeathStreak", conn))
                        AlliesSpawned(entity);
                };
                entity.SetField("deathstreak", 0);
            });
        }
        private void AlliesSpawned(Entity player)
        {
            CheckStreak(player);
        }
        public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
        {
            if (!player.IsValidPlayer())
                return;

            if (mod != "MOD_SUICIDE" && player.GetField<string>("sessionteam") == "axis")
            {
                player.SetField("deathstreak", player.GetField<int>("deathstreak") + 1);
                //attacker.SetField("deathstreak", 0);
            }
            if (player.GetField<string>("sessionteam") == "allies" && attacker.IsValidPlayer())
            {
                attacker.SetField("deathstreak", 0);
            }
        }
        private void CheckStreak(Entity player)
        {
            if (player.GetField<int>("deathstreak") == 2)
            {
                player.Call("SetOffhandPrimaryClass", "other");
                player.GiveWeapon("bouncingbetty_mp");
                //Notify("ShowStreakHUD", player, "Blast Shield Pro", GetKillstreakDpadIcon("_specialty_blastshield_ks_pro"), "Proficiency: Kick", "achieve_blastshield", "earn_perk");
            }
            if (player.GetField<int>("deathstreak") == 4)
            {
                player.GiveWeapon("riotshield_mp");
                player.AfterDelay(1000, entity =>
                {
                    if (player.IsPlayer)
                        player.SwitchToWeaponImmediate("riotshield_mp");
                });
                //Notify("ShowStreakHUD", player, "Blast Shield Pro", GetKillstreakDpadIcon("_specialty_blastshield_ks_pro"), "Proficiency: Kick", "achieve_blastshield", "earn_perk");
            }
            if (player.GetField<int>("deathstreak") == 6)
            {
                player.Call("SetOffhandPrimaryClass", "smoke");
                player.GiveWeapon("smoke_grenade_mp");                
                //Notify("ShowStreakHUD", player, "Blast Shield Pro", GetKillstreakDpadIcon("_specialty_blastshield_ks_pro"), "Proficiency: Kick", "achieve_blastshield", "earn_perk");
            }
            if (player.GetField<int>("deathstreak") == 16)
            {
                player.Call("SetOffhandPrimaryClass", "throwingknife");
                player.GiveWeapon("throwingknife_mp");
                //Notify("ShowStreakHUD", player, "Blast Shield Pro", GetKillstreakDpadIcon("_specialty_blastshield_ks_pro"), "Proficiency: Kick", "achieve_blastshield", "earn_perk");
            }
        }
    }
}
    
