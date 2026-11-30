using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Xml.Linq;

namespace WorkTimeTracker
{
    static class UserData
    {
        private static Colour _cTrayIcon = Config.CreateDefaultTrayIconColor();
        private static Int32 _iWorkDuration = Config.DefaultWorkDuration;
        private static DateTime _dtWorkStartTime = DateTime.MinValue;
        private static DateTime _dtLastLockTime = DateTime.MinValue;
        private static List<Day> _lDays = new List<Day>();
        private static List<Break> _lBreaks = Config.CreateDefaultBreaks().OrderBy(x => x.starttime).ToList();
        private static List<Subtitle> _lSubtitles = Config.CreateDefaultSubtitles().OrderBy(x => x.rangestart).ToList();
        private static List<Threshold> _lThresholds = Config.CreateDefaultThresholds().OrderBy(x => x.value).ToList();

        private static int _batchDepth;
        private static bool _hasPendingSave;

        public static void BatchUpdate(Action updateAction)
        {
            if (updateAction == null)
                return;

            _batchDepth++;
            try
            {
                updateAction();
            }
            finally
            {
                _batchDepth--;
                if (_batchDepth == 0 && _hasPendingSave)
                {
                    _hasPendingSave = false;
                    SaveConfig();
                }
            }
        }

        private static void MarkDirtyAndSave()
        {
            if (_batchDepth > 0)
            {
                _hasPendingSave = true;
                return;
            }

            SaveConfig();
        }

        public static void setTrayIconColor(Colour cTrayIcon)
        {
            _cTrayIcon = cTrayIcon;
            MarkDirtyAndSave();
        }
        public static Colour getTrayIconColor()
        {
            return _cTrayIcon;
        }

        public static void setWorkDuration(Int32 iWorkDuration)
        {
            _iWorkDuration = iWorkDuration;
            MarkDirtyAndSave();
        }
        public static Int32 getWorkDuration()
        {
            return _iWorkDuration;
        }

        public static void setWorkTimeStart(DateTime dtWorkStartTime)
        {
            _dtWorkStartTime = dtWorkStartTime;
            MarkDirtyAndSave();
        }
        public static DateTime getWorkTimeStart()
        {
            return _dtWorkStartTime;
        }

        public static void setLastLockTime(DateTime dtLastLockTime)
        {
            _dtLastLockTime = dtLastLockTime;
            MarkDirtyAndSave();
        }
        public static DateTime getLastLockTime()
        {
            return _dtLastLockTime;
        }

        public static void setDays(List<Day> lDays)
        {
            _lDays = (lDays ?? new List<Day>()).OrderBy(x => x.starttime).ToList();
            MarkDirtyAndSave();
        }
        public static List<Day> getDays()
        {
            return _lDays;
        }

        public static void setBreaks(List<Break> lBreaks)
        {
            _lBreaks = (lBreaks ?? new List<Break>()).OrderBy(x => x.starttime).ToList();
            MarkDirtyAndSave();
        }
        public static List<Break> getBreaks()
        {
            return _lBreaks;
        }

        public static void setSubtitles(List<Subtitle> lSubtitles)
        {
            _lSubtitles = (lSubtitles ?? new List<Subtitle>()).OrderBy(x => x.rangestart).ToList();
            MarkDirtyAndSave();
        }
        public static List<Subtitle> getSubtitles()
        {
            return _lSubtitles;
        }

        public static void setThresholds(List<Threshold> lThresholds)
        {
            _lThresholds = (lThresholds ?? new List<Threshold>()).OrderBy(x => x.value).ToList();
            MarkDirtyAndSave();
        }
        public static List<Threshold> getThresholds()
        {
            return _lThresholds;
        }

