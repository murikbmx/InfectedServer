using InfinityScript;
using InfectedServer;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Text;

namespace INF
{
    public class MapEditor : BaseScript
    {

        private static string anaDizin = "scripts\\maps_edit";

        private static string editorDosyasiDizin = anaDizin + "\\admins.txt";

        private static string klasörDizin = anaDizin + "\\maps\\";

        public static string mapAdi;

        public static string sifre;

        private bool creating = false;

        private float startx;

        private float starty;

        private float startz;

        private float endx;

        private float endy;

        private float endz;

        private Entity _airdropCollision;

        private int curObjID = 0;

        // Entities spawned by the editor. The engine has 2048 entities in total (map, players,
        // killstreaks included); big walls/floors spawn one entity per 30-55 units and used to
        // run into "G_Spawn: no free entities". Past the limit, spawns are skipped.
        private const int MaxEditorEntities = 700;
        private int _spawnedEntities;

        // loadfx only works while the level initializes; the editor loaded effects 2 s later
        // from editYukle. All effects are loaded here, in the constructor, and reused.
        private readonly Dictionary<string, int> _fx = new Dictionary<string, int>();
        private static readonly string[] EditorFx =
        {
            "misc/flare_ambient",
            "misc/flare_ambient_green",
            "smoke/chimney_smoke_large_mp",
            "dust/room_dust_200_z150_mp",
            "fire/firelp_med_pm",
            "smoke/thin_black_smoke_s_fast",
        };

        private int Fx(string name)
        {
            int id;
            if (!_fx.TryGetValue(name, out id))
            {
                id = Function.Call<int>("loadfx", name);
                _fx[name] = id;
            }

            return id;
        }

        private Entity SpawnLimited(params Parameter[] args)
        {
            if (_spawnedEntities >= MaxEditorEntities)
                return null;

            _spawnedEntities++;
            return Call<Entity>("spawn", args);
        }

        private Entity SpawnFxLimited(params Parameter[] args)
        {
            if (_spawnedEntities >= MaxEditorEntities)
                return null;

            _spawnedEntities++;
            return Call<Entity>("spawnFx", args);
        }

        private void PrecacheModelIfSet(string model)
        {
            // getContainer/getBus/... return "" on maps they don't know.
            if (!string.IsNullOrEmpty(model))
                Call("precachemodel", model);
        }

        public MapEditor()
        {
            mapAdi = Call<string>("getdvar", new Parameter[1]
    {
                "mapname"
    });
            Call("precacheshader", "cardicon_cod4");
            Call("precacheshader", "cardicon_biohazard");
            PrecacheModelIfSet(getAlliesFlagModel(mapAdi));
            PrecacheModelIfSet(getContainer(mapAdi));
            PrecacheModelIfSet(getTrashCont(mapAdi));
            PrecacheModelIfSet(getBus(mapAdi));
            foreach (string fx in EditorFx)
                Fx(fx);
            Entity entity = Call<Entity>("getent", new Parameter[2]
    {
                "care_package",
                "targetname"
    });
            // Was an unconditional entity.GetField: NRE in the constructor on maps without a
            // care package, and the whole editor silently didn't load.
            if (entity != null)
            {
                _airdropCollision = Call<Entity>("getent", new Parameter[2]
        {
                    entity.GetField<string>("target"),
                    "targetname"
        });
            }
            ayarDosya();
            AfterDelay(2000, delegate
            {
                wToConsole("");
                wToConsole("Map Name = " + mapAdi);
                // The password used to be printed to the log here.
                wToConsole("Password For Map Edit: see " + editorDosyasiDizin);
                wToConsole("For login : !mapedit [password]");
                wToConsole("For changing password & check edits go to script\\maps_editor");
                wToConsole("For using commands : !commandname");
                wToConsole("<< Common Commands >>");
                wToConsole("<<-- wall,hwall,hramp,tp,htp,tacred,tacgreen,hf,c_inf -->>");
                wToConsole("<< Special Commands >>");
                wToConsole("<< pipe,hardboard -- Carbon >>");
                wToConsole("<< wood,wb -- Baakara >>");
                wToConsole("<< blackOver,windTower,chairQad,pipe0 -- Hardhat >>");
                wToConsole("<< car1,car2,car3,car4,elek,bar,flame,smoke, -- Interchange >>");
                wToConsole("<< grass1,grass2,grass3 -- Seatown >>");
                wToConsole("<< l1,lg1,lg2,lg3 -- Lockdown >>");
                wToConsole("<< wb0,tow0,wb1 -- Underground >>");
                wToConsole("<< aw,metal,crate, -- Bootleg >>");
                editYukle(mapAdi);
                wToConsole("");
            });
            base.PlayerConnected += delegate (Entity player)
            {
                player.SetField("samosifre", "0");
            };
        }
        private string getTrashCont(string mapname)
        {
            switch (mapname)
            {
                case "mp_alpha":
                case "mp_dome":
                case "mp_interchange":
                case "mp_cement":
                case "mp_hillside_ss":
                case "mp_morningwood":
                case "mp_overwatch":
                case "mp_park":
                case "mp_qadeem":
                case "mp_restrepo_ss":
                case "mp_terminal_cls":
                case "mp_roughneck":
                case "mp_boardwalk":
                case "mp_moab":
                case "mp_bootleg":
                case "mp_bravo":
                case "mp_mogadishu":
                case "mp_village":
                case "mp_shipbreaker":
                case "mp_paris":
                case "mp_plaza2":
                case "mp_aground_ss":
                case "mp_courtyard_ss":
                case "mp_italy":
                case "mp_meteora":
                case "mp_underground":
                case "mp_carbon":
                case "mp_hardhat":
                case "mp_lambeth":
                case "mp_seatown":
                case "mp_exchange":
                case "mp_radar":
                    return "me_construction_dumpster_close";
            }
            return "";
        }
        private string getContainer(string mapname)
        {
            switch (mapname)
            {
                case "mp_mogadishu":
                case "mp_carbon":
                    return "cargocontainer_20ft_red";
                case "mp_bootleg":
                case "mp_interchange":
                    return "cargocontainer_20ft_white";
                case "mp_cement":
                    return "cargocontainer_20ft_blue";
            }
            return "";
        }
        private string getBus(string mapname)
        {
            switch (mapname)
            {
                case "mp_exchange":
                case "mp_hardhat":
                    return "vehicle_bus";
                case "mp_interchange":
                    return "vehicle_bus_static";
                case "mp_terminal_cls":
                    return "vehicle_bus2"; //mp_boardwalk
                case "mp_boardwalk":
                    return "bw_vehicle_bus"; //vehicle_berlin_bus_static_open
                case "mp_burn_ss":
                    return "vehicle_bus_destructible_mp"; //vehicle_berlin_bus_static_open
            }
            return "";
        }
        private string getAlliesFlagModel(string mapname)
        {
            switch (mapname)
            {
                case "mp_alpha":
                case "mp_dome":
                case "mp_interchange":
                case "mp_cement":
                case "mp_hillside_ss":
                case "mp_morningwood":
                case "mp_overwatch":
                case "mp_park":
                case "mp_qadeem":
                case "mp_restrepo_ss":
                case "mp_terminal_cls":
                case "mp_roughneck":
                case "mp_boardwalk":
                case "mp_moab":
                    return "prop_flag_delta";
                case "mp_bootleg":
                case "mp_bravo":
                case "mp_mogadishu":
                case "mp_village":
                case "mp_shipbreaker":
                    return "prop_flag_pmc";
                case "mp_paris":
                    return "prop_flag_gign";
                case "mp_plaza2":
                case "mp_aground_ss":
                case "mp_courtyard_ss":
                case "mp_italy":
                case "mp_meteora":
                    return "prop_flag_sas";
                case "mp_underground":
                    return "prop_flag_unionjack";
                case "mp_nola": //prop_flag_american01
                    return "prop_flag_american01";
                case "mp_carbon":
                case "mp_hardhat":
                case "mp_lambeth":
                case "mp_seatown":
                    return "prop_flag_seal";
                case "mp_exchange":
                    return "prop_flag_american05";
                case "mp_radar":
                    return "prop_flag_highwind_red2";
            }
            return "";
        }

