using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using InfinityScript;
using InfectedServer;
using static InfinityScript.GSCFunctions;

namespace INF
{
    /// <summary>
    /// In-game map editor. Admins (scripts\infected_admins.txt, by GUID) or anyone with the
    /// password from scripts\maps_edit\admins.txt log in with "!mapedit [password]" and place
    /// objects with "!command"; they are appended to scripts\maps_edit\maps\&lt;map&gt;.txt and
    /// spawned from that file on the next map load.
    ///
    /// File format (unchanged): "key: (x,y,z) ; (x,y,z)" - for one-point objects the second
    /// vector is the angles (0,yaw,0), for two-point objects it is the end point.
    /// </summary>
    public class MapEditor : BaseScript
    {
        private const string BaseDir = "scripts\\maps_edit";
        private const string PasswordFile = BaseDir + "\\admins.txt";
        private const string MapsDir = BaseDir + "\\maps\\";

        private const string LoginField = "mapedit_login";

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string MapName;

        private static string _password;

        private readonly Entity _airdropCollision;

        // Entities spawned by the editor. The engine has 2048 entities in total (map, players,
        // killstreaks included); big walls/floors spawn one entity per 30-55 units and used to
        // run into "G_Spawn: no free entities". Past the limit, spawns are skipped.
        private readonly int _maxEditorEntities = InfectedConfig.MaxEditorEntities;
        private int _spawnedEntities;
        private bool _limitReported;

        // loadfx only works while the level initializes: all effects are loaded in the
        // constructor and reused.
        private readonly Dictionary<string, int> _fx = new Dictionary<string, int>();

        // Two-point commands: the first use stores the start point, the second writes the object.
        // Shared by all editors, as before.
        private bool _creating;
        private Vector3 _start;

        private readonly List<Teleporter> _teleporters = new List<Teleporter>();

        private sealed class Teleporter
        {
            public Vector3 Enter;
            public Vector3 Exit;
        }

        private enum InputKind
        {
            /// <summary>Player position and yaw.</summary>
            Point,

            /// <summary>Start and end position (command used twice).</summary>
            TwoPoints,
        }

        /// <summary>One editor object: chat command, key in the map file, how it is spawned.</summary>
        private sealed class EditItem
        {
            public string Command;
            public string Key;
            public InputKind Input;
            public string[] Maps;                    // maps where the command may be used; empty = all
            public Action<Vector3, Vector3> Build;   // null = only written to the file (never loaded)
        }

        private readonly Dictionary<string, EditItem> _byCommand = new Dictionary<string, EditItem>();
        private readonly Dictionary<string, EditItem> _byKey = new Dictionary<string, EditItem>();

        public MapEditor()
        {
            MapName = GetDvar("mapname");
            PreCacheShader("cardicon_cod4");
            PreCacheShader("cardicon_biohazard");
            PrecacheModelIfSet(GetAlliesFlagModel(MapName));
            PrecacheModelIfSet(GetContainerModel(MapName));
            PrecacheModelIfSet(GetTrashContainerModel(MapName));
            PrecacheModelIfSet(GetBusModel(MapName));

            foreach (string fx in new[] { "misc/flare_ambient", "misc/flare_ambient_green", "fire/firelp_med_pm", "smoke/thin_black_smoke_s_fast" })
                Fx(fx);

            // Was an unconditional entity.GetField: NRE in the constructor on maps without a
            // care package, and the whole editor silently didn't load.
            Entity carePackage = GetEnt("care_package", "targetname");
            if (carePackage != null)
                _airdropCollision = GetEnt(carePackage.Target, "targetname");

            RegisterItems();
            LoadPassword();

            AfterDelay(2000, () =>
            {
                Print("");
                Print("Map Name = " + MapName);
                Print("Password For Map Edit: see " + PasswordFile + " (admins with mapedit=\"true\" in " + Admins.FilePath + " need none)");
                Print("For login : !mapedit [password]");
                Print("For changing password & check edits go to " + BaseDir);
                Print("For using commands : !commandname");
                Print("<< Common Commands >>");
                Print("<<-- wall,hwall,hramp,tp,htp,tacred,tacgreen,hf,c_inf -->>");
                Print("<< Special Commands >>");
                Print("<< pipe,hardboard -- Carbon >>");
                Print("<< wood,wb -- Baakara >>");
                Print("<< blackOver,windTower,chairQad,pipe0 -- Hardhat >>");
                Print("<< car1,car2,car3,car4,elek,bar,flame,smoke, -- Interchange >>");
                Print("<< grass1,grass2,grass3 -- Seatown >>");
                Print("<< l1,lg1,lg2,lg3 -- Lockdown >>");
                Print("<< wb0,tow0,wb1 -- Underground >>");
                Print("<< aw,metal,crate, -- Bootleg >>");
                LoadMapFile(MapName);
                Print("");
            });

            // One timer for all teleporters (was one per teleporter).
            OnInterval(100, () =>
            {
                foreach (Teleporter tp in _teleporters)
                {
                    foreach (Entity player in Players)
                    {
                        if (player.IsPlayer && player.Origin.DistanceTo(tp.Enter) <= 50f)
                            player.SetOrigin(tp.Exit);
                    }
                }

                return true;
            });
        }