        public static void ReadConfig()
        {
            ResetToDefaults();

            string path = Config.ConfigFilePath;
            if (!File.Exists(path))
            {
                SaveConfig();
                return;
            }

            XDocument doc = Config.LoadXDocument(path);
            XElement root = doc.Root;
            if (root == null)
            {
                SaveConfig();
                return;
            }

            // Handle legacy BinaryFormatter <userconfig> files without invoking BinaryFormatter:
            // preserve a backup, salvage plain scalar settings, and upgrade to clean XML.
            if (root.Name.LocalName == "userconfig")
            {
                string backupPath = path + ".legacy.bak";
                if (!File.Exists(backupPath))
                    File.Copy(path, backupPath);

                _iWorkDuration = Config.ParseInt(root.Element("intWorkDuration")?.Attribute("value")?.Value, Config.DefaultWorkDuration);
                _dtWorkStartTime = Config.ParseDateTime(root.Element("dtWorkStartTime")?.Attribute("value")?.Value, DateTime.MinValue);
                _dtLastLockTime = Config.ParseDateTime(root.Element("dtLastLockTime")?.Attribute("value")?.Value, DateTime.MinValue);

                SaveConfig();
                return;
            }

            if (root.Name.LocalName != "worktimetracker")
                throw new InvalidDataException("Unrecognized configuration root element: " + root.Name.LocalName);

            _iWorkDuration = Config.ParseInt(root.Attribute("workduration")?.Value, Config.DefaultWorkDuration);
            _cTrayIcon = Config.ParseColor(root.Attribute("headcolor")?.Value, allowLegacyArgbInt: true, fallback: Config.CreateDefaultTrayIconColor());
            _dtWorkStartTime = Config.ParseDateTime(root.Attribute("workstarttime")?.Value, DateTime.MinValue);
            _dtLastLockTime = Config.ParseDateTime(root.Attribute("lastlocktime")?.Value, DateTime.MinValue);

            XElement breaksElement = root.Element("breaks");
            if (breaksElement != null)
                _lBreaks = ReadBreaks(breaksElement, allowLegacyBinary: false).OrderBy(x => x.starttime).ToList();

            XElement thresholdsElement = root.Element("thresholds");
            if (thresholdsElement != null)
                _lThresholds = ReadThresholds(thresholdsElement, allowLegacyArgbInt: false).OrderBy(x => x.value).ToList();

            XElement phrasesElement = root.Element("phrases");
            if (phrasesElement != null)
                _lSubtitles = ReadSubtitles(phrasesElement).OrderBy(x => x.rangestart).ToList();

            XElement historyElement = root.Element("history");
            if (historyElement != null)
                _lDays = ReadHistory(historyElement).OrderBy(x => x.starttime).ToList();
        }

        public static void SaveConfig()
        {
            XElement root = new XElement("worktimetracker",
                new XAttribute("version", "2"),
                new XAttribute("workduration", _iWorkDuration.ToString(CultureInfo.InvariantCulture)),
                new XAttribute("headcolor", _cTrayIcon.ToString()),
                new XAttribute("workstarttime", Config.FormatDateTime(_dtWorkStartTime)),
                new XAttribute("lastlocktime", Config.FormatDateTime(_dtLastLockTime)),
                BuildBreaksElement(_lBreaks),
                BuildThresholdsElement(_lThresholds),
                BuildSubtitlesElement(_lSubtitles),
                BuildHistoryElement(_lDays));

            XDocument doc = new XDocument(new XDeclaration("1.0", "utf-8", null), root);
            Config.SaveXDocumentAtomic(doc, Config.ConfigFilePath);
        }

        public static void ConfigToXML(string filename)
        {
            XDocument doc = LoadOrCreateExportDocument(filename);
            XElement root = doc.Root;

            root.SetAttributeValue("workduration", _iWorkDuration.ToString(CultureInfo.InvariantCulture));
            root.SetAttributeValue("headcolor", _cTrayIcon.ToString());

            ReplaceOrAddElement(root, BuildBreaksElement(_lBreaks));
            ReplaceOrAddElement(root, BuildSubtitlesElement(_lSubtitles));
            ReplaceOrAddElement(root, BuildThresholdsElement(_lThresholds));

            Config.SaveXDocumentAtomic(doc, filename);
        }

        public static void XMLToConfig(string filename)
        {
            XDocument doc = Config.LoadXDocument(filename);
            XElement root = doc.Root;
            if (root == null || root.Name.LocalName != "worktimetracker")
                throw new InvalidDataException("Invalid configuration XML: missing <worktimetracker> root element.");

            string headColorRaw = root.Attribute("headcolor")?.Value;
            string workDurationRaw = root.Attribute("workduration")?.Value;
            if (String.IsNullOrWhiteSpace(workDurationRaw) || !Int32.TryParse(workDurationRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int workDuration))
                throw new InvalidDataException("Invalid or missing 'workduration' attribute.");

            bool isNewFormat = true;
            try
            {
                if (String.IsNullOrWhiteSpace(headColorRaw) || !(ColorConverter.ConvertFromString(headColorRaw) is Color))
                    isNewFormat = false;
            }
            catch
            {
                isNewFormat = false;
            }

            Color trayColor;
            if (isNewFormat)
            {
                trayColor = (Color)ColorConverter.ConvertFromString(headColorRaw);
            }
            else if (Int32.TryParse(headColorRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int argb))
            {
                trayColor = Helper.ColorFromArgb(argb);
            }
            else
            {
                throw new InvalidDataException("Invalid or missing 'headcolor' attribute.");
            }

            XElement breaksElement = root.Element("breaks") ?? throw new InvalidDataException("Missing <breaks> element.");
            XElement thresholdsElement = root.Element("thresholds") ?? throw new InvalidDataException("Missing <thresholds> element.");
            XElement phrasesElement = root.Element("phrases") ?? throw new InvalidDataException("Missing <phrases> element.");

            List<Break> importedBreaks = ReadBreaks(breaksElement, allowLegacyBinary: !isNewFormat);
            List<Threshold> importedThresholds = ReadThresholds(thresholdsElement, allowLegacyArgbInt: !isNewFormat);
            List<Subtitle> importedSubtitles = ReadSubtitles(phrasesElement);

            BatchUpdate(() =>
            {
                setWorkDuration(workDuration);
                setTrayIconColor(trayColor);
                setBreaks(importedBreaks);
                setThresholds(importedThresholds);
                setSubtitles(importedSubtitles);
            });
        }

