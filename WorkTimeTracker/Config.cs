using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Media;
using System.Xml;
using System.Xml.Linq;

namespace WorkTimeTracker
{
    public static class Config
    {
        public const int DefaultWorkDuration = 456;

        private static string _configFilePath = GetDefaultConfigFilePath();

        public static string ConfigFilePath
        {
            get { return _configFilePath; }
            internal set { _configFilePath = value; }
        }

        private static string GetDefaultConfigFilePath()
        {
            Assembly entry = Assembly.GetEntryAssembly();
            string baseDir = entry != null
                ? Path.GetDirectoryName(entry.Location)
                : AppDomain.CurrentDomain.BaseDirectory;
            string appName = entry != null ? entry.GetName().Name : "WorkTimeTracker";
            return Path.Combine(baseDir ?? AppDomain.CurrentDomain.BaseDirectory, appName + ".xml");
        }

        public static Colour CreateDefaultTrayIconColor()
        {
            return new Colour(Colors.White);
        }

        public static List<Threshold> CreateDefaultThresholds()
        {
            return new List<Threshold>
            {
                new Threshold("bad", Color.FromArgb(255, 255, 0, 0), 0),
                new Threshold("medium", Color.FromArgb(255, 255, 128, 64), 50),
                new Threshold("good", Color.FromArgb(255, 65, 193, 28), 80)
            };
        }

        public static List<Break> CreateDefaultBreaks()
        {
            return new List<Break>
            {
                new Break("breakfast", true, TimeSpan.FromMinutes(15), new DateTime(2016, 11, 3, 10, 0, 0)),
                new Break("lunch", true, TimeSpan.FromMinutes(30), new DateTime(2016, 11, 3, 13, 0, 0)),
                new Break("dinner", true, TimeSpan.FromMinutes(15), new DateTime(2016, 11, 3, 19, 0, 0))
            };
        }

        public static List<Subtitle> CreateDefaultSubtitles()
        {
            return new List<Subtitle>
            {
                new Subtitle(0, 10, "Good morning, cunt!"),
                new Subtitle(0, 10, "Still drunk, eh?"),
                new Subtitle(10, 50, "You're doomed...."),
                new Subtitle(10, 50, "Eternity awaits..."),
                new Subtitle(50, 90, "Beer is getting closer..."),
                new Subtitle(50, 90, "Juuuust a bit more now"),
                new Subtitle(90, 100, "ENDPSURT!"),
                new Subtitle(100, 100, "Fuck off already!"),
                new Subtitle(100, 100, "Get lost, cunt!")
            };
        }

        public static XDocument LoadXDocument(string path)
        {
            XmlReaderSettings settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            };

            using (XmlReader reader = XmlReader.Create(path, settings))
            {
                return XDocument.Load(reader);
            }
        }

        public static void SaveXDocumentAtomic(XDocument document, string path)
        {
            string directory = Path.GetDirectoryName(path);
            if (!String.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            string tempPath = path + ".tmp";
            try
            {
                XmlWriterSettings settings = new XmlWriterSettings
                {
                    Indent = true,
                    Encoding = new System.Text.UTF8Encoding(false)
                };

                using (XmlWriter writer = XmlWriter.Create(tempPath, settings))
                {
                    document.Save(writer);
                }

                if (File.Exists(path))
                {
                    File.Replace(tempPath, path, null);
                }
                else
                {
                    File.Move(tempPath, path);
                }
            }
            catch
            {
                try
                {
                    if (File.Exists(tempPath))
                        File.Delete(tempPath);
                }
                catch
                {
                    // Best-effort cleanup of temp file
                }

                throw;
            }
        }

        private static readonly string[] IsoDateTimeFormats =
        {
            "O",
            "s",
            "yyyy-MM-ddTHH:mm:ss",
            "yyyy-MM-ddTHH:mm:ss.FFFFFFF",
            "yyyy-MM-ddTHH:mm:ssK",
            "yyyy-MM-ddTHH:mm:ss.FFFFFFFK",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd"
        };

        public static string FormatDateTime(DateTime value)
        {
            return value.ToString("O", CultureInfo.InvariantCulture);
        }

        public static DateTime ParseDateTime(string value, DateTime fallback)
        {
            if (TryParseDateTimeStrict(value, out DateTime parsed))
                return parsed;

            return fallback;
        }

        public static bool TryParseDateTimeStrict(string value, out DateTime parsed)
        {
            parsed = DateTime.MinValue;
            if (String.IsNullOrWhiteSpace(value))
                return false;

            // 1. Always try unambiguous ISO 8601 formats first (all v2 XML files use "O")
            if (DateTime.TryParseExact(value, IsoDateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out parsed))
                return true;

            // 2. For legacy locale-formatted XML files (e.g., de-DE "dd.MM.yyyy HH:mm:ss"),
            //    parse with CurrentCulture BEFORE InvariantCulture so day/month aren't swapped
            if (DateTime.TryParse(value, CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed))
                return true;

            // 3. Final fallback for legacy exports created under an invariant/US culture
            return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed);
        }

        public static string FormatTimeSpan(TimeSpan value)
        {
            return value.ToString("c", CultureInfo.InvariantCulture);
        }

        public static TimeSpan ParseTimeSpan(string value, TimeSpan fallback)
        {
            if (String.IsNullOrWhiteSpace(value))
                return fallback;

            if (TimeSpan.TryParseExact(value, "c", CultureInfo.InvariantCulture, out TimeSpan parsed))
                return parsed;

            if (TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out parsed))
                return parsed;

            if (TimeSpan.TryParse(value, CultureInfo.CurrentCulture, out parsed))
                return parsed;

            return fallback;
        }

        public static bool TryParseTimeSpanStrict(string value, out TimeSpan parsed)
        {
            parsed = TimeSpan.Zero;
            if (String.IsNullOrWhiteSpace(value))
                return false;

            if (TimeSpan.TryParseExact(value, "c", CultureInfo.InvariantCulture, out parsed))
                return true;

            if (TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out parsed))
                return true;

            return TimeSpan.TryParse(value, CultureInfo.CurrentCulture, out parsed);
        }

        public static int ParseInt(string value, int fallback)
        {
            if (Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                return parsed;

            return fallback;
        }

        public static bool ParseBool(string value, bool fallback)
        {
            if (Boolean.TryParse(value, out bool parsed))
                return parsed;

            return fallback;
        }

        public static Color ParseColor(string value, bool allowLegacyArgbInt, Color fallback)
        {
            if (String.IsNullOrWhiteSpace(value))
                return fallback;

            try
            {
                object converted = ColorConverter.ConvertFromString(value);
                if (converted is Color color)
                    return color;
            }
            catch
            {
                // Fall through to legacy ARGB parsing if enabled
            }

            if (allowLegacyArgbInt && Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int argb))
                return Helper.ColorFromArgb(argb);

            return fallback;
        }
    }
}