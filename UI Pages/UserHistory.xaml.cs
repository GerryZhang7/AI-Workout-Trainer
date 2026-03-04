using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using LiveCharts;
using LiveCharts.Wpf;

namespace SmartWorkoutAssistant
{
    /// <summary>
    /// Interaction logic for UserHistory.xaml
    /// </summary>
    public partial class UserHistory : Page
    {
        public UserHistory()
        {
            InitializeComponent();
            DataContext = this;
            List<HomePage.RecentWorkout> items = new List<HomePage.RecentWorkout>();

            // items.Add(new HomePage.RecentWorkout() { WorkoutName = "Bicep Curl", AverageAccuracy = 90 });
            // items.Add(new HomePage.RecentWorkout() { WorkoutName = "jumping jacks", AverageAccuracy = 10.2 });
            // items.Add(new HomePage.RecentWorkout() { WorkoutName = "type3", AverageAccuracy = 0 });
            // items.Add(new HomePage.RecentWorkout() { WorkoutName = "type4", AverageAccuracy = 0 });
            // items.Add(new HomePage.RecentWorkout() { WorkoutName = "type5", AverageAccuracy = 0 });
            // items.Add(new HomePage.RecentWorkout() { WorkoutName = "type6", AverageAccuracy = 0 });
            // items.Add(new HomePage.RecentWorkout() { WorkoutName = "type7", AverageAccuracy = 0 });
            // recentWorkoutList.ItemsSource = items;

            string id = UserInfo.user_id.ToString();
            string userWorkoutsSql = "SELECT workout_type, accuracy FROM UserWorkouts WHERE UserID like '" + id + "' ORDER BY workout_type ASC, id ASC";
            DataTable userWorkoutsTbl = clsDB.Get_DataTable(userWorkoutsSql);
            
            if (userWorkoutsTbl.Rows.Count > 0) {
                string currWorkout = Convert.ToString(userWorkoutsTbl.Rows[0]["workout_type"]);
                int i = 0; //series index

                SeriesCollection = new SeriesCollection
                {
                    new LineSeries
                    {
                        Title = currWorkout,
                        Values = new ChartValues<double> { }
                    },
                };

                foreach (DataRow row in userWorkoutsTbl.Rows) {
                    // create new line for each workout
                    if (currWorkout != Convert.ToString(row["workout_type"])) {
                        i++;
                        currWorkout = Convert.ToString(row["workout_type"]);
                        SeriesCollection.Add(new LineSeries
                        {
                            AreaLimit = -10,
                            Title = currWorkout,
                            Values = new ChartValues<double> { }
                        });
                    }

                    SeriesCollection[i].Values.Add(Convert.ToDouble(row["accuracy"]));
                }
            }

            
        }
        public SeriesCollection SeriesCollection { get; set; }

        private void Back_Button_Click(object sender, RoutedEventArgs e)
        {
            //this.NavigationService.GoBack();
            HomePage page2 = new HomePage();
            this.NavigationService.Navigate(page2);
            //this.NavigationService.Navigate(new Uri("HomePage.xaml", UriKind.Relative));

        }

        private void recentWorkoutList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedWorkout = (HomePage.RecentWorkout)recentWorkoutList.SelectedValue;
            UserInfo.workout_name = selectedWorkout.WorkoutName;

            WorkSession page2 = new WorkSession();
            this.NavigationService.Navigate(page2);
        }

        private void CartesianChart_Loaded(object sender, RoutedEventArgs e)
        {

        }
    }
}
