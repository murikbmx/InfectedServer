using System;
using System.Collections.Generic;
using InfinityScript;

namespace InfectedServer
{
    public static class Common
    {
        private static int _nextObjective = 31;

        /// <summary>
        /// Objective ids are 0..31; counting down from 31 without a limit went negative after
        /// 32 objects (a script error). Returns -1 when none are left; callers then skip the
        /// objective.
        /// </summary>
        public static int NextObjectiveId()
        {
            return _nextObjective >= 0 ? _nextObjective-- : -1;
        }

        /// <summary>Attacker/victim can be the world, a trigger or undefined.</summary>
        public static bool IsValidPlayer(this Entity entity)
        {
            return entity != null && entity.IsPlayer;
        }

        /// <summary>
        /// Chat line to every player: <paramref name="messageFriendly"/> to the team of
        /// <paramref name="self"/>, <paramref name="messageEnemy"/> to everyone else.
        /// </summary>
        public static void SayToTeams(Entity self, string messageFriendly, string messageEnemy)
        {
            string team = self.SessionTeam;

            foreach (Entity player in BaseScript.Players)
            {
                if (!player.IsPlayer)
                    continue;

                Utilities.RawSayTo(player, player.SessionTeam == team ? messageFriendly : messageEnemy);
            }
        }
    }

    /// <summary>
    /// Kills of a player in the current life, by HWID (survives a reconnect within the life the
    /// same way the old per-script dictionaries did). Fires once per life when the count reaches
    /// the threshold. Reset on connect and on every spawn.
    /// </summary>
    public sealed class HwidKillCounter
    {
        private readonly Func<int> _threshold;
        private readonly Dictionary<string, int> _kills = new Dictionary<string, int>();
        private readonly Dictionary<string, bool> _fired = new Dictionary<string, bool>();

        public HwidKillCounter(Func<int> threshold)
        {
            _threshold = threshold;
        }

        private static string Key(Entity player) => (player.HWID ?? string.Empty).ToLowerInvariant();

        /// <summary>Call from PlayerConnected: resets now and on every spawn of this player.</summary>
        public void Track(Entity player)
        {
            Reset(player);
            player.OnNotify("spawned_player", p => Reset(player));
        }

        public void Reset(Entity player)
        {
            string key = Key(player);
            _kills[key] = 0;
            _fired[key] = false;
        }

        /// <summary>
        /// Counts a kill. True exactly once per life, when the attacker reaches the threshold.
        /// Suicides, falling and kills by the world/triggers don't count.
        /// </summary>
        public bool RegisterKill(Entity victim, Entity attacker, string mod)
        {
            // HWID of a non-client (world/trigger) reads client memory at a foreign index.
            if (!attacker.IsValidPlayer())
                return false;

            if (victim == attacker || mod == "MOD_FALLING" || mod == "MOD_SUICIDE")
                return false;

            string key = Key(attacker);

            if (!_kills.TryGetValue(key, out int kills))
            {
                // Not tracked (connected before this script); start counting from the next kill
                // like the old code did.
                _kills[key] = 0;
                _fired[key] = false;
                return false;
            }

            _kills[key] = ++kills;

            if (kills >= _threshold() && !_fired[key])
            {
                _fired[key] = true;
                return true;
            }

            return false;
        }
    }
}