        // ------------------------------------------------------------------------------------
        // Object table
        // ------------------------------------------------------------------------------------

        private void Add(string command, string key, InputKind input, Action<Vector3, Vector3> build, params string[] maps)
        {
            EditItem item = new EditItem { Command = command, Key = key, Input = input, Build = build, Maps = maps };
            _byCommand[command] = item;
            _byKey[key] = item;
        }

        /// <summary>Static model at a point: spawn script_model, set model and angles.</summary>
        private void Model(string command, string model, params string[] maps) =>
            Add(command, command, InputKind.Point, (origin, angles) => SpawnModel(origin, angles, model, false), maps);

        /// <summary>Model with the care package collision (players can stand on it).</summary>
        private void SolidModel(string command, string model, params string[] maps) =>
            Add(command, command, InputKind.Point, (origin, angles) => SpawnModel(origin, angles, model, true), maps);

        private void RegisterItems()
        {
            // --- Two-point structures -------------------------------------------------------
            // Line of solid pieces from end to start, one per "step" units.
            Add("vitrina", "vitrina", InputKind.TwoPoints, (s, e) => BuildLine(s, e, 70, a => a, "storefront_awning01"), "mp_alpha");
            Add("hpipe", "hpipe", InputKind.TwoPoints, (s, e) => BuildLine(s, e, 70, a => a, null));
            Add("pipeTer", "pipeTer", InputKind.TwoPoints, (s, e) => BuildLine(s, e, 70, a => a, "com_pipe_4x96_gas"), "mp_terminal_cls");
            Add("pipe", "pipe", InputKind.TwoPoints, (s, e) => BuildLine(s, e, 70, a => a, "com_pipe_8x128_metal_rusted"), "mp_carbon");
            Add("pipe0", "pipe0", InputKind.TwoPoints, (s, e) => BuildLine(s, e, 60, a => a, "com_pipe_4x256_single_metal"), "mp_hardhat");
            Add("wood", "wood", InputKind.TwoPoints, (s, e) => BuildLine(s, e, 70, a => new Vector3(a.X, a.Y, 90f), "wood_plank1"), "mp_mogadishu");
            // Invisible ramp: start = top, end = bottom.
            Add("hramp", "hramp", InputKind.TwoPoints, (s, e) => BuildLine(s, e, 30, a => new Vector3(a.Z, a.Y + 90f, a.X), null));

            // Vertical walls.
            Add("wall", "wall", InputKind.TwoPoints, (s, e) => BuildWall(s, e, "com_plasticcase_trap_friendly"));
            Add("wall2", "wall2", InputKind.TwoPoints, (s, e) => BuildWall(s, e, "com_pallet_2"));
            Add("hwall", "hwall", InputKind.TwoPoints, (s, e) => BuildWall(s, e, null));

            // Horizontal floors between two corners.
            Add("hf", "hf", InputKind.TwoPoints, (s, e) => BuildFloor(s, e, 50f, 30f, new Vector3(0, 0, 0), null));
            Add("hardboard", "hardboard", InputKind.TwoPoints, (s, e) => BuildFloor(s, e, 95f, 45.711f, new Vector3(0, 0, 90f), "ch_corkboard_woodtrim_4x8"), "mp_carbon");

            // Teleporters: enter -> exit.
            Add("tp", "tp", InputKind.TwoPoints, (s, e) => BuildTeleporter(s, e, "weapon_light_stick_tactical_bombsquad", "mil_emergency_flare_mp", true, true));
            Add("htp", "htp", InputKind.TwoPoints, (s, e) => BuildTeleporter(s, e, "weapon_scavenger_grenadebag", null, false, false));
            Add("tpp", "tpp", InputKind.TwoPoints, (s, e) => BuildTeleporter(s, e, GetAlliesFlagModel(MapName), null, false, true));
            Add("htpPl", "htpPl", InputKind.TwoPoints, (s, e) => BuildTeleporter(s, e, null, null, false, false));

            // Written to the file but never loaded (as before).
            Add("flb", "flb", InputKind.TwoPoints, null);

            // --- Effects and map icons ------------------------------------------------------
            Add("tacred", "tacred", InputKind.Point, (o, a) => SpawnEffect(o, "misc/flare_ambient"));
            Add("tacgreen", "tacgreen", InputKind.Point, (o, a) => SpawnEffect(o, "misc/flare_ambient_green"));
            Add("flame", "flame", InputKind.Point, (o, a) => SpawnEffect(o, "fire/firelp_med_pm"), "mp_interchange");
            Add("smoke", "smoke", InputKind.Point, (o, a) => SpawnEffect(o, "smoke/thin_black_smoke_s_fast"), "mp_interchange");
            Add("c_inf", "c_inf", InputKind.Point, (o, a) => AddObjective(o, "cardicon_biohazard"));
            Add("turret", "turret", InputKind.Point, SpawnMinigunTurret);
            Add("a", "a", InputKind.Point, null);

            // --- Solid single models (care package collision) --------------------------------
            SolidModel("one", "com_plasticcase_friendly");
            SolidModel("oneGreen", "com_plasticcase_beige_big");
            SolidModel("hone", null);
            SolidModel("pharmacy", "paris_chase_pharmacie_sign_01");
            SolidModel("crater", "com_pallet_2");
            SolidModel("cratev", "com_pallet");

            // --- Plain models ---------------------------------------------------------------
            // A model the map doesn't load is a script error, so most of them can only be
            // placed on their map.
            Model("cratev1", "com_pallet");
            Model("airCond3", "com_ex_airconditioner");
            Model("ac130", "vehicle_ac130_coop");
            Model("crater1", "com_pallet_2_snow");
            Model("truckRad", "vehicle_bm21_mobile_bed_castle_destructible");
            Model("craterBoot", "com_pallet_2");
            Model("tire", "bc_military_tire04_big");
            Model("bus", GetBusModel(MapName));
            Model("Container", GetContainerModel(MapName));
            Model("trashCont", GetTrashContainerModel(MapName));

            Model("wt", "com_water_tank2", "mp_mogadishu");
            Model("wts", "com_water_tank2_stand", "mp_mogadishu");
            Model("wb", "afr_corrugated_metal8x8", "mp_mogadishu");
            Model("wbB", "afr_corrugated_metal2x8", "mp_mogadishu");
            Model("trees", "foliage_cod5_tree_jungle_03_animated", "mp_bravo");
            Model("palm", "pb_front_gate", "mp_bravo");
            Model("roofBra", "afr_village_wood_support_02", "mp_bravo");
            Model("airCond", "ny_rooftop_ac_unit", "mp_seatown");
            Model("airCond2", "berlin_roof_ventbox", "mp_seatown");
            Model("grass1", "pipes_metal_vert_128_brick_blue01", "mp_seatown");
            Model("grass2", "foliage_afr_grass_tallcluster_01a", "mp_seatown");
            Model("grass3", "foliage_grass_flowerplants_squareclump", "mp_seatown");
            Model("palmSea", "foliage_afr_tree_asipalm_01a", "mp_seatown");
            Model("Mattress", "mil_bunker_bed_mattress", "mp_seatown");
            Model("barrierLam", "com_barrier_tall1", "mp_lambeth");
            Model("propaneLam", "com_propane_tank02", "mp_lambeth");
            Model("truckLam", "lam_vehicle_bm21_mobile_cover_dstry_static", "mp_lambeth");
            Model("naves", "me_corrugated_metal4x4", "mp_lambeth");
            Model("crate64Rad", "ch_crate64x64", "mp_radar");
            Model("ladderRad", "com_water_tank1_ladder", "mp_radar");
            Model("ladderDom", "com_steel_ladder2", "mp_dome");
            Model("pipeDome", "com_pipe_8x96_gas", "mp_dome");
            Model("fitDome", "com_pipe_8_fit_gas", "mp_dome");
            Model("lampPar", "paris_street_lamp_freestanding_03", "mp_paris");
            Model("tarpRes", "paris_awning_10", "mp_paris");
            Model("lampPl", "berlin_lamp_post_sidewalk_01", "mp_plaza2");
            Model("truckPl", "vehicle_bm21_mobile_cover_under_static", "mp_plaza2");
            Model("truckPl1", "vehicle_uk_delivery_truck_static", "mp_plaza2");
            Model("treeUnd", "ug_oak_tree", "mp_underground");
            Model("wb0", "ug_crate_48x64", "mp_underground");
            Model("tow0", "ug_machinery_cellphone_tower", "mp_underground");
            Model("fenceUnd", "fence_metal_fancy_01", "mp_underground");
            Model("fenceUnd1", "payback_sstorm_fence_chainlink", "mp_underground");
            Model("fenceUnd2", "ny_barrier_pedestrian_01", "mp_underground");
            Model("metallAw", "berlin_hotel_metalawning_03", "mp_italy");
            Model("blackOver", "ny_manhattan_building_wall_05_top", "mp_overwatch");
            Model("windTower", "qad_vista_windtower_02a", "mp_qadeem");
            Model("chairQad", "dub_restaurant_chair_01", "mp_qadeem");
            Model("boatMog", "vehicle_pb_pmc_patrolboat", "mp_mogadishu", "mp_hardhat");
            Model("littleBoatMog", "com_boat_fishing_1", "mp_mogadishu", "mp_hardhat");
            Model("BTR", "vehicle_stryker_config2_static", "mp_interchange", "mp_hardhat");
            Model("balka", "com_pipe_8x64_single_metal_capped_dull", "mp_hardhat");
            Model("fenceHard", "plastic_fence_528x88", "mp_hardhat");
            Model("parash", "hanging_dead_paratrooper01", "mp_overwatch", "mp_hardhat");
            Model("roofVl", "afr_shanty_roof_01", "mp_village");
            Model("wallVl", "afr_twig_fence_02c", "mp_village");
            Model("truckVl", "vehicle_bm21_cover_destructible_dusty", "mp_village", "mp_alpha");
            Model("barrierRest", "bc_hesco_barrier_med", "mp_restrepo_ss");
            Model("bodies", "alpha_hanging_civs", "mp_alpha");
            Model("lampPost", "com_wall_streetlamppost", "mp_alpha");
            Model("tarpAlgr", "prague_awning02", "mp_alpha");
            Model("lg3", "foliage_grass_128_square", "mp_alpha");
            Model("tarpAlred", "prague_awning01_burgundy", "mp_alpha", "mp_underground");
            Model("katusha", "vehicle_prk_sa6_static_woodland", "mp_park");
            Model("trailerPark", "russian_s400_triumf_trailer", "mp_park");
            Model("trailerParkMis", "prk_sign_bulletholes", "mp_park");
            Model("tarpDown", "berlin_hotel_metalawning_01", "mp_exchange");
            Model("truckInt", "vehicle_firetruck", "mp_interchange");
            Model("pipeInt", "com_pipe_8x128_metal_rusted", "mp_interchange");
            Model("pipeCar", "com_pipe_8x128_metal_rusted", "mp_carbon");
            Model("truckNo", "vehicle_bm21_cover_destructible", "mp_nola");
            Model("trailerNo", "nol_s400_triumf_trailer_low_spec", "mp_nola");
            Model("trailerNoMis", "nol_s400_triumf_missile_low_spec", "mp_nola");
            Model("barrelWh", "com_barrel_white_rust", "mp_nola");
            Model("trap", "machinery_stairs_moveable_large", "mp_terminal_cls");
            Model("boatAgr", "com_boat_fishing_1", "mp_aground_ss");
            Model("YelbusBurn", "vehicle_berlin_bus_static_open", "mp_burn_ss");
            Model("aw", "paris_awning_02", "mp_bootleg");
            Model("metal", "intro_props_signs_25", "mp_bootleg");
            Model("crate", "ch_crate48x64", "mp_bootleg");

            // Commands whose file key differs from the command.
            Add("elek", "inter_el", InputKind.Point, (o, a) => SpawnModel(o, a, "com_powerline_tower", false), "mp_interchange");
            Add("bar", "inter_bar", InputKind.Point, (o, a) => SpawnModel(o, a, "com_barrier_tall1", false), "mp_interchange");
        }

