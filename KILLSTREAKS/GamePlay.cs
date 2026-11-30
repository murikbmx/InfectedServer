using System;
using System.Collections.Generic;
using System.Linq;
using InfinityScript;
using System.Text;

using static InfectedServer.LevelClass.INFO;
using static InfectedServer.HUDClass;
using static InfectedServer.LevelClass;
//using static InfectedServer.WeaponClass;
using static InfectedServer.SoundClass;
//using static InfectedServer.InitializateClass;
//using static InfectedServer.DebugClass;
using static InfectedServer.Static; 

namespace InfectedServer
{
    public class GamePlay : BaseScript
    {
        /*public static readonly Dictionary<string, int> STREAK = new Dictionary<string, int>()
        {
            ["helicopter"] = 1000,
            ["airdrop_assault"] = 500,
            ["deployable_vest"] = 900,
            ["airdrop_juggernaut"] = 1800,
            ["predator_missile"] = 15,
            ["ac130"] = 44,
        };*/

        public GamePlay()
        {
            //new InitializateClass();

            START_GAME();

            //OnNotify("debgug_give_killstreak", (self, streak) => GiveKillstreak(self.As<Entity>(), streak.As<string>()));
            OnNotify("predator_missile", (player) => AfterDelay(250, () =>
            {
                if (player.As<Entity>().IsPlayer)
                    StartPredator(player.As<Entity>());
            }));
            OnNotify("Incoming_ac130", (player) => AfterDelay(250, () =>
            {
                if (player.As<Entity>().IsPlayer)
                    StartAC130(player.As<Entity>());
            }));

            OnNotify("XpEventPopup", (self, message, hudColor, glowAlpha) =>
            XpEventPopup(self.As<Entity>(), message.As<string>(), hudColor.As<Vector3>(), glowAlpha.As<float>()));

            OnNotify("ShowStreakHUD", (self, streakname, streakicon, pointstreak, earnSound, killstreakSound) =>
                ShowStreakHUD(self.As<Entity>(),
                streakname.As<string>(),
                streakicon.As<string>(),
                pointstreak.As<string>(),
                earnSound.As<string>(),
                killstreakSound.As<string>()));

            // AlliesSpawned runs on every spawn (see OnPlayerConnected); running it on connect too
            // handed weapons/models to a client that hasn't spawned yet.
            PlayerConnected += OnPlayerConnected;
        }


        private void StartPredator(Entity player)
        {
            GiveKillstreak(player, "predator_missile");
        }
        private void StartAC130(Entity player)
        {
            GiveKillstreak(player, "ac130");
        }

        private bool MayDropWeapon(String weapon)
        {
            if (weapon == "none")
                return false;

            if (weapon.Contains("ac130"))
                return false;

            if (weapon.Contains("killstreak"))
                return false;

            if (Function.Call<string>("WeaponInventoryType", weapon) != "primary")
                return false;

            return true;
        }

