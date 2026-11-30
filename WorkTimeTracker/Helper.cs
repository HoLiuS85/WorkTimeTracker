using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Media;

namespace WorkTimeTracker
{
    static class Helper
    {
        #region DLL Includes
        [DllImport("user32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        private static extern bool DestroyIcon(IntPtr handle);
        #endregion

        private static readonly Random _random = new Random();

        // Get a random subtitle corresponding to workday progress by percent
        public static String getSubtitle(int percent)
        {
            List<Subtitle> lTemp = UserData.getSubtitles().FindAll((Subtitle item) => (percent < item.rangestart ? false : percent <= item.rangeend));
            if (lTemp.Count == 0)
                return String.Empty;

            int index;
            lock (_random)
            {
                index = _random.Next(0, lTemp.Count);
            }

            return lTemp[index].subtitle ?? String.Empty;
        }

        // Get a color corresponding to workday progress by percent
        public static Colour getProgressColor(int percent)
        {
            int clampedPercent = Math.Max(0, Math.Min(100, percent));
            int previous = 0;
            foreach (Threshold threshold in UserData.getThresholds())
            {
                if (clampedPercent >= previous && clampedPercent <= threshold.value)
                    return threshold.colour;

                previous = threshold.value;
            }
            
            return new Colour(Colors.Pink);
        }

        // Get tray icon that is created at runtime
        public static Icon getTrayIcon(Colour cHead, Colour cClock)
        {
            using (Bitmap rawHead = Properties.Resources.icon_head_128)
            using (Bitmap bmpResult = new Bitmap(rawHead.Width, rawHead.Height))
            {
                PointF pDpi = new PointF(rawHead.HorizontalResolution, rawHead.VerticalResolution);
                bmpResult.SetResolution(pDpi.X, pDpi.Y);

                using (Bitmap bmpHead = changeBitmapColor(rawHead, cHead))
                using (Graphics graphic = Graphics.FromImage(bmpResult))
                {
                    bmpHead.SetResolution(pDpi.X, pDpi.Y);
                    graphic.DrawImage(bmpHead, 0, 0);

                    if (cClock != new Colour(Colors.Transparent))
                    {
                        using (Bitmap rawClock = Properties.Resources.icon_clock_128)
                        using (Bitmap bmpClock = changeBitmapColor(rawClock, cClock))
                        {
                            bmpClock.SetResolution(pDpi.X, pDpi.Y);
                            graphic.DrawImage(bmpClock, 0, 0);
                        }
                    }
                }

                IntPtr hIcon = bmpResult.GetHicon();
                try
                {
                    using (Icon icoTemp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)icoTemp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }
                
        // change non-transparent pixels of bitmap to color
        public static Bitmap changeBitmapColor(Bitmap bmpTemp, Colour targetColor)
        {
            ColorMap[] remapTable = {
                new ColorMap {
                    OldColor = System.Drawing.Color.Black,
                    NewColor = System.Drawing.Color.FromArgb(targetColor.A, targetColor.R, targetColor.G, targetColor.B) } };

            Bitmap bmpResult = new Bitmap(bmpTemp.Width, bmpTemp.Height);
            bmpResult.SetResolution(bmpTemp.HorizontalResolution, bmpTemp.VerticalResolution);

            using (ImageAttributes imageAttributes = new ImageAttributes())
            using (Graphics g = Graphics.FromImage(bmpResult))
            {
                imageAttributes.SetRemapTable(remapTable, ColorAdjustType.Bitmap);
                g.DrawImage(bmpTemp, new Rectangle(0, 0, bmpTemp.Width, bmpTemp.Height), 0, 0, bmpTemp.Width, bmpTemp.Height, GraphicsUnit.Pixel, imageAttributes);
            }

            return bmpResult;
        }

        // Format a TimeSpan as HH:mm without wrapping at 24 hours
        public static string FormatTimeSpan(TimeSpan timeSpan, bool showNegativeSign = true, bool prefixPositiveSpace = false)
        {
            bool isNegative = timeSpan < TimeSpan.Zero;
            TimeSpan abs = timeSpan == TimeSpan.MinValue ? TimeSpan.MaxValue : timeSpan.Duration();
            long totalHours = (long)abs.TotalHours;
            string prefix = isNegative
                ? (showNegativeSign ? "-" : String.Empty)
                : (prefixPositiveSpace ? " " : String.Empty);
            return String.Format("{0}{1:00}:{2:00}", prefix, totalHours, abs.Minutes);
        }

        // convert argb string (WinForms) to media color (wpf)
        public static System.Windows.Media.Color ColorFromArgb(int argb)
        {
            byte[] bytes = BitConverter.GetBytes(argb);
            return System.Windows.Media.Color.FromArgb(bytes[3], bytes[2], bytes[1], bytes[0]);
        }
    }
}