        // ------------------------------------------------------------------------------------
        // Map-specific models
        // ------------------------------------------------------------------------------------

        private static readonly HashSet<string> TrashContainerMaps = new HashSet<string>()
        {
            "mp_alpha", "mp_dome", "mp_interchange", "mp_cement", "mp_hillside_ss", "mp_morningwood", "mp_overwatch",
            "mp_park", "mp_qadeem", "mp_restrepo_ss", "mp_terminal_cls", "mp_roughneck", "mp_boardwalk", "mp_moab",
            "mp_bootleg", "mp_bravo", "mp_mogadishu", "mp_village", "mp_shipbreaker", "mp_paris", "mp_plaza2",
            "mp_aground_ss", "mp_courtyard_ss", "mp_italy", "mp_meteora", "mp_underground", "mp_carbon", "mp_hardhat",
            "mp_lambeth", "mp_seatown", "mp_exchange", "mp_radar",
        };

        private static readonly Dictionary<string, string> ContainerModels = new Dictionary<string, string>()
        {
            ["mp_mogadishu"] = "cargocontainer_20ft_red",
            ["mp_carbon"] = "cargocontainer_20ft_red",
            ["mp_bootleg"] = "cargocontainer_20ft_white",
            ["mp_interchange"] = "cargocontainer_20ft_white",
            ["mp_cement"] = "cargocontainer_20ft_blue",
        };

