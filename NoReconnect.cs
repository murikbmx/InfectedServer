using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using InfinityScript;

namespace INF
{
    public class NoReconnect : BaseScript
    {
        private void iPrintBold(Entity player, string message)
        {
            player.Call("iprintlnbold", message);
        }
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

                        if (player.GetField<string>("SessionTeam") == "allies")
                            player.Call("Suicide");

                        AfterDelay(10000, () =>
                        {
                            if (player.IsPlayer)
                                iPrintBold(player, "^3Welcome ^2Back^1! ^1Don't ^5Rage ^2Quit^2!!!");
                        });
                    });
                }
            });
        }                 
        public override void OnPlayerDisconnect(Entity player)
        {
            string hwid = player.HWID;

            // Empty HWID would punish everyone else whose HWID is empty too.
            if (player.GetField<string>("sessionteam") == "axis" && !string.IsNullOrEmpty(hwid) && !FuckedNoobsList.Contains(hwid))
            {
                FuckedNoobsList.Add(hwid);
            }
        }
    }
}
