/*using InfinityScript;
using System;

namespace INF
{
    public class AntiRQ : BaseScript
    {
        public AntiRQ()
        {
            var gameType = Call<string>("getDvar", "g_gametype").ToLower();
            {
                if (gameType == "infect")
                {
                    PlayerConnected += new Action<Entity>(entity =>

                        entity.OnInterval(100, (Func<Entity, bool>)(player =>
                        {
                            if ((string)player.GetField<string>("sessionteam") != "allies")
                                player.Call("closeIngameMenu", new Parameter[0]);
                            return true;
                        })));
                }
            }
        }
    }
}*/