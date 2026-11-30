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
    }
}
