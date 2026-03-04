using System;
using System.Collections.Generic;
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
using System.Data.Sql;
using System.Data.SqlClient;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Forms;
using SmartWorkoutAssistant.UI_Pages;
using System.Windows.Forms;
using Path = System.IO.Path;
//using Microsoft.Samples.Kinect.BodyBasics;

namespace SmartWorkoutAssistant
{
    /// <summary>
    /// Interaction logic for HomePage.xaml
    /// </summary>
    public partial class HomePage : Page
    {
        private readonly string workout_path = Directory.GetParent(System.IO.Directory.GetCurrentDirectory()).Parent.Parent.FullName + "\\data\\";
        public class RecentWorkout
        {
            public string WorkoutName { get; set; }
            public double AverageAccuracy { get; set; }
        }

        public class AllWorkout
        {
            public string WorkoutName { get; set; }
        }
        public HomePage()
        {
            InitializeComponent();
            this.textUserName.Text = "Hello, " + UserInfo.user_name;

            // get user id from login table
            string userIdSql = "SELECT UserID FROM login_tbl where [UserName] Like '" + UserInfo.user_name + "'";
            DataTable userIdTbl = clsDB.Get_DataTable(userIdSql);

            if (userIdTbl.Rows.Count > 0)
            {

                // RECENT WORKOUTS
                int userId = Convert.ToInt32(userIdTbl.Rows[0]["UserID"]);
                UserInfo.user_id = userId;
                string id = UserInfo.user_id.ToString();

                // display user form average
                string accAverageSql = "SELECT AVG(accuracy) AS AverageAccuracy FROM UserWorkouts WHERE UserID like '" + id + "'";
                DataTable accAverageTbl = clsDB.Get_DataTable(accAverageSql);

                
                string avgAcc = Convert.ToString(accAverageTbl.Rows[0]["AverageAccuracy"]);
                if (avgAcc == "")
                {
                    avgAcc = "0";
                }
                

                Debug.WriteLine("Average acc is: " + avgAcc);

                // 4 char limit to truncate 1 decimal place (xx.x)
                if (avgAcc.Length > 4)
                {
                    avgAcc = avgAcc.Substring(0, 4);
                }
                this.textFormAverage.Text = "Form Average: " + avgAcc + "%";

                // get unique recent workouts, order by most recent
                string userWorkoutsSql = "SELECT workout_type, accuracy FROM UserWorkouts WHERE id in (SELECT MAX(id) FROM UserWorkouts WHERE UserID like '" + id + "' GROUP BY workout_type) ORDER BY id DESC";
                DataTable userWorkoutsTbl = clsDB.Get_DataTable(userWorkoutsSql);
                Debug.WriteLine(userWorkoutsTbl);

                List<RecentWorkout> userWorkouts = new List<RecentWorkout>();

                // loop through rows
                foreach (DataRow row in userWorkoutsTbl.Rows)
                {
                    userWorkouts.Add(new RecentWorkout() { WorkoutName = row["workout_type"].ToString(), AverageAccuracy = Math.Round(Convert.ToDouble(row["accuracy"]), 2) });
                }
                if (userWorkouts.Count == 0)
                {
                    this.No_Recent_Label.Content = "No recent workouts";
                } else
                {
                    this.No_Recent_Label.Content = "";
                }

                // Fetch all user defined workouts
                string userCreatedWorkoutsSql = "SELECT workout_type FROM Workouts WHERE [created_by] Like '" + id + "' ORDER BY id DESC";
                DataTable userCreatedWorkoutsTbl = clsDB.Get_DataTable(userCreatedWorkoutsSql);
                List<AllWorkout> allWorkouts = new List<AllWorkout>();

                foreach (DataRow row in userCreatedWorkoutsTbl.Rows)
                {
                    allWorkouts.Add(new AllWorkout() { WorkoutName = row["workout_type"].ToString() });
                }

                // ALL WORKOUTS
                // Fetch all workouts baked into the app
                string allWorkoutsSql = "SELECT workout_type FROM Workouts WHERE [created_by] IS NULL";
                DataTable allWorkoutsTbl = clsDB.Get_DataTable(allWorkoutsSql);

                foreach (DataRow row in allWorkoutsTbl.Rows)
                {
                    allWorkouts.Add(new AllWorkout() { WorkoutName = row["workout_type"].ToString() });
                }


                recentWorkoutList.ItemsSource = userWorkouts;
                newSessionList.ItemsSource = allWorkouts;

            }

            Debug.WriteLine("It should be uploaded");

            // List<RecentWorkout> items = new List<RecentWorkout>();
            List<AllWorkout> items2 = new List<AllWorkout>();

            // items.Add(new RecentWorkout() { WorkoutName = "Bicep Curl", AverageAccuracy = 90 });
            // items.Add(new RecentWorkout() { WorkoutName = "jumping jacks", AverageAccuracy = 10.2 });
            // items.Add(new RecentWorkout() { WorkoutName = "type3", AverageAccuracy = 0 });
            // items.Add(new RecentWorkout() { WorkoutName = "type4", AverageAccuracy = 0 });
            // items.Add(new RecentWorkout() { WorkoutName = "type5", AverageAccuracy = 0 });
            // items.Add(new RecentWorkout() { WorkoutName = "type6", AverageAccuracy = 0 });
            // items.Add(new RecentWorkout() { WorkoutName = "type7", AverageAccuracy = 0 });


            // items2.Add(new AllWorkout() { WorkoutName = "Bicep Curl" });
            // items2.Add(new AllWorkout() { WorkoutName = "jumping jacks" });
            // items2.Add(new AllWorkout() { WorkoutName = "type3" });
            // items2.Add(new AllWorkout() { WorkoutName = "type4" });
            // items2.Add(new AllWorkout() { WorkoutName = "type5" });
            // items2.Add(new AllWorkout() { WorkoutName = "type6" });
            // items2.Add(new AllWorkout() { WorkoutName = "type7" });

            // recentWorkoutList.ItemsSource = items;
            // newSessionList.ItemsSource = items2;
        }

