using System;
using System.Collections.Generic;
using InfinityScript;

using static InfinityScript.GSCFunctions;
using static InfectedServer.LevelClass.INFO;

namespace InfectedServer.KILLSTREAKS
{
    /// <summary>
    /// "AC130 Strike" (from GreatStreak): a survivor who spawned with a juggernaut skin gets it for
    /// JuggStrikeKills kills in that life (once per life). The player picks a point on the map and
    /// three 105 mm shells hit it.
    ///
    /// Uses killstreak slot 1 / action slot 5 with the "precision_airstrike" weapon, because slot 0
    /// / action slot 4 belongs to the Predator and the AC130 (switching to the "ac130" weapon starts
    /// the full AC130 in GamePlay).
    /// </summary>
    public class AC130Strike : BaseScript
    {
        private const string StreakName = "precision_airstrike";
        private const string Selector = "map_artillery_selector";
        private const int StreakSlot = 1;
        private const int ActionSlot = 5;

        // Fields on the player (cleared by the IS on connect).
        private const string KillsField = "jugg_strike_kills";
        private const string GivenField = "jugg_strike_given";   // earned in this life (only once)
        private const string ReadyField = "jugg_strike_ready";   // can be used now
        private const string ActiveField = "jugg_strike_active"; // location selection running

        private readonly string _weapon;

        public AC130Strike()
        {
            // Precache while the level initializes.
            PreCacheShader("dpad_killstreak_ac130");
            PreCacheShader("dpad_killstreak_precision_airstrike_static");
            PreCacheLocationSelector(Selector);

            _weapon = GetKillstreakWeapon(StreakName);
            if (string.IsNullOrEmpty(_weapon))
                InfinityScript.Log.Error("[INFECTED] AC130 Strike disabled: no weapon for \"" + StreakName + "\" in mp/killstreakTable.csv");

            PlayerConnected += OnPlayerConnected;

            // From !gimme (GamePlay already checked admin rights and the juggernaut skin).
            ScriptEvents.On("give_ac130_strike", a =>
            {
                Entity player = (Entity)a[0];
                if (!player.IsPlayer || !player.IsAlive || player.GetFieldOr("is_jugg", 0) != 1)
                    return;
                if (player.GetFieldOr(ReadyField, 0) == 1 || player.GetFieldOr(ActiveField, 0) == 1)
                    return;

                player.SetField(GivenField, 1);
                GiveStreak(player, player.GetFieldOr(KillsField, 0));
            });
        }

        private void OnPlayerConnected(Entity player)
        {
            // GamePlay sets "is_jugg" on spawn; here only this streak's own state is reset.
            player.OnNotify("spawned_player", p =>
            {
                if (player.GetFieldOr(ReadyField, 0) == 1 || player.GetFieldOr(ActiveField, 0) == 1)
                    ClearStreak(player);

                player.SetField(KillsField, 0);
                player.SetField(GivenField, 0);
                player.SetField(ReadyField, 0);
                player.SetField(ActiveField, 0);
            });

            player.OnNotify("weapon_change", p =>
            {
                if (p.Length == 0 || string.IsNullOrEmpty(_weapon) || (string)p[0] != _weapon)
                    return;

                if (player.GetFieldOr(ReadyField, 0) != 1 || player.GetFieldOr(ActiveField, 0) == 1)
                    return;

                StartStrike(player);
            });
        }

        public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
        {
            try
            {
                if (!attacker.IsValidPlayer() || attacker == player || mod == "MOD_SUICIDE" || mod == "MOD_FALLING")
                    return;

                if (attacker.GetFieldOr("is_jugg", 0) != 1 || attacker.GetFieldOr(GivenField, 0) == 1)
                    return;

                int kills = attacker.GetFieldOr(KillsField, 0) + 1;
                attacker.SetField(KillsField, kills);

                if (kills == InfectedConfig.JuggStrikeKills)
                {
                    attacker.SetField(GivenField, 1);
                    AfterDelay(100, () =>
                    {
                        if (attacker.IsPlayer && attacker.IsAlive)
                            GiveStreak(attacker, kills);
                    });
                }
            }
            catch (Exception e)
            {
                InfinityScript.Log.Error("[INFECTED] AC130Strike.OnPlayerKilled: " + e);
            }
        }

