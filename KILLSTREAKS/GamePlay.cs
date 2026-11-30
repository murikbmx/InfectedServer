using System;
using InfinityScript;

using static InfinityScript.GSCFunctions;
using static InfectedServer.LevelClass.INFO;
using static InfectedServer.LevelClass;
using static InfectedServer.SoundClass;

namespace InfectedServer
{
    public class GamePlay : BaseScript
    {
        public GamePlay()
        {
            START_GAME();

            ScriptEvents.On("predator_missile", a => AfterDelay(250, () =>
            {
                Entity player = (Entity)a[0];
                if (player.IsPlayer)
                    StartPredator(player);
            }));
            ScriptEvents.On("Incoming_ac130", a => AfterDelay(250, () =>
            {
                Entity player = (Entity)a[0];
                if (player.IsPlayer)
                    StartAC130(player);
            }));

            ScriptEvents.On("XpEventPopup", a =>
                XpEventPopup((Entity)a[0], (string)a[1], (Vector3)a[2], Convert.ToSingle(a[3])));

            ScriptEvents.On("ShowStreakHUD", a =>
                ShowStreakHUD((Entity)a[0],
                (string)a[1],
                (string)a[2],
                (string)a[3],
                (string)a[4],
                (string)a[5]));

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

        private bool MayDropWeapon(string weapon)
        {
            if (weapon == "none")
                return false;

            if (weapon.Contains("ac130"))
                return false;

            if (weapon.Contains("killstreak"))
                return false;

            if (WeaponInventoryType(weapon) != "primary")
                return false;

            return true;
        }

        private void OnPlayerConnected(Entity player)
        {
            // Subscriptions on the player are removed on "disconnect", so handlers of a previous
            // player in this slot don't fire again (was: N reconnects = N AC130s per weapon switch).
            player.OnNotify("spawned_player", p =>
            {
                AlliesSpawned(player);
                AxisSpawned(player);
            });
            player.SetClientDvar("r_fog", "0");
            player.SetClientDvar("g_TeamName_Allies", "^2Survivors");
            player.SetClientDvar("g_TeamName_Axis", "^1Infected");
            player.SetField("lastDroppableWeapon", string.Empty);

            player.OnNotify("weapon_change", p =>
            {
                string weaponName = (string)p[0];

                if (MayDropWeapon(weaponName))
                    player.SetField("lastDroppableWeapon", new Parameter(weaponName));

                if (weaponName == GetKillstreakWeapon("ac130"))
                {
                    ScriptEvents.Raise("ac130", player, player.Origin);
                    AfterDelay(500, () =>
                    {
                        if (!player.IsPlayer)
                            return;

                        player.SetPlayerData("killstreaksState", "hasStreak", 0, false);
                        player.SetPlayerData("killstreaksState", "icons", 0, GetKillstreakIndex("ac130"));
                        player.TakeWeapon(GetKillstreakWeapon("ac130"));
                    });
                }

                if (weaponName == GetKillstreakWeapon("predator_missile"))
                {
                    AfterDelay(500, () =>
                    {
                        if (!player.IsPlayer)
                            return;

                        ScriptEvents.Raise("remote_mortar", player);
                        player.SetPlayerData("killstreaksState", "hasStreak", 0, false);
                        player.SetPlayerData("killstreaksState", "icons", 0, GetKillstreakIndex("predator_missile"));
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

            if (player.SessionTeam == "allies")
            {
                string mapname = GetDvar("mapname");
                if (mapname.Equals("mp_alpha") || (mapname.Equals("mp_bootleg") || (mapname.Equals("mp_bravo") || (mapname.Equals("mp_dome") || (mapname.Equals("mp_exchange") || (mapname.Equals("mp_hardhat") || (mapname.Equals("mp_interchange") || (mapname.Equals("mp_lambeth") || (mapname.Equals("mp_mogadishu") || (mapname.Equals("mp_paris") || (mapname.Equals("mp_plaza2") || (mapname.Equals("mp_seatown") || (mapname.Equals("mp_radar") || (mapname.Equals("mp_underground") || (mapname.Equals("mp_village") || (mapname.Equals("mp_terminal_cls") || (mapname.Equals("mp_cement") || (mapname.Equals("mp_italy") || (mapname.Equals("mp_meteora") || (mapname.Equals("mp_morningwood") || (mapname.Equals("mp_overwatch") || (mapname.Equals("mp_park") || (mapname.Equals("mp_qadeem") || (mapname.Equals("mp_roughneck") || (mapname.Equals("mp_boardwalk") || (mapname.Equals("mp_moab") || (mapname.Equals("mp_nola") || (mapname.Equals("mp_shipbreaker") || (mapname.Equals("mp_aground_ss") || (mapname.Equals("mp_courtyard_ss") || (mapname.Equals("mp_hillside_ss") || (mapname.Equals("mp_restrepo_ss") || (mapname.Equals("mp_crosswalk_ss") || (mapname.Equals("mp_burn_ss") || (mapname.Equals("mp_six_ss"))))))))))))))))))))))))))))))))))))
                {
                    player.TakeAllWeapons();
                    player.Weapon();
                    AlliesModels(player, player.EntRef);
                    PrimaryOffhand(player, player.EntRef);
                    SecondaryOffhand(player, player.EntRef);
                    player.AlliesPerks();
                }
                if (mapname.Equals("mp_carbon"))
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

        private void AxisSpawned(Entity player)
        {
            if (!player.IsPlayer)
                return;

            if (player.SessionTeam == "axis")
            {
                // Ghillie models are precached by the game according to the map's "environment",
                // so pick them from it instead of a hard-coded map list (a model the map hasn't
                // loaded is a script error).
                string hands = null;
                string body = null;

                switch (GetMapCustom("environment"))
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
                    player.DetachAll();
                    player.SetViewModel(hands);
                    player.SetModel(body);
                    player.Attach("head_ally_delta_sniper", "j_eyeball", true);
                }

                player.AxisPerks();

                string mapname = GetDvar("mapname");
                if (mapname == "mp_terminal_cls" || mapname == "mp_interchange")
                {
                    // Was GiveWeapon("nothing") 2 times out of 5 - not a weapon, script error.
                    if (new Random().Next(2) == 0)
                    {
                        player.SetOffhandPrimaryClass("other");
                        player.GiveWeapon("bouncingbetty_mp");
                    }
                }

                player.MaxHealth = 85;
                player.Health = 85;
            }
        }

        public void AlliesModels(Entity player, int ID)
        {
            int? seconds = new Random().Next(12);
            switch (seconds)
            {
                case 0:
                    player.AxischarA();
                    break;
                case 1:
                    player.AxischarB();
                    break;
                case 2:
                    player.AxischarC();
                    break;
                case 3:
                    player.AxischarD();
                    break;
                case 4:
                    player.AxischarE();
                    break;
                case 5:
                    player.AlliescharF();
                    break;
                case 6:
                    player.AlliescharG();
                    break;
                case 7:
                    player.AlliescharH();
                    break;
                case 8:
                    player.AlliescharI();
                    break;
                case 9:
                    player.AlliescharJ();
                    break;
                case 10:
                    player.JuggOpforce();
                    break;
                case 11:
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
                    player.CarbonA();
                    break;
                case 1:
                    player.CarbonB();
                    break;
                case 2:
                    player.CarbonC();
                    break;
                case 3:
                    player.CarbonD();
                    break;
                case 4:
                    player.CarbonE();
                    break;
                case 5:
                    player.CarbonF();
                    break;
                case 6:
                    player.CarbonG();
                    break;
                case 7:
                    player.CarbonH();
                    break;
                case 8:
                    player.CarbonI();
                    break;
                case 15:
                    player.JuggOpforce();
                    break;
                case 16:
                    player.JuggAlly();
                    break;
            }
        }

        public void PrimaryOffhand(Entity player, int ID)
        {
            int? primary = new Random().Next(6);
            switch (primary)
            {
                case 0:
                    player.SetOffhandPrimaryClass("frag");
                    player.GiveWeapon("frag_grenade_mp");
                    break;
                case 1:
                    player.SetOffhandPrimaryClass("throwingknife");
                    player.GiveWeapon("throwingknife_mp");
                    break;
                case 2:
                    player.SetOffhandPrimaryClass("other");
                    player.GiveWeapon("c4_mp");
                    break;
                case 3:
                    player.SetOffhandPrimaryClass("other");
                    player.GiveWeapon("semtex_mp");
                    break;
                case 4:
                    player.SetOffhandPrimaryClass("other");
                    player.GiveWeapon("claymore_mp");
                    break;
                case 5:
                    player.SetOffhandPrimaryClass("other");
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
                    player.SetOffhandSecondaryClass("flash");
                    player.GiveWeapon("flash_grenade_mp");
                    break;
                case 1:
                    player.SetOffhandSecondaryClass("smoke");
                    player.GiveWeapon("concussion_grenade_mp");
                    break;
                case 2:
                    player.SetOffhandSecondaryClass("smoke");
                    player.GiveWeapon("smoke_grenade_mp");
                    break;
                case 3:
                    player.SetOffhandSecondaryClass("flash");
                    player.GiveWeapon("trophy_mp");
                    break;
                case 4:
                    player.SetOffhandSecondaryClass("flash");
                    player.GiveWeapon("emp_grenade_mp");
                    player.SetWeaponAmmoClip("emp_grenade_mp", 2);
                    player.SetWeaponAmmoStock("emp_grenade_mp", 2);
                    break;
            }
        }

        public void START_GAME()
        {
            Utilities.ExecuteCommand("set scr_killcam_time \"7\"");
            Utilities.ExecuteCommand("set scr_killcam_posttime \"2\"");

            GameNotify.On("prematch_done", (ent, p) =>
            {
                InitializateLevel();
                ScriptEvents.Raise("spawn_uav");
                IPrintLn("^:INFECTED ^7Classic ^2v3.1");
            });
        }

        public void ShowStreakHUD(Entity self, string streakname, string streakicon, string pointstreak, string earnSound, string killstreakSound)
        {
            if (!self.IsPlayer || !self.HasField("streaknameHUD"))
                return;

            self.GetField<HudElem>("streaknameHUD").SetText(streakname);
            self.GetField<HudElem>("streaknameHUD").Alpha = 1;

            self.GetField<HudElem>("streakiconHUD").SetPoint("center top", "center top", 0, 40);
            self.GetField<HudElem>("streakiconHUD").SetShader(streakicon, 40, 40);
            self.GetField<HudElem>("streakiconHUD").Alpha = 1;

            self.GetField<HudElem>("pointstreakHUD").SetText(pointstreak);
            self.GetField<HudElem>("pointstreakHUD").Alpha = 1;

            self.PlayLocalSound(killstreakSound);
            PlayLeaderDialog(self, earnSound);

            AfterDelay(2000, () =>
            {
                // The player's HUD elements are freed when they disconnect.
                if (!self.IsPlayer || !self.HasField("streaknameHUD"))
                    return;

                self.GetField<HudElem>("streaknameHUD").FadeOverTime(.2f);
                self.GetField<HudElem>("streaknameHUD").Alpha = 0;

                self.GetField<HudElem>("streakiconHUD").ScaleOverTime(1.0f, 96, 96);
                self.GetField<HudElem>("streakiconHUD").FadeOverTime(.5f);
                self.GetField<HudElem>("streakiconHUD").Alpha = 0;

                self.GetField<HudElem>("pointstreakHUD").FadeOverTime(.2f);
                self.GetField<HudElem>("pointstreakHUD").Alpha = 0;
            });
        }

        public void XpEventPopup(Entity self, string message, Vector3 hudColor, float glowAlpha)
        {
            if (!self.IsPlayer || !self.HasField("hud_xpEventPopup"))
                return;

            HudElem popup = self.GetField<HudElem>("hud_xpEventPopup");
            popup.Color = hudColor;
            popup.GlowColor = hudColor;
            popup.GlowAlpha = glowAlpha;

            popup.SetText(message);
            popup.Alpha = 0.85f;

            AfterDelay(5000, () =>
            {
                if (!self.IsPlayer || !self.HasField("hud_xpEventPopup"))
                    return;

                HudElem hud = self.GetField<HudElem>("hud_xpEventPopup");
                hud.FadeOverTime(0.75f);
                hud.Alpha = 0;
            });
        }

        public override EventEat OnSay2(Entity player, string name, string message)
        {
            // "!gimme <slot> <streak>" removed: anyone could give themselves an AC130, and an
            // arbitrary slot number (e.g. 99999) went straight into Entity.GetEntity -> crash.

            if (message == "pos")
                InfinityScript.Log.Info(player.Origin.ToString());
            return base.OnSay2(player, name, message);
        }

        private void GiveKillstreak(Entity self, string streak)
        {
            switch (streak)
            {
                case "ac130":
                    self.SetActionSlot(4, "weapon", GetKillstreakWeapon("ac130"));
                    self.GiveWeapon(GetKillstreakWeapon("ac130"));

                    self.SetPlayerData("killstreaksState", "hasStreak", 0, true);
                    self.SetPlayerData("killstreaksState", "icons", 0, GetKillstreakIndex("ac130"));

                    ScriptEvents.Raise("ShowStreakHUD", self, "AC130",
                        GetKillstreakDpadIcon("ac130"),
                        self.Kills + " Point Streak!",
                        GetKillstreakEarnSound("ac130"), GetKillstreakSound("ac130"));
                    break;

                case "predator_missile":
                    self.SetActionSlot(4, "weapon", GetKillstreakWeapon("predator_missile"));
                    self.GiveWeapon(GetKillstreakWeapon("predator_missile"));

                    self.SetPlayerData("killstreaksState", "hasStreak", 0, true);
                    self.SetPlayerData("killstreaksState", "icons", 0, GetKillstreakIndex("predator_missile"));

                    ScriptEvents.Raise("ShowStreakHUD", self, "Predator missile",
                        GetKillstreakDpadIcon("predator_missile"),
                        self.Kills + " Point Streak!",
                        GetKillstreakEarnSound("predator_missile"), GetKillstreakSound("predator_missile"));
                    break;
            }
        }
    }
}