        private void editYukle(string mapname)
        {
            /*if (mapAdi == "mp_dome")
            {
                dome0(-900.7947f, -398.0489f, -402.4267f);
                dome0(-825.929f, 688.1044f, -249.8282f);
                dome0(339.3272f, 760.6506f, -280.8648f);
                fxRed(-902.1962f, -397.8184f, 760.8351f);
                fxRed(-823.0779f, 687.4818f, 915.3027f);
                fxRed(338.8662f, 760.5039f, 880.4094f);
                fxRed(-1405.841f, -1883.769f, 583.1462f);
                fxRed(1638.749f, -1920.797f, 737.0776f);
            }*/
            /*if (mapAdi == "mp_paris")
            {
                //res(736.274f, 129.5756f, -800.125f);                
                firePar(1767.182f, 410.3278f, 58.15681f);
                firePar1(1767.182f, 410.3278f, 58.15681f);
                firePar(1703.017f, 381.1681f, 45.42846f);
                firePar1(1703.017f, 381.1681f, 45.42846f);
                firePar(114.3548f, -1153.969f, 245.125f);
                smokePar(114.3548f, -1153.969f, 245.125f);
                smokePar1(146.1034f, -1109.9f, 261.1688f);
                firePar1(146.1034f, -1109.9f, 261.1688f);
                smokePar(158.7583f, -1315.651f, 252.6207f);
                firePar(158.7583f, -1315.651f, 252.6207f);
                firePar1(193.4296f, -1306.272f, 246.6353f);
                smokePar1(193.4296f, -1306.272f, 246.6353f);
                smokePar(170.9106f, -1482.586f, 246.6272f);
                smokePar(191.9083f, -1482.902f, 246.6272f);
                smokePar1(214.1304f, -1020.994f, 156.1378f);
                smokePar(113.6594f, -1159.705f, 272.7648f);
                smokePar(118.8939f, -1166.208f, 272.7648f);
                smokePar(97.50911f, -1127f, 272.7648f);
            }
            if (mapAdi == "mp_seatown")
            {
                fireSea(-1598.574f, -903.6456f, 436.9624f);
            }*/
            //if (mapAdi == "mp_terminal_cls")
            //{
            //Turret(new Vector3(612.6815f, 2830.575f, 410.6096f), new Vector3(0, 86.63272f, 0));
            //Turret(new Vector3(612.6132f, 2349.308f, 573.9059f), new Vector3(0, 86.63272f, 0));
            //}
            //if (mapAdi == "mp_mogadishu")
            //{
            //	bakara(-269.4137f, 1376.092f, 250.1337f);
            //	bakara(-1016.947f, 1568.637f, 232.1555f);
            //	bakara(-1166.504f, 13.69813f, 232.144f);
            //	bakara(-964.1918f, -720.525f, -31.69715f);
            //	bakara(504.0493f, -662.8351f, 242.1342f);
            //	bakara(1385.308f, -143.909f, 232.1305f);
            //	bakara(931.6132f, 2905.101f, 306.135f);
            //	bakara(-732.5098f, 3441.751f, 548.1338f);
            //}
            //if (mapAdi == "mp_seatown")
            //{
            //	seatown0(70.5535f, 1203.551f, 320.125f);
            //	seatown0(84.92244f, 1189.108f, 322.125f);
            //	seatown0(64.38165f, 1187.431f, 322.125f);
            //	seatown0(58.51499f, 1171.132f, 322.125f);
            //	seatown0(79.50759f, 1157.724f, 320.125f);
            //	seatown0(85.51237f, 1158.241f, 322.125f);
            //	seatown0(87.56413f, 1133.51f, 320.125f);
            //	seatown0(60.1776f, 1130.969f, 320.125f);
            //	seatown0(61.32911f, 1116.954f, 322.125f);
            //	seatown0(91.65382f, 1114.078f, 322.125f);
            //	seatown0(94.18841f, 1087.354f, 324.7269f);
            //	seatown0(53.23429f, 1083.913f, 320.125f);
            //	seatown0(55.64949f, 1058.215f, 322.125f);
            //	seatown0(83.03989f, 1060.764f, 322.125f);
            //	seatown0(85.0105f, 1037.448f, 322.125f);
            //	seatown0(58.66595f, 1023.989f, 320.125f);
            //	seatown0(93.5204f, 1007.041f, 320.125f);
            //	seatown0(83.75903f, 1013.046f, 320.125f);
            //	seatown0(73.73248f, 1041.704f, 322.125f);
            //}
            try
            {
                // using: the reader was never closed, the map file stayed locked and every
                // File.AppendAllText from the in-game commands failed with IOException.
                using (StreamReader streamReader = new StreamReader(klasörDizin + mapname + ".txt"))
                while (!streamReader.EndOfStream)
                {
                    string text = streamReader.ReadLine();
                    // Per line: one broken line used to abort loading the rest of the file.
                    try
                    {
                    if (!text.StartsWith("//") && !text.Equals(string.Empty))
                    {
                        string[] array = text.Split(':');
                        string text2 = array[0];
                        switch (text2)
                        {
                            case "pharmacy":
                                array = array[1].Split(';');
                                farmCrate(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "pipe":
                                array = array[1].Split(';');
                                PipeYap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "cratev":
                                array = array[1].Split(';');
                                crateVill(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "cratev1":
                                array = array[1].Split(';');
                                crateV1(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "bus":
                                array = array[1].Split(';');
                                bus(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "tire":
                                array = array[1].Split(';');
                                tire(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "boatMog": //littleBoatMog
                                array = array[1].Split(';');
                                boatMog(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "BTR": //littleBoatMog
                                array = array[1].Split(';');
                                BTR(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "littleBoatMog": //littleBoatMog
                                array = array[1].Split(';');
                                littleBoatMog(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "balka":
                                array = array[1].Split(';');
                                balka(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "roofVl":
                                array = array[1].Split(';');
                                roofVl(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "wallVl":
                                array = array[1].Split(';');
                                wallVl(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "barrierRest":
                                array = array[1].Split(';');
                                barrierRest(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "palmSea":
                                array = array[1].Split(';');
                                palmSea(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "bodies":
                                array = array[1].Split(';');
                                bodies(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "lampPost":
                                array = array[1].Split(';');
                                lampPost(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "katusha":
                                array = array[1].Split(';');
                                katusha(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "parash":
                                array = array[1].Split(';');
                                parash(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "fenceHard":
                                array = array[1].Split(';');
                                fenceHard(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "pipeDome":
                                array = array[1].Split(';');
                                pipeDome(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "fitDome":
                                array = array[1].Split(';');
                                fitDome(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "tarpDown":
                                array = array[1].Split(';');
                                tarpDown(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "truckInt":
                                array = array[1].Split(';');
                                truckInt(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "pipeInt":
                                array = array[1].Split(';');
                                pipeInt(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "pipeCar":
                                array = array[1].Split(';');
                                pipeInt(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "Container":
                                array = array[1].Split(';');
                                Container(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "truckPl":
                                array = array[1].Split(';');
                                truckPl(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "truckNo":
                                array = array[1].Split(';');
                                truckNo(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "barrelWh":
                                array = array[1].Split(';');
                                barrelWh(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "trailerNo":
                                array = array[1].Split(';');
                                trailerNo(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "trailerNoMis":
                                array = array[1].Split(';');
                                trailerNoMis(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "trailerPark":
                                array = array[1].Split(';');
                                trailerPark(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "trailerParkMis":
                                array = array[1].Split(';');
                                trailerParkMis(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "truckPl1":
                                array = array[1].Split(';');
                                truckPl1(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "truckVl":
                                array = array[1].Split(';');
                                truckVl(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "truckLam":
                                array = array[1].Split(';');
                                truckLam(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "naves":
                                array = array[1].Split(';');
                                naves(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "trap":
                                array = array[1].Split(';');
                                trap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "tarpAlgr":
                                array = array[1].Split(';');
                                tarpAlgr(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "tarpAlred":
                                array = array[1].Split(';');
                                tarpAlred(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "tarpRes":
                                array = array[1].Split(';');
                                tarpRes(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "Mattress":
                                array = array[1].Split(';');
                                Mattress(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "turret":
                                array = array[1].Split(';');
                                turretGun(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "one":
                                array = array[1].Split(';');
                                oneCrate(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "oneGreen":
                                array = array[1].Split(';');
                                oneGreen(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "hone":
                                array = array[1].Split(';');
                                hone(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "crater":
                                array = array[1].Split(';');
                                crateRad(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "vitrina":
                                array = array[1].Split(';');
                                lockYap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "wt":
                                array = array[1].Split(';');
                                wtYap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "wts":
                                array = array[1].Split(';');
                                wtsYap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "wall2":
                                array = array[1].Split(';');
                                wallTwo(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "hpipe":
                                array = array[1].Split(';');
                                hpipe(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "pipeTer":
                                array = array[1].Split(';');
                                terYap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "ac130":
                                array = array[1].Split(';');
                                ac130(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "airCond":
                                array = array[1].Split(';');
                                airCond(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "airCond2":
                                array = array[1].Split(';');
                                airCond2(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "barrierLam":
                                array = array[1].Split(';');
                                barrierLam(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "roofBra":
                                array = array[1].Split(';');
                                roofBra(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "crater1":
                                array = array[1].Split(';');
                                crateRad1(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "truckRad":
                                array = array[1].Split(';');
                                truckRad(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "craterBoot":
                                array = array[1].Split(';');
                                crateBoot(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "palm":
                                array = array[1].Split(';');
                                palm(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "trees":
                                array = array[1].Split(';');
                                trees(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "hwall":
                                array = array[1].Split(';');
                                hwall(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "hramp":
                                array = array[1].Split(';');
                                hRamp(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "wood":
                                array = array[1].Split(';');
                                woodYap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "hardboard":
                                array = array[1].Split(';');
                                suntaYap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "wall":
                                array = array[1].Split(';');
                                duvarKoy(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "tp":
                                array = array[1].Split(';');
                                tp(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "htp":
                                array = array[1].Split(';');
                                htp(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "tpp":
                                array = array[1].Split(';');
                                tpp(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "htpPl":
                                array = array[1].Split(';');
                                htpPl(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "grass1":
                                array = array[1].Split(';');
                                grass1(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "grass3":
                                array = array[1].Split(';');
                                grass3(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "grass2":
                                array = array[1].Split(';');
                                grass2(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "crate64Rad":
                                array = array[1].Split(';');
                                crate64Rad(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "propaneLam":
                                array = array[1].Split(';');
                                propaneLam(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "trashCont":
                                array = array[1].Split(';');
                                trashCont(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "ladderRad":
                                array = array[1].Split(';');
                                ladderRad(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "ladderDom":
                                array = array[1].Split(';');
                                ladderDom(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "lampPar":
                                array = array[1].Split(';');
                                lampPar(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "lampPl":
                                array = array[1].Split(';');
                                lampPl(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "treeUnd":
                                array = array[1].Split(';');
                                treeUnd(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "metallAw":
                                array = array[1].Split(';');
                                metallAw(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "inter_el":
                                array = array[1].Split(';');
                                gerilimHatti(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "inter_bar":
                                array = array[1].Split(';');
                                barier(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "tacred":
                                array = array[1].Split(';');
                                kirmiziFX(parseVec3(array[0]));
                                break;
                            case "tacgreen":
                                array = array[1].Split(';');
                                yesilFX(parseVec3(array[0]));
                                break;
                            case "flame":
                                array = array[1].Split(';');
                                alevFX(parseVec3(array[0]));
                                break;
                            case "smoke":
                                array = array[1].Split(';');
                                smokeFX(parseVec3(array[0]));
                                break;
                            /*case "smokePar":
                                array = array[1].Split(';');
                                smokePar(parseVec3(array[0]));
                                break;
                            case "smokePar1":
                                array = array[1].Split(';');
                                smokePar1(parseVec3(array[0]));
                                break;
                            case "firePar":
                                array = array[1].Split(';');
                                firePar(parseVec3(array[0]));
                                break;
                            case "firePar1":
                                array = array[1].Split(';');
                                firePar1(parseVec3(array[0]));
                                break;*/
                            case "c_inf":
                                array = array[1].Split(';');
                                infCardiconU(parseVec3(array[0]));
                                break;
                            case "blackOver":
                                array = array[1].Split(';');
                                blackOver(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "chairQad":
                                array = array[1].Split(';');
                                chairQad(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "windTower":
                                array = array[1].Split(';');
                                windTower(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "pipe0":
                                array = array[1].Split(';');
                                Pipe0Yap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "wb":
                                array = array[1].Split(';');
                                wpYap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "wbB":
                                array = array[1].Split(';');
                                wbB(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "boatAgr":
                                array = array[1].Split(';');
                                boatAgr(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "YelbusBurn":
                                array = array[1].Split(';');
                                YelbusBurn(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "lg3":
                                array = array[1].Split(';');
                                lg3(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "wb0":
                                array = array[1].Split(';');
                                wp0Yap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "tow0":
                                array = array[1].Split(';');
                                tow0Yap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "fenceUnd":
                                array = array[1].Split(';');
                                fenceUnd(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "fenceUnd1":
                                array = array[1].Split(';');
                                fenceUnd1(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "fenceUnd2":
                                array = array[1].Split(';');
                                fenceUnd2(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "aw":
                                array = array[1].Split(';');
                                awYap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "metal":
                                array = array[1].Split(';');
                                metalYap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "crate":
                                array = array[1].Split(';');
                                crateYap(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "airCond3":
                                array = array[1].Split(';');
                                airCond3(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                            case "hf":
                                array = array[1].Split(';');
                                hfKoy(parseVec3(array[0]), parseVec3(array[1]));
                                break;
                        }
                    }
                    }
                    catch (Exception e)
                    {
                        wToConsole("MapEditor: skipped line \"" + text + "\": " + e.Message);
                    }
                }
            }
            catch (Exception e)
            {
                wToConsole("MapEditor: can't load " + mapname + ": " + e.Message);
            }
        }
        public void turretGun(Vector3 origin, Vector3 angles)
        {
            Entity entity = Call<Entity>("spawnTurret", new Parameter[] { "misc_turret", new Parameter(origin), "sentry_minigun_mp" });
            entity.Call("setmodel", new Parameter[] { "weapon_minigun" });
            entity.SetField("angles", angles);
            AfterDelay(300, () => entity.Call("sethintstring", "Press ^3[{+activate}] ^7to use Turret."));
        }
        public Entity Turret(Vector3 position, Vector3 angles)
        {
            Entity turret = Function.Call<Entity>("spawnTurret", "misc_turret", position, "sentry_minigun_mp");
            turret.SetField("angles", angles);
            turret.Call("setModel", "sentry_minigun");
            turret.Call("makeTurretOperable");
            turret.Call("SetDefaultDropPitch", 0);

            turret.Call("setCursorHint", "HINT_NOICON");
            turret.Call("setHintString", "Press ^3[{+activate}] ^7for use Turret.");
            turret.Call("makeUsable");
            turret.Call("laserOn");

            return turret;
        }
        public Entity bus(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setModel", getBus(mapAdi));
            entity.SetField("angles", v);
            return entity;
        }
        public Entity tire(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "bc_military_tire04_big");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity boatMog(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "vehicle_pb_pmc_patrolboat");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity BTR(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "vehicle_stryker_config2_static");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity littleBoatMog(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_boat_fishing_1");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity balka(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_pipe_8x64_single_metal_capped_dull");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity roofVl(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "afr_shanty_roof_01"); //afr_shanty_roof_01 afr_twig_fence_02c
            entity.SetField("angles", v);
            return entity;
        }
        public Entity wallVl(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "afr_twig_fence_02c");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity barrierRest(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "bc_hesco_barrier_med");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity palmSea(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "foliage_afr_tree_asipalm_01a"); //foliage_hedge_wall_group_1 foliage_afr_tree_asipalm_01a
            entity.SetField("angles", v);
            return entity;
        }
        public Entity bodies(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "alpha_hanging_civs");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity lampPost(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_wall_streetlamppost");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity katusha(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "vehicle_prk_sa6_static_woodland");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity parash(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "hanging_dead_paratrooper01");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity fenceHard(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "plastic_fence_528x88");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity pipeDome(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_pipe_8x96_gas"); //com_pipe_8x96_gas //com_pipe_8_fit_gas
            entity.SetField("angles", v);
            return entity;
        }
        public Entity fitDome(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_pipe_8_fit_gas"); //com_pipe_8x96_gas //com_pipe_8_fit_gas
            entity.SetField("angles", v);
            return entity;
        }
        public Entity tarpDown(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "berlin_hotel_metalawning_01");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity Container(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setModel", getContainer(mapAdi));
            entity.SetField("angles", v);
            return entity;
        }
        public Entity truckNo(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "vehicle_bm21_cover_destructible"); //vehicle_bm21_cover_destructible nol_s400_triumf_trailer_low_spec
            entity.SetField("angles", v);
            return entity;
        }
        public Entity barrelWh(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_barrel_white_rust");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity trailerNo(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "nol_s400_triumf_trailer_low_spec"); //vehicle_bm21_cover_destructible nol_s400_triumf_trailer_low_spec
            entity.SetField("angles", v);
            return entity;
        }
        public Entity trailerNoMis(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "nol_s400_triumf_missile_low_spec"); //vehicle_bm21_cover_destructible nol_s400_triumf_trailer_low_spec
            entity.SetField("angles", v);
            return entity;
        }
        public Entity trailerPark(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "russian_s400_triumf_trailer"); //vehicle_bm21_cover_destructible nol_s400_triumf_trailer_low_spec
            entity.SetField("angles", v);
            return entity;
        }
        public Entity trailerParkMis(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "prk_sign_bulletholes"); //russian_s400_triumf_missile
            entity.SetField("angles", v);
            return entity;
        }
        public Entity truckPl(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "vehicle_bm21_mobile_cover_under_static");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity truckPl1(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "vehicle_uk_delivery_truck_static");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity truckVl(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "vehicle_bm21_cover_destructible_dusty");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity truckLam(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "lam_vehicle_bm21_mobile_cover_dstry_static");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity naves(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "me_corrugated_metal4x4");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity truckInt(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "vehicle_firetruck");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity pipeInt(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_pipe_8x128_metal_rusted");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity trap(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "machinery_stairs_moveable_large");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity tarpAlgr(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "prague_awning02");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity tarpRes(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "paris_awning_10");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity Mattress(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "mil_bunker_bed_mattress");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity tarpAlred(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "prague_awning01_burgundy");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity oneCrate(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[] { "script_model", new Parameter(origin) });
            entity.Call("setmodel", new Parameter[] { "com_plasticcase_friendly" });
            entity.SetField("angles", new Parameter(angles));
            entity.Call(0x8249, new Parameter[] { _airdropCollision });
            return entity;
        }
        public Entity oneGreen(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[] { "script_model", new Parameter(origin) });
            entity.Call("setmodel", new Parameter[] { "com_plasticcase_beige_big" });
            entity.SetField("angles", new Parameter(angles));
            entity.Call(0x8249, new Parameter[] { _airdropCollision });
            return entity;
        }
        public Entity hone(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[] { "script_model", new Parameter(origin) });
            entity.Call("setmodel", new Parameter[] { "" });
            entity.SetField("angles", new Parameter(angles));
            entity.Call(0x8249, new Parameter[] { _airdropCollision });
            return entity;
        }
        public Entity farmCrate(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[] { "script_model", new Parameter(origin) });
            entity.Call("setmodel", new Parameter[] { "paris_chase_pharmacie_sign_01" });
            entity.SetField("angles", new Parameter(angles));
            entity.Call(0x8249, new Parameter[] { _airdropCollision });
            return entity;
        }
        public Entity crateRad(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[] { "script_model", new Parameter(origin) });
            entity.Call("setmodel", new Parameter[] { "com_pallet_2" });
            entity.SetField("angles", new Parameter(angles));
            entity.Call(0x8249, new Parameter[] { _airdropCollision });
            return entity;
        }
        public Entity crateVill(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[] { "script_model", new Parameter(origin) });
            entity.Call("setmodel", new Parameter[] { "com_pallet" });
            entity.SetField("angles", new Parameter(angles));
            entity.Call(0x8249, new Parameter[] { _airdropCollision });
            return entity;
        }

        public void lockYap(Vector3 baslangic, Vector3 bitis)
        {
            float num = baslangic.DistanceTo(bitis);
            int num2 = (int)Math.Ceiling(num / 70f);
            Vector3 vector = new Vector3((baslangic.X - bitis.X) / (float)num2, (baslangic.Y - bitis.Y) / (float)num2, (baslangic.Z - bitis.Z) / (float)num2);
            Vector3 vector2 = Call<Vector3>("vectortoangles", new Parameter[1]
            {
    new Parameter(baslangic - bitis)
            });
            Vector3 angles = new Vector3(vector2.X, vector2.Y, vector2.Z);
            for (int i = 0; i <= num2; i++)
            {
                vitrinaSeysi(bitis + vector * i, angles);
            }
        }
        public Entity vitrinaSeysi(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(origin)
            });
            entity.Call("setmodel", "storefront_awning01"); //storefront_awning01 red prague_awning01_burgundy
            entity.SetField("angles", new Parameter(angles));
            entity.Call(33353, _airdropCollision);
            return entity;
        }
        public Entity wtYap(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_water_tank2");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity wtsYap(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_water_tank2_stand");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity wallTwo(Vector3 start, Vector3 end)
        {
            float num = new Vector3(start.X, start.Y, 0f).DistanceTo(new Vector3(end.X, end.Y, 0f));
            float num2 = new Vector3(0f, 0f, start.Z).DistanceTo(new Vector3(0f, 0f, end.Z));
            int num3 = (int)Math.Round(num / 55f, 0);
            int num4 = (int)Math.Round(num2 / 30f, 0);
            Vector3 vector = end - start;
            Vector3 vector2 = new Vector3(vector.X / (float)num3, vector.Y / (float)num3, vector.Z / (float)num4);
            float num5 = vector2.X / 4f;
            float num6 = vector2.Y / 4f;
            Vector3 vector3 = Call<Vector3>("vectortoangles", new Parameter[1]
            {
    new Parameter(vector)
            });
            vector3 = new Vector3(0f, vector3.Y, 90f);
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_origin",
    new Parameter(new Vector3((start.X + end.X) / 2f, (start.Y + end.Y) / 2f, (start.Z + end.Z) / 2f))
            });
            for (int i = 0; i < num4; i++)
            {
                Entity entity2 = wallTwo2(start + new Vector3(num5, num6, 10f) + new Vector3(0f, 0f, vector2.Z) * i, vector3);
                entity2.Call("enablelinkto");
                entity2.Call("linkto", entity);
                for (int j = 0; j < num3; j++)
                {
                    entity2 = wallTwo2(start + new Vector3(vector2.X, vector2.Y, 0f) * j + new Vector3(0f, 0f, 10f) + new Vector3(0f, 0f, vector2.Z) * i, vector3);
                    entity2.Call("enablelinkto");
                    entity2.Call("linkto", entity);
                }
                entity2 = wallTwo2(new Vector3(end.X, end.Y, start.Z) + new Vector3(num5 * -1f, num6 * -1f, 10f) + new Vector3(0f, 0f, vector2.Z) * i, vector3);
                entity2.Call("enablelinkto");
                entity2.Call("linkto", entity);
            }
            return entity;
        }

        public Entity wallTwo2(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(origin)
            });
            entity.Call("setmodel", "com_pallet_2");
            entity.SetField("angles", new Parameter(angles));
            entity.Call(33353, _airdropCollision);
            return entity;
        }
        public void hpipe(Vector3 baslangic, Vector3 bitis)
        {
            float num = baslangic.DistanceTo(bitis);
            int num2 = (int)Math.Ceiling(num / 70f);
            Vector3 vector = new Vector3((baslangic.X - bitis.X) / (float)num2, (baslangic.Y - bitis.Y) / (float)num2, (baslangic.Z - bitis.Z) / (float)num2);
            Vector3 vector2 = Call<Vector3>("vectortoangles", new Parameter[1]
            {
    new Parameter(baslangic - bitis)
            });
            Vector3 angles = new Vector3(vector2.X, vector2.Y, vector2.Z);
            for (int i = 0; i <= num2; i++)
            {
                hiddenPipe(bitis + vector * i, angles);
            }
        }
        public Entity hiddenPipe(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(origin)
            });
            //entity.Call("setmodel", "berlin_com_plasticcase_green_big_ru_dirt");
            entity.SetField("angles", new Parameter(angles));
            entity.Call(33353, _airdropCollision);
            return entity;
        }
        public void terYap(Vector3 baslangic, Vector3 bitis)
        {
            float num = baslangic.DistanceTo(bitis);
            int num2 = (int)Math.Ceiling(num / 70f);
            Vector3 vector = new Vector3((baslangic.X - bitis.X) / (float)num2, (baslangic.Y - bitis.Y) / (float)num2, (baslangic.Z - bitis.Z) / (float)num2);
            Vector3 vector2 = Call<Vector3>("vectortoangles", new Parameter[1]
            {
    new Parameter(baslangic - bitis)
            });
            Vector3 angles = new Vector3(vector2.X, vector2.Y, vector2.Z);
            for (int i = 0; i <= num2; i++)
            {
                terSeysi(bitis + vector * i, angles);
            }
        }
        public Entity terSeysi(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(origin)
            });
            entity.Call("setmodel", "com_pipe_4x96_gas");
            entity.SetField("angles", new Parameter(angles));
            entity.Call(33353, _airdropCollision);
            return entity;
        }
        public Entity ac130(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "vehicle_ac130_coop");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity airCond(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "ny_rooftop_ac_unit");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity airCond2(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "berlin_roof_ventbox");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity barrierLam(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_barrier_tall1");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity roofBra(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "afr_village_wood_support_02");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity crateRad1(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_pallet_2_snow");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity truckRad(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "vehicle_bm21_mobile_bed_castle_destructible");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity crateBoot(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_pallet_2");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity crateV1(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_pallet");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity palm(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "pb_front_gate"); //props_common_fence_old_01 
            entity.SetField("angles", v);
            return entity;
        }
        public Entity trees(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "foliage_cod5_tree_jungle_03_animated");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity floorBak(Vector3 corner1, Vector3 corner2)
        {
            float width = corner1.X - corner2.X;
            if (width < 0) width = width * -1;
            float length = corner1.Y - corner2.Y;
            if (length < 0) length = length * -1;

            int bwide = (int)Math.Round(width / 55, 0);
            int blength = (int)Math.Round(length / 30, 0);
            Vector3 C = corner2 - corner1;
            Vector3 A = new Vector3(C.X / bwide, C.Y / blength, 0);
            Entity center = SpawnLimited("script_origin", new Parameter(new Vector3(
                (corner1.X + corner2.X) / 2, (corner1.Y + corner2.Y) / 2, corner1.Z)));
            for (int i = 0; i < bwide; i++)
            {
                for (int j = 0; j < blength; j++)
                {
                    Entity crate = floorMog(corner1 + (new Vector3(A.X, 0, 0) * i) + (new Vector3(0, A.Y, 0) * j), new Vector3(0, 0, 0));
                    crate.Call("enablelinkto");
                    crate.Call("linkto", center);
                }
            }
            return center;
        }
        public Entity floorMog(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(origin)
            });

            entity.Call("setmodel", "berlin_com_plasticcase_green_big_ru_dirt");
            entity.SetField("angles", new Parameter(angles));
            entity.Call(33353, _airdropCollision);
            return entity;
        }
        public void PipeYap(Vector3 baslangic, Vector3 bitis)
        {
            float num = baslangic.DistanceTo(bitis);
            int num2 = (int)Math.Ceiling(num / 70f);
            Vector3 vector = new Vector3((baslangic.X - bitis.X) / (float)num2, (baslangic.Y - bitis.Y) / (float)num2, (baslangic.Z - bitis.Z) / (float)num2);
            Vector3 vector2 = Call<Vector3>("vectortoangles", new Parameter[1]
            {
    new Parameter(baslangic - bitis)
            });
            Vector3 angles = new Vector3(vector2.X, vector2.Y, vector2.Z);
            for (int i = 0; i <= num2; i++)
            {
                pipeSeysi(bitis + vector * i, angles);
            }
        }
        public Entity pipeSeysi(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(origin)
            });
            entity.Call("setmodel", "com_pipe_8x128_metal_rusted");
            entity.SetField("angles", new Parameter(angles));
            entity.Call(33353, _airdropCollision);
            return entity;
        }

        public void suntaYap0(Vector3 baslangic, Vector3 bitis)
        {
            float num = baslangic.DistanceTo(bitis);
            int num2 = (int)Math.Ceiling(num / 70f);
            Vector3 vector = new Vector3((baslangic.X - bitis.X) / (float)num2, (baslangic.Y - bitis.Y) / (float)num2, (baslangic.Z - bitis.Z) / (float)num2);
            Vector3 vector2 = Call<Vector3>("vectortoangles", new Parameter[1]
            {
    new Parameter(baslangic - bitis)
            });
            Vector3 angles = new Vector3(vector2.X, vector2.Y, vector2.Z);
            wToConsole(num2 + " " + num);
            for (int i = 0; i <= num2; i++)
            {
                pipeSeysi(bitis + vector * i, angles);
            }
        }

        public Entity suntaSeysi(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(origin)
            });
            entity.Call("setmodel", "ch_corkboard_woodtrim_4x8");
            entity.SetField("angles", new Parameter(angles));
            entity.Call(33353, _airdropCollision);
            return entity;
        }

        public Entity suntaYap(Vector3 corner1, Vector3 corner2)
        {
            float num = corner1.X - corner2.X;
            if (num < 0f)
            {
                num *= -1f;
            }
            float num2 = corner1.Y - corner2.Y;
            if (num2 < 0f)
            {
                num2 *= -1f;
            }
            int num3 = (int)Math.Round(num / 95f, 0);
            int num4 = (int)Math.Round(num2 / 45.711f);
            Vector3 vector = corner2 - corner1;
            Vector3 vector2 = new Vector3(vector.X / (float)num3, vector.Y / (float)num4, 0f);
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_origin",
    new Parameter(new Vector3((corner1.X + corner2.X) / 2f, (corner1.Y + corner2.Y) / 2f, corner1.Z))
            });
            for (int i = 0; i < num3; i++)
            {
                for (int j = 0; j < num4; j++)
                {
                    Entity entity2 = suntaSeysi(corner1 + new Vector3(vector2.X, 0f, 0f) * i + new Vector3(0f, vector2.Y, 0f) * j, new Vector3(0f, 0f, 90f));
                    entity2.Call("enablelinkto");
                    entity2.Call("linkto", entity);
                }
            }
            return entity;
        }

        public Entity dome0(float x, float y, float z)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Vector3(x, y, z)
            });
            entity.Call("setmodel", "bc_military_comm_tower");
            entity.SetField("angles", new Vector3(0f, 90f, 0f));
            return entity;
        }

        private void fxRed(float x, float y, float z)
        {
            int v = Fx("misc/flare_ambient");
            Entity v2 = SpawnFxLimited(new Parameter[2]
            {
    v,
    new Vector3(x, y, z)
            });
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
        }
        private void smokePar(float x, float y, float z)
        {
            int v = Fx("smoke/chimney_smoke_large_mp");
            Entity v2 = SpawnFxLimited(new Parameter[2]
        {
    v,
    new Vector3(x, y, z)
        });
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
        }
        private void smokePar1(float x, float y, float z)
        {
            int v = Fx("dust/room_dust_200_z150_mp");
            Entity v2 = SpawnFxLimited(new Parameter[2]
        {
    v,
    new Vector3(x, y, z)
        });
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
        }
        private void firePar(float x, float y, float z)
        {
            int v = Fx("fire/firelp_med_pm_cheap");
            Entity v2 = SpawnFxLimited(new Parameter[2]
        {
    v,
    new Vector3(x, y, z)
        });
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
        }
        private void firePar1(float x, float y, float z)
        {
            int v = Fx("fire/building_hole_embers_mp");
            Entity v2 = SpawnFxLimited(new Parameter[2]
        {
    v,
    new Vector3(x, y, z)
        });
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
        }
        private void fireSea(float x, float y, float z)
        {
            int v = Fx("fire/car_fire_mp");
            Entity v2 = SpawnFxLimited(new Parameter[2]
        {
    v,
    new Vector3(x, y, z)
        });
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
        }

        public Entity duvarKoy(Vector3 start, Vector3 end)
        {
            float num = new Vector3(start.X, start.Y, 0f).DistanceTo(new Vector3(end.X, end.Y, 0f));
            float num2 = new Vector3(0f, 0f, start.Z).DistanceTo(new Vector3(0f, 0f, end.Z));
            int num3 = (int)Math.Round(num / 55f, 0);
            int num4 = (int)Math.Round(num2 / 30f, 0);
            Vector3 vector = end - start;
            Vector3 vector2 = new Vector3(vector.X / (float)num3, vector.Y / (float)num3, vector.Z / (float)num4);
            float num5 = vector2.X / 4f;
            float num6 = vector2.Y / 4f;
            Vector3 vector3 = Call<Vector3>("vectortoangles", new Parameter[1]
            {
    new Parameter(vector)
            });
            vector3 = new Vector3(0f, vector3.Y, 90f);
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_origin",
    new Parameter(new Vector3((start.X + end.X) / 2f, (start.Y + end.Y) / 2f, (start.Z + end.Z) / 2f))
            });
            for (int i = 0; i < num4; i++)
            {
                Entity entity2 = dıvarSeyi(start + new Vector3(num5, num6, 10f) + new Vector3(0f, 0f, vector2.Z) * i, vector3);
                entity2.Call("enablelinkto");
                entity2.Call("linkto", entity);
                for (int j = 0; j < num3; j++)
                {
                    entity2 = dıvarSeyi(start + new Vector3(vector2.X, vector2.Y, 0f) * j + new Vector3(0f, 0f, 10f) + new Vector3(0f, 0f, vector2.Z) * i, vector3);
                    entity2.Call("enablelinkto");
                    entity2.Call("linkto", entity);
                }
                entity2 = dıvarSeyi(new Vector3(end.X, end.Y, start.Z) + new Vector3(num5 * -1f, num6 * -1f, 10f) + new Vector3(0f, 0f, vector2.Z) * i, vector3);
                entity2.Call("enablelinkto");
                entity2.Call("linkto", entity);
            }
            return entity;
        }

        public Entity dıvarSeyi(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(origin)
            });
            entity.Call("setmodel", "com_plasticcase_trap_friendly");
            entity.SetField("angles", new Parameter(angles));
            entity.Call(33353, _airdropCollision);
            return entity;
        }

        public void tp(Vector3 enter, Vector3 exit)
        {
            int v = Fx("misc/flare_ambient");
            Entity v2 = SpawnFxLimited(new Parameter[2]
            {
    v,
    enter
            });
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            Call("triggerfx", v2);
            int v3 = Fx("misc/flare_ambient_green");
            Entity v4 = SpawnFxLimited(new Parameter[2]
            {
    v3,
    exit
            });
            Call("triggerfx", v4);
            Call("triggerfx", v4);
            Call("triggerfx", v4);
            Call("triggerfx", v4);
            Call("triggerfx", v4);
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(enter)
            });
            entity.Call("setModel", "weapon_light_stick_tactical_bombsquad");
            Entity entity2 = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(exit)
            });
            entity2.Call("setModel", "mil_emergency_flare_mp");
            // Objective ids are 0..31: "31 - curObjID++" went negative after 32 teleports
            // (script error) and overlapped with Zipline's ids.
            int v5 = Guards.NextObjectiveId();
            if (v5 >= 0)
            {
                Call(431, v5, "active");
                Call(435, v5, new Parameter(entity.Origin));
                Call(434, v5, "cardicon_cod4");
            }
            OnInterval(100, delegate
            {
                foreach (Entity player in base.Players)
                {
                    if (player.Origin.DistanceTo(enter) <= 50f)
                    {
                        player.Call("setorigin", new Parameter(exit));
                    }
                }
                return true;
            });
        }

        public void htp(Vector3 enter, Vector3 exit)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(enter)
            });
            entity.Call("setModel", "weapon_scavenger_grenadebag");
            Entity entity2 = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(exit)
            });
            entity2.Call("setModel", "");
            OnInterval(100, delegate
            {
                foreach (Entity player in base.Players)
                {
                    if (player.Origin.DistanceTo(enter) <= 50f)
                    {
                        player.Call("setorigin", new Parameter(exit));
                    }
                }
                return true;
            });
        }
        public void tpp(Vector3 enter, Vector3 exit)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(enter)
            });
            // Objective ids are 0..31: "31 - curObjID++" went negative after 32 teleports
            // (script error) and overlapped with Zipline's ids.
            int v5 = Guards.NextObjectiveId();
            if (v5 >= 0)
            {
                Call(431, v5, "active");
                Call(435, v5, new Parameter(entity.Origin));
                Call(434, v5, "cardicon_cod4");
            }
            entity.Call("setModel", getAlliesFlagModel(mapAdi));
            Entity entity2 = SpawnLimited(new Parameter[2]

            {
    "script_model",
    new Parameter(exit)
            });
            entity2.Call("setModel", "");
            OnInterval(100, delegate
            {
                foreach (Entity player in base.Players)
                {
                    if (player.Origin.DistanceTo(enter) <= 50f)
                    {
                        player.Call("setorigin", new Parameter(exit));
                    }
                }
                return true;
            });
        }
        public void htpPl(Vector3 enter, Vector3 exit)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(enter)
            });
            entity.Call("setModel", ""); //food_soda_single01
            Entity entity2 = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(exit)
            });
            entity2.Call("setModel", "");
            OnInterval(100, delegate
            {
                foreach (Entity player in base.Players)
                {
                    if (player.Origin.DistanceTo(enter) <= 50f)
                    {
                        player.Call("setorigin", new Parameter(exit));
                    }
                }
                return true;
            });
        }

        public Entity seatown0(float x, float y, float z)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Vector3(x, y, z)
            });
            entity.Call("setmodel", "foliage_drygrass_smallsquareclump");
            entity.SetField("angles", new Vector3(0f, 90f, 0f));
            return entity;
        }

        public Entity grass1(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "pipes_metal_vert_128_brick_blue01");
            entity.SetField("angles", v);
            return entity;
        }

        public Entity grass2(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "foliage_afr_grass_tallcluster_01a");
            entity.SetField("angles", v);
            return entity;
        }

        public Entity grass3(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "foliage_grass_flowerplants_squareclump");
            entity.SetField("angles", v);
            return entity;
        }

        public Entity res(float x, float y, float z)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Vector3(x, y, z)
            });
            entity.Call("setmodel", "ac_prs_mon_eiffel_tower");
            entity.SetField("angles", new Vector3(0f, 0f, 0f));
            return entity;
        }

        public void woodYap(Vector3 baslangic, Vector3 bitis)
        {
            float num = baslangic.DistanceTo(bitis);
            int num2 = (int)Math.Ceiling(num / 70f);
            Vector3 vector = new Vector3((baslangic.X - bitis.X) / (float)num2, (baslangic.Y - bitis.Y) / (float)num2, (baslangic.Z - bitis.Z) / (float)num2);
            Vector3 vector2 = Call<Vector3>("vectortoangles", new Parameter[1]
            {
    new Parameter(baslangic - bitis)
            });
            Vector3 angles = new Vector3(vector2.X, vector2.Y, 90f);
            for (int i = 0; i <= num2; i++)
            {
                woodSeysi(bitis + vector * i, angles);
            }
        }

        public Entity woodSeysi(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(origin)
            });
            entity.Call("setmodel", "wood_plank1");
            entity.SetField("angles", new Parameter(angles));
            entity.Call(33353, _airdropCollision);
            return entity;
        }

        public Entity bakara(float x, float y, float z)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Vector3(x, y, z)
            });
            entity.Call("setmodel", "com_tower_crane");
            entity.SetField("angles", new Vector3(0f, 0f, 0f));
            return entity;
        }

        public void hRamp(Vector3 top, Vector3 bottom)
        {
            float num = top.DistanceTo(bottom);
            int num2 = (int)Math.Ceiling(num / 30f);
            Vector3 vector = new Vector3((top.X - bottom.X) / (float)num2, (top.Y - bottom.Y) / (float)num2, (top.Z - bottom.Z) / (float)num2);
            Vector3 vector2 = Call<Vector3>("vectortoangles", new Parameter[1]
            {
    new Parameter(top - bottom)
            });
            Vector3 angles = new Vector3(vector2.Z, vector2.Y + 90f, vector2.X);
            for (int i = 0; i <= num2; i++)
            {
                hrampa0(bottom + vector * i, angles);
            }
        }

        public Entity hrampa0(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(origin)
            });
            entity.SetField("angles", new Parameter(angles));
            entity.Call(33353, _airdropCollision);
            return entity;
        }

        public Entity hwall(Vector3 start, Vector3 end)
        {
            float num = new Vector3(start.X, start.Y, 0f).DistanceTo(new Vector3(end.X, end.Y, 0f));
            float num2 = new Vector3(0f, 0f, start.Z).DistanceTo(new Vector3(0f, 0f, end.Z));
            int num3 = (int)Math.Round(num / 55f, 0);
            int num4 = (int)Math.Round(num2 / 30f, 0);
            Vector3 vector = end - start;
            Vector3 vector2 = new Vector3(vector.X / (float)num3, vector.Y / (float)num3, vector.Z / (float)num4);
            float num5 = vector2.X / 4f;
            float num6 = vector2.Y / 4f;
            Vector3 vector3 = Call<Vector3>("vectortoangles", new Parameter[1]
            {
    new Parameter(vector)
            });
            vector3 = new Vector3(0f, vector3.Y, 90f);
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_origin",
    new Parameter(new Vector3((start.X + end.X) / 2f, (start.Y + end.Y) / 2f, (start.Z + end.Z) / 2f))
            });
            for (int i = 0; i < num4; i++)
            {
                Entity entity2 = hdıvar0(start + new Vector3(num5, num6, 10f) + new Vector3(0f, 0f, vector2.Z) * i, vector3);
                entity2.Call("enablelinkto");
                entity2.Call("linkto", entity);
                for (int j = 0; j < num3; j++)
                {
                    entity2 = hdıvar0(start + new Vector3(vector2.X, vector2.Y, 0f) * j + new Vector3(0f, 0f, 10f) + new Vector3(0f, 0f, vector2.Z) * i, vector3);
                    entity2.Call("enablelinkto");
                    entity2.Call("linkto", entity);
                }
                entity2 = hdıvar0(new Vector3(end.X, end.Y, start.Z) + new Vector3(num5 * -1f, num6 * -1f, 10f) + new Vector3(0f, 0f, vector2.Z) * i, vector3);
                entity2.Call("enablelinkto");
                entity2.Call("linkto", entity);
            }
            return entity;
        }

        public Entity hdıvar0(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(origin)
            });
            entity.SetField("angles", new Parameter(angles));
            entity.Call(33353, _airdropCollision);
            return entity;
        }

        public Entity crate64Rad(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "ch_crate64x64"); //cliffhanger_fence_orange
            entity.SetField("angles", v);
            return entity;
        }
        public Entity propaneLam(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_propane_tank02"); //cliffhanger_fence_orange me_construction_dumpster_close com_industrialtrashbin com_propane_tank02
            entity.SetField("angles", v);
            return entity;
        }
        public Entity trashCont(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setModel", getTrashCont(mapAdi));
            entity.SetField("angles", v);
            return entity;
        }
        public Entity ladderRad(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_water_tank1_ladder");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity ladderDom(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_steel_ladder2");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity lampPar(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "paris_street_lamp_freestanding_03");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity lampPl(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "berlin_lamp_post_sidewalk_01");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity treeUnd(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "ug_oak_tree"); //ch_crate48x64
            entity.SetField("angles", v);
            return entity;
        }

        public Entity metallAw(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "berlin_hotel_metalawning_03");
            entity.SetField("angles", v);
            return entity;
        }

        public Entity gerilimHatti(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_powerline_tower");
            entity.SetField("angles", v);
            return entity;
        }

        public Entity barier(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_barrier_tall1");
            entity.SetField("angles", v);
            return entity;
        }

        private void kirmiziFX(Vector3 vek)
        {
            int v = Fx("misc/flare_ambient");
            Entity v2 = SpawnFxLimited(new Parameter[2]
            {
    v,
    vek
            });
            Call("triggerfx", v2);
        }

        private void yesilFX(Vector3 vek)
        {
            int v = Fx("misc/flare_ambient_green");
            Entity v2 = SpawnFxLimited(new Parameter[2]
            {
    v,
    vek
            });
            Call("triggerfx", v2);
        }

        private void alevFX(Vector3 vek)
        {
            int v = Fx("fire/firelp_med_pm");
            Entity v2 = SpawnFxLimited(new Parameter[2]
            {
    v,
    vek
            });
            Call("triggerfx", v2);
        }

        private void smokeFX(Vector3 vek)
        {
            int v = Fx("smoke/thin_black_smoke_s_fast");
            Entity v2 = SpawnFxLimited(new Parameter[2]
            {
    v,
    vek
            });
            Call("triggerfx", v2);
        }
        private void infCardiconU(Vector3 vek)
        {
            int v = Guards.NextObjectiveId();
            if (v < 0)
                return;
            Call("objective_state", v, "active");
            Call("objective_position", v, vek);
            Call("objective_icon", v, "cardicon_biohazard");
        }

        public Entity blackOver(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "ny_manhattan_building_wall_05_top"); //ny_manhattan_building_wall_05_top
            entity.SetField("angles", v);
            return entity;
        }

        public Entity chairQad(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "dub_restaurant_chair_01");
            entity.SetField("angles", v);
            return entity;
        }

        public Entity windTower(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "qad_vista_windtower_02a"); //qad_fence_glass qad_vista_windtower_02
            entity.SetField("angles", v);
            return entity;
        }

        public void Pipe0Yap(Vector3 baslangic, Vector3 bitis)
        {
            float num = baslangic.DistanceTo(bitis);
            int num2 = (int)Math.Ceiling(num / 60f);
            Vector3 vector = new Vector3((baslangic.X - bitis.X) / (float)num2, (baslangic.Y - bitis.Y) / (float)num2, (baslangic.Z - bitis.Z) / (float)num2);
            Vector3 vector2 = Call<Vector3>("vectortoangles", new Parameter[1]
            {
    new Parameter(baslangic - bitis)
            });
            Vector3 angles = new Vector3(vector2.X, vector2.Y, vector2.Z);
            for (int i = 0; i <= num2; i++)
            {
                pipe0Seysi(bitis + vector * i, angles);
            }
        }

        public Entity pipe0Seysi(Vector3 origin, Vector3 angles)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    new Parameter(origin)
            });
            entity.Call("setmodel", "com_pipe_4x256_single_metal");
            entity.SetField("angles", new Parameter(angles));
            entity.Call(33353, _airdropCollision);
            return entity;
        }

        public Entity hfKoy(Vector3 corner1, Vector3 corner2)
        {
            float num = corner1.X - corner2.X;
            if (num < 0f)
            {
                num *= -1f;
            }
            float num2 = corner1.Y - corner2.Y;
            if (num2 < 0f)
            {
                num2 *= -1f;
            }
            int num3 = (int)Math.Round(num / 50f, 0);
            int num4 = (int)Math.Round(num2 / 30f, 0);
            Vector3 vector = corner2 - corner1;
            Vector3 vector2 = new Vector3(vector.X / (float)num3, vector.Y / (float)num4, 0f);
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_origin",
    new Parameter(new Vector3((corner1.X + corner2.X) / 2f, (corner1.Y + corner2.Y) / 2f, corner1.Z))
            });
            for (int i = 0; i < num3; i++)
            {
                for (int j = 0; j < num4; j++)
                {
                    Entity entity2 = hrampa0(corner1 + new Vector3(vector2.X, 0f, 0f) * i + new Vector3(0f, vector2.Y, 0f) * j, new Vector3(0f, 0f, 0f));
                    entity2.Call("enablelinkto");
                    entity2.Call("linkto", entity);
                }
            }
            return entity;
        }

        public Entity wpYap(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "afr_corrugated_metal8x8");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity wbB(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "afr_corrugated_metal2x8");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity boatAgr(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_boat_fishing_1");
            entity.SetField("angles", v);
            return entity;
        }

        public Entity YelbusBurn(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "vehicle_berlin_bus_static_open"); //vehicle_bus_destructible_mp
            entity.SetField("angles", v);
            return entity;
        }
        public Entity lg3(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "foliage_grass_128_square");
            entity.SetField("angles", v);
            return entity;
        }

        public Entity wp0Yap(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "ug_crate_48x64");
            entity.SetField("angles", v);
            return entity;
        }

        public Entity tow0Yap(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "ug_machinery_cellphone_tower");
            entity.SetField("angles", v);
            return entity;
        }