        private void OnPlayerConnected(Entity player)
        {
            // Handlers from a previous player in this slot stay registered (old IS entity cache);
            // without this guard they all fire again: N reconnects = N AC130s per weapon switch.
            int conn = player.NewConnection("GamePlay");

            player.SpawnedPlayer += () =>
            {
                if (!player.IsSameConnection("GamePlay", conn))
                    return;

                AlliesSpawned(player);
                AxisSpawned(player);
            };
            player.SetClientDvar("r_fog", "0");
            player.SetClientDvar("g_TeamName_Allies", "^2Survivors");
            player.SetClientDvar("g_TeamName_Axis", "^1Infected");
            player.SetField("lastDroppableWeapon", string.Empty);


            player.OnNotify("weapon_change", (_p, _weapon) =>
            {
                if (!player.IsSameConnection("GamePlay", conn))
                    return;

                String weaponName = _weapon.As<String>();

                if (MayDropWeapon(weaponName))
                    player.SetField("lastDroppableWeapon", new Parameter(weaponName));

                
                if (weaponName == GetKillstreakWeapon("ac130"))
                {
                    Notify("ac130", player, player.Origin);
                    AfterDelay(500, () =>
                    {
                        if (!player.IsPlayer)
                            return;

                        player.Call("SetPlayerData", "killstreaksState", "hasStreak", 0, false);
                        player.Call("SetPlayerData", "killstreaksState", "icons", 0, GetKillstreakIndex("ac130"));
                        player.TakeWeapon(GetKillstreakWeapon("ac130"));
                    });//predator_missile
                }

                if (weaponName == GetKillstreakWeapon("predator_missile"))
                {
                    //Notify("remote_mortar", player, player.Origin);
                    AfterDelay(500, () =>
                    {
                        if (!player.IsPlayer)
                            return;

                        Notify("remote_mortar", player);
                        player.Call("SetPlayerData", "killstreaksState", "hasStreak", 0, false);
                        player.Call("SetPlayerData", "killstreaksState", "icons", 0, GetKillstreakIndex("predator_missile"));
                    });
                }
            });

            AfterDelay(250, () =>
            {
                if (!player.IsPlayer)
                    return;

                player.CreateXpEventPopup();
                player.CreateStreakHUD();

            });

        }
        private void AlliesSpawned(Entity player)
        {
            if (!player.IsPlayer)
                return;

            if (player.GetField<string>("sessionteam") == "allies")
            {
                if (Call<string>("getdvar", "mapname").Equals("mp_alpha") || (Call<string>("getdvar", "mapname").Equals("mp_bootleg") || (Call<string>("getdvar", "mapname").Equals("mp_bravo") || (Call<string>("getdvar", "mapname").Equals("mp_dome") || (Call<string>("getdvar", "mapname").Equals("mp_exchange") || (Call<string>("getdvar", "mapname").Equals("mp_hardhat") || (Call<string>("getdvar", "mapname").Equals("mp_interchange") || (Call<string>("getdvar", "mapname").Equals("mp_lambeth") || (Call<string>("getdvar", "mapname").Equals("mp_mogadishu") || (Call<string>("getdvar", "mapname").Equals("mp_paris") || (Call<string>("getdvar", "mapname").Equals("mp_plaza2") || (Call<string>("getdvar", "mapname").Equals("mp_seatown") || (Call<string>("getdvar", "mapname").Equals("mp_radar") || (Call<string>("getdvar", "mapname").Equals("mp_underground") || (Call<string>("getdvar", "mapname").Equals("mp_village") || (Call<string>("getdvar", "mapname").Equals("mp_terminal_cls") || (Call<string>("getdvar", "mapname").Equals("mp_cement") || (Call<string>("getdvar", "mapname").Equals("mp_italy") || (Call<string>("getdvar", "mapname").Equals("mp_meteora") || (Call<string>("getdvar", "mapname").Equals("mp_morningwood") || (Call<string>("getdvar", "mapname").Equals("mp_overwatch") || (Call<string>("getdvar", "mapname").Equals("mp_park") || (Call<string>("getdvar", "mapname").Equals("mp_qadeem") || (Call<string>("getdvar", "mapname").Equals("mp_roughneck") || (Call<string>("getdvar", "mapname").Equals("mp_boardwalk") || (Call<string>("getdvar", "mapname").Equals("mp_moab") || (Call<string>("getdvar", "mapname").Equals("mp_nola") || (Call<string>("getdvar", "mapname").Equals("mp_shipbreaker") || (Call<string>("getdvar", "mapname").Equals("mp_aground_ss") || (Call<string>("getdvar", "mapname").Equals("mp_courtyard_ss") || (Call<string>("getdvar", "mapname").Equals("mp_hillside_ss") || (Call<string>("getdvar", "mapname").Equals("mp_restrepo_ss") || (Call<string>("getdvar", "mapname").Equals("mp_crosswalk_ss") || (Call<string>("getdvar", "mapname").Equals("mp_burn_ss") || (Call<string>("getdvar", "mapname").Equals("mp_six_ss"))))))))))))))))))))))))))))))))))))
                {
                    player.TakeAllWeapons();
                    player.Weapon();
                    AlliesModels(player, player.EntRef);
                    PrimaryOffhand(player, player.EntRef);
                    SecondaryOffhand(player, player.EntRef);
                    player.AlliesPerks();
                }
                if (Call<string>("getdvar", "mapname").Equals("mp_carbon"))
                {
                    player.TakeAllWeapons();
                    player.Weapon();
                    AlliesModelsCarbon(player, player.EntRef);
                    PrimaryOffhand(player, player.EntRef);
                    SecondaryOffhand(player, player.EntRef);
                    player.AlliesPerks();
                }
            }
        }
        /*void OnAxis(Entity player)
        {
            player.SpawnedPlayer += () => AxisSpawned(player);
        }*/
        private void AxisSpawned(Entity player)
        {
            if (!player.IsPlayer)
                return;

            if (player.GetField<string>("sessionteam") == "axis")
            {
                // Ghillie models are precached by the game according to the map's "environment",
                // so pick them from it instead of a hard-coded map list (a model the map hasn't
                // loaded is a script error).
                string hands = null;
                string body = null;

                switch (Call<string>("GetMapCustom", "environment"))
                {
                    case "desert":
                    case "desert_militia":
                        hands = "viewhands_iw5_ghillie_desert";
                        body = "mp_body_ally_ghillie_desert_sniper";
                        break;
                    case "arctic":
                    case "arctic_militia":
                        hands = "viewhands_iw5_ghillie_arctic";
                        body = "mp_body_ally_ghillie_desert_sniper";
                        break;
                    case "urban":
                    case "urban_militia":
                        hands = "viewhands_iw5_ghillie_urban";
                        body = "mp_body_ally_ghillie_urban_sniper";
                        break;
                    case "forest":
                    case "forest_militia":
                        hands = "viewhands_iw5_ghillie_woodland";
                        body = "mp_body_ally_ghillie_woodland_sniper";
                        break;
                }

                if (body != null)
                {
                    player.Call("detachall");
                    player.Call("SetViewModel", hands);
                    player.Call("SetModel", body);
                    player.Call("attach", "head_ally_delta_sniper", "j_eyeball", true);
                }

                player.AxisPerks();

                string mapname = Call<string>("getdvar", "mapname");
                if (mapname == "mp_terminal_cls" || mapname == "mp_interchange")
                {
                    // Was GiveWeapon("nothing") 2 times out of 5 - not a weapon, script error.
                    if (new Random().Next(2) == 0)
                    {
                        player.Call("SetOffhandPrimaryClass", "other");
                        player.GiveWeapon("bouncingbetty_mp");
                    }
                }

                player.SetField("maxHealth", 85);
                player.Health = 85;
            }
        }

