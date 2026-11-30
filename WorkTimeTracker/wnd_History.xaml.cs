using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace WorkTimeTracker
{
    /// <summary>
    /// Interaktionslogik für wnd_History.xaml
    /// </summary>
    public partial class wnd_History : Window
    {
        ObservableCollection<Day> lDay;
        private ListSortDirection _dateSortDirection = ListSortDirection.Descending;

        public wnd_History()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            //Import configuration into temporary variables
            lDay = new ObservableCollection<Day>(UserData.getDays());

            //Initialize user control values
            lvDays.ItemsSource = lDay;
            ApplyDateSort();
        }

        private void ApplyDateSort()
        {
            ICollectionView view = CollectionViewSource.GetDefaultView(lvDays.ItemsSource);
            if (view == null)
                return;

            using (view.DeferRefresh())
            {
                view.SortDescriptions.Clear();
                view.SortDescriptions.Add(new SortDescription(nameof(Day.starttime), _dateSortDirection));
            }

            headerDate.Content = _dateSortDirection == ListSortDirection.Descending ? "Date ▼" : "Date ▲";
        }

        #region UI Event Handler
        private void headerDate_Click(object sender, RoutedEventArgs e)
        {
            _dateSortDirection = _dateSortDirection == ListSortDirection.Descending
                ? ListSortDirection.Ascending
                : ListSortDirection.Descending;

            ApplyDateSort();
        }

        private void buttonItemAdd_Click(object sender, RoutedEventArgs e)
        {
            DateTime today = DateTime.Today;
            Day newDay = new Day(today, today, UserData.getWorkDuration(), TimeSpan.Zero);
            lDay.Add(newDay);
            lvDays.ScrollIntoView(newDay);
        }

        private void buttonItemDelete_OnClick(object sender, RoutedEventArgs e)
        {
            Button b = sender as Button;

            if (b?.CommandParameter is Day day)
                lDay.Remove(day);
        }

        private void buttonImport_OnClick(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog() { CheckFileExists = true, Filter = "XML Files (*.xml)|*.xml" };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    UserData.XMLToHistory(openFileDialog.FileName);
                    Window_Loaded(null, new RoutedEventArgs());
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show("Failed to import Workday History from: " + openFileDialog.FileName + Environment.NewLine + ex.Message, "Import failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void buttonExport_OnClick(object sender, RoutedEventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog() { CheckFileExists = false, ValidateNames = true, Filter = "XML Files (*.xml)|*.xml" };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    UserData.HistoryToXML(saveFileDialog.FileName);
                    System.Windows.MessageBox.Show("Workday History successfully exported to: " + saveFileDialog.FileName, "Export successful", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show("Failed to export Workday History to: " + saveFileDialog.FileName + Environment.NewLine + ex.Message, "Export failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void buttonSave_OnClick(object sender, RoutedEventArgs e)
        {
            UserData.setDays(lDay.ToList());

            Close();
        }

        private void buttonCancel_OnClick(object sender, RoutedEventArgs e)
        {
            Close();
        }
        #endregion
    }
}
