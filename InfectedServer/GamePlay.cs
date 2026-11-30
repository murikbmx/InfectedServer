using System;
using System.Collections.Generic;
using System.Linq;
using InfinityScript;
using System.Text;
using InfectedServer.KILLSTREAKS;

using static InfinityScript.GSCFunctions;
using static InfectedServer.LevelClass.INFO;
using static InfectedServer.HUDClass;
using static InfectedServer.LevelClass;
using static InfectedServer.WeaponClass;
using static InfectedServer.SoundClass;
using static InfectedServer.DebugClass;

namespace InfectedServer
{
    public class GamePlay : BaseScript
    {
        public static readonly Dictionary<string, int> STREAK = new Dictionary<string, int>()
        {
            ["helicopter"] = 1,
            ["airdrop_assault"] = 5,
            ["deployable_vest"] = 9,
            ["airdrop_juggernaut"] = 18,
            ["ac130"] = 30,
        };

        public GamePlay()
        {
            new InitializateClass();

            START_GAME();

            ScriptEvents.On("XpEventPopup", a =>
                XpEventPopup((Entity)a[0], (string)a[1], (Vector3)a[2], Convert.ToSingle(a[3])));

            ScriptEvents.On("ShowStreakHUD", a =>
                ShowStreakHUD((Entity)a[0],
                (string)a[1],
                (string)a[2],
                (string)a[3],
                (string)a[4],
                (string)a[5]));

            PlayerConnected += OnPlayerConnected;
            PlayerDisconnected += GamePlay_PlayerDisconnected;
        }

        private void GamePlay_PlayerDisconnected(Entity player)
        {
            if (CarePackage.ProgressBarForPlayer.ContainsKey(player))
                CarePackage.ProgressBarForPlayer.Remove(player);
        }

        private bool MayDropWeapon(String weapon)
        {
            if (weapon == "none")
                return false;

            if (weapon.Contains("ac130"))
                return false;

            if (weapon.Contains("killstreak"))
                return false;

            if (weapon.Contains("gl_mp"))
                return false;

            if (WeaponInventoryType(weapon) != "primary")
                return false;

            return true;
        }

        private void OnPlayerConnected(Entity player)
        {
            ScriptEvents.Raise("stinger_init", player);
            player.SetField("lastDroppableWeapon", string.Empty);

            if (!CarePackage.ProgressBarForPlayer.ContainsKey(player))
                CarePackage.ProgressBarForPlayer.Add(player, player.CreateBar());

            player.OnNotify("weapon_change", p =>
            {
                String weaponName = (string)p[0];

                if (MayDropWeapon(weaponName))
                    player.SetField("lastDroppableWeapon", new Parameter(weaponName));

                if (weaponName == GetKillstreakWeapon("helicopter"))
                {
                    if (!CanSpawnAirVehicle())
                    {
                        // Keep the streak, just put the weapon away.
                        AirSpaceTooCrowded(player);
                        AfterDelay(500, () => player.SwitchToWeapon(player.GetField<String>("lastDroppableWeapon")));
                        return;
                    }

                    ScriptEvents.Raise("cobra", player, player.Origin);
                    AfterDelay(500, () =>
                    {
                        player.SetPlayerData("killstreaksState", "hasStreak", 0, false);
                        player.SetPlayerData("killstreaksState", "icons", 0, GetKillstreakIndex("helicopter"));
                        player.SwitchToWeapon(player.GetField<String>("lastDroppableWeapon"));
                        player.TakeWeapon(GetKillstreakWeapon("helicopter"));
                    });
                }


                if (weaponName == GetKillstreakWeapon("ac130"))
                {
                    ScriptEvents.Raise("ac130", player, player.Origin);
                    AfterDelay(500, () =>
                    {
                        player.SetPlayerData("killstreaksState", "hasStreak", 0, false);
                        player.SetPlayerData("killstreaksState", "icons", 0, GetKillstreakIndex("ac130"));
                        player.TakeWeapon(GetKillstreakWeapon("ac130"));
                    });//predator_missile
                }

                if (weaponName == GetKillstreakWeapon("predator_missile"))
                {
                    AfterDelay(500, () =>
                    {
                        ScriptEvents.Raise("remote_mortar", player);
                        player.SetPlayerData("killstreaksState", "hasStreak", 0, false);
                        player.SetPlayerData("killstreaksState", "icons", 0, GetKillstreakIndex("predator_missile"));
                    });
                }

                if (weaponName == "killstreak_remote_turret_laptop_mp")
                {
                    if (!CanSpawnAirVehicle())
                    {
                        AirSpaceTooCrowded(player);
                        AfterDelay(500, () => player.SwitchToWeapon(player.GetField<String>("lastDroppableWeapon")));
                        return;
                    }

                    AfterDelay(500, () =>
                    {
                        ScriptEvents.Raise("final_heli", player);
                        player.SetPlayerData("killstreaksState", "hasStreak", 0, false);
                        player.SetPlayerData("killstreaksState", "icons", 0, GetKillstreakIndex("helicopter_flares"));
                    });
                }//killstreak_remote_turret_laptop_mp
            });

            AfterDelay(250, () =>
            {
                WelcomeHUD(player);
                player.CreateXpEventPopup();
                player.CreateStreakHUD();

                if (player.SessionTeam == "allies")
                    HumanStartPack(player, BuildWeapon(WeaponClass.Type.ShotGuns, 4), "iw5_fnfiveseven_mp_xmags_tactical");

                if (player.SessionTeam == "axis")
                {
                    player.SetMoveSpeedScale(1.35f);
                    player.SetPlayerData("killstreaksState", "isSpecialist", true);

                    if (player.CurrentWeapon.Contains("iw5_deserteagle"))
                    {
                        player.SetWeaponAmmoClip(player.CurrentWeapon, 0);
                        player.SetWeaponAmmoStock(player.CurrentWeapon, 0);
                        AfterDelay(500, () =>
                        {
                            player.SetWeaponAmmoClip(player.CurrentWeapon, 0);
                            player.SetWeaponAmmoStock(player.CurrentWeapon, 0);
                        });
                    }

                    player.SetClientDvar("bg_viewBobAmplitudeSprinting", "0 0");

                    player.MaxHealth = 65;
                    player.Health = 65;
                }
            });

            player.OnNotify("spawned_player", p =>
            {
                AfterDelay(250, () =>
                {
                    OnPlayerSpawned(player);
                });
            });
        }