        public void AlliesModels(Entity player, int ID)
        {
            int? seconds = new Random().Next(12);
            switch (seconds)
            {
                case 0:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.AxischarA();
                    break;
                case 1:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.AxischarB();
                    break;
                case 2:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.AxischarC();
                    break;
                case 3:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.AxischarD();
                    break;
                case 4:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.AxischarE();
                    break;
                case 5:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.AlliescharF();
                    break;
                case 6:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.AlliescharG();
                    break;
                case 7:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.AlliescharH();
                    break;
                case 8:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.AlliescharI();
                    break;
                case 9:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.AlliescharJ();
                    break;
                case 10:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.JuggOpforce();
                    break;
                case 11:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.JuggAlly();
                    break;
            }
        }
        public void AlliesModelsCarbon(Entity player, int ID)
        {
            // Only factions loaded on mp_carbon (PMC / Africa militia) and the juggernaut models:
            // CarbonJ (Delta head) and CarbonK..S (henchmen / SAS) set models the map doesn't have.
            int? seconds = new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 15, 16 }[new Random().Next(11)];
            switch (seconds)
            {
                case 0:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonA();
                    break;
                case 1:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonB();
                    break;
                case 2:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonC();
                    break;
                case 3:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonD();
                    break;
                case 4:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonE();
                    break;
                case 5:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonF();
                    break;
                case 6:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonG();
                    break;
                case 7:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonH();
                    break;
                case 8:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonI();
                    break;
                case 9:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonJ();
                    break;
                case 10:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonK();
                    break;
                case 11:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonL();
                    break;
                case 12:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonM();
                    break;
                case 13:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonN();
                    break;
                case 14:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonO();
                    break;
                case 15:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.JuggOpforce();
                    break;
                case 16:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.JuggAlly();
                    break;
                case 17:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonP();
                    break;
                case 18:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonQ();
                    break;
                case 19:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonR();
                    break;
                case 20:
                    //player.SetClientDvar("camera_thirdperson", "2");
                    player.CarbonS();
                    break;
            }
        }
        public void PrimaryOffhand(Entity player, int ID)
        {
            int? primary = new Random().Next(6);
            switch (primary)
            {
                case 0:
                    player.Call("SetOffhandPrimaryClass", "frag");
                    player.GiveWeapon("frag_grenade_mp");
                    break;
                case 1:
                    player.Call("SetOffhandPrimaryClass", "throwingknife");
                    player.GiveWeapon("throwingknife_mp");
                    break;
                case 2:
                    player.Call("SetOffhandPrimaryClass", "other");
                    player.GiveWeapon("c4_mp");
                    break;
                case 3:
                    player.Call("SetOffhandPrimaryClass", "other");
                    player.GiveWeapon("semtex_mp");
                    break;
                case 4:
                    player.Call("SetOffhandPrimaryClass", "other");
                    player.GiveWeapon("claymore_mp");
                    break;
                case 5:
                    player.Call("SetOffhandPrimaryClass", "other");
                    player.GiveWeapon("bouncingbetty_mp");
                    break;
            }
        }
        public void SecondaryOffhand(Entity player, int ID)
        {
            int? secondary = new Random().Next(5);
            switch (secondary)
            {
                case 0:
                    player.Call("SetOffhandSecondaryClass", "flash");
                    player.GiveWeapon("flash_grenade_mp");
                    break;
                case 1:
                    player.Call("SetOffhandSecondaryClass", "smoke");
                    player.GiveWeapon("concussion_grenade_mp");
                    break;
                case 2:
                    player.Call("SetOffhandSecondaryClass", "smoke");
                    player.GiveWeapon("smoke_grenade_mp");
                    break;
                case 3:
                    player.Call("SetOffhandSecondaryClass", "flash");
                    player.GiveWeapon("trophy_mp");
                    break;
                case 4:
                    player.Call("SetOffhandSecondaryClass", "flash");
                    player.GiveWeapon("emp_grenade_mp");
                    player.Call("setweaponammoclip", "emp_grenade_mp", 2);
                    player.Call("setweaponammostock", "emp_grenade_mp", 2);
                    break;
            }
        }
        public void START_GAME()
        {
            Utilities.ExecuteCommand("set scr_killcam_time \"7\"");
            Utilities.ExecuteCommand("set scr_killcam_posttime \"2\"");

            OnNotify("prematch_done", () =>
            {
                //Function.Call("SetTeamRadar", "axis", true);
                InitializateLevel();
                Notify("spawn_uav");
                //Utilities.RawSayAll("^:INFECTED ^7Mod v2.0");
                Call("iprintln", "^:INFECTED ^7Classic ^2v3.1");
            });
        }       

