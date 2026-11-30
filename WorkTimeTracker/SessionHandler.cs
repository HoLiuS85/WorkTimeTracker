using Microsoft.Win32;
using System;

namespace WorkTimeTracker
{
    class SessionHandler : IDisposable
    {
        public delegate void EventDelegate();
        public event EventDelegate MyWorkdayEvent;

        private bool _disposed;

        private void OnWorkdayEvent()
        {
            MyWorkdayEvent?.Invoke();
        }

        public SessionHandler()
        {
            //Register Events for session End (Logoff/Shutdown)
            SystemEvents.SessionEnding += OnSessionEnding;

            //Register Event for session Switch (Un-/Lock Workstation)
            SystemEvents.SessionSwitch += SessionSwitch;
        }

        private void OnSessionEnding(object sender, SessionEndingEventArgs e)
        {
            //Call Session Change manually to store current time as last lock time
            SessionSwitch(null, new SessionSwitchEventArgs(SessionSwitchReason.SessionLogoff));
        }

        private void SessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            ////logoff or shutdown or locked
            if (e.Reason == SessionSwitchReason.SessionLogoff || e.Reason == SessionSwitchReason.SessionLock)
            {
                //Save the Lock timestamp
                UserData.setLastLockTime(DateTime.Now);
            }
            ////startup or logon or unlock
            else if (e.Reason == SessionSwitchReason.SessionLogon || e.Reason == SessionSwitchReason.SessionUnlock)
            {
                ////startup or logon or unlock
                VerifySessionState();
            }
        }

        public void VerifySessionState()
        {
            //If LastLockTime is not today
            if (!UserData.getLastLockTime().Date.Equals(DateTime.Now.Date))
            {
                //Raise the event
                OnWorkdayEvent();
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            SystemEvents.SessionEnding -= OnSessionEnding;
            SystemEvents.SessionSwitch -= SessionSwitch;
        }
    }
}
