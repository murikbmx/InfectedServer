using System;
using System.Collections.Generic;
using InfinityScript;
using static InfinityScript.GSCFunctions;

namespace InfectedServer
{
    public static class Static
    {
        public static void JuggOpforce(this Entity player)
        {
            player.DetachAll();
            player.SetModel("mp_fullbody_opforce_juggernaut");
            player.SetViewModel("viewhands_juggernaut_opforce");
        }

        public static void JuggAlly(this Entity player)
        {
            player.DetachAll();
            player.SetModel("mp_fullbody_ally_juggernaut");
            player.SetViewModel("viewhands_juggernaut_ally");
        }

        private static readonly string[] AxisPerkList =
        {
            "specialty_longersprint", "specialty_fastmantle", "specialty_quickdraw", "specialty_fastoffhand",
            "specialty_stalker", "specialty_rollover", "specialty_assists", "specialty_bulletaccuracy",
            "specialty_fastsprintrecovery", "specialty_autospot", "specialty_holdbreath", "specialty_lightweight",
            "specialty_fastermelee", "specialty_quieter",
        };

        private static readonly string[] AlliesPerkList =
        {
            "specialty_fastreload", "specialty_quickswap", "specialty_longersprint", "specialty_fastmantle",
            "specialty_stalker", "specialty_bulletaccuracy", "specialty_fastsprintrecovery", "specialty_bulletpenetration",
            "specialty_quickdraw", "specialty_fastoffhand", "specialty_lightweight",
        };

        public static void AxisPerks(this Entity player)
        {
            foreach (string perk in AxisPerkList)
                player.SetPerk(perk, true, false);

            player.SetClientDvar("lowAmmoWarningNoAmmoColor1", "0 0 0 0");
            player.SetClientDvar("lowAmmoWarningNoAmmoColor2", "0 0 0 0");
            player.SetClientDvar("lowAmmoWarningNoReloadColor1", "0 0 0 0");
            player.SetClientDvar("lowAmmoWarningNoReloadColor2", "0 0 0 0");
            player.SetClientDvar("lowAmmoWarningColor1", "1 0 0");
            player.SetClientDvar("lowAmmoWarningColor2", "1 0 0");
        }

        public static void AlliesPerks(this Entity player)
        {
            foreach (string perk in AlliesPerkList)
                player.SetPerk(perk, true, false);
        }

        /// <summary>One character model: view hands, body (random of Bodies) and head (random of Heads).</summary>
        private sealed class CharModel
        {
            public string ViewModel;
            public string[] Bodies;
            public string[] Heads;

            public CharModel(string viewModel, string body, params string[] heads)
                : this(viewModel, new[] { body }, heads)
            {
            }

            public CharModel(string viewModel, string[] bodies, params string[] heads)
            {
                ViewModel = viewModel;
                Bodies = bodies;
                Heads = heads;
            }

            public void Apply(Entity player)
            {
                player.DetachAll();
                player.SetViewModel(ViewModel);
                player.SetModel(Pick(Bodies));
                player.Attach(Pick(Heads), "j_eyeball", true);
            }

            // Same engine RNG as before (RandomIntRange(0, n) = 0..n-1).
            private static string Pick(string[] options) =>
                options.Length == 1 ? options[0] : options[RandomIntRange(0, options.Length)];
        }

        private static string[] Prefixed(string prefix, params string[] names)
        {
            string[] result = new string[names.Length];
            for (int i = 0; i < names.Length; i++)
                result[i] = prefix + names[i];
            return result;
        }

        private static CharModel[] Faction(string viewModel, string[] heads, params string[] bodies)
        {
            CharModel[] models = new CharModel[bodies.Length];
            for (int i = 0; i < bodies.Length; i++)
                models[i] = new CharModel(viewModel, bodies[i], heads);
            return models;
        }

