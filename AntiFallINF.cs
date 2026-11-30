/*using InfinityScript;
using System;

namespace INF
{
    public class AntiFallInfect : BaseScript
    {
        public AntiFallInfect()
        {
        }
        public override void OnPlayerDamage(Entity player, Entity inflictor, Entity attacker, int damage, int dFlags, string mod, string weapon, Vector3 point, Vector3 dir, string hitLoc)
        {
            var gameType = Call<string>("getDvar", "g_gametype").ToLower();
            {
                if (gameType == "infect")
                {
                    if (player.GetField<string>("sessionteam") == "axis")

                        if (mod == "MOD_FALLING")
                            {
                                player.SetField("old_health", player.Health);
                                player.Health += damage;
                                AfterDelay(100, () =>
                                {
                                    player.Health = player.GetField<int>("old_health");
                                    //InfinityScript.Log.Info($"{player.Health}");
                                });
                            }

                    base.OnPlayerDamage(player, inflictor, attacker, damage, dFlags, mod, weapon, point, dir, hitLoc);
                }
            }
        }
    }
}*/