using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace WorkTimeTracker
{
    /// <summary>
    /// Interaction logic for wndNotification.xaml
    /// </summary>
    public partial class wnd_Notification : Window
    {
        public event Action RequestOpenStartModify;
        public event Action RequestOpenEnd;

        private DispatcherTimer _updateTimer;

        public wnd_Notification()
        {
            InitializeComponent();
        }

        private void UpdateTimer_Tick(object sender, EventArgs e)
        {
            UpdateWorkdayDisplay();
        }

        private void UpdateWorkdayDisplay()
        {
            DateTime workStart = UserData.getWorkTimeStart();
            TimeSpan remaining = WorkdayHandler.getWorkTimeRemaining(workStart);
            int percent = WorkdayHandler.getPercent(workStart);

            labelRemainingTime.Text = Helper.FormatTimeSpan(remaining, showNegativeSign: false);
            labelRemainingText.Text = remaining < TimeSpan.Zero ? "Overtime:" : "Remaining Time:";
            labelElapsedTime.Text = Helper.FormatTimeSpan(WorkdayHandler.getWorkTimeElapsed(workStart), showNegativeSign: true);
            labelEndTime.Text = WorkdayHandler.getWorkTimeEnd(workStart).ToShortTimeString();
            labelStartTime.Text = workStart.ToShortTimeString();
            labelPercentage.Text = percent.ToString() + "%";
            progressbarWorktime.Value = percent;
            progressbarWorktime.Foreground = new SolidColorBrush(Helper.getProgressColor(percent));
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            labelHeaderSubtitle.Text = Helper.getSubtitle(WorkdayHandler.getPercent(UserData.getWorkTimeStart()));
            UpdateWorkdayDisplay();

            if (!WorkdayHandler.getIsStarted())
            {
                labelWorkdayModify.Visibility = Visibility.Collapsed;
                labelWorkdayStartEnd.Text = "Start new Workday";
            }
            else
            {
                labelWorkdayModify.Visibility = Visibility.Visible;
                labelWorkdayStartEnd.Text = "End current Workday";
            }

            _updateTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(10)
            };
            _updateTimer.Tick += UpdateTimer_Tick;
            _updateTimer.Start();
        }

        protected override void OnClosed(EventArgs e)
        {
            if (_updateTimer != null)
            {
                _updateTimer.Stop();
                _updateTimer.Tick -= UpdateTimer_Tick;
                _updateTimer = null;
            }

            base.OnClosed(e);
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

        private void Label_OnMouseEnter(object sender, MouseEventArgs e)
        {
            ((TextBlock)sender).TextDecorations.Add(TextDecorations.Underline[0]);
        }

        private void Label_OnMouseLeave(object sender, MouseEventArgs e)
        {
            ((TextBlock)sender).TextDecorations.Remove(TextDecorations.Underline[0]);
        }

        private void labelStartEnd_OnMouseClick(object sender, MouseButtonEventArgs e)
        {
            Action callback = !WorkdayHandler.getIsStarted() ? RequestOpenStartModify : RequestOpenEnd;
            Close();
            callback?.Invoke();
        }

        private void LabelModify_OnMouseClick(object sender, MouseButtonEventArgs e)
        {
            Action callback = RequestOpenStartModify;
            Close();
            callback?.Invoke();
        }
        #endregion
    }
}