        // Survivor skins taken from the map's axis faction (GetMapCustom("axischar")):
        // assault, shotgun, smg, lmg, sniper (were AxischarA..E).
        private static readonly Dictionary<string, CharModel[]> AxisFactionModels = new Dictionary<string, CharModel[]>()
        {
            ["opforce_air"] = Faction("viewhands_russian_b",
                Prefixed("head_", "russian_military_aa", "russian_military_bb", "russian_military_d", "russian_military_f", "opforce_russian_air_sniper"),
                "mp_body_russian_military_assault_a_airborne", "mp_body_russian_military_shotgun_a_airborne",
                "mp_body_russian_military_smg_a_airborne", "mp_body_russian_military_lmg_a_airborne", "mp_body_opforce_russian_air_sniper"),

            ["opforce_snow"] = Faction("viewhands_russian_d",
                Prefixed("head_", "russian_military_aa_arctic", "russian_military_dd_arctic", "russian_military_b_arctic", "russian_military_d_arctic", "opforce_russian_arctic_sniper"),
                "mp_body_russian_military_assault_a_arctic", "mp_body_russian_military_shotgun_a_arctic",
                "mp_body_russian_military_smg_a_arctic", "mp_body_russian_military_lmg_a_arctic", "mp_body_opforce_russian_arctic_sniper"),

            ["opforce_urban"] = Faction("viewhands_russian_a",
                Prefixed("head_", "russian_military_aa", "russian_military_b", "russian_military_dd", "russian_military_f", "opforce_russian_urban_sniper"),
                "mp_body_russian_military_assault_a", "mp_body_russian_military_shotgun_a",
                "mp_body_russian_military_smg_a", "mp_body_russian_military_lmg_a", "mp_body_opforce_russian_urban_sniper"),

            ["opforce_woodland"] = Faction("viewhands_russian_c",
                Prefixed("head_", "russian_military_a", "russian_military_b", "russian_military_cc", "russian_military_e"),
                "mp_body_russian_military_assault_a_woodland", "mp_body_russian_military_shotgun_a_woodland",
                "mp_body_russian_military_smg_a_woodland", "mp_body_russian_military_lmg_a_woodland", "mp_body_opforce_russian_woodland_sniper"),

            ["opforce_africa"] = AfricaMilitia(),

            ["opforce_henchmen"] = Faction("viewhands_henchmen",
                Prefixed("head_", "henchmen_a", "henchmen_aa", "henchmen_aaa", "henchmen_b", "henchmen_bb", "henchmen_bbb", "henchmen_c", "henchmen_cc"),
                "mp_body_henchmen_assault_a", "mp_body_henchmen_shotgun_a",
                "mp_body_henchmen_smg_a", "mp_body_henchmen_lmg_a", "mp_body_opforce_henchmen_sniper"),
        };

        private static CharModel[] AfricaMilitia()
        {
            string[] heads = Prefixed("head_", "africa_militia_a_mp", "africa_militia_b_mp", "africa_militia_c_mp", "africa_militia_d", "ghillie_africa_militia_sniper");
            CharModel[] models = Faction("viewhands_african_militia", heads,
                "mp_body_africa_militia_assault_a", "mp_body_africa_militia_shotgun_b",
                "mp_body_africa_militia_smg_b", "mp_body_africa_militia_lmg_b", "mp_body_opforce_africa_militia_sniper");
            // The militia sniper uses the base view hands.
            models[4] = new CharModel("viewmodel_base_viewhands", models[4].Bodies, heads);
            return models;
        }

