/*using System;
using System.Collections.Generic;
using InfinityScript;

namespace INF
{
    public class Model_Axis : BaseScript
    {
        public Model_Axis()
        {
            var gameType = Call<string>("getDvar", "g_gametype").ToLower();
            {
                if (gameType == "infect")
                {
                    PlayerConnected += new Action<Entity>(player =>
                    {
                        player.SpawnedPlayer += new Action(() =>
                        {
                            if (player.GetField<string>("sessionteam") == "axis")
                            {
                                if (Call<string>("getdvar", "mapname").Equals("mp_radar"))
                                {
                                    player.Call("detachall");
                                    player.Call("SetViewModel", "viewhands_iw5_ghillie_arctic");
                                    player.Call("SetModel", "mp_body_ally_ghillie_desert_sniper");
                                    player.Call("attach", "head_ally_delta_sniper", "j_eyeball", true);
                                    //player.Call("HidePart", "j_head");
                                    //player.SetClientDvar("g_TeamIcon_Allies", "iw5_cardicon_russian_black");
                                    //player.SetClientDvar("g_TeamIcon_Axis", "iw5_cardicon_keegan");
                                }
                            }
                        });
                    });
                    PlayerConnected += new Action<Entity>(player =>
                    {
                        player.SpawnedPlayer += new Action(() =>
                        {
                            if (player.GetField<string>("sessionteam") == "axis")
                            {
                                if (Call<string>("getdvar", "mapname").Equals("mp_seatown") || (Call<string>("getdvar", "mapname").Equals("mp_dome") || (Call<string>("getdvar", "mapname").Equals("mp_moab") || (Call<string>("getdvar", "mapname").Equals("mp_shipbreaker") || (Call<string>("getdvar", "mapname").Equals("mp_restrepo_ss") || (Call<string>("getdvar", "mapname").Equals("mp_burn_ss")))))))
                                {
                                    player.Call("detachall");
                                    player.Call("SetViewModel", "viewhands_iw5_ghillie_desert");
                                    player.Call("SetModel", "mp_body_ally_ghillie_desert_sniper");
                                    player.Call("attach", "head_ally_delta_sniper", "j_eyeball", true);
                                    //player.Call("HidePart", "j_head");
                                    //player.SetClientDvar("g_TeamIcon_Allies", "iw5_cardicon_russian_black");
                                    //player.SetClientDvar("g_TeamIcon_Axis", "iw5_cardicon_keegan");
                                }
                            }
                        });
                    });
                    PlayerConnected += new Action<Entity>(player =>
                    {
                        player.SpawnedPlayer += new Action(() =>
                        {
                            if (player.GetField<string>("sessionteam") == "axis")
                            {
                                if (Call<string>("getdvar", "mapname").Equals("mp_alpha") || (Call<string>("getdvar", "mapname").Equals("mp_bootleg") || (Call<string>("getdvar", "mapname").Equals("mp_exchange") || (Call<string>("getdvar", "mapname").Equals("mp_hardhat") || (Call<string>("getdvar", "mapname").Equals("mp_mogadishu") || (Call<string>("getdvar", "mapname").Equals("mp_paris") || (Call<string>("getdvar", "mapname").Equals("mp_plaza2") || (Call<string>("getdvar", "mapname").Equals("mp_underground") || (Call<string>("getdvar", "mapname").Equals("mp_cement") || (Call<string>("getdvar", "mapname").Equals("mp_italy") || (Call<string>("getdvar", "mapname").Equals("mp_meteora") || (Call<string>("getdvar", "mapname").Equals("mp_morningwood") || (Call<string>("getdvar", "mapname").Equals("mp_overwatch") || (Call<string>("getdvar", "mapname").Equals("mp_qadeem") || (Call<string>("getdvar", "mapname").Equals("mp_roughneck") || (Call<string>("getdvar", "mapname").Equals("mp_boardwalk") || (Call<string>("getdvar", "mapname").Equals("mp_nola") || (Call<string>("getdvar", "mapname").Equals("mp_aground_ss") || (Call<string>("getdvar", "mapname").Equals("mp_courtyard_ss") || (Call<string>("getdvar", "mapname").Equals("mp_hillside_ss") || (Call<string>("getdvar", "mapname").Equals("mp_crosswalk_ss"))))))))))))))))))))))
                                {
                                    player.Call("detachall");
                                    player.Call("SetViewModel", "viewhands_iw5_ghillie_urban");
                                    player.Call("SetModel", "mp_body_ally_ghillie_urban_sniper");
                                    player.Call("attach", "head_ally_delta_sniper", "j_eyeball", true);
                                    //player.Call("HidePart", "j_head");
                                    //player.SetClientDvar("g_TeamIcon_Allies", "iw5_cardicon_russian_black");
                                    //player.SetClientDvar("g_TeamIcon_Axis", "iw5_cardicon_keegan");
                                }
                            }
                        });
                    });
                    PlayerConnected += new Action<Entity>(player =>
                    {
                        player.SpawnedPlayer += new Action(() =>
                        {
                            if (player.GetField<string>("sessionteam") == "axis")
                            {
                                if (Call<string>("getdvar", "mapname").Equals("mp_terminal_cls") || (Call<string>("getdvar", "mapname").Equals("mp_interchange")))
                                {
                                    player.Call("detachall");
                                    player.Call("SetViewModel", "viewhands_iw5_ghillie_urban");
                                    player.Call("SetModel", "mp_body_ally_ghillie_urban_sniper");
                                    player.Call("attach", "head_ally_delta_sniper", "j_eyeball", true);
                                    //player.Call("HidePart", "j_head");
                                }
                            }
                        });
                    });
                    PlayerConnected += new Action<Entity>(player =>
                    {
                        player.SpawnedPlayer += new Action(() =>
                        {
                            if (player.GetField<string>("sessionteam") == "axis")
                            {
                                if (Call<string>("getdvar", "mapname").Equals("mp_bravo") || (Call<string>("getdvar", "mapname").Equals("mp_carbon") || (Call<string>("getdvar", "mapname").Equals("mp_lambeth") || (Call<string>("getdvar", "mapname").Equals("mp_village") || (Call<string>("getdvar", "mapname").Equals("mp_park") || (Call<string>("getdvar", "mapname").Equals("mp_six_ss")))))))
                                {
                                    player.Call("detachall");
                                    player.Call("SetViewModel", "viewhands_iw5_ghillie_woodland");
                                    player.Call("SetModel", "mp_body_ally_ghillie_woodland_sniper");
                                    player.Call("attach", "head_ally_delta_sniper", "j_eyeball", true);
                                    //player.Call("HidePart", "j_head");
                                    //player.SetClientDvar("g_TeamIcon_Allies", "iw5_cardicon_militia");
                                    //player.SetClientDvar("g_TeamIcon_Axis", "iw5_cardicon_keegan");
                                }
                            }
                        });
                    });
                }
            }
        }
    }
}*/