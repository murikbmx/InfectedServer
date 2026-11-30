using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using InfinityScript;

using static InfinityScript.GSCFunctions;
using static InfectedServer.LevelClass.INFO;

namespace InfectedServer
{
    public static class SoundClass
    {
        /// <summary>
        /// Play leader dialog for player
        /// </summary>
        /// <param name="self">Player</param>
        /// <param name="sound">Sound</param>
        public static void PlayLeaderDialog(Entity self, string sound)
        {
            if (self.SessionTeam == "allies")
                self.PlayLocalSound(GetTeamVoicePrefix(GetMapCustom("allieschar")) + "1mc_" + sound);
            else
                self.PlayLocalSound(GetTeamVoicePrefix(GetMapCustom("axischar")) + "1mc_" + sound);
        }

        /// <summary>
        /// Play leader dialog for all players
        /// </summary>
        /// <param name="self">Owner sound</param>
        /// <param name="soundFriendly">Friendly sound</param>
        /// <param name="soundEnemy">Enemy sound</param>
        public static void PlayLeaderDialogForPlayers(Entity self, string soundFriendly, string soundEnemy)
        {
            for (int i = 0; i < 18; i++)
            {
                if (!(Entity.GetEntity(i).IsAlive || Entity.GetEntity(i).IsPlayer))
                    continue;

                if (Entity.GetEntity(i).SessionTeam == self.SessionTeam && self.SessionTeam == "allies")
                    Entity.GetEntity(i).PlayLocalSound(GetTeamVoicePrefix(GetMapCustom("allieschar")) + "1mc_" + soundFriendly);
                else
                    Entity.GetEntity(i).PlayLocalSound(GetTeamVoicePrefix(GetMapCustom("axischar")) + "1mc_" + soundEnemy);
            }
        }

        /// <summary>
        /// Radio for AC130
        /// </summary>
        /// <param name="self">Player</param>
        /// <param name="sound">Sound</param>
        public static void PlayRadio(Entity self, String sound)
        {
            if (self.SessionTeam == "allies")
                self.PlayLocalSound(GetTeamVoicePrefix(GetMapCustom("allieschar") + sound));
            else
                self.PlayLocalSound(GetTeamVoicePrefix(GetMapCustom("axischar")) + sound);
        }
    }
}