        // Survivor skins from the map's allies faction (GetMapCustom("allieschar")):
        // assault, shotgun, smg, lmg, sniper (were AlliescharF..J).
        private static readonly Dictionary<string, CharModel[]> AlliesFactionModels = new Dictionary<string, CharModel[]>()
        {
            ["delta_multicam"] = AlliesFaction("viewhands_delta",
                Prefixed("head_", "delta_elite_a", "delta_elite_b", "delta_elite_c", "delta_elite_d"),
                Prefixed("mp_body_", "delta_elite_assault_ab", "delta_elite_assault_ba"),
                "mp_body_delta_elite_shotgun_a", "mp_body_delta_elite_smg_b", "mp_body_delta_elite_lmg_b",
                "mp_body_ally_delta_sniper", "head_ally_delta_sniper"),

            ["gign_paris"] = AlliesFaction("viewhands_sas",
                Prefixed("head_", "gign_a", "gign_b", "gign_c", "gign_d", "gign_saber_gasmask"),
                new[] { "mp_body_gign_paris_assault" },
                "mp_body_gign_paris_shotgun", "mp_body_gign_paris_smg", "mp_body_gign_paris_lmg",
                "mp_body_ally_sas_sniper", "head_ally_sas_sniper"),

            ["pmc_africa"] = AlliesFaction("viewhands_pmc",
                Prefixed("head_", "pmc_africa_a", "pmc_africa_b", "pmc_africa_c", "pmc_africa_cc", "pmc_africa_d", "pmc_africa_dd", "pmc_africa_e", "pmc_africa_f", "pmc_africa_ff"),
                new[] { "mp_body_pmc_africa_assault_a" },
                "mp_body_pmc_africa_shotgun_a", "mp_body_pmc_africa_smg_a", "mp_body_pmc_africa_lmg_a",
                "mp_body_ally_pmc_sniper", "head_ally_delta_sniper"),

            ["sas_urban"] = AlliesFaction("viewhands_sas",
                Prefixed("head_", "sas_a", "sas_b", "sas_c"),
                new[] { "mp_body_sas_urban_assault" },
                "mp_body_sas_urban_shotgun", "mp_body_sas_urban_smg", "mp_body_sas_urban_lmg",
                "mp_body_ally_sas_sniper", "head_ally_sas_sniper"),
        };

        private static CharModel[] AlliesFaction(string viewModel, string[] heads, string[] assaultBodies,
            string shotgun, string smg, string lmg, string sniperBody, string sniperHead)
        {
            return new[]
            {
                new CharModel(viewModel, assaultBodies, heads),
                new CharModel(viewModel, shotgun, heads),
                new CharModel(viewModel, smg, heads),
                new CharModel(viewModel, lmg, heads),
                new CharModel(viewModel, sniperBody, sniperHead),
            };
        }

        private static void ApplyFactionModel(Entity player, Dictionary<string, CharModel[]> factions, string factionKey, int slot, string onlyFaction)
        {
            string faction = GetMapCustom(factionKey);

            if (onlyFaction != null && faction != onlyFaction)
                return;

            // Unknown faction: the model is left as it is (as the old switch statements did).
            if (factions.TryGetValue(faction, out CharModel[] models))
                models[slot].Apply(player);
        }

        /// <summary>
        /// Random survivor skin: one of 5 axis-faction skins, 5 allies-faction skins or a juggernaut.
        /// On mp_carbon only PMC / Africa militia skins and the juggernauts are used: the allies
        /// sniper (Delta head) is not loaded there.
        /// Returns true when a juggernaut skin was chosen.
        /// </summary>
        public static bool ApplyRandomSurvivorModel(this Entity player, bool carbon)
        {
            // 0..4 axis faction, 5..9 allies faction, 10 juggernaut (opforce), 11 juggernaut (ally).
            int choice = carbon
                ? new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 11 }[Random.Next(11)]
                : Random.Next(12);

            if (choice < 5)
            {
                ApplyFactionModel(player, AxisFactionModels, "axischar", choice, carbon ? "opforce_africa" : null);
                return false;
            }

            if (choice < 10)
            {
                ApplyFactionModel(player, AlliesFactionModels, "allieschar", choice - 5, carbon ? "pmc_africa" : null);
                return false;
            }

            if (choice == 10)
                player.JuggOpforce();
            else
                player.JuggAlly();

            return true;
        }

        private static readonly Random Random = new Random();

        public static void Weapon(this Entity player)
        {
            string weaponP = GenerateRandomWeapon(RifleType.ShotGun); //Pistol
            player.GiveWeapon(weaponP);
            BaseScript.AfterDelay(100, () =>
            {
                if (player.IsPlayer)
                    player.SwitchToWeapon(weaponP);
            });
            string weaponS = GenerateRandomWeapon(RifleType.Pistol); //Pistol
            player.GiveWeapon(weaponS);
        }
        private static Random random = new Random();

