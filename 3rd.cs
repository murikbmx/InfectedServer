using System;
using InfinityScript;
using InfectedServer;
using static InfinityScript.GSCFunctions;

namespace INF
{
    public class ThirdPerson : BaseScript
    {
        public ThirdPerson()
        {
            THIRD_PERSON();
            PlayerDisconnected += OnPlayerDisconnected;
            PlayerConnected += new Action<Entity>(player =>
            {
                // Stop when this player leaves: the timer used to run forever (one more per
                // reconnect) and call closeIngameMenu on an empty slot -> script error.
                Connection connection = player.TrackConnection();

                OnInterval(100, () =>
                {
                    if (!connection.Active)
                        return false;

                    if (player.SessionTeam != "allies")
                        player.CloseInGameMenu();
                    return true;
                });
            });
        }

        public void THIRD_PERSON()
        {
            GameNotify.On("prematch_done", (ent, p) =>
            {
                SetDvar("camera_thirdperson", "0"); //r_fog
                SetDvar("g_hardcore", "0");
                SetDvar("cg_drawCrosshair", "1");
                SetDvar("ui_drawCrosshair", "1");
            });
            GameNotify.On("game_over", (ent, p) =>
            {
                SetDvar("camera_thirdperson", "1");
                SetDvar("g_hardcore", "1");
                SetDvar("cg_drawCrosshair", "0");
                SetDvar("ui_drawCrosshair", "0");
            });
        }

        public void OnPlayerDisconnected(Entity player)
        {
            if (player.SessionTeam == "axis")
            {
                Utilities.RawSayAll("console:" + " ^2" + player.Name + " ^1left the game^7.");
            }
        }

        public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
        {
            // attacker can be the world / a trigger / undefined.
            if (!player.IsValidPlayer() || !attacker.IsValidPlayer())
                return;

            if (player.SessionTeam == "axis" && attacker.SessionTeam == "allies")
            {
                AfterDelay(2000, () =>
                {
                    if (!player.IsPlayer)
                        return;

                    player.IPrintLnBold("^2 " + player.Name + " ^1Don't ^5Rage ^2Quit ^7and ^3AFK^7===>^1BAN^7!!!");
                });
            }
        }

        public override void OnPlayerDamage(Entity player, Entity inflictor, Entity attacker, int damage, int dFlags, string mod, string weapon, Vector3 point, Vector3 dir, string hitLoc)
        {
            if (player.SessionTeam == "axis")
            {
                if (mod == "MOD_FALLING")
                {
                    player.SetField("old_health", player.Health);
                    player.Health += damage;
                    AfterDelay(100, () =>
                    {
                        if (!player.IsPlayer || !player.IsAlive)
                            return;

                        player.Health = player.GetField<int>("old_health");
                    });
                }
                base.OnPlayerDamage(player, inflictor, attacker, damage, dFlags, mod, weapon, point, dir, hitLoc);
            }
        }
    }
}