        private void OnPlayerSpawned(Entity player)
        {
            if (player.SessionTeam == "allies")
                HumanStartPack(player, BuildWeapon(WeaponClass.Type.ShotGuns, 4), "iw5_fnfiveseven_mp_xmags_tactical");

            if (player.SessionTeam == "axis")
            {
                if (player.CurrentWeapon.Contains("iw5_deserteagle"))
                {
                    player.SetWeaponAmmoClip(player.CurrentWeapon, 0);
                    player.SetWeaponAmmoStock(player.CurrentWeapon, 0);
                    AfterDelay(500, () =>
                    {
                        player.SetWeaponAmmoClip(player.CurrentWeapon, 0);
                        player.SetWeaponAmmoStock(player.CurrentWeapon, 0);
                    });
                }

                player.SetClientDvar("bg_viewBobAmplitudeSprinting", "0 0");

                player.MaxHealth = 65;
                player.Health = 65;
            }
        }

        public void START_GAME()
        {
            Utilities.ExecuteCommand("set scr_killcam_time \"5\"");
            Utilities.ExecuteCommand("set scr_killcam_posttime \"1\"");

            GameNotify.On("prematch_done", (ent, p) =>
            {
                //SetTeamRadar("axis", true);
                InitializateLevel();
                ScriptEvents.Raise("spawn_uav");
            });
        }

