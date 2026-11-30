using System;
using System.Windows;

namespace WorkTimeTracker
{
    /// <summary>
    /// Interaction logic for wnd_WorkdayEnd.xaml
    /// </summary>
    public partial class wnd_WorkdayEnd : Window
    {
        public wnd_WorkdayEnd()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            pickerEndtime.Value = DateTime.Now;
        }

        #region UI Events
        private void Window_OnDeactivated(object sender, EventArgs e)
        {
            try
            {
                Close();
            }
            catch (InvalidOperationException)
            {
                // Window is already closing
            }
        }

        private void buttonCancel_OnClick(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void buttonSave_OnClick(object sender, RoutedEventArgs e)
        {
            if (!pickerEndtime.Value.HasValue)
            {
                MessageBox.Show("Please enter a valid end time.", "Invalid input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // End the current workday on the same calendar date as its start time
            DateTime workStart = UserData.getWorkTimeStart();
            DateTime selectedEnd = pickerEndtime.Value.Value;
            DateTime endTime = workStart.Date.Add(selectedEnd.TimeOfDay);

            WorkdayHandler.WorkdayEnd(endTime);
            base.Close();
        }
        #endregion
    }
}
