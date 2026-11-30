using InfinityScript;
using static InfinityScript.GSCFunctions;
using static InfectedServer.LevelClass.INFO;

namespace InfectedServer
{
    public static class SoundClass
    {
        private static string TeamVoicePrefix(Entity self) =>
            GetTeamVoicePrefix(GetMapCustom(self.SessionTeam == "allies" ? "allieschar" : "axischar"));

        /// <summary>
        /// Play leader dialog for player
        /// </summary>
        /// <param name="self">Player</param>
        /// <param name="sound">Sound</param>
        public static void PlayLeaderDialog(Entity self, string sound)
        {
            if (self == null || !self.IsPlayer)
                return;

            self.PlayLocalSound(TeamVoicePrefix(self) + "1mc_" + sound);
        }

        /// <summary>
        /// Play leader dialog for all players
        /// </summary>
        /// <param name="self">Owner sound</param>
        /// <param name="soundFriendly">Friendly sound</param>
        /// <param name="soundEnemy">Enemy sound</param>
        public static void PlayLeaderDialogForPlayers(Entity self, string soundFriendly, string soundEnemy)
        {
            foreach (Entity player in BaseScript.Players)
            {
                if (!player.IsPlayer)
                    continue;

                if (player.SessionTeam == self.SessionTeam && self.SessionTeam == "allies")
                    player.PlayLocalSound(GetTeamVoicePrefix(GetMapCustom("allieschar")) + "1mc_" + soundFriendly);
                else
                    player.PlayLocalSound(GetTeamVoicePrefix(GetMapCustom("axischar")) + "1mc_" + soundEnemy);
            }
        }

        /// <summary>
        /// Radio for AC130
        /// </summary>
        /// <param name="self">Player</param>
        /// <param name="sound">Sound</param>
        public static void PlayRadio(Entity self, string sound)
        {
            self.PlayLocalSound(TeamVoicePrefix(self) + sound);
        }
    }
}