        public void HumanStartPack(Entity player,
            string weap1,
            string weap2,
            string streak1 = "airdrop_assault",
            string streak2 = "deployable_vest",
            string streak3 = "airdrop_juggernaut")
        {
            player.SetViewModel("viewmodel_base_viewhands");

            player.TakeAllWeapons();

            player.GiveWeapon(weap1);
            player.GiveWeapon(weap2);

            player.SwitchToWeaponImmediate(weap1);



            player.SetPlayerData("killstreaksState", "countToNext", STREAK["airdrop_assault"]);
            player.SetPlayerData("killstreaksState", "nextIndex", 1);

            player.SetPlayerData("killstreaksState", "hasStreak", 1, false);
            player.SetPlayerData("killstreaksState", "icons", 1, GetKillstreakIndex(streak1));

            player.SetPlayerData("killstreaksState", "hasStreak", 2, false);
            player.SetPlayerData("killstreaksState", "icons", 2, GetKillstreakIndex(streak2));

            player.SetPlayerData("killstreaksState", "hasStreak", 3, false);
            player.SetPlayerData("killstreaksState", "icons", 3, GetKillstreakIndex(streak3));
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

            self.PlayLocalSound(killstreakSound);
            PlayLeaderDialog(self, earnSound);

            AfterDelay(2000, () =>
            {
                self.GetField<HudElem>("streaknameHUD").FadeOverTime(.2f);
                self.GetField<HudElem>("streaknameHUD").Alpha = 0;

                self.GetField<HudElem>("streakiconHUD").ScaleOverTime(1.0f, 96, 96);
                self.GetField<HudElem>("streakiconHUD").FadeOverTime(.5f);
                self.GetField<HudElem>("streakiconHUD").Alpha = 0;

                self.GetField<HudElem>("pointstreakHUD").FadeOverTime(.2f);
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
                self.GetField<HudElem>("hud_xpEventPopup").FadeOverTime(0.75f);
                self.GetField<HudElem>("hud_xpEventPopup").Alpha = 0;
            });
        }

        public void WelcomeHUD(Entity self)
        {
            if (self.HasField("isWelcomed"))
                return;

            HudElem Welcome = HudElem.CreateFontString(self, HudElem.Fonts.Objective, 1.7f);
            Welcome.SetPoint("TOPCENTER", "TOPCENTER", 0, 145); //150
            Welcome.SetText("Hi " + self.Name + " !");
            Welcome.HideWhenInMenu = true;
            Welcome.Archived = false;
            Welcome.GlowAlpha = 1;
            Welcome.GlowColor = new Vector3(1, 0, 0);
            Welcome.SetPulseFX(100, 3700, 1000);

            AfterDelay(5000, () =>
            {
                Welcome.Destroy();
                self.SetField("isWelcomed", true);
            });
        }

        public void Updater(Entity attacker)
        {
            AfterDelay(150, () =>
            {
                if (STREAK["helicopter"] == attacker.Kills)
                {
                    PlayLeaderDialog(attacker, "kill_confirmed");
                    AfterDelay(1800, () => GiveKillstreak(attacker, "helicopter"));
                }
                else if (STREAK["airdrop_assault"] == attacker.Kills)
                {
                    GiveKillstreak(attacker, "airdrop_assault");
                    attacker.SetPlayerData("killstreaksState", "countToNext", STREAK["deployable_vest"]);
                    attacker.SetPlayerData("killstreaksState", "nextIndex", 2);
                }
                else if (STREAK["deployable_vest"] == attacker.Kills)
                {
                    GiveKillstreak(attacker, "deployable_vest");
                    attacker.SetPlayerData("killstreaksState", "countToNext", STREAK["airdrop_juggernaut"]);
                    attacker.SetPlayerData("killstreaksState", "nextIndex", 3);
                }
                else if (STREAK["airdrop_juggernaut"] == attacker.Kills)
                {
                    GiveKillstreak(attacker, "airdrop_juggernaut");
                    attacker.SetPlayerData("killstreaksState", "countToNext", 0);
                    attacker.SetPlayerData("killstreaksState", "numAvailable", 0);
                    attacker.SetPlayerData("killstreaksState", "selectedIndex", -1);
                    attacker.SetPlayerData("killstreaksState", "nextIndex", 1);
                }
                else if (STREAK["ac130"] == attacker.Kills)
                {
                    GiveKillstreak(attacker, "ac130");
                }
            });
        }
        public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
        {
            if (attacker.IsPlayer && player.IsPlayer && player != attacker && attacker.SessionTeam == "allies")
            {
                Updater(attacker);
                //attacker.SetField("Kills", attacker.GetPlayerData("killstreaksState", "count"));

                if ((int)attacker.GetPlayerData("killstreaksState", "icons", 0) == MOAB_INDEX &&
                    (int)attacker.GetPlayerData("killstreaksState", "hasStreak", 0) == 1)
                    ScriptEvents.Raise("anticamp_start", attacker);
            }
            base.OnPlayerKilled(player, inflictor, attacker, damage, mod, weapon, dir, hitLoc);
        }