        public void ShowStreakHUD(Entity self, String streakname, String streakicon, String pointstreak, String earnSound, String killstreakSound)
        {
            self.GetField<HudElem>("streaknameHUD").SetText(streakname);
            self.GetField<HudElem>("streaknameHUD").Alpha = 1;

            self.GetField<HudElem>("streakiconHUD").SetPoint("center top", "center top", 0, 40);
            self.GetField<HudElem>("streakiconHUD").SetShader(streakicon, 40, 40);
            self.GetField<HudElem>("streakiconHUD").Alpha = 1;

            self.GetField<HudElem>("pointstreakHUD").SetText(pointstreak);
            self.GetField<HudElem>("pointstreakHUD").Alpha = 1;

            self.Call("PlayLocalSound", killstreakSound);
            PlayLeaderDialog(self, earnSound);

            AfterDelay(2000, () =>
            {
                // The player's HUD elements are freed when they disconnect.
                if (!self.IsPlayer)
                    return;

                self.GetField<HudElem>("streaknameHUD").Call("FadeOverTime", .2f);
                self.GetField<HudElem>("streaknameHUD").Alpha = 0;

                self.GetField<HudElem>("streakiconHUD").Call("ScaleOverTime", 1.0f, 96, 96);
                self.GetField<HudElem>("streakiconHUD").Call("FadeOverTime", .5f);
                self.GetField<HudElem>("streakiconHUD").Alpha = 0;

                self.GetField<HudElem>("pointstreakHUD").Call("FadeOverTime", .2f);
                self.GetField<HudElem>("pointstreakHUD").Alpha = 0;
            });
        }