        private void View_History_Button_Click(object sender, RoutedEventArgs e)
        {
            UserHistory page2 = new UserHistory();
            this.NavigationService.Navigate(page2);
        }

        private void Logout_Button_Click(object sender, RoutedEventArgs e)
        {
            LoginPage page2 = new LoginPage();
            this.NavigationService.Navigate(page2);
        }

        private void Record_New_Button_Click(object sender, RoutedEventArgs e)
        {
            var window = new RecordNewExercisePrompt();

            if ((bool)window.ShowDialog())
            {
                UserInfo.recording_new = true;
                UserInfo.recording_new_workout = window.exercise_name;

                this.NavigationService.Navigate(new WorkSession());
            }
            else
            {
                System.Windows.MessageBox.Show("Name for Exercise not provided");
            }
        }


        private void recentWorkoutList_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var selectedWorkout = (RecentWorkout)recentWorkoutList.SelectedValue;
            if (selectedWorkout != null)
            {
                if (File.Exists(workout_path + selectedWorkout.WorkoutName + ".json"))
                {
                    UserInfo.workout_name = selectedWorkout.WorkoutName;
                    this.NavigationService.Navigate(new WorkSession());
                }
                else
                {
                    recentWorkoutList.SelectedValue = null;
                }
            }
        }

        private void newSessionList_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var selectedWorkout = (AllWorkout)newSessionList.SelectedValue;
            if (selectedWorkout != null)
            {
                if (File.Exists(workout_path + selectedWorkout.WorkoutName + ".json"))
                {
                    UserInfo.workout_name = selectedWorkout.WorkoutName;
                    this.NavigationService.Navigate(new WorkSession());
                }
                else
                {
                    newSessionList.SelectedValue = null;
                }
            }
        }
    }
}