        public override EventEat OnSay2(Entity player, string name, string message)
        {
                if (message.Split(' ')[0] == "!gs")
            {
                if(Entity.GetEntity(int.Parse(message.Split(' ')[1])).IsPlayer)
                    GiveKillstreak(Entity.GetEntity(int.Parse(message.Split(' ')[1])), message.Split(' ')[2]);
            }

            if (message == "pos")
                InfinityScript.Log.Info(player.Origin.ToString());
            return base.OnSay2(player, name, message);
        }

        private void GiveKillstreak(Entity self, string streak)
        {
            switch (streak)
            {
                case "helicopter":
                    self.SetActionSlot(4, "weapon", GetKillstreakWeapon("helicopter"));
                    self.GiveWeapon(GetKillstreakWeapon("helicopter"));

                    self.SetPlayerData("killstreaksState", "hasStreak", 0, true);
                    self.SetPlayerData("killstreaksState", "icons", 0, GetKillstreakIndex("helicopter"));

                    ScriptEvents.Raise("ShowStreakHUD", self, "Emergency airdrop", GetKillstreakDpadIcon("helicopter"), "First Point Streak!", "achieve_emergairdrop", "mp_killstreak_osprey");

                    self.SetPlayerData("killstreaksState", "countToNext", STREAK["airdrop_assault"]);
                    self.SetPlayerData("killstreaksState", "nextIndex", 1);
                    break;
                case "helicopter_flares":
                    self.SetActionSlot(4, "weapon", "killstreak_remote_turret_laptop_mp");
                    self.GiveWeapon("killstreak_remote_turret_laptop_mp");

                    self.SetPlayerData("killstreaksState", "hasStreak", 0, true);
                    self.SetPlayerData("killstreaksState", "icons", 0, GetKillstreakIndex("helicopter_flares"));

                    ScriptEvents.Raise("ShowStreakHUD", self, "Remote PaveLow",
                        GetKillstreakDpadIcon("helicopter_flares"),
                        "PaveLow",
                        "achieve_pavelow",
                        GetKillstreakSound("helicopter_flares"));
                    break;
                case "airdrop_assault":
                    self.SetActionSlot(5, "weapon", GetKillstreakWeapon("airdrop_assault"));
                    self.GiveWeapon(GetKillstreakWeapon("airdrop_assault"));

                    self.SetPlayerData("killstreaksState", "hasStreak", 1, true);
                    self.SetPlayerData("killstreaksState", "icons", 1, GetKillstreakIndex("airdrop_assault"));

                    ScriptEvents.Raise("ShowStreakHUD", self, "Care Package", GetKillstreakDpadIcon("airdrop_assault"),
                        self.Kills + " Point Streak!",
                        "achieve_harriers", GetKillstreakSound("airdrop_assault"));
                    break;
                case "deployable_vest":
                    self.SetActionSlot(6, "weapon", GetKillstreakWeapon("deployable_vest"));
                    self.GiveWeapon(GetKillstreakWeapon("deployable_vest"));

                    self.SetPlayerData("killstreaksState", "hasStreak", 2, true);
                    self.SetPlayerData("killstreaksState", "icons", 2, GetKillstreakIndex("deployable_vest"));

                    ScriptEvents.Raise("ShowStreakHUD", self, "Ballistic Vest", GetKillstreakDpadIcon("deployable_vest"),
                        self.Kills + " Point Streak!",
                        GetKillstreakEarnSound("deployable_vest"),
                        GetKillstreakSound("deployable_vest"));
                    break;
                case "airdrop_juggernaut":
                    self.SetActionSlot(7, "weapon", GetKillstreakWeapon("airdrop_juggernaut"));
                    self.GiveWeapon(GetKillstreakWeapon("airdrop_juggernaut"));

                    self.SetPlayerData("killstreaksState", "hasStreak", 3, true);
                    self.SetPlayerData("killstreaksState", "icons", 3, GetKillstreakIndex("airdrop_juggernaut"));

                    ScriptEvents.Raise("ShowStreakHUD", self, "Juggernaut",
                        GetKillstreakDpadIcon("airdrop_juggernaut"),
                        self.Kills + " Point Streak!",
                        GetKillstreakEarnSound("airdrop_juggernaut"), GetKillstreakSound("airdrop_juggernaut"));
                    break;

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
