using System;
using InfinityScript;
using InfectedServer;
using static InfinityScript.GSCFunctions;

namespace INF
{
    public class DeathStreak : BaseScript
    {
        public DeathStreak()
        {
            PlayerConnected += new Action<Entity>(entity =>
            {
                // Removed automatically on "disconnect": no handlers of previous players in this slot.
                entity.OnNotify("spawned_player", p => CheckStreak(entity));
                entity.SetField("deathstreak", 0);
            });
        }

        private static int GetDeathStreak(Entity player) => player.GetFieldOr("deathstreak", 0);

        public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
        {
            if (!player.IsValidPlayer())
                return;

            if (mod != "MOD_SUICIDE" && player.SessionTeam == "axis")
            {
                player.SetField("deathstreak", GetDeathStreak(player) + 1);
            }
            if (player.SessionTeam == "allies" && attacker.IsValidPlayer())
            {
                attacker.SetField("deathstreak", 0);
            }
        }

        private void CheckStreak(Entity player)
        {
            if (!player.IsPlayer)
                return;

            int streak = GetDeathStreak(player);

            if (streak == 2)
            {
                player.SetOffhandPrimaryClass("other");
                player.GiveWeapon("bouncingbetty_mp");
            }
            if (streak == 4)
            {
                player.GiveWeapon("riotshield_mp");
                AfterDelay(1000, () =>
                {
                    if (player.IsPlayer)
                        player.SwitchToWeaponImmediate("riotshield_mp");
                });
            }
            if (streak == 6)
            {
                player.SetOffhandPrimaryClass("smoke");
                player.GiveWeapon("smoke_grenade_mp");
            }
            if (streak == 16)
            {
                player.SetOffhandPrimaryClass("throwingknife");
                player.GiveWeapon("throwingknife_mp");
            }
        }
    }
}
