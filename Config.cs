using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using InfinityScript;

namespace InfectedServer
{
    /// <summary>
    /// All settings in scripts\killstreaks.xml: killstreaks (kills in one life, on/off), anti-camp,
    /// map editor and admins with their rights (!gimme, !mapedit). The file is created with the
    /// defaults when it doesn't exist and re-read when it changes (checked at most every 5 s).
    /// </summary>
    public static class InfectedConfig
    {
        public const string FilePath = "scripts\\killstreaks.xml";

        /// <summary>Admin list of the previous versions, imported once when the XML is created.</summary>
        private const string OldAdminsFile = "scripts\\infected_admins.txt";

        private sealed class Values
        {
            public int PredatorKills = 15;
            public bool PredatorOn = true;
            public int AC130Kills = 45;
            public int AC130Duration = 50;
            public bool AC130On = true;
            public int StrikeKills = 5;
            public bool StrikeOn = true;
            public int AntiCampKills = 27;
            public bool AntiCampOn = true;
            public int MaxEditorEntities = 700;
            public List<AdminEntry> Admins = new List<AdminEntry>();
        }

        public sealed class AdminEntry
        {
            public string Guid;
            public string Name;
            public bool Gimme;
            public bool MapEdit;
        }

        private static Values _v = new Values();
        private static DateTime _loadedWriteTime = DateTime.MinValue;
        private static int _lastCheck = Environment.TickCount - 10000;

        // Disabled streak = threshold nobody reaches.
        public static int PredatorKills { get { Refresh(); return _v.PredatorOn ? _v.PredatorKills : int.MaxValue; } }
        public static int AC130Kills { get { Refresh(); return _v.AC130On ? _v.AC130Kills : int.MaxValue; } }
        public static int AC130Duration { get { Refresh(); return _v.AC130Duration; } }
        public static int JuggStrikeKills { get { Refresh(); return _v.StrikeOn ? _v.StrikeKills : int.MaxValue; } }
        public static int AntiCampKills { get { Refresh(); return _v.AntiCampOn ? _v.AntiCampKills : int.MaxValue; } }
        public static int MaxEditorEntities { get { Refresh(); return _v.MaxEditorEntities; } }
        public static List<AdminEntry> AdminList { get { Refresh(); return _v.Admins; } }

        public static void Refresh()
        {
            if (unchecked(Environment.TickCount - _lastCheck) < 5000)
                return;
            _lastCheck = Environment.TickCount;

            try
            {
                if (!File.Exists(FilePath))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                    File.WriteAllText(FilePath, DefaultFile(ImportOldAdmins()));
                    Log.Info("[INFECTED] Created " + FilePath + " with default settings");
                }

                DateTime writeTime = File.GetLastWriteTimeUtc(FilePath);
                if (writeTime == _loadedWriteTime)
                    return;
                _loadedWriteTime = writeTime;

                _v = Parse(FilePath);
                Log.Info("[INFECTED] Loaded " + FilePath);
            }
            catch (Exception e)
            {
                // Broken file: keep what was loaded before (defaults on the first load).
                Log.Error("[INFECTED] Can't read " + FilePath + ", keeping previous settings: " + e.Message);
            }
        }

        private static Values Parse(string path)
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(path);
            XmlElement root = doc.DocumentElement;
            Values v = new Values();

            XmlElement e = Find(root, "Killstreaks/Predator");
            v.PredatorKills = Int(e, "kills", v.PredatorKills);
            v.PredatorOn = Bool(e, "enabled", v.PredatorOn);

            e = Find(root, "Killstreaks/AC130");
            v.AC130Kills = Int(e, "kills", v.AC130Kills);
            v.AC130Duration = Int(e, "duration", v.AC130Duration);
            v.AC130On = Bool(e, "enabled", v.AC130On);

            e = Find(root, "Killstreaks/AC130Strike");
            v.StrikeKills = Int(e, "kills", v.StrikeKills);
            v.StrikeOn = Bool(e, "enabled", v.StrikeOn);

            e = Find(root, "AntiCamp");
            v.AntiCampKills = Int(e, "kills", v.AntiCampKills);
            v.AntiCampOn = Bool(e, "enabled", v.AntiCampOn);

            v.MaxEditorEntities = Int(Find(root, "MapEditor"), "maxEntities", v.MaxEditorEntities);

            XmlNodeList admins = root.SelectNodes("Admins/Admin");
            if (admins != null)
            {
                foreach (XmlNode node in admins)
                {
                    XmlElement a = (XmlElement)node;
                    string guid = a.GetAttribute("guid").Trim();
                    if (guid.Length == 0)
                        continue;

                    v.Admins.Add(new AdminEntry
                    {
                        Guid = guid,
                        Name = a.GetAttribute("name"),
                        Gimme = Bool(a, "gimme", false),
                        MapEdit = Bool(a, "mapedit", false),
                    });
                }
            }

