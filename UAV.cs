using System;
using InfinityScript;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace InfectedServer
{
    public class LastUAV : BaseScript
    {
        public LastUAV()
        {
            PlayerConnected += OnPlayerConnected;
        }
        private void OnPlayerConnected(Entity player)
        {
            //player.SpawnedPlayer += () => OnPlayerSpawned(player);
            // Without this the timer of a previous player in the same slot keeps running once
            // the slot is taken again (IsPlayer is true for the new player) - they pile up.
            int conn = player.NewConnection("LastUAV");

            AfterDelay(1000, () =>
            {
                OnInterval(2000, () =>
                {
                    if (!player.IsSameConnection("LastUAV", conn))
                        return false;

                    if (Players.Where(self => self.GetField<string>("sessionteam") == "allies").Count() <= 2 && Players.Where(self => self.GetField<string>("sessionteam") == "axis").Count() > 1)
                    {
                        if (player.GetField<string>("sessionteam") == "allies")
                        {
                            //player.SetPerk("specialty_radararrow", true, false);
                            Function.Call("SetTeamRadar", "axis", true);
                        }
                    }
                    if (Players.Where(self => self.GetField<string>("sessionteam") == "allies").Count() > 2 && Players.Where(self => self.GetField<string>("sessionteam") == "axis").Count() > 1)
                    {
                        if (player.GetField<string>("sessionteam") == "allies")
                        {
                            //player.Call("UnSetPerk", "specialty_radararrow");
                            Function.Call("SetTeamRadar", "axis", false);
                        }
                    }
                    return true;
                });
            });
        }
        /*private void OnPlayerSpawned(Entity player)
        {
            AfterDelay(10000, () =>
            {
                OnInterval(5000, () =>
                {
                    if (Players.Where(self => self.GetField<string>("sessionteam") == "allies").Count() <= 2 && Players.Where(self => self.GetField<string>("sessionteam") == "axis").Count() > 1)
                    {
                        if (player.GetField<string>("sessionteam") == "allies")
                        {
                            //player.SetPerk("specialty_radararrow", true, false);
                            Function.Call("SetTeamRadar", "axis", true);
                        }
                    }
                    if (Players.Where(self => self.GetField<string>("sessionteam") == "allies").Count() > 2 && Players.Where(self => self.GetField<string>("sessionteam") == "axis").Count() > 1)
                    {
                        if (player.GetField<string>("sessionteam") == "allies")
                        {
                            //player.Call("UnSetPerk", "specialty_radararrow");
                            Function.Call("SetTeamRadar", "axis", false);
                        }
                    }
                    return player.IsPlayer;
                });
            });
        }*/
    }
}
