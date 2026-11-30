using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using InfinityScript;

namespace InfectedServer
{
    /// <summary>
    /// Settings from scripts\infected.cfg (key=value, '#' or '//' comments).
    /// The file is created with the defaults when it doesn't exist.
    /// </summary>
    public static class InfectedConfig
    {
        public const string FilePath = "scripts\\infected.cfg";

        /// <summary>Kills in one life for the Predator missile.</summary>
        public static int PredatorKills { get; private set; } = 15;

        /// <summary>Kills in one life after which anti-camp starts for a survivor.</summary>
        public static int AntiCampKills { get; private set; } = 27;

        /// <summary>Kills in one life for the AC130.</summary>
        public static int AC130Kills { get; private set; } = 45;

        /// <summary>AC130 duration, seconds.</summary>
        public static int AC130Duration { get; private set; } = 50;

        /// <summary>Kills in one life for "AC130 Strike" (survivors with a juggernaut skin only).</summary>
        public static int JuggStrikeKills { get; private set; } = 5;

        /// <summary>Most entities MapEditor may spawn (the engine has 2048 for everything).</summary>
        public static int MaxEditorEntities { get; private set; } = 700;

        static InfectedConfig()
        {
            Load();
        }

        private static string DefaultFile() =>
            "# INFECTED settings. Delete this file to get the defaults back.\r\n" +
            "# Kills in one life for the Predator missile\r\n" +
            "PredatorKills=" + PredatorKills + "\r\n" +
            "# Kills in one life after which anti-camp starts for a survivor\r\n" +
            "AntiCampKills=" + AntiCampKills + "\r\n" +
            "# Kills in one life for the AC130\r\n" +
            "AC130Kills=" + AC130Kills + "\r\n" +
            "# AC130 duration, seconds\r\n" +
            "AC130Duration=" + AC130Duration + "\r\n" +
            "# Kills in one life for AC130 Strike (survivors that spawned as a juggernaut)\r\n" +
            "JuggStrikeKills=" + JuggStrikeKills + "\r\n" +
            "# Most entities the map editor may spawn (the engine has 2048 in total)\r\n" +
            "MaxEditorEntities=" + MaxEditorEntities + "\r\n";

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                    File.WriteAllText(FilePath, DefaultFile());
                    Log.Info("[INFECTED] Created " + FilePath + " with default settings");
                    return;
                }

                Dictionary<string, int> values = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                foreach (string rawLine in File.ReadAllLines(FilePath))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("//"))
                        continue;

                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        Log.Error("[INFECTED] " + FilePath + ": bad line \"" + rawLine + "\"");
                        continue;
                    }

                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();

                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) && number > 0)
                        values[key] = number;
                    else
                        Log.Error("[INFECTED] " + FilePath + ": \"" + key + "\" must be a positive integer, got \"" + value + "\"");
                }

                PredatorKills = Get(values, "PredatorKills", PredatorKills);
                AntiCampKills = Get(values, "AntiCampKills", AntiCampKills);
                AC130Kills = Get(values, "AC130Kills", AC130Kills);
                AC130Duration = Get(values, "AC130Duration", AC130Duration);
                JuggStrikeKills = Get(values, "JuggStrikeKills", JuggStrikeKills);
                MaxEditorEntities = Get(values, "MaxEditorEntities", MaxEditorEntities);
            }
            catch (Exception e)
            {
                Log.Error("[INFECTED] Can't read " + FilePath + ", using defaults: " + e.Message);
            }
        }

        private static int Get(Dictionary<string, int> values, string key, int defaultValue) =>
            values.TryGetValue(key, out int value) ? value : defaultValue;
    }

    /// <summary>
    /// Admins from scripts\infected_admins.txt: one GUID per line (as GetGUID() prints it, hex,
    /// or the decimal Entity.GUID), '#' or '//' comments. Re-read when the file changes.
    /// </summary>
    public static class Admins
    {
        public const string FilePath = "scripts\\infected_admins.txt";

        private static readonly HashSet<string> Guids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static DateTime _loadedWriteTime = DateTime.MinValue;

        private static void Reload()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                    File.WriteAllText(FilePath,
                        "# INFECTED admins: one player GUID per line (hex as in the server status, or decimal).\r\n" +
                        "# Admins can log in to the map editor with !mapedit without a password.\r\n");
                }

                DateTime writeTime = File.GetLastWriteTimeUtc(FilePath);
                if (writeTime == _loadedWriteTime)
                    return;

                Guids.Clear();
                foreach (string rawLine in File.ReadAllLines(FilePath))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("//"))
                        continue;

                    Guids.Add(line);
                }

                _loadedWriteTime = writeTime;
            }
            catch (Exception e)
            {
                Log.Error("[INFECTED] Can't read " + FilePath + ": " + e.Message);
            }
        }

        public static bool IsAdmin(Entity player)
        {
            if (player == null || !player.IsPlayer)
                return false;

            Reload();

            if (Guids.Count == 0)
                return false;

            try
            {
                string hex = GSCFunctions.GetGUID(player);
                if (string.IsNullOrEmpty(hex))
                    return false;

                return Guids.Contains(hex)
                    || Guids.Contains(hex.TrimStart('0'))
                    || Guids.Contains(player.GUID.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception e)
            {
                Log.Error("[INFECTED] Can't read the GUID of " + player.Name + ": " + e.Message);
                return false;
            }
        }
    }
}