        private static readonly Dictionary<string, string> BusModels = new Dictionary<string, string>()
        {
            ["mp_exchange"] = "vehicle_bus",
            ["mp_hardhat"] = "vehicle_bus",
            ["mp_interchange"] = "vehicle_bus_static",
            ["mp_terminal_cls"] = "vehicle_bus2",
            ["mp_boardwalk"] = "bw_vehicle_bus",
            ["mp_burn_ss"] = "vehicle_bus_destructible_mp",
        };

        private static readonly Dictionary<string, string> AlliesFlagModels = new Dictionary<string, string>()
        {
            ["mp_alpha"] = "prop_flag_delta",
            ["mp_dome"] = "prop_flag_delta",
            ["mp_interchange"] = "prop_flag_delta",
            ["mp_cement"] = "prop_flag_delta",
            ["mp_hillside_ss"] = "prop_flag_delta",
            ["mp_morningwood"] = "prop_flag_delta",
            ["mp_overwatch"] = "prop_flag_delta",
            ["mp_park"] = "prop_flag_delta",
            ["mp_qadeem"] = "prop_flag_delta",
            ["mp_restrepo_ss"] = "prop_flag_delta",
            ["mp_terminal_cls"] = "prop_flag_delta",
            ["mp_roughneck"] = "prop_flag_delta",
            ["mp_boardwalk"] = "prop_flag_delta",
            ["mp_moab"] = "prop_flag_delta",
            ["mp_bootleg"] = "prop_flag_pmc",
            ["mp_bravo"] = "prop_flag_pmc",
            ["mp_mogadishu"] = "prop_flag_pmc",
            ["mp_village"] = "prop_flag_pmc",
            ["mp_shipbreaker"] = "prop_flag_pmc",
            ["mp_paris"] = "prop_flag_gign",
            ["mp_plaza2"] = "prop_flag_sas",
            ["mp_aground_ss"] = "prop_flag_sas",
            ["mp_courtyard_ss"] = "prop_flag_sas",
            ["mp_italy"] = "prop_flag_sas",
            ["mp_meteora"] = "prop_flag_sas",
            ["mp_underground"] = "prop_flag_unionjack",
            ["mp_nola"] = "prop_flag_american01",
            ["mp_carbon"] = "prop_flag_seal",
            ["mp_hardhat"] = "prop_flag_seal",
            ["mp_lambeth"] = "prop_flag_seal",
            ["mp_seatown"] = "prop_flag_seal",
            ["mp_exchange"] = "prop_flag_american05",
            ["mp_radar"] = "prop_flag_highwind_red2",
        };