        public static void HistoryToXML(string filename)
        {
            XDocument doc = LoadOrCreateExportDocument(filename);
            XElement root = doc.Root;

            ReplaceOrAddElement(root, BuildHistoryElement(_lDays));

            Config.SaveXDocumentAtomic(doc, filename);
        }

        public static void XMLToHistory(string filename)
        {
            XDocument doc = Config.LoadXDocument(filename);
            XElement root = doc.Root;
            if (root == null || root.Name.LocalName != "worktimetracker")
                throw new InvalidDataException("Invalid history XML: missing <worktimetracker> root element.");

            XElement historyElement = root.Element("history") ?? throw new InvalidDataException("Missing <history> element.");
            List<Day> importedDays = ReadHistory(historyElement);
            setDays(importedDays);
        }

        private static void ResetToDefaults()
        {
            _cTrayIcon = Config.CreateDefaultTrayIconColor();
            _iWorkDuration = Config.DefaultWorkDuration;
            _dtWorkStartTime = DateTime.MinValue;
            _dtLastLockTime = DateTime.MinValue;
            _lDays = new List<Day>();
            _lBreaks = Config.CreateDefaultBreaks().OrderBy(x => x.starttime).ToList();
            _lSubtitles = Config.CreateDefaultSubtitles().OrderBy(x => x.rangestart).ToList();
            _lThresholds = Config.CreateDefaultThresholds().OrderBy(x => x.value).ToList();
        }

        private static XDocument LoadOrCreateExportDocument(string filename)
        {
            if (File.Exists(filename))
            {
                try
                {
                    XDocument existing = Config.LoadXDocument(filename);
                    if (existing.Root != null && existing.Root.Name.LocalName == "worktimetracker")
                        return existing;
                }
                catch
                {
                    // Overwrite unreadable/unrelated file with a clean document
                }
            }

            return new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement("worktimetracker"));
        }

        private static void ReplaceOrAddElement(XElement parent, XElement child)
        {
            XElement existing = parent.Element(child.Name);
            if (existing != null)
                existing.ReplaceWith(child);
            else
                parent.Add(child);
        }

        private static XElement BuildBreaksElement(IEnumerable<Break> breaks)
        {
            XElement breaksNode = new XElement("breaks");
            foreach (Break lBreak in breaks)
            {
                breaksNode.Add(new XElement("break",
                    new XAttribute("name", lBreak.name ?? String.Empty),
                    new XAttribute("enabled", lBreak.enabled.ToString(CultureInfo.InvariantCulture)),
                    new XAttribute("start", Config.FormatDateTime(lBreak.starttime)),
                    new XAttribute("duration", Config.FormatTimeSpan(lBreak.duration))));
            }
            return breaksNode;
        }

        private static XElement BuildSubtitlesElement(IEnumerable<Subtitle> subtitles)
        {
            XElement phrasesNode = new XElement("phrases");
            foreach (Subtitle lSubtitle in subtitles)
            {
                phrasesNode.Add(new XElement("phrase",
                    new XAttribute("start", lSubtitle.rangestart.ToString(CultureInfo.InvariantCulture)),
                    new XAttribute("end", lSubtitle.rangeend.ToString(CultureInfo.InvariantCulture)),
                    new XAttribute("string", lSubtitle.subtitle ?? String.Empty)));
            }
            return phrasesNode;
        }

        private static XElement BuildThresholdsElement(IEnumerable<Threshold> thresholds)
        {
            XElement thresholdsNode = new XElement("thresholds");
            foreach (Threshold lThreshold in thresholds)
            {
                thresholdsNode.Add(new XElement("threshold",
                    new XAttribute("name", lThreshold.name ?? String.Empty),
                    new XAttribute("value", lThreshold.value.ToString(CultureInfo.InvariantCulture)),
                    new XAttribute("color", lThreshold.colour.ToString())));
            }
            return thresholdsNode;
        }

