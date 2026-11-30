using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using InfinityScript;
using static InfectedServer.DebugClass;

namespace InfectedServer.KILLSTREAKS
{
    public class Juggernaut : BaseScript
    {
        public List<Entity> JuggernautList = new List<Entity>();

        public Juggernaut()
        {
            ScriptEvents.On("set_juggernaut_armor", a => SetJuggArmor((Entity)a[0]));
            ScriptEvents.On("remove_juggernaut_armor", a => RemoveJuggernaut((Entity)a[0]));
        }

        public void SetJuggArmor(Entity player)
        {
            player.SetField("juggernaut", new Parameter(player.CreateTemplateOverlay("goggles_overlay")));

            if(player.HasField("combathigh_overlay"))
                ScriptEvents.Raise("remove_vest_armor", player);

            player.MaxHealth = 500;
            player.Health = 2000;

            player.MaxHealth = 500;
            player.Health = 2000;

            AfterDelay(500, () =>
            {
                player.MaxHealth = 500;
                player.Health = 2000;
            });

            AfterDelay(2500, () =>
            {
                player.MaxHealth = 500;
                player.Health = 2000;
            });

            JuggernautList.Add(player);

            ScriptEvents.Raise("anticamp_start", player);
        }

        public override void OnPlayerDamage(Entity player, Entity inflictor, Entity attacker, int damage, int dFlags, string mod, string weapon, Vector3 point, Vector3 dir, string hitLoc)
        {
            try
            {
                if (player.IsPlayer && attacker.IsPlayer  && JuggernautList.Contains(player))
                {
                    if (attacker.SessionTeam == "axis")
                        ScriptEvents.Raise("damage_feedback", attacker, "damage_feedback_juggernaut");


                }
            }
            catch (Exception ex)
            {
                //SendConsole("[FUCKED EXCEPTION] [JuggClass] Info: " + ex.ToString());
            }

        }

        public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
        {
            if (JuggernautList.Contains(player))
                RemoveJuggernaut(player);

            base.OnPlayerKilled(player, inflictor, attacker, damage, mod, weapon, dir, hitLoc);
        }

        public void RemoveJuggernaut(Entity player)
        {
            player.MaxHealth = 100;
            player.Health = 100;

            JuggernautList.Remove(player);
            player.GetField<HudElem>("juggernaut").Destroy();
        }
    }
}