        // These return "" on maps they don't know (no model is set then).
        private static string GetTrashContainerModel(string map) => TrashContainerMaps.Contains(map) ? "me_construction_dumpster_close" : "";

        private static string GetContainerModel(string map) => ContainerModels.TryGetValue(map, out string model) ? model : "";

        private static string GetBusModel(string map) => BusModels.TryGetValue(map, out string model) ? model : "";

        private static string GetAlliesFlagModel(string map) => AlliesFlagModels.TryGetValue(map, out string model) ? model : "";

        private static void PrecacheModelIfSet(string model)
        {
            if (!string.IsNullOrEmpty(model))
                PreCacheModel(model);
        }

        // ------------------------------------------------------------------------------------
        // Spawning
        // ------------------------------------------------------------------------------------

        private int Fx(string name)
        {
            if (!_fx.TryGetValue(name, out int id))
            {
                id = LoadFX(name);
                _fx[name] = id;
            }

            return id;
        }

        private bool ReserveEntity()
        {
            if (_spawnedEntities >= _maxEditorEntities)
            {
                if (!_limitReported)
                {
                    _limitReported = true;
                    Print("MapEditor: entity limit (" + _maxEditorEntities + ") reached, the rest of " + MapName + " is skipped. See MaxEditorEntities in " + InfectedConfig.FilePath);
                }

                return false;
            }

            _spawnedEntities++;
            return true;
        }

