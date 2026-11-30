using System;
using System.Windows;

namespace WorkTimeTracker
{
    /// <summary>
    /// Interaction logic for wnd_WorkdayStart.xaml
    /// </summary>
    public partial class wnd_WorkdayStart : Window
    {
        public wnd_WorkdayStart()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (!WorkdayHandler.getIsStarted())
            {
                labelHeaderTitle.Text = "Start new Workday";
                pickerStartTime.Value = DateTime.Now;
            }
            else
            {
                labelHeaderTitle.Text = "Modify current Workday";
                pickerStartTime.Value = UserData.getWorkTimeStart();
            }

            pickerWorkDuration.Value = UserData.getWorkDuration();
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

        private void buttonCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void buttonSave_Click(object sender, RoutedEventArgs e)
        {
            if (!pickerWorkDuration.Value.HasValue || pickerWorkDuration.Value.Value < 0)
            {
                MessageBox.Show("Please enter a valid work duration.", "Invalid input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!pickerStartTime.Value.HasValue)
            {
                MessageBox.Show("Please enter a valid start time.", "Invalid input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            WorkdayHandler.WorkdayStart(pickerWorkDuration.Value.Value, pickerStartTime.Value.Value);
            Close();
        }
        #endregion
    }
}
