using System;
using System.Threading;
using System.Windows;

namespace WorkTimeTracker
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private const string SingleInstanceMutexName = "Local\\WorkTimeTracker_SingleInstance";

        private Mutex _singleInstanceMutex;
        private bool _ownsMutex;
        private ui_NotifyIcon _notifyIcon;
        private SessionHandler _userSession;
        private WindowManager _windowManager;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out _ownsMutex);
            if (!_ownsMutex)
            {
                MessageBox.Show("WorkTimeTracker is already running in the system tray.", "WorkTimeTracker", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown(0);
                return;
            }

            try
            {
                UserData.ReadConfig();

                _windowManager = new WindowManager();

                _notifyIcon = new ui_NotifyIcon();
                _notifyIcon.trayIcon.Click += OnTrayClick;
                _notifyIcon.trayIcon.ContextMenu.MenuItems["settings"].Click += OnSettingsClick;
                _notifyIcon.trayIcon.ContextMenu.MenuItems["history"].Click += OnHistoryClick;
                _notifyIcon.trayIcon.ContextMenu.MenuItems["exit"].Click += OnExitClick;

                _userSession = new SessionHandler();
                _userSession.MyWorkdayEvent += OnSessionStateChange;
                _userSession.VerifySessionState();
            }
            catch (Exception ex)
            {
                CleanupResources();
                MessageBox.Show("Startup error: " + ex.Message + Environment.NewLine + ex.StackTrace, "WorkTimeTracker Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            CleanupResources();
            base.OnExit(e);
        }

        private void OnSessionStateChange()
        {
            if (Dispatcher != null && !Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(OnSessionStateChange));
                return;
            }

            _windowManager?.ShowWorkdayAutomation();
        }

        private void OnTrayClick(object sender, EventArgs e)
        {
            if (e is System.Windows.Forms.MouseEventArgs mouseArgs && mouseArgs.Button == System.Windows.Forms.MouseButtons.Left)
                _windowManager?.ShowOrToggleNotification();
        }

        private void OnSettingsClick(object sender, EventArgs e)
        {
            _windowManager?.ShowSettings();
        }

        private void OnHistoryClick(object sender, EventArgs e)
        {
            _windowManager?.ShowHistory();
        }

        private void OnExitClick(object sender, EventArgs e)
        {
            Shutdown(0);
        }

        private void CleanupResources()
        {
            if (_userSession != null)
            {
                _userSession.MyWorkdayEvent -= OnSessionStateChange;
                _userSession.Dispose();
                _userSession = null;
            }

            if (_windowManager != null)
            {
                _windowManager.CloseAll();
                _windowManager = null;
            }

            if (_notifyIcon != null)
            {
                _notifyIcon.Dispose();
                _notifyIcon = null;
            }

            if (_singleInstanceMutex != null)
            {
                if (_ownsMutex)
                {
                    try { _singleInstanceMutex.ReleaseMutex(); }
                    catch (ApplicationException) { }
                    _ownsMutex = false;
                }

                _singleInstanceMutex.Dispose();
                _singleInstanceMutex = null;
            }
        }
    }
}
