using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Threading;
using MediaColor = System.Windows.Media.Color;
using MediaColors = System.Windows.Media.Colors;

namespace WorkTimeTracker
{
    class ui_NotifyIcon : IDisposable
    {
        public NotifyIcon trayIcon;
        private DispatcherTimer tUpdateIcon;
        private Boolean bIcon;
        private MediaColor? _lastHeadColor;
        private MediaColor? _lastClockColor;
        private bool _disposed;

        public ui_NotifyIcon()
        {
            trayIcon = new NotifyIcon();
            trayIcon.Text = "WorkTimeTracker";
            trayIcon.ContextMenu = IconCreateMenu();
            UpdateIcon();
            trayIcon.Visible = true;

            tUpdateIcon = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            tUpdateIcon.Tick += tUpdateIcon_Tick;
            tUpdateIcon.Start();
        }

        private ContextMenu IconCreateMenu()
        {
            ContextMenu contextMenu = new ContextMenu();
            contextMenu.MenuItems.Add(new MenuItem() { Text = "Settings", Name = "settings" });
            contextMenu.MenuItems.Add(new MenuItem() { Text = "History", Name = "history" });
            contextMenu.MenuItems.Add("-");
            contextMenu.MenuItems.Add(new MenuItem() { Text = "Exit", Name = "exit" });
            return contextMenu;
        }

        private void tUpdateIcon_Tick(object sender, EventArgs e)
        {
            UpdateIcon();
        }

        private void UpdateIcon()
        {
            if (_disposed || trayIcon == null)
                return;

            Colour headColor;
            Colour clockColor;

            if (!WorkdayHandler.getIsStarted())
            {
                headColor = UserData.getTrayIconColor();
                clockColor = new Colour(MediaColors.Transparent);
            }
            else
            {
                int percent = WorkdayHandler.getPercent(UserData.getWorkTimeStart());
                Colour progressColor = Helper.getProgressColor(percent);

                if (percent == 100)
                {
                    if (bIcon)
                    {
                        headColor = UserData.getTrayIconColor();
                        clockColor = progressColor;
                        bIcon = false;
                    }
                    else
                    {
                        headColor = progressColor;
                        clockColor = UserData.getTrayIconColor();
                        bIcon = true;
                    }
                }
                else
                {
                    headColor = UserData.getTrayIconColor();
                    clockColor = progressColor;
                }
            }

            MediaColor currentHead = headColor;
            MediaColor currentClock = clockColor;
            if (_lastHeadColor == currentHead && _lastClockColor == currentClock)
                return;

            Icon newIcon = Helper.getTrayIcon(headColor, clockColor);
            Icon oldIcon = trayIcon.Icon;
            trayIcon.Icon = newIcon;
            oldIcon?.Dispose();

            _lastHeadColor = currentHead;
            _lastClockColor = currentClock;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            if (tUpdateIcon != null)
            {
                tUpdateIcon.Stop();
                tUpdateIcon.Tick -= tUpdateIcon_Tick;
                tUpdateIcon = null;
            }

            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                Icon oldIcon = trayIcon.Icon;
                trayIcon.Icon = null;
                oldIcon?.Dispose();

                trayIcon.ContextMenu?.Dispose();
                trayIcon.Dispose();
                trayIcon = null;
            }
        }
    }
}
