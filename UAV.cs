using System.Linq;
using InfinityScript;
using static InfinityScript.GSCFunctions;

namespace InfectedServer
{
    public class LastUAV : BaseScript
    {
        public LastUAV()
        {
            // One timer for the whole server instead of one per connected player (every player's
            // timer did exactly the same thing, and the timers of players who left kept running).
            OnInterval(2000, () =>
            {
                int allies = Players.Count(p => p.IsPlayer && p.SessionTeam == "allies");
                int axis = Players.Count(p => p.IsPlayer && p.SessionTeam == "axis");

                if (axis > 1)
                {
                    // The old per-player check only ran for allies players, so radar is only
                    // turned on while at least one survivor is left.
                    if (allies >= 1 && allies <= 2)
                        SetTeamRadar("axis", true);
                    else if (allies > 2)
                        SetTeamRadar("axis", false);
                }

                return true;
            });
        }
    }
}