            return v;
        }

        private static XmlElement Find(XmlElement root, string xpath) => root.SelectSingleNode(xpath) as XmlElement;

        private static int Int(XmlElement e, string attr, int def)
        {
            if (e == null || !e.HasAttribute(attr))
                return def;

            string s = e.GetAttribute(attr).Trim();
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > 0)
                return n;

            Log.Error("[INFECTED] " + FilePath + ": <" + e.Name + " " + attr + "=\"" + s + "\"> must be a positive integer, using " + def);
            return def;
        }

        private static bool Bool(XmlElement e, string attr, bool def)
        {
            if (e == null || !e.HasAttribute(attr))
                return def;

            string s = e.GetAttribute(attr).Trim().ToLowerInvariant();
            if (s == "true" || s == "1" || s == "yes")
                return true;
            if (s == "false" || s == "0" || s == "no")
                return false;

            Log.Error("[INFECTED] " + FilePath + ": <" + e.Name + " " + attr + "=\"" + s + "\"> must be true/false, using " + def);
            return def;
        }

        private static List<string> ImportOldAdmins()
        {
            List<string> guids = new List<string>();
            try
            {
                if (File.Exists(OldAdminsFile))
                {
                    foreach (string raw in File.ReadAllLines(OldAdminsFile))
                    {
                        string line = raw.Trim();
                        if (line.Length > 0 && !line.StartsWith("#") && !line.StartsWith("//"))
                            guids.Add(line);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("[INFECTED] Can't import " + OldAdminsFile + ": " + e.Message);
            }
            return guids;
        }

        private static string DefaultFile(List<string> importedAdmins)
        {
            Values d = new Values();
            string admins = string.Empty;
            foreach (string guid in importedAdmins)
                admins += "    <Admin guid=\"" + SecurityElementEscape(guid) + "\" name=\"\" gimme=\"true\" mapedit=\"true\" />\r\n";
            if (admins.Length == 0)
                admins = "    <!-- <Admin guid=\"0110000100000001\" name=\"Player\" gimme=\"true\" mapedit=\"true\" /> -->\r\n";

            return
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" +
                "<!-- INFECTED settings. Changes are picked up within a few seconds (no restart needed).\r\n" +
                "     Delete this file to get the defaults back. -->\r\n" +
                "<Infected>\r\n" +
                "  <!-- kills = kills in one life (dying resets the count); enabled=\"false\" turns the streak off. -->\r\n" +
                "  <Killstreaks>\r\n" +
                "    <Predator kills=\"" + d.PredatorKills + "\" enabled=\"true\" />\r\n" +
                "    <!-- duration in seconds. Not given on maps without the AC130 rig. -->\r\n" +
                "    <AC130 kills=\"" + d.AC130Kills + "\" duration=\"" + d.AC130Duration + "\" enabled=\"true\" />\r\n" +
                "    <!-- AC130 Strike (3 x 105mm shells on a picked point): ONLY survivors that spawned with a\r\n" +
                "         juggernaut skin, once per life. -->\r\n" +
                "    <AC130Strike kills=\"" + d.StrikeKills + "\" enabled=\"true\" />\r\n" +
                "  </Killstreaks>\r\n" +
                "\r\n" +
                "  <!-- Survivor with this many kills in one life must keep moving or takes damage. -->\r\n" +
                "  <AntiCamp kills=\"" + d.AntiCampKills + "\" enabled=\"true\" />\r\n" +
                "\r\n" +
                "  <!-- Most entities the map editor may spawn (the engine has 2048 in total). -->\r\n" +
                "  <MapEditor maxEntities=\"" + d.MaxEditorEntities + "\" />\r\n" +
                "\r\n" +
                "  <!-- guid: player GUID (hex as in the server status, or decimal).\r\n" +
                "       gimme=\"true\":   may use \"!gimme <predator|ac130|strike> [player]\".\r\n" +
                "       mapedit=\"true\": logs in to the map editor with \"!mapedit\" without a password. -->\r\n" +
                "  <Admins>\r\n" +
                admins +
                "  </Admins>\r\n" +
                "</Infected>\r\n";
        }

        private static string SecurityElementEscape(string s) => System.Security.SecurityElement.Escape(s);
    }

    /// <summary>Admin rights from the &lt;Admins&gt; section of scripts\killstreaks.xml.</summary>
    public static class Admins
    {
        public const string FilePath = InfectedConfig.FilePath;

        public static bool CanGimme(Entity player) => Find(player)?.Gimme == true;

        public static bool CanMapEdit(Entity player) => Find(player)?.MapEdit == true;

        private static InfectedConfig.AdminEntry Find(Entity player)
        {
            if (player == null || !player.IsPlayer)
                return null;

            List<InfectedConfig.AdminEntry> list = InfectedConfig.AdminList;
            if (list.Count == 0)
                return null;

            try
            {
                string hex = GSCFunctions.GetGUID(player);
                if (string.IsNullOrEmpty(hex))
                    return null;

                string trimmed = hex.TrimStart('0');
                string dec = player.GUID.ToString(CultureInfo.InvariantCulture);

                foreach (InfectedConfig.AdminEntry a in list)
                {
                    if (string.Equals(a.Guid, hex, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(a.Guid, trimmed, StringComparison.OrdinalIgnoreCase)
                        || a.Guid == dec)
                        return a;
                }
            }
            catch (Exception e)
            {
                Log.Error("[INFECTED] Can't read the GUID of " + player.Name + ": " + e.Message);
            }

            return null;
        }
    }
}