        public void XpEventPopup(Entity self, String message, Vector3 hudColor, Single glowAlpha)
        {
            self.GetField<HudElem>("hud_xpEventPopup").Color = hudColor;
            self.GetField<HudElem>("hud_xpEventPopup").GlowColor = hudColor;
            self.GetField<HudElem>("hud_xpEventPopup").GlowAlpha = glowAlpha;

            self.GetField<HudElem>("hud_xpEventPopup").SetText(message);
            self.GetField<HudElem>("hud_xpEventPopup").Alpha = 0.85f;

            AfterDelay(5000, () =>
            {
                if (!self.IsPlayer)
                    return;

                self.GetField<HudElem>("hud_xpEventPopup").Call("FadeOverTime", 0.75f);
                self.GetField<HudElem>("hud_xpEventPopup").Alpha = 0;
            });
        }
        /*public void Updater(Entity attacker)
        {
            AfterDelay(250, () =>
            {                
                if (STREAK["ac130"] == attacker.GetField<int>("Kills"))
                {
                    GiveKillstreak(attacker, "ac130");
                }
                else if (STREAK["predator_missile"] == attacker.GetField<int>("Kills"))
                {
                    GiveKillstreak(attacker, "predator_missile");
                }
            });
        }
        public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
        {
            if (attacker.IsPlayer && player.IsPlayer && player != attacker && attacker.GetField<string>("SessionTeam") == "allies")
            {
                Updater(attacker);
                //attacker.SetField("Kills", attacker.Call<int>("GetPlayerData", "killstreaksState", "count"));

                if (attacker.Call<int>("GetPlayerData", "killstreaksState", "icons", 0) == MOAB_INDEX &&
                    attacker.Call<int>("GetPlayerData", "killstreaksState", "hasStreak", 0) == 1)
                    //Notify("anticamp_start", attacker);
                    Notify("set_vest_armor", attacker);
            }
            base.OnPlayerKilled(player, inflictor, attacker, damage, mod, weapon, dir, hitLoc);
        }*/

        public override EventEat OnSay2(Entity player, string name, string message)
        {
            // "!gimme <slot> <streak>" removed: anyone could give themselves an AC130, and an
            // arbitrary slot number (e.g. 99999) went straight into Entity.GetEntity -> crash.

            if (message == "pos")
                Log.Info(player.Origin.ToString());
            return base.OnSay2(player, name, message);
        }
        private void GiveKillstreak(Entity self, string streak)
        {
            switch (streak)
            {                

                case "ac130":
                    self.Call("SetActionSlot", 4, "weapon", GetKillstreakWeapon("ac130"));
                    self.GiveWeapon(GetKillstreakWeapon("ac130"));

                    self.Call("SetPlayerData", "killstreaksState", "hasStreak", 0, true);
                    self.Call("SetPlayerData", "killstreaksState", "icons", 0, GetKillstreakIndex("ac130"));

                    Notify("ShowStreakHUD", self, "AC130",
                        GetKillstreakDpadIcon("ac130"),
                        self.GetField<int>("Kills") + " Point Streak!",
                        GetKillstreakEarnSound("ac130"), GetKillstreakSound("ac130"));
                    break;

                case "predator_missile":
                    self.Call("SetActionSlot", 4, "weapon", GetKillstreakWeapon("predator_missile"));
                    self.GiveWeapon(GetKillstreakWeapon("predator_missile"));

                    self.Call("SetPlayerData", "killstreaksState", "hasStreak", 0, true);
                    self.Call("SetPlayerData", "killstreaksState", "icons", 0, GetKillstreakIndex("predator_missile"));

                    Notify("ShowStreakHUD", self, "Predator missile",
                        GetKillstreakDpadIcon("predator_missile"),
                        self.GetField<int>("Kills") + " Point Streak!",
                        GetKillstreakEarnSound("predator_missile"), GetKillstreakSound("predator_missile"));
                    break;
            }
        }
    }
}