        private Entity SpawnLimited(string classname, Vector3 origin) =>
            ReserveEntity() ? Spawn(classname, origin) : null;

        /// <summary>
        /// script_model with a model (none when null/empty) and angles; solid = takes the care
        /// package collision so players can stand on it.
        /// </summary>
        private Entity SpawnModel(Vector3 origin, Vector3 angles, string model, bool solid)
        {
            Entity entity = SpawnLimited("script_model", origin);
            if (entity == null)
                return null;

            if (!string.IsNullOrEmpty(model))
                entity.SetModel(model);

            entity.Angles = angles;

            if (solid && _airdropCollision != null)
                entity.CloneBrushModelToScriptModel(_airdropCollision);

            return entity;
        }

        private static void LinkPiece(Entity piece, Entity parent)
        {
            if (piece == null || parent == null)
                return;

            piece.EnableLinkTo();
            piece.LinkTo(parent);
        }

        /// <summary>Solid pieces every <paramref name="step"/> units from end to start.</summary>
        private void BuildLine(Vector3 start, Vector3 end, float step, Func<Vector3, Vector3> angleTransform, string model)
        {
            float length = start.DistanceTo(end);
            int count = Math.Max(1, (int)Math.Ceiling(length / step));
            Vector3 delta = new Vector3((start.X - end.X) / count, (start.Y - end.Y) / count, (start.Z - end.Z) / count);
            Vector3 angles = angleTransform(VectorToAngles(start - end));

            for (int i = 0; i <= count; i++)
                SpawnModel(end + delta * i, angles, model, true);
        }

        /// <summary>Vertical wall of solid pieces (55 wide, 30 high) linked to a script_origin.</summary>
        private Entity BuildWall(Vector3 start, Vector3 end, string model)
        {
            float horizontal = new Vector3(start.X, start.Y, 0f).DistanceTo(new Vector3(end.X, end.Y, 0f));
            float vertical = new Vector3(0f, 0f, start.Z).DistanceTo(new Vector3(0f, 0f, end.Z));
            int columns = (int)Math.Round(horizontal / 55f, 0);
            int rows = (int)Math.Round(vertical / 30f, 0);
            Vector3 size = end - start;
            Vector3 cell = new Vector3(size.X / Math.Max(1, columns), size.Y / Math.Max(1, columns), size.Z / Math.Max(1, rows));
            float edgeX = cell.X / 4f;
            float edgeY = cell.Y / 4f;
            Vector3 angles = new Vector3(0f, VectorToAngles(size).Y, 90f);

            Entity center = SpawnLimited("script_origin", new Vector3((start.X + end.X) / 2f, (start.Y + end.Y) / 2f, (start.Z + end.Z) / 2f));

            for (int i = 0; i < rows; i++)
            {
                Vector3 rowOffset = new Vector3(0f, 0f, cell.Z) * i;

                LinkPiece(SpawnModel(start + new Vector3(edgeX, edgeY, 10f) + rowOffset, angles, model, true), center);

                for (int j = 0; j < columns; j++)
                    LinkPiece(SpawnModel(start + new Vector3(cell.X, cell.Y, 0f) * j + new Vector3(0f, 0f, 10f) + rowOffset, angles, model, true), center);

                LinkPiece(SpawnModel(new Vector3(end.X, end.Y, start.Z) + new Vector3(-edgeX, -edgeY, 10f) + rowOffset, angles, model, true), center);
            }

            return center;
        }

