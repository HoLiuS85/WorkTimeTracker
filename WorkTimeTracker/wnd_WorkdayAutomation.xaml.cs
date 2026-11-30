using System;
using System.Windows;

namespace WorkTimeTracker
{
    /// <summary>
    /// Interaktionslogik für wnd_WorkdayAutomation.xaml
    /// </summary>
    public partial class wnd_WorkdayAutomation : Window
    {
        public wnd_WorkdayAutomation()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            DateTime dtTempNow = DateTime.Now;

            if (!WorkdayHandler.getIsStarted())
            {
                Title = "First daily logon detected - No workday active";
                cbEndWorkday.IsEnabled = false;
                cbEndWorkday.IsChecked = false;
                pickerEndTime.IsEnabled = false;
                pickerStartTime.Value = dtTempNow;
            }
            else
            {
                DateTime workStart = UserData.getWorkTimeStart();
                DateTime lastLock = UserData.getLastLockTime();

                Title = "First daily logon detected - Workday on '" + workStart.ToShortDateString() + "' still active";
                pickerStartTime.Value = dtTempNow;

                // Guard against missing/stale LastLockTime or a lock timestamp on a different calendar date
                if (lastLock.Date == workStart.Date && lastLock >= workStart && lastLock <= dtTempNow)
                {
                    pickerEndTime.Value = lastLock;
                }
                else
                {
                    DateTime expectedEnd = WorkdayHandler.getWorkTimeEnd(workStart);
                    DateTime endOfStartDay = workStart.Date.Add(new TimeSpan(23, 59, 59));
                    if (expectedEnd.Date > workStart.Date)
                        expectedEnd = endOfStartDay;

                    pickerEndTime.Value = expectedEnd <= dtTempNow ? expectedEnd : dtTempNow;
                }
            }
        }

        #region UI Events
        private void buttonOK_Click(object sender, RoutedEventArgs e)
        {
            bool endWorkday = cbEndWorkday.IsChecked == true;
            bool startWorkday = cbStartWorkday.IsChecked == true;

            if (endWorkday && !pickerEndTime.Value.HasValue)
            {
                MessageBox.Show("Please enter a valid end time.", "Invalid input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (startWorkday && !pickerStartTime.Value.HasValue)
            {
                MessageBox.Show("Please enter a valid start time.", "Invalid input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            UserData.BatchUpdate(() =>
            {
                if (endWorkday)
                    WorkdayHandler.WorkdayEnd(pickerEndTime.Value.Value);

                if (startWorkday)
                {
                    WorkdayHandler.WorkdayStart(UserData.getWorkDuration(), pickerStartTime.Value.Value);
                    UserData.setLastLockTime(DateTime.Now);
                }
            });

            Close();
        }

        private void buttonCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
        #endregion
    }
}
