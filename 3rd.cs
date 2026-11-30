using System;
using System.Collections.Generic;
using InfinityScript;
using InfectedServer;
//using static InfectedServer.LevelClass.INFO;

namespace INF
{
    public class ThirdPerson : BaseScript
    {        
        //private HudElem thrdp;
        private void iPrintBold(Entity player, string message)
        {
            player.Call("iprintlnbold", message);
        }
        public ThirdPerson()
        {
            THIRD_PERSON();
            //PlayerConnected += ThirdPerson_PlayerConnected;
            //PlayerConnected += Dvar_PlayerConnected;
            //PlayerConnecting += Dvar_PlayerConnecting;
            PlayerDisconnected += OnPlayerDisconnected;
            //PlayerConnected += OnPlayerConnected;
            PlayerConnected += new Action<Entity>(entity =>
            {
                // Stop when this player leaves: the timer used to run forever (one more per
                // reconnect) and call closeIngameMenu on an empty slot -> script error.
                int conn = entity.NewConnection("ThirdPerson");

                entity.OnInterval(100, (Func<Entity, bool>)(player =>
                {
                    if (!player.IsSameConnection("ThirdPerson", conn))
                        return false;

                    if ((string)player.GetField<string>("sessionteam") != "allies")
                        player.Call("closeIngameMenu", new Parameter[0]);
                    return true;
                }));
            });
        } //Notify("ShowStreakHUD", player, "", GetKillstreakDpadIcon("specialty_longersprint_ks_pro"), "^:" + player.Name + " ^1Rage Quitted^7!", "achieve_longersprint", "ammo_crate_use");
        public void THIRD_PERSON()
        {
            OnNotify("prematch_done", () =>
            {
                Call("SetDvar", "camera_thirdperson", "0"); //r_fog
                Call("SetDvar", "g_hardcore", "0");
                Call("SetDvar", "cg_drawCrosshair", "1");
                Call("SetDvar", "ui_drawCrosshair", "1");
            });
            OnNotify("game_over", () =>
            {
                Call("SetDvar", "camera_thirdperson", "1");
                Call("SetDvar", "g_hardcore", "1");
                Call("SetDvar", "cg_drawCrosshair", "0");
                Call("SetDvar", "ui_drawCrosshair", "0");
                //thrdp.Call("destroy");
            });
        }
        /*private void ThirdPerson_PlayerConnected(Entity entity)
        {
            entity.SetClientDvar("r_fog", "0");
            thrdp = HudElem.CreateServerFontString("objective", 0.7f);
            thrdp.SetPoint("TOPLEFT", "TOPLEFT", 6, 105);
            thrdp.HideWhenInMenu = true;
            thrdp.SetText("^7Press ^5[{+actionslot 3}] ^7For ^53rd Person");
            entity.Call("notifyonplayercommand", (Parameter)"button-pressed", (Parameter)"+actionslot 3");
            entity.SetField(nameof(ThirdPerson), (Parameter)"0");
            entity.SetField("HasSpawned", (Parameter)0);
            entity.OnNotify("button-pressed", (Action<Entity>)(ent =>
            {
                string str = ent.GetField<string>(nameof(ThirdPerson)) == "0" ? "1" : "0";
                ent.SetField(nameof(ThirdPerson), (Parameter)str);
                ent.SetClientDvar("cg_thirdperson", str);
                //ent.SetClientDvar("cg_thirdPersonRange", "100");
                ent.SetClientDvar("cg_drawCrosshair", "1");
                ent.SetClientDvar("ui_drawCrosshair", "1");                
            }));
        }*/
        public void OnPlayerDisconnected(Entity player)
        {
            if (player.GetField<string>("sessionteam") == "axis")
            {
                Utilities.RawSayAll("console:" + " ^2" + player.Name + " ^1left the game^7.");
            }
        }
        public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
        {
            // attacker can be the world / a trigger / undefined.
            if (!player.IsValidPlayer() || !attacker.IsValidPlayer())
                return;

            if (GetPlayerTeam(player) == "axis" && GetPlayerTeam(attacker) == "allies")
            {
                AfterDelay(2000, () =>
                {
                    if (!player.IsPlayer)
                        return;

                    iPrintBold(player, "^2 " + player.Name + " ^1Don't ^5Rage ^2Quit ^7and ^3AFK^7===>^1BAN^7!!!");//iPrintBold(player, "^:Zombie^7, ^1Don't ^5Rage ^2Quit^2!!!");
                });
            }
        }
        public string GetPlayerTeam(Entity player)
        {
            return player.GetField<string>("sessionteam");
        }
        public override void OnPlayerDamage(Entity player, Entity inflictor, Entity attacker, int damage, int dFlags, string mod, string weapon, Vector3 point, Vector3 dir, string hitLoc)
        {
            if (player.GetField<string>("sessionteam") == "axis")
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
                        //InfinityScript.Log.Info($"{player.Health}");
                    });
                }
                base.OnPlayerDamage(player, inflictor, attacker, damage, dFlags, mod, weapon, point, dir, hitLoc);
            }
        }
    }
}
    