        /// <summary>Horizontal floor of solid pieces between two corners, linked to a script_origin.</summary>
        private Entity BuildFloor(Vector3 corner1, Vector3 corner2, float stepX, float stepY, Vector3 angles, string model)
        {
            int columns = (int)Math.Round(Math.Abs(corner1.X - corner2.X) / stepX, 0);
            int rows = (int)Math.Round(Math.Abs(corner1.Y - corner2.Y) / stepY, 0);
            Vector3 size = corner2 - corner1;
            Vector3 cell = new Vector3(size.X / Math.Max(1, columns), size.Y / Math.Max(1, rows), 0f);

            Entity center = SpawnLimited("script_origin", new Vector3((corner1.X + corner2.X) / 2f, (corner1.Y + corner2.Y) / 2f, corner1.Z));

            for (int i = 0; i < columns; i++)
            {
                for (int j = 0; j < rows; j++)
                    LinkPiece(SpawnModel(corner1 + new Vector3(cell.X, 0f, 0f) * i + new Vector3(0f, cell.Y, 0f) * j, angles, model, true), center);
            }

            return center;
        }

        private void BuildTeleporter(Vector3 enter, Vector3 exit, string enterModel, string exitModel, bool flares, bool objective)
        {
            if (flares)
            {
                SpawnEffect(enter, "misc/flare_ambient");
                SpawnEffect(exit, "misc/flare_ambient_green");
            }

            SpawnModel(enter, new Vector3(0, 0, 0), enterModel, false);
            SpawnModel(exit, new Vector3(0, 0, 0), exitModel, false);

            if (objective)
                AddObjective(enter, "cardicon_cod4");

            _teleporters.Add(new Teleporter { Enter = enter, Exit = exit });
        }

        private void SpawnEffect(Vector3 origin, string effect)
        {
            if (!ReserveEntity())
                return;

            TriggerFX(SpawnFX(Fx(effect), origin));
        }

        private static void AddObjective(Vector3 origin, string icon)
        {
            // Objective ids are 0..31: "31 - curObjID++" went negative after 32 objects.
            int id = Common.NextObjectiveId();
            if (id < 0)
                return;

            Objective_State(id, "active");
            Objective_Position(id, origin);
            Objective_Icon(id, icon);
        }

        private void SpawnMinigunTurret(Vector3 origin, Vector3 angles)
        {
            if (!ReserveEntity())
                return;

            Entity turret = SpawnTurret("misc_turret", origin, "sentry_minigun_mp");
            turret.SetModel("weapon_minigun");
            turret.Angles = angles;
            AfterDelay(300, () => turret.SetHintString("Press ^3[{+activate}] ^7to use Turret."));
        }

        // ------------------------------------------------------------------------------------
        // Map file
        // ------------------------------------------------------------------------------------

        private void LoadMapFile(string map)
        {
            string path = MapsDir + map + ".txt";

            if (!File.Exists(path))
                return;

            try
            {
                // ReadAllLines closes the file: a reader left open locked it and every
                // File.AppendAllText from the in-game commands failed.
                foreach (string line in File.ReadAllLines(path))
                {
                    // Per line: one broken line used to abort loading the rest of the file.
                    try
                    {
                        LoadLine(line);
                    }
                    catch (Exception e)
                    {
                        Print("MapEditor: skipped line \"" + line + "\": " + e.Message);
                    }
                }
            }
            catch (Exception e)
            {
                Print("MapEditor: can't load " + map + ": " + e.Message);
            }
        }

        private void LoadLine(string text)
        {
            if (text.Length == 0 || text.StartsWith("//"))
                return;

            string[] parts = text.Split(':');
            if (parts.Length < 2 || !_byKey.TryGetValue(parts[0], out EditItem item) || item.Build == null)
                return;

            string[] vectors = parts[1].Split(';');
            Vector3 first = ParseVec3(vectors[0]);
            // Effects and icons only need the first vector.
            Vector3 second = vectors.Length > 1 ? ParseVec3(vectors[1]) : new Vector3(0, 0, 0);

            item.Build(first, second);
        }

        private static Vector3 ParseVec3(string vec3)
        {
            vec3 = vec3.Replace(" ", string.Empty);
            if (!vec3.StartsWith("(") || !vec3.EndsWith(")"))
                throw new IOException("Wrong Edit Detected!");

            string[] array = vec3.Replace("(", string.Empty).Replace(")", string.Empty).Split(',');
            if (array.Length < 3)
                throw new IOException("Wrong Edit Detected!");

            // InvariantCulture: on a Russian-locale server "123.45" threw and no map edits loaded.
            return new Vector3(float.Parse(array[0], Inv), float.Parse(array[1], Inv), float.Parse(array[2], Inv));
        }

