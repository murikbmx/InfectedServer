using System;
using System.Collections.Generic;
using InfinityScript;
using static InfinityScript.GSCFunctions;

namespace INF
{
    public class NoReconnect : BaseScript
    {
        public static List<string> FuckedNoobsList = new List<string>();

        public NoReconnect()
        {
            PlayerConnected += new Action<Entity>(player =>
            {
                string hwid = player.HWID;

                if (!string.IsNullOrEmpty(hwid) && FuckedNoobsList.Contains(hwid))
                {
                    // Punish once per rage quit, otherwise the list only grows and the player
                    // is killed on every join for the rest of the map.
                    FuckedNoobsList.Remove(hwid);

                    AfterDelay(1000, () =>
                    {
                        // IsPlayer first: the player may have left again within the second.
                        if (!player.IsPlayer)
                            return;

                        if (player.SessionTeam == "allies")
                            player.Suicide();

                        AfterDelay(10000, () =>
                        {
                            if (player.IsPlayer)
                                player.IPrintLnBold("^3Welcome ^2Back^1! ^1Don't ^5Rage ^2Quit^2!!!");
                        });
                    });
                }
            });
        }

        public override void OnPlayerDisconnect(Entity player)
        {
            string hwid = player.HWID;

            // Empty HWID would punish everyone else whose HWID is empty too.
            if (player.SessionTeam == "axis" && !string.IsNullOrEmpty(hwid) && !FuckedNoobsList.Contains(hwid))
            {
                FuckedNoobsList.Add(hwid);
            }

            base.OnPlayerDisconnect(player);
        }
    }
}
