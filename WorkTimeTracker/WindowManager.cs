using System;
using System.Windows;
using System.Windows.Media;

namespace WorkTimeTracker
{
    internal sealed class WindowManager
    {
        private enum WindowPlacement
        {
            Default,
            CenterOnActiveScreen
        }

        private wnd_Settings _settingsWindow;
        private wnd_History _historyWindow;
        private wnd_WorkdayAutomation _automationWindow;
        private wnd_Notification _notificationWindow;
        private wnd_WorkdayStart _startModifyWindow;
        private wnd_WorkdayEnd _endWindow;

        private DateTime _lastNotificationDeactivatedUtc = DateTime.MinValue;

        public void ShowSettings()
        {
            ShowSingleWindow(ref _settingsWindow, () => new wnd_Settings(), WindowPlacement.Default);
        }

        public void ShowHistory()
        {
            ShowSingleWindow(ref _historyWindow, () => new wnd_History(), WindowPlacement.Default);
        }

        public void ShowWorkdayAutomation()
        {
            ShowSingleWindow(ref _automationWindow, () => new wnd_WorkdayAutomation(), WindowPlacement.CenterOnActiveScreen);
        }

        public void ShowOrToggleNotification()
        {
            // If the popup just closed due to clicking the tray icon itself, treat the click as a toggle-close
            if (_notificationWindow == null &&
                (DateTime.UtcNow - _lastNotificationDeactivatedUtc).TotalMilliseconds < 250)
            {
                return;
            }

            if (_notificationWindow != null)
            {
                _notificationWindow.Close();
                return;
            }

            wnd_Notification notification = new wnd_Notification();
            _notificationWindow = notification;

            notification.RequestOpenStartModify += ShowWorkdayStartModify;
            notification.RequestOpenEnd += ShowWorkdayEnd;
            notification.SizeChanged += OnPopupSizeChanged;
            notification.Deactivated += OnNotificationDeactivated;
            notification.Closed += OnNotificationClosed;

            notification.Show();
            notification.Activate();
        }

        public void ShowWorkdayStartModify()
        {
            ShowSingleWindow(ref _startModifyWindow, () => new wnd_WorkdayStart(), WindowPlacement.CenterOnActiveScreen);
        }

        public void ShowWorkdayEnd()
        {
            ShowSingleWindow(ref _endWindow, () => new wnd_WorkdayEnd(), WindowPlacement.CenterOnActiveScreen);
        }

        public void CloseAll()
        {
            CloseIfOpen(ref _notificationWindow);
            CloseIfOpen(ref _startModifyWindow);
            CloseIfOpen(ref _endWindow);
            CloseIfOpen(ref _automationWindow);
            CloseIfOpen(ref _settingsWindow);
            CloseIfOpen(ref _historyWindow);
        }

        private void ShowSingleWindow<T>(ref T field, Func<T> factory, WindowPlacement placement) where T : Window
        {
            if (field != null)
            {
                if (field.WindowState == WindowState.Minimized)
                    field.WindowState = WindowState.Normal;

                field.Activate();
                return;
            }

            T window = factory();
            field = window;

            if (placement == WindowPlacement.CenterOnActiveScreen)
                window.SizeChanged += OnCenteredWindowSizeChanged;

            window.Closed += (sender, args) =>
            {
                if (placement == WindowPlacement.CenterOnActiveScreen)
                    window.SizeChanged -= OnCenteredWindowSizeChanged;

                ClearWindowReference(window);
            };

            window.Show();
            window.Activate();
        }

        private void ClearWindowReference(Window window)
        {
            if (ReferenceEquals(_settingsWindow, window)) _settingsWindow = null;
            else if (ReferenceEquals(_historyWindow, window)) _historyWindow = null;
            else if (ReferenceEquals(_automationWindow, window)) _automationWindow = null;
            else if (ReferenceEquals(_startModifyWindow, window)) _startModifyWindow = null;
            else if (ReferenceEquals(_endWindow, window)) _endWindow = null;
        }

        private void OnNotificationDeactivated(object sender, EventArgs e)
        {
            _lastNotificationDeactivatedUtc = DateTime.UtcNow;
        }

        private void OnNotificationClosed(object sender, EventArgs e)
        {
            if (sender is wnd_Notification notification)
            {
                notification.RequestOpenStartModify -= ShowWorkdayStartModify;
                notification.RequestOpenEnd -= ShowWorkdayEnd;
                notification.SizeChanged -= OnPopupSizeChanged;
                notification.Deactivated -= OnNotificationDeactivated;
                notification.Closed -= OnNotificationClosed;
            }

            if (ReferenceEquals(_notificationWindow, sender))
                _notificationWindow = null;
        }

        private void OnPopupSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (sender is Window popup)
                PositionPopupNearCursor(popup);
        }

        private void OnCenteredWindowSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (sender is Window window)
                CenterWindowOnActiveScreen(window);
        }

        private static Rect GetActiveWorkAreaDip(Window window, out Point mouseDip)
        {
            System.Drawing.Point mousePx = System.Windows.Forms.Control.MousePosition;
            System.Windows.Forms.Screen screen = System.Windows.Forms.Screen.FromPoint(mousePx);
            System.Drawing.Rectangle workAreaPx = screen.WorkingArea;

            Matrix transform = Matrix.Identity;
            PresentationSource source = PresentationSource.FromVisual(window);
            if (source?.CompositionTarget != null)
                transform = source.CompositionTarget.TransformFromDevice;

            mouseDip = transform.Transform(new Point(mousePx.X, mousePx.Y));
            Point workTopLeft = transform.Transform(new Point(workAreaPx.Left, workAreaPx.Top));
            Point workBottomRight = transform.Transform(new Point(workAreaPx.Right, workAreaPx.Bottom));
            return new Rect(workTopLeft, workBottomRight);
        }

        internal static void CenterWindowOnActiveScreen(Window window)
        {
            Rect workArea = GetActiveWorkAreaDip(window, out _);

            double left = workArea.Left + ((workArea.Width - window.ActualWidth) / 2.0);
            double top = workArea.Top + ((workArea.Height - window.ActualHeight) / 2.0);

            if (left < workArea.Left)
                left = workArea.Left;
            if (top < workArea.Top)
                top = workArea.Top;

            window.Left = left;
            window.Top = top;
        }

        internal static void PositionPopupNearCursor(Window popup)
        {
            Rect workArea = GetActiveWorkAreaDip(popup, out Point mouseDip);

            double width = popup.ActualWidth;
            double height = popup.ActualHeight;

            double left = mouseDip.X - (width / 2.0);
            double top;

            if (mouseDip.Y <= workArea.Top + 60)
                top = workArea.Top;
            else if (mouseDip.Y >= workArea.Bottom - 60)
                top = workArea.Bottom - height;
            else
                top = mouseDip.Y - (height / 2.0);

            // Clamp strictly within the active monitor's working area
            if (left + width > workArea.Right)
                left = workArea.Right - width;
            if (left < workArea.Left)
                left = workArea.Left;

            if (top + height > workArea.Bottom)
                top = workArea.Bottom - height;
            if (top < workArea.Top)
                top = workArea.Top;

            popup.Left = left;
            popup.Top = top;
        }

        private static void CloseIfOpen<T>(ref T window) where T : Window
        {
            if (window == null)
                return;

            T target = window;
            window = null;
            try
            {
                target.Close();
            }
            catch (InvalidOperationException)
            {
                // Window is already closing
            }
        }
    }
}

