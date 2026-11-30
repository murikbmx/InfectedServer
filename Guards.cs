using InfinityScript;

namespace InfectedServer
{
    /// <summary>
    /// Old InfinityScript caches one Entity object per slot, so fields, SpawnedPlayer/OnNotify
    /// subscriptions and OnInterval timers outlive the player who created them and pile up on
    /// every reconnect into the same slot. There is no way to unsubscribe, so handlers capture
    /// the connection they were registered for and do nothing once that connection is gone.
    /// </summary>
    public static class Guards
    {
        private static int _connectionCounter;

        /// <summary>Call from PlayerConnected; returns the id of this connection for this script.</summary>
        public static int NewConnection(this Entity player, string script)
        {
            int id = ++_connectionCounter;
            player.SetField("conn_" + script, id);
            return id;
        }

        /// <summary>True while the player who connected with <paramref name="id"/> is still on the server.</summary>
        public static bool IsSameConnection(this Entity player, string script, int id)
        {
            return player != null
                && player.IsPlayer
                && player.HasField("conn_" + script)
                && player.GetField<int>("conn_" + script) == id;
        }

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
    }
}