        private static readonly Dictionary<RifleType, List<string>> Weapons = new Dictionary<RifleType, List<string>>()
        {
            [RifleType.AssaultRifle] = new List<string>()
            {
                "iw5_acr",
                "iw5_type95",
                "iw5_m4",
                "iw5_ak47",
                "iw5_m16",
                "iw5_mk14",
                "iw5_g36c",
                "iw5_scar",
                "iw5_fad",
                "iw5_cm901"
            },
            [RifleType.SMG] = new List<string>()
            {
                "iw5_mp5",
                "iw5_p90",
                "iw5_m9",
                "iw5_pp90m1",
                "iw5_ump45",
                "iw5_mp7"
            },
            [RifleType.ShotGun] = new List<string>()
            {
                "iw5_spas12",
                //"iw5_aa12",
                "iw5_striker",
                "iw5_1887",
                "iw5_usas12",
                "iw5_ksg"
            },
            [RifleType.LMG] = new List<string>()
            {
                "iw5_m60",
                "iw5_mk46",
                "iw5_pecheneg",
                "iw5_sa80",
                "iw5_mg36"
            },
            [RifleType.SniperRifle] = new List<string>()
            {
                "iw5_barrett",
                "iw5_msr",
                "iw5_rsass",
                "iw5_dragunov",
                "iw5_as50",
                "iw5_l96a1"
            },
            [RifleType.Pistol] = new List<string>()
            {
                "iw5_usp45",
                "iw5_mp412",
                "iw5_44magnum",
                "iw5_deserteagle",
                "iw5_p99",
                "iw5_fnfiveseven"
            },
            [RifleType.MachinePistol] = new List<string>()
            {
                "iw5_fmg9",
                "iw5_g18",
                "iw5_mp9",
                "iw5_skorpion"
            },
        };
        private static readonly Dictionary<string, List<string>> Attachments = new Dictionary<string, List<string>>()
        {
            ["iw5_acr"] = new List<string>()
            {
                "reflex",
                "silencer",
                //"m320",
                "acog",
                //"heartbeat",
                "eotech",
                //"shotgun",
                "hybrid",
                "xmags",
                "thermal"
            },
            ["iw5_type95"] = new List<string>()
            {
                "reflex",
                "silencer",
                //"m320",
                "acog",
                "rof",
                //"heartbeat",
                "eotech",
                //"shotgun",
                "hybrid",
                "xmags",
                "thermal"
            },
            ["iw5_m4"] = new List<string>()
            {
                "reflex",
                "silencer",
                //"gl",
                "acog",
                //"heartbeat",
                "eotech",
                //"shotgun",
                "hybrid",
                "xmags",
                "thermal"
            },
            ["iw5_ak47"] = new List<string>()
            {
                "reflex",
                "silencer",
                //"gp25",
                "acog",
                //"heartbeat",
                "eotech",
                //"shotgun",
                "hybrid",
                "xmags",
                "thermal"
            },
            ["iw5_m16"] = new List<string>()
            {
                "reflex",
                "silencer",
                //"gl",
                "acog",
                "rof",
                //"heartbeat",
                "eotech",
                //"shotgun",
                "hybrid",
                "xmags",
                "thermal"
            },
            ["iw5_mk14"] = new List<string>()
            {
                "reflex",
                "silencer",
                //"gl",
                "acog",
                "rof",
                //"heartbeat",
                "eotech",
                //"shotgun",
                "hybrid",
                "xmags",
                "thermal",
                "rof"
            },
            ["iw5_g36c"] = new List<string>()
            {
                "reflex",
                "silencer",
                //"m320",
                "acog",
                //"heartbeat",
                "eotech",
                //"shotgun",
                "hybrid",
                "xmags",
                "thermal"
            },
            ["iw5_scar"] = new List<string>()
            {
                "reflex",
                "silencer",
                //"m320",
                "acog",
                //"heartbeat",
                "eotech",
                //"shotgun",
                "hybrid",
                "xmags",
                "thermal"
            },
            ["iw5_fad"] = new List<string>()
            {
                "reflex",
                "silencer",
                //"m320",
                "acog",
                //"heartbeat",
                "eotech",
                //"shotgun",
                "hybrid",
                "xmags",
                "thermal"
            },
            ["iw5_cm901"] = new List<string>()
            {
                "reflex",
                "silencer",
                //"m320",
                "acog",
                //"heartbeat",
                "eotech",
                //"shotgun",
                "hybrid",
                "xmags",
                "thermal"
            },
            ["iw5_mp5"] = new List<string>()
            {
                "reflexsmg",
                "silencer",
                "rof",
                "acogsmg",
                "eotechsmg",
                "hamrhybrid",
                "xmags",
                "thermalsmg"
            },
            ["iw5_p90"] = new List<string>()
            {
                "reflexsmg",
                "silencer",
                "rof",
                "acogsmg",
                "eotechsmg",
                "hamrhybrid",
                "xmags",
                "thermalsmg"
            },
            ["iw5_m9"] = new List<string>()
            {
                "reflexsmg",
                "silencer",
                "rof",
                "acogsmg",
                "eotechsmg",
                "hamrhybrid",
                "xmags",
                "thermalsmg"
            },
            ["iw5_pp90m1"] = new List<string>()
            {
                "reflexsmg",
                "silencer",
                "rof",
                "acogsmg",
                "eotechsmg",
                "hamrhybrid",
                "xmags",
                "thermalsmg"
            },
            ["iw5_ump45"] = new List<string>()
            {
                "reflexsmg",
                "silencer",
                "rof",
                "acogsmg",
                "eotechsmg",
                "hamrhybrid",
                "xmags",
                "thermalsmg"
            },
            ["iw5_mp7"] = new List<string>()
            {
                "reflexsmg",
                "silencer",
                "rof",
                "acogsmg",
                "eotechsmg",
                "hamrhybrid",
                "xmags",
                "thermalsmg"
            },
            ["iw5_spas12"] = new List<string>()
            {
                "grip"
                //"reflex",
                //"eotech",
                //"xmags"
                //"silencer03"
            },
            /*["iw5_aa12"] = new List<string>()
            {
                "grip",
                "reflex",
                "eotech",
                "xmags",
                "silencer03"
            },*/
            ["iw5_striker"] = new List<string>()
            {
                "grip"
                //"reflex",
                //"eotech",
                //"xmags"
                //"silencer03"
            },
            ["iw5_1887"] = new List<string>(),
            ["iw5_usas12"] = new List<string>()
            {
                "grip"
                //"reflex",
                //"eotech",
                //"xmags"
                //"silencer03"
            },
            ["iw5_ksg"] = new List<string>()
            {
                "grip"
                //"reflex",
                //"eotech",
                //"xmags"
                //"silencer03"
            },
            ["iw5_m60"] = new List<string>()
            {
                "reflexlmg",
                "silencer",
                "grip",
                "acog",
                "rof",
                "eotechlmg",
                "xmags",
                "thermal"
            },
            ["iw5_mk46"] = new List<string>()
            {
                "reflexlmg",
                "silencer",
                "grip",
                "acog",
                "rof",
                //"heartbeat",
                "eotechlmg",
                "xmags",
                "thermal"
            },
            ["iw5_pecheneg"] = new List<string>()
            {
                "reflexlmg",
                "silencer",
                "grip",
                "acog",
                "rof",
                "eotechlmg",
                "xmags",
                "thermal"
            },
            ["iw5_sa80"] = new List<string>()
            {
                "reflexlmg",
                "silencer",
                "grip",
                "acog",
                "rof",
                //"heartbeat",
                "eotechlmg",
                "xmags",
                "thermal"
            },
            ["iw5_mg36"] = new List<string>()
            {
                "reflexlmg",
                "silencer",
                "grip",
                "acog",
                "rof",
                //"heartbeat",
                "eotechlmg",
                "xmags",
                "thermal"
            },
            ["iw5_barrett"] = new List<string>()
            {
                "acog",
                //"heartbeat",
                "xmags",
                "thermal",
                "barrettscopevz",
                "silencer03"
            },
            ["iw5_msr"] = new List<string>()
            {
                "acog",
                //"heartbeat",
                "xmags",
                "thermal",
                "msrscopevz",
                "silencer03"
            },
            ["iw5_rsass"] = new List<string>()
            {
                "acog",
                //"heartbeat",
                "xmags",
                "thermal",
                "rsassscopevz",
                "silencer03"
            },
            ["iw5_dragunov"] = new List<string>()
            {
                "acog",
                //"heartbeat",
                "xmags",
                "thermal",
                "dragunovscopevz",
                "silencer03"
            },
            ["iw5_as50"] = new List<string>()
            {
                "acog",
                //"heartbeat",
                "xmags",
                "thermal",
                "as50scopevz",
                "silencer03"
            },
            ["iw5_l96a1"] = new List<string>()
            {
                "acog",
                //"heartbeat",
                "xmags",
                "thermal",
                "l96a1scopevz",
                "silencer03"
            },
            ["iw5_usp45"] = new List<string>()
            {
                "silencer02",
                //"akimbo",
                "tactical",
                "xmags"
            },
            ["iw5_mp412"] = new List<string>()
            {
                //"akimbo",
                "tactical"
            },
            ["iw5_44magnum"] = new List<string>()
            {
                //"akimbo",
                "tactical"
            },
            ["iw5_deserteagle"] = new List<string>()
            {
                //"akimbo",
                "tactical"
            },
            ["iw5_p99"] = new List<string>()
            {
                "silencer02",
                //"akimbo",
                "tactical",
                "xmags"
            },
            ["iw5_fnfiveseven"] = new List<string>()
            {
                "silencer02",
                //"akimbo",
                "tactical",
                "xmags"

            },
            ["iw5_fmg9"] = new List<string>()
            {
                "silencer02",
                "akimbo",
                "reflexsmg",
                "xmags"
            },
            ["iw5_g18"] = new List<string>()
            {
                "silencer02",
                "akimbo",
                "reflexsmg",
                "xmags"
            },
            ["iw5_mp9"] = new List<string>()
            {
                "silencer02",
                "akimbo",
                "reflexsmg",
                "xmags"
            },
            ["iw5_skorpion"] = new List<string>()
            {
                "silencer02",
                "akimbo",
                "reflexsmg",
                "xmags"
            }
        };
        private static readonly Dictionary<string, string> DefaultSniperScopes = new Dictionary<string, string>()
        {
            ["iw5_barrett"] = "barrettscope",
            ["iw5_as50"] = "as50scope",
            ["iw5_l96a1"] = "l96a1scope",
            ["iw5_msr"] = "msrscope",
            ["iw5_dragunov"] = "dragunovscope",
            ["iw5_rsass"] = "rsassscope"
        };
        private static readonly Dictionary<string, List<string>> AttachmentExclusions = new Dictionary<string, List<string>>()
        {
            ["reflex"] = new List<string>()
            {
                "reflex",
                "acog",
                "thermal",
                "eotech",
                "vzscope",
                "hamrhybrid",
                "hybrid"
            },
            ["reflexsmg"] = new List<string>()
            {
                "reflexsmg",
                "acogsmg",
                "thermalsmg",
                "eotechsmg",
                "vzscope",
                "hamrhybrid",
                "hybrid",
                "akimbo"
            },
            ["reflexlmg"] = new List<string>()
            {
                "reflexlmg",
                "acog",
                "thermal",
                "eotechlmg",
                "vzscope",
                "hamrhybrid",
                "hybrid"
            },
            ["silencer"] = new List<string>()
            {
                "silencer",
                "silencer02",
                "silencer03",
                "akimbo"
            },
            ["silencer02"] = new List<string>()
            {
                "silencer",
                "silencer02",
                "silencer03",
                "akimbo"
            },
            ["silencer03"] = new List<string>()
            {
                "silencer",
                "silencer02",
                "silencer03",
                "akimbo"
            },
            ["acog"] = new List<string>()
            {
                "acog",
                "reflex",
                "thermal",
                "eotech",
                "vzscope",
                "hamrhybrid",
                "hybrid",
                "akimbo"
            },
            ["acogsmg"] = new List<string>()
            {
                "acogsmg",
                "reflexsmg",
                "thermalsmg",
                "eotechsmg",
                "vzscope",
                "hamrhybrid",
                "hybrid",
                "akimbo"
            },
            ["grip"] = new List<string>()
            {
                "grip"
            },
            ["akimbo"] = new List<string>()
            {
                "akimbo",
                "acog",
                "acogsmg",
                "reflex",
                "reflexsmg",
                "thermal",
                "thermalsmg",
                "eotech",
                "vzscope",
                "hamrhybrid",
                "hybrid",
                "tactical",
                "silencer",
                "silencer02",
                "silencer03"
            },
            ["thermal"] = new List<string>()
            {
                "akimbo",
                "acog",
                "reflex",
                "thermal",
                "eotech",
                "vzscope",
                "hamrhybrid",
                "hybrid"
            },
            ["thermalsmg"] = new List<string>()
            {
                "akimbo",
                "acogsmg",
                "reflexsmg",
                "thermalsmg",
                "eotechsmg",
                "vzscope",
                "hamrhybrid",
                "hybrid"
            },
            /*[//"shotgun"] = new List<string>()
            {
                "akimbo",
                //"gl",
                //"gp25",
                //"m320",
                //"shotgun"
            },*/
            /*["heartbeat"] = new List<string>()
            {
                "heartbeat"
            },*/
            ["xmags"] = new List<string>()
            {
                "xmags"
            },
            ["rof"] = new List<string>()
            {
                "rof"
            },
            ["eotech"] = new List<string>()
            {
                "acog",
                "reflex",
                "thermal",
                "eotech",
                "vzscope",
                "hamrhybrid",
                "hybrid"
            },
            ["eotechsmg"] = new List<string>()
            {
                "acogsmg",
                "reflexsmg",
                "thermalsmg",
                "eotechsmg",
                "vzscope",
                "hamrhybrid",
                "hybrid"
            },
            ["eotechlmg"] = new List<string>()
            {
                "acog",
                "reflexlmg",
                "thermal",
                "eotechlmg",
                "vzscope",
                "hamrhybrid",
                "hybrid"
            },
            ["tactical"] = new List<string>()
            {
                "tactical",
                "akimbo"
            },
            ["barrettscopevz"] = new List<string>()
            {
                "acog",
                "reflex",
                "thermal",
                "eotech",
                "barrettscopevz",
                "hamrhybrid",
                "hybrid"
            },
            ["as50scopevz"] = new List<string>()
            {
                "acog",
                "reflex",
                "thermal",
                "eotech",
                "as50scopevz",
                "hamrhybrid",
                "hybrid"
            },
            ["l96a1scopevz"] = new List<string>()
            {
                "acog",
                "reflex",
                "thermal",
                "eotech",
                "l96a1scopevz",
                "hamrhybrid",
                "hybrid"
            },
            ["msrscopevz"] = new List<string>()
            {
                "acog",
                "reflex",
                "thermal",
                "eotech",
                "msrscopevz",
                "hamrhybrid",
                "hybrid"
            },
            ["dragunovscopevz"] = new List<string>()
            {
                "acog",
                "reflex",
                "thermal",
                "eotech",
                "dragunovscopevz",
                "hamrhybrid",
                "hybrid"
            },
            ["rsassscopevz"] = new List<string>()
            {
                "acog",
                "reflex",
                "thermal",
                "eotech",
                "rsassscopevz",
                "hamrhybrid",
                "hybrid"
            },
            ["hamrhybrid"] = new List<string>()
            {
                "acog",
                "reflex",
                "thermal",
                "thermalsmg",
                "eotech",
                "vzscope",
                "hamrhybrid",
                "hybrid",
                "reflexsmg",
                "eotechsmg"
            },
            ["hybrid"] = new List<string>()
            {
                "acog",
                "reflex",
                "thermal",
                "eotech",
                "vzscope",
                "hamrhybrid",
                "hybrid"
            },
            /*["gl"] = new List<string>()
            {
                //"gl",
                //"gp25",
                //"m320",
                //"shotgun"
            },
            ["gp25"] = new List<string>()
            {
                //"gl",
                //"gp25",
                //"m320",
                //"shotgun"
            },
            ["m320"] = new List<string>()
            {
                //"gl",
                //"gp25",
                //"m320",
                //"shotgun"
            }*/
        };
        private static readonly List<string> ReticuleSights = new List<string>()
        {
            "reflex",
            "acog",
            "eotech",
            "reflexlmg",
            "reflexsmg",
            "eotechsmg",
            "eotechlmg",
            "acogsmg",
            "thermalsmg"
        };
        private static readonly List<string> SniperSights = new List<string>()
        {
            "barrettscopevz",
            "as50scopevz",
            "l96a1scopevz",
            "msrscopevz",
            "dragunovscopevz",
            "rsassscopevz",
            "acog",
            "thermal"
        };
        private static readonly List<string> Camouflages = new List<string>()
        {
            "none",
            "camo01",
            "camo02",
            "camo03",
            "camo04",
            "camo05",
            "camo06",
            "camo07",
            "camo08",
            "camo09",
            "camo10",
            "camo11",
            "camo12",
            "camo13"
        };
        private static readonly List<string> Reticles = new List<string>()
        {
            "none",
            "scope1",
            "scope2",
            "scope3",
            "scope4",
            "scope5",
            "scope6"
        };


