using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static InfinityScript.GSCFunctions;
using static InfectedServer.DebugClass;
using static InfectedServer.LevelClass.INFO;
using InfinityScript;

namespace InfectedServer.KILLSTREAKS
{
    public class SignalGrenade : BaseScript
    {
        public SignalGrenade()
        {
            GameNotify.On("grenade_fire", (ent, p) =>
            {
                try
                {
                    Entity grenade = p[0].As<Entity>();
                    String weaponName = (string)p[1];

                    if (weaponName == GetKillstreakWeapon("airdrop_assault"))
                    {
                        OnStuck(grenade, () =>
                        {
                            if (GetMissileOwner(grenade).HasWeapon(GetKillstreakWeapon("airdrop_assault")))
                            {
                                if (!CanSpawnAirVehicle())
                                {
                                    // Keep the streak: refill the marker so it can be thrown again later.
                                    Entity owner = GetMissileOwner(grenade);
                                    AirSpaceTooCrowded(owner);
                                    owner.GiveMaxAmmo(GetKillstreakWeapon("airdrop_assault"));
                                    grenade.Detonate();
                                    return;
                                }

                                ScriptEvents.Raise("harrier", GetMissileOwner(grenade), grenade.Origin);

                                GetMissileOwner(grenade).SetPlayerData("killstreaksState", "hasStreak", 1, false);
                                GetMissileOwner(grenade).SetPlayerData("killstreaksState", "icons", 1, GetKillstreakIndex("airdrop_assault"));

                                GetMissileOwner(grenade).TakeWeapon(GetKillstreakWeapon("airdrop_assault"));

                                grenade.Detonate();

                                return;
                            }
                        });
                    }

                    if (weaponName == GetKillstreakWeapon("airdrop_juggernaut"))
                    {
                        OnStuck(grenade, () =>
                        {
                            if (GetMissileOwner(grenade).HasWeapon(GetKillstreakWeapon("airdrop_juggernaut")))
                            {
                                ScriptEvents.Raise("jugg", GetMissileOwner(grenade), grenade.Origin);

                                GetMissileOwner(grenade).SetPlayerData("killstreaksState", "hasStreak", 3, false);
                                GetMissileOwner(grenade).SetPlayerData("killstreaksState", "icons", 3, GetKillstreakIndex("airdrop_juggernaut"));

                                GetMissileOwner(grenade).TakeWeapon(GetKillstreakWeapon("airdrop_juggernaut"));

                                grenade.Detonate();

                                return;
                            }
                        });
                    }

                    if (weaponName == GetKillstreakWeapon("deployable_vest"))
                    {
                        OnStuck(grenade, () =>
                        {
                            if (GetMissileOwner(grenade).HasWeapon(GetKillstreakWeapon("deployable_vest")))
                            {
                                ScriptEvents.Raise("Deploy_Stuck", GetMissileOwner(grenade), grenade);

                                Entity box = Spawn("script_model", grenade.Origin);
                                box.ClearFields("owner", "streakName");
                                box.SetModel("com_deploy_ballistic_vest_friend_world");
                                box.SetField("owner", GetMissileOwner(grenade));
                                box.SetField("streakName", "deployable_vest");

                                ScriptEvents.Raise("run_init_crate", box);

                                GetMissileOwner(grenade).SetPlayerData("killstreaksState", "hasStreak", 2, false);
                                GetMissileOwner(grenade).SetPlayerData("killstreaksState", "icons", 2, GetKillstreakIndex("deployable_vest"));

                                GetMissileOwner(grenade).TakeWeapon(GetKillstreakWeapon("deployable_vest"));
                            }
                        });
                    }
                }
                catch (Exception ex)
                {
                    SendConsole("[FUCKED EXCEPTION] [Grenade] Info: " + ex.ToString());
                }
            });
        }

        /// <summary>
        /// Runs the action once when the grenade sticks; the subscription is dropped afterwards
        /// (or when the grenade dies) so it doesn't fire for a later entity reusing the entref.
        /// </summary>
        private static void OnStuck(Entity grenade, Action action)
        {
            IDisposable stuck = null;
            IDisposable death = null;

            stuck = grenade.OnNotify("missile_stuck", p =>
            {
                stuck.Dispose();
                death.Dispose();
                action();
            });

            death = grenade.OnNotify("death", p =>
            {
                stuck.Dispose();
                death.Dispose();
            });
        }
    }
}
