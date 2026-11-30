/*using System;
using System.Collections.Generic;
using System.IO;
using Utility;
using InfinityScript;
using static InfectedServer.LevelClass.INFO;
using static InfectedServer.SoundClass;

namespace AntiCamp
{
    public class AntiCamp : BaseScript
    {
        int Interval = 5;
        int Distance = 50;
        int Hit = 20;
        int NeedKills = 25;
        string SayServerTo = null;
        private Dictionary<string, int> KillClients = new Dictionary<string, int>();
        private Dictionary<string, bool> ActiveForPlayer = new Dictionary<string, bool>();

        string ImmunePlayers;
        List<string> Immunes = new List<string>();

        bool AntiCampON = true;


        bool Test = false;

        public AntiCamp()
            : base()
        {
            CheckFile();

            Interval = int.Parse(UL.GET.GetServerCFG("AntiCamp", "Interval", "5")) * 1000;
            Distance = int.Parse(UL.GET.GetServerCFG("AntiCamp", "Distance", "600"));
            Hit = int.Parse(UL.GET.GetServerCFG("AntiCamp", "Hit", "15"));
            NeedKills = int.Parse(UL.GET.GetServerCFG("AntiCamp", "NeedKills", "26"));
            ImmunePlayers = UL.GET.GetServerCFG("AntiCamp", "ImmunePlayers", "");
            AntiCampON = bool.Parse(UL.GET.GetServerCFG("AntiCamp", "ON", "true"));
            SayServerTo = UL.GET.GetServerCFG("AntiCamp", "ServerSayTo", "^;You ^7called the ^2M^7.^2O^7.^2A^7.^2B^7! Leave your spot and ^1RUN^7!");

            Test = bool.Parse(UL.GET.GetServerCFG("AntiCamp", "Test", "true"));

            //if (Interval < 5)
            //    Interval = 5;

            if (!ImmunePlayers.Equals(""))
                Immunes = new List<string>(ImmunePlayers.ToLower().Split(','));

            UL.ServerPrint("AntiCamp by _first");

            PlayerConnected += new Action<Entity>(player =>
            {
                if (KillClients.ContainsKey(player.HWID.ToLower()))
                    KillClients[player.HWID.ToLower()] = 0;
                else
                    KillClients.Add(player.HWID.ToLower(), 0);

                if (ActiveForPlayer.ContainsKey(player.HWID.ToLower()))
                    ActiveForPlayer[player.HWID.ToLower()] = false;
                else
                    ActiveForPlayer.Add(player.HWID.ToLower(), false);


                player.SpawnedPlayer += new Action(() =>
                {
                    if (KillClients.ContainsKey(player.HWID.ToLower()))
                        KillClients[player.HWID.ToLower()] = 0;
                    else
                        KillClients.Add(player.HWID.ToLower(), 0);

                    if (ActiveForPlayer.ContainsKey(player.HWID.ToLower()))
                        ActiveForPlayer[player.HWID.ToLower()] = false;
                    else
                        ActiveForPlayer.Add(player.HWID.ToLower(), false);
                });
            });
        }

        public override void OnPlayerKilled(Entity player, Entity inflictor, Entity attacker, int damage, string mod, string weapon, Vector3 dir, string hitLoc)
        {
            try
            {
                if (player != attacker && mod != "MOD_FALLING" && mod != "MOD_SUICIDE")
                {
                    if (KillClients.ContainsKey(attacker.HWID.ToLower()))
                    {
                        KillClients[attacker.HWID.ToLower()]++;

                        if (KillClients[attacker.HWID.ToLower()] >= NeedKills && !IsImmune(attacker) && AntiCampON && !ActiveForPlayer[attacker.HWID.ToLower()])
                        {
                            AntiCampEnable(attacker);
                            ActiveForPlayer[attacker.HWID.ToLower()] = true;
                        }
                    }
                    else
                    {
                        KillClients.Add(attacker.HWID.ToLower(), 0);
                    }
                }
            }
            catch (Exception e)
            {
                UL.ServerPrint("ERROR AntiCamp[OnPlayerKilled.Message]: " + e.Message);
            }
        }

        public void AntiCampEnable(Entity attacker)
        {

            try
            {
                Vector3 OldOriginAttacker = attacker.GetOrigin();
                attacker.OnInterval(Interval, (ent) =>
                {
                    if (KillClients[attacker.HWID.ToLower()] >= NeedKills && KillClients.ContainsKey(attacker.HWID.ToLower()) && attacker.IsAlive)
                    {
                        if (UL.GET.GetDistance(OldOriginAttacker, attacker.GetOrigin()) <= Distance && AntiCampON)
                        {
                            SayServerTo = SayServerTo.Replace("{0}", attacker.Name);
                            attacker.Call("iprintlnbold", SayServerTo);
                            PlayLeaderDialog(attacker, "pushforward");
                            //attacker.Call("playlocalsound", "mp_killstreak_radar");
                            int oldHealth = attacker.Health;
                            attacker.Health -= Hit;

                            if (Test)
                            {
                                UL.iPrintLn("HEALTH: ^2" + attacker.Health + " ^7| OLDHEALTH: ^3" + oldHealth, attacker);
                            }

                            attacker.Notify("damage", (oldHealth - attacker.Health), attacker, new Vector3(0, 0, 0), new Vector3(0, 0, 0), "MOD_EXPLOSIVE", "", "", "", 0, "frag_grenade_mp");

                            if (attacker.Health < 5)
                                attacker.Call("suicide");
                        }
                        OldOriginAttacker = attacker.GetOrigin();
                        return true;
                    }
                    else
                        return false;
                });
            }
            catch (Exception e)
            {
                UL.ServerPrint("ERROR AntiCamp[AntiCampEnable]:" + e.Message);
            }
        }

        public override BaseScript.EventEat OnSay2(Entity player, string name, string Message)
        {
            string[] parsed = Message.Split(null as char[], StringSplitOptions.RemoveEmptyEntries);

            if (Message.ToLower().StartsWith("!camppertest") && Test)
            {
                if ((int)parsed.Length <= 1)
                {
                    KillClients[player.HWID.ToLower()] = NeedKills;
                    UL.TellClient("NOW U HAVE ^1" + KillClients[player.HWID.ToLower()] + " ^7KILLSTREAK!", player);
                    AntiCampEnable(player);
                }
                else
                {
                    KillClients[player.HWID.ToLower()] = int.Parse(parsed[1]);
                    UL.TellClient("NOW U HAVE ^1" + KillClients[player.HWID.ToLower()] + " ^7KILLSTREAK!", player);
                    AntiCampEnable(player);
                }
                return EventEat.EatGame;
            }

            if (Message.ToLower().StartsWith("!campper"))
            {
                if ((int)parsed.Length <= 1)
                {
                    UL.TellClient("^7Use: ^2!camp 0 ^7or ^2!camp 1", player);
                    return EventEat.EatGame;
                }
                else
                {
                    int num;
                    string str = parsed[1];
                    bool isNumber = int.TryParse(str, out num);

                    if (isNumber)
                    {
                        if (str == "1")
                        {
                            AntiCampON = true;
                            UL.SET.SetServerCFG("AntiCamp", "ON", "true");
                            UL.TellClient("AntiCamp ^2Enabled", player);
                        }
                        else
                        {
                            AntiCampON = false;
                            UL.SET.SetServerCFG("AntiCamp", "ON", "false");
                            UL.TellClient("AntiCamp ^1Disabled", player);
                        }
                        return EventEat.EatGame;
                    }
                    else
                    {
                        UL.TellClient("^1Invalid value. ^7Use: ^2!camp 1 ^7or ^2!camp 0", player);
                        return EventEat.EatGame;
                    }
                }
            }
            return EventEat.EatNone;
        }

        public void CheckFile()
        {
            if (!File.Exists("scripts\\sv_config.ini"))
            {
                Log.Info("SV_CONFIG.INI HAS CREATED (SCRIPTS\\\\SV_CONFIG.INI)");

                using (StreamWriter sw = new StreamWriter("scripts\\sv_config.ini", true))
                {
                    sw.WriteLine("[AntiCamp]");
                    sw.WriteLine("Interval=5");
                    sw.WriteLine("Distance=600");
                    sw.WriteLine("NeedKills=26");
                    sw.WriteLine("Hit=15");
                    sw.WriteLine("ServerSayTo=^;You ^7called the ^2M^7.^2O^7.^2A^7.^2B^7! Leave your spot and ^1RUN^7!");
                    sw.WriteLine("ImmunePlayers=HWID,GUID,XUID,IP");
                    sw.WriteLine("ON=true");
                    sw.WriteLine("Test=true");
                }
            }
        }

        private bool IsImmune(Entity player)
        {
            return Immunes.Contains(player.HWID.ToLower()) || Immunes.Contains(player.GUID.ToString().ToLower()) || Immunes.Contains(player.GetXUID().ToLower()) || Immunes.Contains(player.IP.Address.ToString());
        }
    }
}*/