using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace GhostPro
{
    public class AppSettings
    {
        private static AppSettings _current;
        public static AppSettings Current
        {
            get
            {
                if (_current == null)
                    _current = Load();
                return _current;
            }
        }

        public const string DefaultTextColor = "#E2E8F0";
        public const string DefaultBackgroundColor = "#0B1320";
        public const string DefaultSnowColor = "#FFFFFF";
        public const double DefaultWindowOpacity = 1.0;

        public string TextColor { get; set; } = DefaultTextColor;
        public string BackgroundColor { get; set; } = DefaultBackgroundColor;
        public string SnowColor { get; set; } = DefaultSnowColor;
        public double WindowOpacity { get; set; } = DefaultWindowOpacity;

        private static string SettingsFilePath
        {
            get
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "GhostPro");
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);
                return Path.Combine(folder, "settings.json");
            }
        }

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    string json = File.ReadAllText(SettingsFilePath);
                    var ser = new JavaScriptSerializer();
                    var dict = ser.Deserialize<Dictionary<string, object>>(json);
                    var s = new AppSettings();

                    if (dict.ContainsKey("TextColor"))
                        s.TextColor = dict["TextColor"]?.ToString() ?? DefaultTextColor;
                    if (dict.ContainsKey("BackgroundColor"))
                        s.BackgroundColor = dict["BackgroundColor"]?.ToString() ?? DefaultBackgroundColor;
                    if (dict.ContainsKey("SnowColor"))
                        s.SnowColor = dict["SnowColor"]?.ToString() ?? DefaultSnowColor;
                    if (dict.ContainsKey("WindowOpacity"))
                    {
                        double op;
                        if (double.TryParse(dict["WindowOpacity"]?.ToString(),
                            System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out op))
                            s.WindowOpacity = Math.Max(0.1, Math.Min(1.0, op));
                    }

                    _current = s;
                    return s;
                }
            }
            catch { }

            var def = new AppSettings();
            _current = def;
            return def;
        }

        public void Save()
        {
            try
            {
                var dict = new Dictionary<string, object>
                {
                    { "TextColor", TextColor },
                    { "BackgroundColor", BackgroundColor },
                    { "SnowColor", SnowColor },
                    { "WindowOpacity", WindowOpacity }
                };
                var ser = new JavaScriptSerializer();
                string json = ser.Serialize(dict);
                File.WriteAllText(SettingsFilePath, json);
            }
            catch { }
        }

        public void ResetToDefaults()
        {
            TextColor = DefaultTextColor;
            BackgroundColor = DefaultBackgroundColor;
            SnowColor = DefaultSnowColor;
            WindowOpacity = DefaultWindowOpacity;
        }

        public static event Action SettingsChanged;
        public static void RaiseSettingsChanged()
        {
            SettingsChanged?.Invoke();
        }
    }
}