        private static XElement BuildHistoryElement(IEnumerable<Day> days)
        {
            XElement historyNode = new XElement("history");
            foreach (Day lDay in days)
            {
                XElement dayNode = new XElement("day",
                    new XAttribute("start", Config.FormatDateTime(lDay.starttime)),
                    new XAttribute("end", Config.FormatDateTime(lDay.endtime)));

                if (lDay.workDurationMinutes.HasValue)
                    dayNode.Add(new XAttribute("workduration", lDay.workDurationMinutes.Value.ToString(CultureInfo.InvariantCulture)));
                if (lDay.breakDuration.HasValue)
                    dayNode.Add(new XAttribute("breakduration", Config.FormatTimeSpan(lDay.breakDuration.Value)));

                historyNode.Add(dayNode);
            }
            return historyNode;
        }

        private static List<Break> ReadBreaks(XElement breaksElement, bool allowLegacyBinary)
        {
            List<Break> result = new List<Break>();
            foreach (XElement breakNode in breaksElement.Elements("break"))
            {
                string name = breakNode.Attribute("name")?.Value ?? String.Empty;
                bool enabled = Config.ParseBool(breakNode.Attribute("enabled")?.Value, true);

                string startRaw = breakNode.Attribute("start")?.Value;
                string durationRaw = breakNode.Attribute("duration")?.Value;

                DateTime start;
                TimeSpan duration;

                if (allowLegacyBinary && Int64.TryParse(startRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out long startBin))
                    start = DateTime.FromBinary(startBin);
                else if (!Config.TryParseDateTimeStrict(startRaw, out start))
                    throw new InvalidDataException("Invalid break 'start' value: " + startRaw);

                if (allowLegacyBinary && Int64.TryParse(durationRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out long durationTicks))
                    duration = TimeSpan.FromTicks(durationTicks);
                else if (!Config.TryParseTimeSpanStrict(durationRaw, out duration))
                    throw new InvalidDataException("Invalid break 'duration' value: " + durationRaw);

                result.Add(new Break(name, enabled, duration, start));
            }
            return result;
        }

        private static List<Threshold> ReadThresholds(XElement thresholdsElement, bool allowLegacyArgbInt)
        {
            List<Threshold> result = new List<Threshold>();
            foreach (XElement thresholdNode in thresholdsElement.Elements("threshold"))
            {
                string name = thresholdNode.Attribute("name")?.Value ?? String.Empty;
                string valueRaw = thresholdNode.Attribute("value")?.Value;
                if (!Int32.TryParse(valueRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
                    throw new InvalidDataException("Invalid threshold 'value': " + valueRaw);

                string colorRaw = thresholdNode.Attribute("color")?.Value;
                Color color = Config.ParseColor(colorRaw, allowLegacyArgbInt, Colors.Pink);
                result.Add(new Threshold(name, color, value));
            }
            return result;
        }

        private static List<Subtitle> ReadSubtitles(XElement phrasesElement)
        {
            List<Subtitle> result = new List<Subtitle>();
            foreach (XElement phraseNode in phrasesElement.Elements("phrase"))
            {
                string subtitle = phraseNode.Attribute("string")?.Value ?? String.Empty;
                string startRaw = phraseNode.Attribute("start")?.Value;
                string endRaw = phraseNode.Attribute("end")?.Value;

                if (!Int32.TryParse(startRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int start) ||
                    !Int32.TryParse(endRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int end))
                    throw new InvalidDataException("Invalid phrase range attributes.");

                result.Add(new Subtitle(start, end, subtitle));
            }
            return result;
        }

        private static List<Day> ReadHistory(XElement historyElement)
        {
            List<Day> result = new List<Day>();
            foreach (XElement dayNode in historyElement.Elements("day"))
            {
                string startRaw = dayNode.Attribute("start")?.Value;
                string endRaw = dayNode.Attribute("end")?.Value;
                if (!Config.TryParseDateTimeStrict(startRaw, out DateTime start) ||
                    !Config.TryParseDateTimeStrict(endRaw, out DateTime end))
                    throw new InvalidDataException("Invalid history day 'start' or 'end' attribute.");

                int? workDuration = null;
                string workDurationRaw = dayNode.Attribute("workduration")?.Value;
                if (!String.IsNullOrWhiteSpace(workDurationRaw) &&
                    Int32.TryParse(workDurationRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedDuration))
                    workDuration = parsedDuration;

                TimeSpan? breakDuration = null;
                string breakDurationRaw = dayNode.Attribute("breakduration")?.Value;
                if (!String.IsNullOrWhiteSpace(breakDurationRaw) &&
                    Config.TryParseTimeSpanStrict(breakDurationRaw, out TimeSpan parsedBreak))
                    breakDuration = parsedBreak;

                result.Add(new Day(start, end, workDuration, breakDuration));
            }
            return result;
        }
    }
}