        private void GiveStreak(Entity player, int kills)
        {
            if (string.IsNullOrEmpty(_weapon))
                return;

            player.GiveWeapon(_weapon);
            player.SetActionSlot(ActionSlot, "weapon", _weapon);
            player.SetPlayerData("killstreaksState", "hasStreak", StreakSlot, true);
            player.SetPlayerData("killstreaksState", "icons", StreakSlot, GetKillstreakIndex(StreakName));
            player.SetField(ReadyField, 1);

            ScriptEvents.Raise("ShowStreakHUD", player, "AC130 Strike", "dpad_killstreak_ac130",
                kills + " Kill Streak!", GetKillstreakEarnSound(StreakName), GetKillstreakSound(StreakName));
        }

        private void StartStrike(Entity player)
        {
            player.SetField(ReadyField, 0);
            player.SetField(ActiveField, 1);

            player.DisableOffhandWeapons();
            SetUsingRemote(player);

            // As in GreatStreak: wait for the laptop to come up before showing the map.
            AfterDelay(2000, () =>
            {
                if (!player.IsPlayer)
                    return;

                if (!player.IsAlive || player.GetFieldOr(ActiveField, 0) != 1)
                {
                    FinishStrike(player, null);
                    return;
                }

                player.SetDepthOfField(0, 110, 512, 4096, 6f, 1.8f);
                player.BeginLocationSelection(Selector);

                // One-shot: whichever comes first ends the selection and drops the others
                // (GreatStreak added two more handlers on every use).
                List<IDisposable> subs = new List<IDisposable>();
                Action<Vector3?> done = location =>
                {
                    foreach (IDisposable sub in subs)
                        sub.Dispose();
                    subs.Clear();

                    FinishStrike(player, location);
                };

                subs.Add(player.OnNotify("confirm_location", p =>
                {
                    if (p.Length > 0 && !p[0].IsNull)
                        done(p[0].As<Vector3>());
                    else
                        done(null);
                }));
                subs.Add(player.OnNotify("cancel_location", p => done(null)));
                subs.Add(player.OnNotify("death", p => done(null)));
            });
        }

        /// <summary>Ends the selection, fires when a location was confirmed, takes the streak away.</summary>
        private void FinishStrike(Entity player, Vector3? location)
        {
            if (!player.IsPlayer)
                return;

            bool wasSelecting = player.GetFieldOr(ActiveField, 0) == 1;
            player.SetField(ActiveField, 0);

            if (player.IsAlive && wasSelecting)
                player.EndLocationSelection();

            if (location.HasValue)
                BulletsAirStrike(player, location.Value);

            player.EnableOffhandWeapons();
            player.FreezeControls(false);
            player.SetDepthOfField(0, 0, 512, 512, 4f, 0f);
            StopUsingRemote(player);

            ClearStreak(player);

            if (player.IsAlive)
                player.SwitchToWeapon(player.GetFieldOr("lastDroppableWeapon", string.Empty));
        }

        private void ClearStreak(Entity player)
        {
            player.SetField(ReadyField, 0);
            player.SetPlayerData("killstreaksState", "hasStreak", StreakSlot, false);

            if (!string.IsNullOrEmpty(_weapon))
                player.TakeWeapon(_weapon);
        }

        private static void BulletsAirStrike(Entity player, Vector3 loc)
        {
            Vector3 start = new Vector3(loc.X + 4000, loc.Y, loc.Z + 6000);

            MagicBullet("ac130_105mm_mp", start, loc, player);
            AfterDelay(300, () =>
            {
                if (player.IsPlayer)
                    MagicBullet("ac130_105mm_mp", start, new Vector3(loc.X + 300, loc.Y, loc.Z), player);
            });
            AfterDelay(600, () =>
            {
                if (player.IsPlayer)
                    MagicBullet("ac130_105mm_mp", start, new Vector3(loc.X + 300, loc.Y + 300, loc.Z), player);
            });
        }
    }
}