        public Entity fenceUnd(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "fence_metal_fancy_01"); //fence_metal_fancy_01  payback_sstorm_fence_chainlink (Высокий) me_iron_gate высокой жел забор
            entity.SetField("angles", v);
            return entity;
        }
        public Entity fenceUnd1(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "payback_sstorm_fence_chainlink"); //fence_metal_fancy_01  payback_sstorm_fence_chainlink (Высокий) me_iron_gate высокой жел забор
            entity.SetField("angles", v);
            return entity;
        }
        public Entity fenceUnd2(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "ny_barrier_pedestrian_01"); //ny_barrier_pedestrian_01 fence_metal_fancy_01  payback_sstorm_fence_chainlink (Высокий) me_iron_gate высокой жел забор
            entity.SetField("angles", v);
            return entity;
        }

        public Entity awYap(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "paris_awning_02");
            entity.SetField("angles", v);
            return entity;
        }

        public Entity metalYap(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "intro_props_signs_25");
            entity.SetField("angles", v);
            return entity;
        }

        public Entity crateYap(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "ch_crate48x64");
            entity.SetField("angles", v);
            return entity;
        }
        public Entity airCond3(Vector3 vek, Vector3 v)
        {
            Entity entity = SpawnLimited(new Parameter[2]
            {
    "script_model",
    vek
            });
            entity.Call("setmodel", "com_ex_airconditioner");
            entity.SetField("angles", v);
            return entity;
        }
        private Vector3 parseVec3(string vec3)
        {
            vec3 = vec3.Replace(" ", string.Empty);
            if (!vec3.StartsWith("(") || !vec3.EndsWith(")"))
            {
                throw new IOException("Wrong Edit Detected!");
            }
            vec3 = vec3.Replace("(", string.Empty);
            vec3 = vec3.Replace(")", string.Empty);
            string[] array = vec3.Split(',');
            if (array.Length < 3)
            {
                throw new IOException("Wrong Edit Detected!");
            }
            // InvariantCulture: on a Russian-locale server "123.45" threw and no map edits loaded.
            System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
            return new Vector3(float.Parse(array[0], inv), float.Parse(array[1], inv), float.Parse(array[2], inv));
        }

        private void ayarDosya()
        {
            // Was a hard-coded "2084" (printed to the log). A new file now gets a random password;
            // read it from admins.txt.
            string newPassword = new Random().Next(100000, 1000000).ToString();
            string[] t = new string[] { "[Password]=" + newPassword };
            if (!Directory.Exists(anaDizin))
            {
                Directory.CreateDirectory(anaDizin);
            }
            if (!Directory.Exists(anaDizin + "\\maps"))
            {
                Directory.CreateDirectory(anaDizin + "\\maps");
            }
            // sifre used to stay null in both branches below, and "!mapedit" + null == "!mapedit"
            // let anyone log in with "!mapedit <anything>".
            if (!File.Exists(editorDosyasiDizin))
            {
                File.Create(editorDosyasiDizin).Close();
                File.WriteAllLines(editorDosyasiDizin, t);
                sifre = newPassword;
            }
            else if (dosyaBos(editorDosyasiDizin))
            {
                File.Delete(editorDosyasiDizin);
                File.Create(editorDosyasiDizin).Close();
                File.WriteAllLines(editorDosyasiDizin, t);
                sifre = newPassword;
            }
            else
            {
                string[] x = File.ReadAllLines(editorDosyasiDizin);
                char[] sperate = new char[] { '=' };
                foreach (var s in x)
                {
                    if (s.StartsWith("[Password]="))
                        sifre = s.Split(sperate)[1];
                }

            }
        }

        public int satirlar(string dizin)
        {
            List<string> list = new List<string>();
            using (StreamReader streamReader = new StreamReader(dizin))
            {
                string item;
                while ((item = streamReader.ReadLine()) != null)
                {
                    list.Add(item);
                }
            }
            string[] array = list.ToArray();
            return array.Length;
        }

        public bool dosyaBos(string dizin)
        {
            if (satirlar(dizin) > 0)
            {
                return false;
            }
            return true;
        }

        private void wToConsole(string s)
        {
            EDITOR(s);
        }

        private void EDITOR(string s)
        {
            Log.Write(LogLevel.All, s);
        }


        public Entity spawnCrate(Vector3 origin, Vector3 angles)
        {
            Entity ent = SpawnLimited("script_model", new Parameter(origin));

            StreamReader sr = new StreamReader("model.txt");
            var read = sr.ReadLine();

            ent.Call("setmodel", read);
            sr.Close();


            ent.SetField("angles", new Parameter(angles));
            ent.Call(33353, _airdropCollision); // clonebrushmodeltoscriptmodel
            return ent;
        }
        public override void OnSay(Entity player, string playerName, string text)
        {
            /*System.IO.StreamWriter sw = new System.IO.StreamWriter("DUMP.txt");

            for (int i = 0; i < 2048; i++)
            {
                Entity ent = Entity.GetEntity(i);
                if (player.Origin.DistanceTo(ent.Origin) < 512)
                    sw.WriteLine(ent.GetField<string>("model"));
            }

            sw.Close();*/

            string[] array = text.Split(' ');
            // Empty/missing password = login disabled. array[1] used to throw on a bare "!mapedit".
            bool passwordSet = !string.IsNullOrEmpty(sifre);
            if (passwordSet && ((array[0] == "!mapedit" && array.Length > 1 && array[1] == sifre) || (array[0] == "!mapedit" + sifre)))
            {
                player.Call("iprintlnbold", "^2You succesfully loged in");
                player.SetField("samosifre", "1");
            }
            /*if (array[0] == "model")
            {
                if (array[1] == null || array[1] == "")
                    return;
                Call("precachemodel", array[1]);
                Entity ent = SpawnLimited("script_model", new Parameter(player.Origin));
                ent.Call("setmodel", array[1]);
                ent.SetField("angles", new Parameter(player.GetField<Vector3>("angles")));

                player.Call("iprintlnbold", "SET: " + player.Origin);
                endx = player.Origin.X;
                endy = player.Origin.Y;
                endz = player.Origin.Z;
                creating = false;
                File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "model:" + array[1] + "; (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");

            }*/
            if (array[0] == "!vitrina" && !creating)
            {
                if (mapAdi == "mp_alpha")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        player.Call("iprintlnbold", "START SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        creating = true;
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in CARBON");
                }
            }
            else if (array[0] == "!vitrina" && creating)
            {
                if (mapAdi == "mp_alpha")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        player.Call("iprintlnbold", "END SET: " + player.Origin);
                        endx = player.Origin.X;
                        endy = player.Origin.Y;
                        endz = player.Origin.Z;
                        creating = false;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "vitrina: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in CARBON");
                }
            }
            if (array[0] == "!wt" && !creating)
            {
                if (mapAdi == "mp_mogadishu")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "wt: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in BAKAARA");
                }
            }
            if (array[0] == "!wts" && !creating)
            {
                if (mapAdi == "mp_mogadishu")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "wts: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in BAKAARA");
                }
            }
            if (array[0] == "!wall2" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "START SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    creating = true;
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            else if (array[0] == "!wall2" && creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "END SET: " + player.Origin);
                    endx = player.Origin.X;
                    endy = player.Origin.Y;
                    endz = player.Origin.Z;
                    creating = false;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "wall2: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!hpipe" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "START SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    creating = true;
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            else if (array[0] == "!hpipe" && creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "END SET: " + player.Origin);
                    endx = player.Origin.X;
                    endy = player.Origin.Y;
                    endz = player.Origin.Z;
                    creating = false;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "hpipe: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!pipeTer" && !creating)
            {
                if (mapAdi == "mp_terminal_cls")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        player.Call("iprintlnbold", "START SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        creating = true;
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in CARBON");
                }
            }
            else if (array[0] == "!pipeTer" && creating)
            {
                if (mapAdi == "mp_terminal_cls")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        player.Call("iprintlnbold", "END SET: " + player.Origin);
                        endx = player.Origin.X;
                        endy = player.Origin.Y;
                        endz = player.Origin.Z;
                        creating = false;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "pipeTer: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in CARBON");
                }
            }
            if (array[0] == "!turret" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "turret: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!one" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "one: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!oneGreen" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "oneGreen: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!hone" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "hone: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!pharmacy" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "pharmacy: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!airCond3" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "airCond3: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!crater" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "crater: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!cratev" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "cratev: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!cratev1" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "cratev1: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!flb" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "START SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    creating = true;
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            else if (array[0] == "!flb" && creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "END SET: " + player.Origin);
                    endx = player.Origin.X;
                    endy = player.Origin.Y;
                    endz = player.Origin.Z;
                    creating = false;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "flb: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!trees" && !creating)
            {
                if (mapAdi == "mp_bravo")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector5 = default(Vector3);
                        vector5.X = 0f;
                        vector5.Y = player.GetField<Vector3>("angles").Y;
                        vector5.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector5.X;
                        endy = vector5.Y;
                        endz = vector5.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "trees: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!palm" && !creating)
            {
                if (mapAdi == "mp_bravo")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector5 = default(Vector3);
                        vector5.X = 0f;
                        vector5.Y = player.GetField<Vector3>("angles").Y;
                        vector5.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector5.X;
                        endy = vector5.Y;
                        endz = vector5.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "palm: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!ac130" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "ac130: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!airCond" && !creating)
            {
                if (mapAdi == "mp_seatown")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector15 = default(Vector3);
                        vector15.X = 0f;
                        vector15.Y = player.GetField<Vector3>("angles").Y;
                        vector15.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector15.X;
                        endy = vector15.Y;
                        endz = vector15.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "airCond: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in Seatown");
                }
            }
            if (array[0] == "!airCond2" && !creating)
            {
                if (mapAdi == "mp_seatown")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector15 = default(Vector3);
                        vector15.X = 0f;
                        vector15.Y = player.GetField<Vector3>("angles").Y;
                        vector15.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector15.X;
                        endy = vector15.Y;
                        endz = vector15.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "airCond2: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in Seatown");
                }
            }
            if (array[0] == "!barrierLam" && !creating)
            {
                if (mapAdi == "mp_lambeth")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector15 = default(Vector3);
                        vector15.X = 0f;
                        vector15.Y = player.GetField<Vector3>("angles").Y;
                        vector15.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector15.X;
                        endy = vector15.Y;
                        endz = vector15.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "barrierLam: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in Seatown");
                }
            }
            if (array[0] == "!roofBra" && !creating)
            {
                if (mapAdi == "mp_bravo")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector15 = default(Vector3);
                        vector15.X = 0f;
                        vector15.Y = player.GetField<Vector3>("angles").Y;
                        vector15.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector15.X;
                        endy = vector15.Y;
                        endz = vector15.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "roofBra: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in Seatown");
                }
            }
            if (array[0] == "!crater1" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "crater1: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!truckRad" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "truckRad: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!craterBoot" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "craterBoot: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!hwall" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "START SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    creating = true;
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            else if (array[0] == "!hwall" && creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "END SET: " + player.Origin);
                    endx = player.Origin.X;
                    endy = player.Origin.Y;
                    endz = player.Origin.Z;
                    creating = false;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "hwall: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!hf" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "START SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    creating = true;
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            else if (array[0] == "!hf" && creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "END SET: " + player.Origin);
                    endx = player.Origin.X;
                    endy = player.Origin.Y;
                    endz = player.Origin.Z;
                    creating = false;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "hf: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!hramp" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "START SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    creating = true;
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            else if (array[0] == "!hramp" && creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "END SET: " + player.Origin);
                    endx = player.Origin.X;
                    endy = player.Origin.Y;
                    endz = player.Origin.Z;
                    creating = false;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "hramp: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!wall" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "START SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    creating = true;
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            else if (array[0] == "!wall" && creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "END SET: " + player.Origin);
                    endx = player.Origin.X;
                    endy = player.Origin.Y;
                    endz = player.Origin.Z;
                    creating = false;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "wall: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!pipe" && !creating)
            {
                if (mapAdi == "mp_carbon")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        player.Call("iprintlnbold", "START SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        creating = true;
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in CARBON");
                }
            }
            else if (array[0] == "!pipe" && creating)
            {
                if (mapAdi == "mp_carbon")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        player.Call("iprintlnbold", "END SET: " + player.Origin);
                        endx = player.Origin.X;
                        endy = player.Origin.Y;
                        endz = player.Origin.Z;
                        creating = false;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "pipe: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in CARBON");
                }
            }
            if (array[0] == "!wood" && !creating)
            {
                if (mapAdi == "mp_mogadishu")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        player.Call("iprintlnbold", "START SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        creating = true;
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in BAAKARA");
                }
            }
            else if (array[0] == "!wood" && creating)
            {
                if (mapAdi == "mp_mogadishu")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        player.Call("iprintlnbold", "END SET: " + player.Origin);
                        endx = player.Origin.X;
                        endy = player.Origin.Y;
                        endz = player.Origin.Z;
                        creating = false;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "wood: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in BAAKARA");
                }
            }
            if (array[0] == "!hardboard" && !creating)
            {
                if (mapAdi == "mp_carbon")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        player.Call("iprintlnbold", "START SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        creating = true;
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in CARBON");
                }
            }
            else if (array[0] == "!hardboard" && creating)
            {
                if (mapAdi == "mp_carbon")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        player.Call("iprintlnbold", "END SET: " + player.Origin);
                        endx = player.Origin.X;
                        endy = player.Origin.Y;
                        endz = player.Origin.Z;
                        creating = false;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "hardboard: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in CARBON");
                }
            }
            if (array[0] == "!tp" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "START SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    creating = true;
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            else if (array[0] == "!tp" && creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "END SET: " + player.Origin);
                    endx = player.Origin.X;
                    endy = player.Origin.Y;
                    endz = player.Origin.Z;
                    creating = false;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "tp: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!htp" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "START SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    creating = true;
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            else if (array[0] == "!htp" && creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "END SET: " + player.Origin);
                    endx = player.Origin.X;
                    endy = player.Origin.Y;
                    endz = player.Origin.Z;
                    creating = false;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "htp: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!tpp" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "START SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    creating = true;
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            else if (array[0] == "!tpp" && creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "END SET: " + player.Origin);
                    endx = player.Origin.X;
                    endy = player.Origin.Y;
                    endz = player.Origin.Z;
                    creating = false;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "tpp: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!htpPl" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "START SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    creating = true;
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            else if (array[0] == "!htpPl" && creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    player.Call("iprintlnbold", "END SET: " + player.Origin);
                    endx = player.Origin.X;
                    endy = player.Origin.Y;
                    endz = player.Origin.Z;
                    creating = false;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "htpPl: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!a" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector = default(Vector3);
                    vector.X = 0f;
                    vector.Y = player.GetField<Vector3>("angles").Y;
                    vector.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector.X;
                    endy = vector.Y;
                    endz = vector.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "a: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!grass1" && !creating)
            {
                if (mapAdi == "mp_seatown")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector2 = default(Vector3);
                        vector2.X = 0f;
                        vector2.Y = player.GetField<Vector3>("angles").Y;
                        vector2.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector2.X;
                        endy = vector2.Y;
                        endz = vector2.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "grass1: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in SEATOWN");
                }
            }
            if (array[0] == "!grass3" && !creating)
            {
                if (mapAdi == "mp_seatown")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector3 = default(Vector3);
                        vector3.X = 0f;
                        vector3.Y = player.GetField<Vector3>("angles").Y;
                        vector3.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector3.X;
                        endy = vector3.Y;
                        endz = vector3.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "grass3: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in SEATOWN");
                }
            }
            if (array[0] == "!grass2" && !creating)
            {
                if (mapAdi == "mp_seatown")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector4 = default(Vector3);
                        vector4.X = 0f;
                        vector4.Y = player.GetField<Vector3>("angles").Y;
                        vector4.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector4.X;
                        endy = vector4.Y;
                        endz = vector4.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "grass2: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in SEATOWN");
                }
            }
            if (array[0] == "!crate64Rad" && !creating)
            {
                if (mapAdi == "mp_radar")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector5 = default(Vector3);
                        vector5.X = 0f;
                        vector5.Y = player.GetField<Vector3>("angles").Y;
                        vector5.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector5.X;
                        endy = vector5.Y;
                        endz = vector5.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "crate64Rad: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!propaneLam" && !creating)
            {
                if (mapAdi == "mp_lambeth")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector5 = default(Vector3);
                        vector5.X = 0f;
                        vector5.Y = player.GetField<Vector3>("angles").Y;
                        vector5.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector5.X;
                        endy = vector5.Y;
                        endz = vector5.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "propaneLam: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!trashCont" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector5 = default(Vector3);
                    vector5.X = 0f;
                    vector5.Y = player.GetField<Vector3>("angles").Y;
                    vector5.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector5.X;
                    endy = vector5.Y;
                    endz = vector5.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "trashCont: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }

            if (array[0] == "!ladderRad" && !creating)
            {
                if (mapAdi == "mp_radar")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector6 = default(Vector3);
                        vector6.X = 0f;
                        vector6.Y = player.GetField<Vector3>("angles").Y;
                        vector6.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector6.X;
                        endy = vector6.Y;
                        endz = vector6.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "ladderRad: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!ladderDom" && !creating)
            {
                if (mapAdi == "mp_dome")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector6 = default(Vector3);
                        vector6.X = 0f;
                        vector6.Y = player.GetField<Vector3>("angles").Y;
                        vector6.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector6.X;
                        endy = vector6.Y;
                        endz = vector6.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "ladderDom: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!lampPar" && !creating)
            {
                if (mapAdi == "mp_paris")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector6 = default(Vector3);
                        vector6.X = 0f;
                        vector6.Y = player.GetField<Vector3>("angles").Y;
                        vector6.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector6.X;
                        endy = vector6.Y;
                        endz = vector6.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "lampPar: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!lampPl" && !creating)
            {
                if (mapAdi == "mp_plaza2")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector6 = default(Vector3);
                        vector6.X = 0f;
                        vector6.Y = player.GetField<Vector3>("angles").Y;
                        vector6.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector6.X;
                        endy = vector6.Y;
                        endz = vector6.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "lampPl: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!treeUnd" && !creating)
            {
                if (mapAdi == "mp_underground")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector7 = default(Vector3);
                        vector7.X = 0f;
                        vector7.Y = player.GetField<Vector3>("angles").Y;
                        vector7.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector7.X;
                        endy = vector7.Y;
                        endz = vector7.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "treeUnd: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!metallAw" && !creating)
            {
                if (mapAdi == "mp_italy")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector8 = default(Vector3);
                        vector8.X = 0f;
                        vector8.Y = player.GetField<Vector3>("angles").Y;
                        vector8.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector8.X;
                        endy = vector8.Y;
                        endz = vector8.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "metallAw: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!elek" && !creating)
            {
                if (mapAdi == "mp_interchange")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector9 = default(Vector3);
                        vector9.X = 0f;
                        vector9.Y = player.GetField<Vector3>("angles").Y;
                        vector9.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector9.X;
                        endy = vector9.Y;
                        endz = vector9.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "inter_el: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!bar" && !creating)
            {
                if (mapAdi == "mp_interchange")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector10 = default(Vector3);
                        vector10.X = 0f;
                        vector10.Y = player.GetField<Vector3>("angles").Y;
                        vector10.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector10.X;
                        endy = vector10.Y;
                        endz = vector10.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "inter_bar: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!tacred" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector11 = default(Vector3);
                    vector11.X = 0f;
                    vector11.Y = player.GetField<Vector3>("angles").Y;
                    vector11.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector11.X;
                    endy = vector11.Y;
                    endz = vector11.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "tacred: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!tacgreen" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector12 = default(Vector3);
                    vector12.X = 0f;
                    vector12.Y = player.GetField<Vector3>("angles").Y;
                    vector12.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector12.X;
                    endy = vector12.Y;
                    endz = vector12.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "tacgreen: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!flame" && !creating)
            {
                if (mapAdi == "mp_interchange")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector13 = default(Vector3);
                        vector13.X = 0f;
                        vector13.Y = player.GetField<Vector3>("angles").Y;
                        vector13.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector13.X;
                        endy = vector13.Y;
                        endz = vector13.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "flame: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!smoke" && !creating)
            {
                if (mapAdi == "mp_interchange")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector14 = default(Vector3);
                        vector14.X = 0f;
                        vector14.Y = player.GetField<Vector3>("angles").Y;
                        vector14.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector14.X;
                        endy = vector14.Y;
                        endz = vector14.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "smoke: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            /*if (array[0] == "!smokePar" && !creating)
            {
                if (mapAdi == "mp_paris")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector14 = default(Vector3);
                        vector14.X = 0f;
                        vector14.Y = player.GetField<Vector3>("angles").Y;
                        vector14.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector14.X;
                        endy = vector14.Y;
                        endz = vector14.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "smokePar: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!smokePar1" && !creating)
            {
                if (mapAdi == "mp_paris")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector14 = default(Vector3);
                        vector14.X = 0f;
                        vector14.Y = player.GetField<Vector3>("angles").Y;
                        vector14.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector14.X;
                        endy = vector14.Y;
                        endz = vector14.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "smokePar1: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!firePar" && !creating)
            {
                if (mapAdi == "mp_paris")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector14 = default(Vector3);
                        vector14.X = 0f;
                        vector14.Y = player.GetField<Vector3>("angles").Y;
                        vector14.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector14.X;
                        endy = vector14.Y;
                        endz = vector14.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "firePar: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }
            if (array[0] == "!firePar1" && !creating)
            {
                if (mapAdi == "mp_paris")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector14 = default(Vector3);
                        vector14.X = 0f;
                        vector14.Y = player.GetField<Vector3>("angles").Y;
                        vector14.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector14.X;
                        endy = vector14.Y;
                        endz = vector14.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "firePar1: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in INTERCHANGE");
                }
            }*/
            if (array[0] == "!c_inf" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector15 = default(Vector3);
                    vector15.X = 0f;
                    vector15.Y = player.GetField<Vector3>("angles").Y;
                    vector15.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector15.X;
                    endy = vector15.Y;
                    endz = vector15.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "c_inf: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!blackOver" && !creating)
            {
                if (mapAdi == "mp_overwatch")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector16 = default(Vector3);
                        vector16.X = 0f;
                        vector16.Y = player.GetField<Vector3>("angles").Y;
                        vector16.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector16.X;
                        endy = vector16.Y;
                        endz = vector16.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "blackOver: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in HARDHAT");
                }
            }
            if (array[0] == "!windTower" && !creating)
            {
                if (mapAdi == "mp_qadeem")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector17 = default(Vector3);
                        vector17.X = 0f;
                        vector17.Y = player.GetField<Vector3>("angles").Y;
                        vector17.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector17.X;
                        endy = vector17.Y;
                        endz = vector17.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "windTower: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in HARDHAT");
                }
            }
            if (array[0] == "!chairQad" && !creating)
            {
                if (mapAdi == "mp_qadeem")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector18 = default(Vector3);
                        vector18.X = 0f;
                        vector18.Y = player.GetField<Vector3>("angles").Y;
                        vector18.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector18.X;
                        endy = vector18.Y;
                        endz = vector18.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "chairQad: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in HARDHAT");
                }
            }
            if (array[0] == "!pipe0" && !creating)
            {
                if (mapAdi == "mp_hardhat")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        player.Call("iprintlnbold", "START SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        creating = true;
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in HARDHAT");
                }
            }
            else if (array[0] == "!pipe0" && creating)
            {
                if (mapAdi == "mp_hardhat")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        player.Call("iprintlnbold", "END SET: " + player.Origin);
                        endx = player.Origin.X;
                        endy = player.Origin.Y;
                        endz = player.Origin.Z;
                        creating = false;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "pipe0: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This is only in HARDHAT");
                }
            }
            if (array[0] == "!wb" && !creating)
            {
                if (mapAdi == "mp_mogadishu")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "wb: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in BAKAARA");
                }
            }
            if (array[0] == "!wbB" && !creating)
            {
                if (mapAdi == "mp_mogadishu")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "wbB: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in BAKAARA");
                }
            }
            if (array[0] == "!bus" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector19 = default(Vector3);
                    vector19.X = 0f;
                    vector19.Y = player.GetField<Vector3>("angles").Y;
                    vector19.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector19.X;
                    endy = vector19.Y;
                    endz = vector19.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "bus: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }

            if (array[0] == "!tire" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector19 = default(Vector3);
                    vector19.X = 0f;
                    vector19.Y = player.GetField<Vector3>("angles").Y;
                    vector19.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector19.X;
                    endy = vector19.Y;
                    endz = vector19.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "tire: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!boatMog" && !creating) //littleBoatMog
            {
                if (mapAdi == "mp_mogadishu" || mapAdi == "mp_hardhat")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "boatMog: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!BTR" && !creating) //littleBoatMog
            {
                if (mapAdi == "mp_interchange" || mapAdi == "mp_hardhat")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "BTR: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!littleBoatMog" && !creating) //littleBoatMog
            {
                if (mapAdi == "mp_mogadishu" || mapAdi == "mp_hardhat")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "littleBoatMog: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!balka" && !creating)
            {
                if (mapAdi == "mp_hardhat")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "balka: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!roofVl" && !creating)
            {
                if (mapAdi == "mp_village")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "roofVl: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!wallVl" && !creating)
            {
                if (mapAdi == "mp_village")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "wallVl: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!barrierRest" && !creating)
            {
                if (mapAdi == "mp_restrepo_ss")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "barrierRest: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!palmSea" && !creating)
            {
                if (mapAdi == "mp_seatown")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "palmSea: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!bodies" && !creating)
            {
                if (mapAdi == "mp_alpha")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "bodies: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!lampPost" && !creating)
            {
                if (mapAdi == "mp_alpha")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "lampPost: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!katusha" && !creating)
            {
                if (mapAdi == "mp_park")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "katusha: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!parash" && !creating)
            {
                if (mapAdi == "mp_overwatch" || mapAdi == "mp_hardhat")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "parash: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!fenceHard" && !creating)
            {
                if (mapAdi == "mp_hardhat")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "fenceHard: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!pipeDome" && !creating)
            {
                if (mapAdi == "mp_dome")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "pipeDome: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!fitDome" && !creating)
            {
                if (mapAdi == "mp_dome")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "fitDome: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!tarpDown" && !creating)
            {
                if (mapAdi == "mp_exchange")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "tarpDown: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!truckInt" && !creating)
            {
                if (mapAdi == "mp_interchange")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "truckInt: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!pipeInt" && !creating)
            {
                if (mapAdi == "mp_interchange")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "pipeInt: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!pipeCar" && !creating)
            {
                if (mapAdi == "mp_carbon")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "pipeCar: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!Container" && !creating)
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector19 = default(Vector3);
                    vector19.X = 0f;
                    vector19.Y = player.GetField<Vector3>("angles").Y;
                    vector19.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector19.X;
                    endy = vector19.Y;
                    endz = vector19.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "Container: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            if (array[0] == "!truckPl" && !creating)
            {
                if (mapAdi == "mp_plaza2")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "truckPl: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!truckNo" && !creating)
            {
                if (mapAdi == "mp_nola")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "truckNo: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!trailerNo" && !creating)
            {
                if (mapAdi == "mp_nola")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "trailerNo: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!trailerNoMis" && !creating)
            {
                if (mapAdi == "mp_nola")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "trailerNoMis: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!trailerPark" && !creating)
            {
                if (mapAdi == "mp_park")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "trailerPark: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!trailerParkMis" && !creating)
            {
                if (mapAdi == "mp_park")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "trailerParkMis: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!barrelWh" && !creating)
            {
                if (mapAdi == "mp_nola")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "barrelWh: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!truckPl1" && !creating)
            {
                if (mapAdi == "mp_plaza2")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "truckPl1: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!truckVl" && !creating)
            {
                if (mapAdi == "mp_village" || mapAdi == "mp_alpha")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "truckVl: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!truckLam" && !creating)
            {
                if (mapAdi == "mp_lambeth")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "truckLam: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!naves" && !creating)
            {
                if (mapAdi == "mp_lambeth")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "naves: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!trap" && !creating)
            {
                if (mapAdi == "mp_terminal_cls")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "trap: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!tarpAlgr" && !creating)
            {
                if (mapAdi == "mp_alpha")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "tarpAlgr: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!tarpRes" && !creating)
            {
                if (mapAdi == "mp_paris")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "tarpRes: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!Mattress" && !creating)
            {
                if (mapAdi == "mp_seatown")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "Mattress: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!tarpAlred" && !creating)
            {
                if (mapAdi == "mp_alpha" || mapAdi == "mp_underground")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector19 = default(Vector3);
                        vector19.X = 0f;
                        vector19.Y = player.GetField<Vector3>("angles").Y;
                        vector19.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector19.X;
                        endy = vector19.Y;
                        endz = vector19.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "tarpAlred: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in DOWNTURN");
                }
            }
            if (array[0] == "!boatAgr" && !creating)
            {
                if (mapAdi == "mp_aground_ss")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector20 = default(Vector3);
                        vector20.X = 0f;
                        vector20.Y = player.GetField<Vector3>("angles").Y;
                        vector20.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector20.X;
                        endy = vector20.Y;
                        endz = vector20.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "boatAgr: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in LOCKDOWN");
                }
            }
            if (array[0] == "!YelbusBurn" && !creating)
            {
                if (mapAdi == "mp_burn_ss")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector21 = default(Vector3);
                        vector21.X = 0f;
                        vector21.Y = player.GetField<Vector3>("angles").Y;
                        vector21.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector21.X;
                        endy = vector21.Y;
                        endz = vector21.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "YelbusBurn: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in LOCKDOWN");
                }
            }
            if (array[0] == "!lg3" && !creating)
            {
                if (mapAdi == "mp_alpha")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector22 = default(Vector3);
                        vector22.X = 0f;
                        vector22.Y = player.GetField<Vector3>("angles").Y;
                        vector22.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector22.X;
                        endy = vector22.Y;
                        endz = vector22.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "lg3: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in LOCKDOWN");
                }
            }
            if (array[0] == "!wb0" && !creating)
            {
                if (mapAdi == "mp_underground")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector24 = default(Vector3);
                        vector24.X = 0f;
                        vector24.Y = player.GetField<Vector3>("angles").Y;
                        vector24.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector24.X;
                        endy = vector24.Y;
                        endz = vector24.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "wb0: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in UNDERGROUND");
                }
            }
            if (array[0] == "!tow0" && !creating)
            {
                if (mapAdi == "mp_underground")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector25 = default(Vector3);
                        vector25.X = 0f;
                        vector25.Y = player.GetField<Vector3>("angles").Y;
                        vector25.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector25.X;
                        endy = vector25.Y;
                        endz = vector25.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "tow0: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in UNDERGROUND");
                }
            }
            if (array[0] == "!fenceUnd" && !creating)
            {
                if (mapAdi == "mp_underground")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector26 = default(Vector3);
                        vector26.X = 0f;
                        vector26.Y = player.GetField<Vector3>("angles").Y;
                        vector26.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector26.X;
                        endy = vector26.Y;
                        endz = vector26.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "fenceUnd: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in UNDERGROUD");
                }
            }
            if (array[0] == "!fenceUnd1" && !creating)
            {
                if (mapAdi == "mp_underground")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector26 = default(Vector3);
                        vector26.X = 0f;
                        vector26.Y = player.GetField<Vector3>("angles").Y;
                        vector26.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector26.X;
                        endy = vector26.Y;
                        endz = vector26.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "fenceUnd1: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in UNDERGROUD");
                }
            }
            if (array[0] == "!fenceUnd2" && !creating)
            {
                if (mapAdi == "mp_underground")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector26 = default(Vector3);
                        vector26.X = 0f;
                        vector26.Y = player.GetField<Vector3>("angles").Y;
                        vector26.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector26.X;
                        endy = vector26.Y;
                        endz = vector26.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "fenceUnd2: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in UNDERGROUD");
                }
            }
            if (array[0] == "!aw" && !creating)
            {
                if (mapAdi == "mp_bootleg")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector27 = default(Vector3);
                        vector27.X = 0f;
                        vector27.Y = player.GetField<Vector3>("angles").Y;
                        vector27.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector27.X;
                        endy = vector27.Y;
                        endz = vector27.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "aw: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in BOOTLEG");
                }
            }
            if (array[0] == "!metal" && !creating)
            {
                if (mapAdi == "mp_bootleg")
                {
                    if (player.GetField<string>("samosifre") == "1")
                    {
                        Vector3 vector28 = default(Vector3);
                        vector28.X = 0f;
                        vector28.Y = player.GetField<Vector3>("angles").Y;
                        vector28.Z = 0f;
                        player.Call("iprintlnbold", "SET: " + player.Origin);
                        startx = player.Origin.X;
                        starty = player.Origin.Y;
                        startz = player.Origin.Z;
                        endx = vector28.X;
                        endy = vector28.Y;
                        endz = vector28.Z;
                        File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "metal: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                    }
                    else
                    {
                        player.Call("iprintlnbold", "You need login for mapedit");
                    }
                }
                else
                {
                    player.Call("iprintlnbold", "This in only in BOOTLEG");
                }
            }
            if (!(array[0] == "!crate") || creating)
            {
                return;
            }
            if (mapAdi == "mp_bootleg")
            {
                if (player.GetField<string>("samosifre") == "1")
                {
                    Vector3 vector29 = default(Vector3);
                    vector29.X = 0f;
                    vector29.Y = player.GetField<Vector3>("angles").Y;
                    vector29.Z = 0f;
                    player.Call("iprintlnbold", "SET: " + player.Origin);
                    startx = player.Origin.X;
                    starty = player.Origin.Y;
                    startz = player.Origin.Z;
                    endx = vector29.X;
                    endy = vector29.Y;
                    endz = vector29.Z;
                    File.AppendAllText(klasörDizin + mapAdi + ".txt", Environment.NewLine + "crate: (" + startx + "," + starty + "," + startz + ") ; (" + endx + "," + endy + "," + endz + ")");
                }
                else
                {
                    player.Call("iprintlnbold", "You need login for mapedit");
                }
            }
            else
            {
                player.Call("iprintlnbold", "This in only in BOOTLEG");
            }
        }
    }
}