        private static string FormatVec3(Vector3 v) =>
            "(" + v.X.ToString(Inv) + "," + v.Y.ToString(Inv) + "," + v.Z.ToString(Inv) + ")";

        private static void AppendToMapFile(string key, Vector3 first, Vector3 second)
        {
            // Invariant formatting: on a Russian-locale server "1,5" was written and the comma
            // broke the file format.
            File.AppendAllText(MapsDir + MapName + ".txt", Environment.NewLine + key + ": " + FormatVec3(first) + " ; " + FormatVec3(second));
        }

        // ------------------------------------------------------------------------------------
        // Password / login
        // ------------------------------------------------------------------------------------

        private static void LoadPassword()
        {
            try
            {
                Directory.CreateDirectory(MapsDir);

                // No hard-coded password: a new (or empty) file gets a random one.
                if (!File.Exists(PasswordFile) || new FileInfo(PasswordFile).Length == 0)
                {
                    _password = new Random().Next(100000, 1000000).ToString(Inv);
                    File.WriteAllLines(PasswordFile, new[] { "[Password]=" + _password });
                    return;
                }

                // No "[Password]=" line: password login disabled; admins by GUID can still log in.
                _password = null;
                foreach (string line in File.ReadAllLines(PasswordFile))
                {
                    if (line.StartsWith("[Password]="))
                        _password = line.Substring("[Password]=".Length);
                }
            }
            catch (Exception e)
            {
                _password = null;
                Print("MapEditor: can't read " + PasswordFile + ", password login disabled: " + e.Message);
            }
        }

        private static bool IsLoggedIn(Entity player) => player.GetFieldOr(LoginField, 0) == 1;

        /// <summary>"!mapedit password", "!mapedit&lt;password&gt;" or "!mapedit" by an admin.</summary>
        private static bool TryLogin(Entity player, string[] words)
        {
            if (!words[0].StartsWith("!mapedit"))
                return false;

            // Empty/missing password = password login disabled ("!mapedit" + null == "!mapedit"
            // once let anyone in).
            bool passwordOk = !string.IsNullOrEmpty(_password)
                && ((words[0] == "!mapedit" && words.Length > 1 && words[1] == _password) || words[0] == "!mapedit" + _password);

            if (passwordOk || Admins.CanMapEdit(player))
            {
                player.IPrintLnBold("^2You succesfully loged in");
                player.SetField(LoginField, 1);
            }

            return true;
        }

        // ------------------------------------------------------------------------------------
        // Chat commands
        // ------------------------------------------------------------------------------------

        public override void OnSay(Entity player, string playerName, string text)
        {
            if (string.IsNullOrEmpty(text) || !player.IsPlayer)
                return;

            string[] words = text.Split(' ');

            if (TryLogin(player, words))
                return;

            if (!words[0].StartsWith("!") || !_byCommand.TryGetValue(words[0].Substring(1), out EditItem item))
                return;

            // A one-point command is ignored while a two-point object is being placed.
            if (item.Input == InputKind.Point && _creating)
                return;

            if (item.Maps.Length > 0 && Array.IndexOf(item.Maps, MapName) < 0)
            {
                player.IPrintLnBold("This is only in " + string.Join(", ", item.Maps));
                return;
            }

            if (!IsLoggedIn(player))
            {
                player.IPrintLnBold("You need login for mapedit");
                return;
            }

            try
            {
                Vector3 origin = player.Origin;

                if (item.Input == InputKind.Point)
                {
                    player.IPrintLnBold("SET: " + origin);
                    AppendToMapFile(item.Key, origin, new Vector3(0f, player.Angles.Y, 0f));
                }
                else if (!_creating)
                {
                    player.IPrintLnBold("START SET: " + origin);
                    _start = origin;
                    _creating = true;
                }
                else
                {
                    // Finishes whatever two-point object was started (as before).
                    player.IPrintLnBold("END SET: " + origin);
                    _creating = false;
                    AppendToMapFile(item.Key, _start, origin);
                }
            }
            catch (Exception e)
            {
                player.IPrintLnBold("^1MapEditor: can't write the map file");
                Print("MapEditor: can't write " + MapsDir + MapName + ".txt: " + e.Message);
            }
        }

        private static void Print(string s)
        {
            InfinityScript.Log.Write(LogLevel.All, s);
        }
    }
}
