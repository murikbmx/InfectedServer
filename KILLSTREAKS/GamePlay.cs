using System;
using System.Collections.Generic;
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
                player.SetField("is_jugg", 0);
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

        // Maps where survivors get a random class (models from the map's factions). On maps not
        // listed here the game's own class is kept, as before.
        private static readonly HashSet<string> SurvivorClassMaps = new HashSet<string>()
        {
            "mp_alpha", "mp_bootleg", "mp_bravo", "mp_dome", "mp_exchange", "mp_hardhat", "mp_interchange",
            "mp_lambeth", "mp_mogadishu", "mp_paris", "mp_plaza2", "mp_seatown", "mp_radar", "mp_underground",
            "mp_village", "mp_terminal_cls", "mp_cement", "mp_italy", "mp_meteora", "mp_morningwood",
            "mp_overwatch", "mp_park", "mp_qadeem", "mp_roughneck", "mp_boardwalk", "mp_moab", "mp_nola",
            "mp_shipbreaker", "mp_aground_ss", "mp_courtyard_ss", "mp_hillside_ss", "mp_restrepo_ss",
            "mp_crosswalk_ss", "mp_burn_ss", "mp_six_ss",
            "mp_carbon",
        };

        // Read once per map (the script is created when the level loads).
        private readonly string MapName = GetDvar("mapname");

        private void AlliesSpawned(Entity player)
        {
            if (!player.IsPlayer)
                return;

            if (player.SessionTeam != "allies" || !SurvivorClassMaps.Contains(MapName))
                return;

            player.TakeAllWeapons();
            player.Weapon();
            // A juggernaut skin earns "AC130 Strike" (see AC130Strike).
            player.SetField("is_jugg", player.ApplyRandomSurvivorModel(MapName == "mp_carbon") ? 1 : 0);
            PrimaryOffhand(player);
            SecondaryOffhand(player);
            player.AlliesPerks();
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

                if (MapName == "mp_terminal_cls" || MapName == "mp_interchange")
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

        public void PrimaryOffhand(Entity player)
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

        public void SecondaryOffhand(Entity player)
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
            // Old "!gimme <slot> <streak>": anyone could use it and a bad slot number crashed the
            // server. Now: admins with gimme="true" in killstreaks.xml, player looked up by name.
            if (message.StartsWith("!gimme", StringComparison.OrdinalIgnoreCase))
            {
                Gimme(player, message);
                return EventEat.EatGame;
            }

            if (message == "pos")
                InfinityScript.Log.Info(player.Origin.ToString());
            return base.OnSay2(player, name, message);
        }

        /// <summary>"!gimme &lt;predator|ac130|strike&gt; [part of a player name]" (default: yourself).</summary>
        private void Gimme(Entity admin, string message)
        {
            if (!Admins.CanGimme(admin))
            {
                admin.IPrintLnBold("^1No access to !gimme");
                return;
            }

            string[] words = message.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length < 2)
            {
                admin.IPrintLnBold("Usage: !gimme <predator|ac130|strike> [player]");
                return;
            }

            Entity target = admin;
            if (words.Length > 2)
            {
                string part = string.Join(" ", words, 2, words.Length - 2);
                target = null;
                int found = 0;
                foreach (Entity p in Players)
                {
                    if (p.IsPlayer && p.Name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        target = p;
                        found++;
                    }
                }

                if (found != 1)
                {
                    admin.IPrintLnBold(found == 0 ? "^1No player matches \"" + part + "\"" : "^1Several players match \"" + part + "\"");
                    return;
                }
            }

            if (!target.IsAlive || target.SessionTeam != "allies")
            {
                admin.IPrintLnBold("^1" + target.Name + " is not an alive survivor");
                return;
            }

            switch (words[1].ToLowerInvariant())
            {
                case "predator":
                case "predator_missile":
                    GiveKillstreak(target, "predator_missile");
                    break;
                case "ac130":
                    if (AC130_LEVEL == null)
                    {
                        admin.IPrintLnBold("^1AC130 is not available on this map");
                        return;
                    }
                    GiveKillstreak(target, "ac130");
                    break;
                case "strike":
                case "ac130strike":
                    if (target.GetFieldOr("is_jugg", 0) != 1)
                    {
                        admin.IPrintLnBold("^1AC130 Strike is for juggernauts only");
                        return;
                    }
                    ScriptEvents.Raise("give_ac130_strike", target);
                    break;
                default:
                    admin.IPrintLnBold("^1Unknown streak. Use predator, ac130 or strike");
                    return;
            }

            admin.IPrintLnBold("^2Given " + words[1] + " to " + target.Name);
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