        public enum RifleType
        {
            SniperRifle,
            AssaultRifle,
            MachinePistol,
            ShotGun,
            SMG,
            LMG,
            Pistol
        }

        public static string GenerateRandomWeapon(RifleType type, bool akimbo = false)
        {
            // The engine only knows weapon names whose attachments are unique, compatible and
            // sorted alphabetically (base_mp_att1_att2_camoNN_scopeN). An invalid name makes
            // GiveWeapon raise a script error, which takes the server down.
            string WeaponTechName = Weapons[type][random.Next(Weapons[type].Count)];
            List<string> available = Attachments[WeaponTechName];
            List<string> chosen = new List<string>();

            if (akimbo)
                chosen.Add("akimbo");

            if (available.Count != 0)
            {
                string first = available[random.Next(available.Count)];
                if (IsCompatible(first, chosen))
                    chosen.Add(first);

                // Try a few times to find a distinct, compatible second attachment.
                for (int attempt = 0; attempt < 10 && chosen.Count < 2; attempt++)
                {
                    string second = available[random.Next(available.Count)];
                    if (IsCompatible(second, chosen))
                    {
                        chosen.Add(second);
                        break;
                    }
                }
            }

            if (type == RifleType.SniperRifle && !chosen.Exists(a => SniperSights.Contains(a)))
                chosen.Add(DefaultSniperScopes[WeaponTechName]);

            chosen.Sort(StringComparer.Ordinal);

            string WeaponFullName = WeaponTechName + "_mp";
            foreach (string attachment in chosen)
                WeaponFullName += "_" + attachment;

            if (!(type == RifleType.Pistol || type == RifleType.MachinePistol))
            {
                string camo = Camouflages[random.Next(Camouflages.Count)];

                if (camo != "none")
                    WeaponFullName += "_" + camo;
            }

            if (chosen.Exists(a => ReticuleSights.Contains(a)))
            {
                string Scope = Reticles[random.Next(Reticles.Count)];

                if (Scope != "none")
                    WeaponFullName += "_" + Scope;
            }

            return WeaponFullName;
        }

        private static bool IsCompatible(string attachment, List<string> chosen)
        {
            foreach (string other in chosen)
            {
                if (other == attachment)
                    return false;

                List<string> excluded;
                if (AttachmentExclusions.TryGetValue(other, out excluded) && excluded.Contains(attachment))
                    return false;
                if (AttachmentExclusions.TryGetValue(attachment, out excluded) && excluded.Contains(other))
                    return false;
            }

            return true;
        }
    }
}
