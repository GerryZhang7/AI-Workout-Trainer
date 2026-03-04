using Accord.IO;
using Microsoft.Kinect;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Navigation;
using System.Windows.Shapes;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;

namespace SmartWorkoutAssistant
{
    /// <summary>
    /// Interaction logic for WorkoutSummary.xaml
    /// </summary>
    public partial class WorkoutSummary : Page, INotifyPropertyChanged, IDisposable
    {


        /// <summary>
        /// Object to render the user and saved skeleton
        /// </summary>
        private RenderTargetBitmap newImage = null;

        private List<Point> skeletonPoints = new List<Point>
        {
            new Point(275.887848,328.940216),
            new Point(272.913574,199.53334),
            new Point(269.935028,74.5368347),
            new Point(267.9677,15.619873),
            new Point(205.839645,136.589371),
            new Point(166.7381,235.033569),
            new Point(128.332062,299.7152),
            new Point(128.878555,304.8548),
            new Point(340.2317,135.69783),
            new Point(377.821075,233.556274),
            new Point(413.9464,301.0439),
            new Point(420.1931,322.288361),
            new Point(245.695587,328.147369),
            new Point(228.8114,501.6605),
            new Point(229.606781,663.4205),
            new Point(231.589844,665.8705),
            new Point(306.2289,328.200439),
            new Point(324.657745,501.599976),
            new Point(324.357269,663.3073),
            new Point(324.7721,665.7875),
            new Point(270.672272,105.204544),
            new Point(124.243973,335.7893),
            new Point(141.793,316.724182),
            new Point(424.5844,346.850525),
            new Point(439.033234,322.431335),
        };

        public WorkoutSummary()
        {
            this.newImage = new RenderTargetBitmap(590 , 675, 96.0, 96.0, PixelFormats.Pbgra32);

            InitializeComponent();
            // TODO: 
            this.textWorkoutName.Text = "Workout Type: " + UserInfo.workout_name;
            this.textWorkoutAccuracy.Text = "Workout Accuracy: " + Math.Round(UserInfo.Workout_Accuracy, 2) + "%";

            // insert data to userWorkouts DB
            float accuracy = (float) (double.IsNaN(UserInfo.Workout_Accuracy) ? 0 : UserInfo.Workout_Accuracy);
            string insertWorkoutSummarySQL = "INSERT INTO UserWorkouts ([workout_type], [accuracy], [rep_count], [sets], [UserID]) VALUES('" + UserInfo.workout_name + "','" + accuracy + "','" + UserInfo.rep_count + "','" + 0 + "','" + UserInfo.user_id + "'" + ")";
            clsDB.Execute_SQL(insertWorkoutSummarySQL);
            this.DataContext = this;

            RenderSkeleton();
        }

        private void RenderSkeleton()
        {
            UserInfo.user_skeleton_result.points = skeletonPoints;

            // Use a DrawingVisual and DrawingContext for drawing
            DrawingVisual dv = new DrawingVisual();
            this.newImage.Clear();
            dv.Opacity = 0.8;
            using (DrawingContext dc = dv.RenderOpen())
            {
                //dc.DrawRectangle(Brushes.Black, null, new Rect(new Size(590, 675)));
                SmartWorkoutUtils.DrawBody(UserInfo.user_skeleton_result,dc);
                //UserInfo.user_skeleton_result;
            }
            tb_neck_spine.Text = (UserInfo.user_skeleton_result.boneDifference[1] / UserInfo.summary_update_count).ToString("F2");
            tb_spine.Text = (UserInfo.user_skeleton_result.boneDifference[3] / UserInfo.summary_update_count).ToString("F2");
            tb_right_shoulder.Text = (UserInfo.user_skeleton_result.boneDifference[4] / UserInfo.summary_update_count).ToString("F2");
            tb_left_shoulder.Text = (UserInfo.user_skeleton_result.boneDifference[5] / UserInfo.summary_update_count).ToString("F2");
            tb_right_hip.Text = (UserInfo.user_skeleton_result.boneDifference[6] / UserInfo.summary_update_count).ToString("F2");
            tb_left_hip.Text = (UserInfo.user_skeleton_result.boneDifference[7] / UserInfo.summary_update_count).ToString("F2");
            tb_right_elbow.Text = (UserInfo.user_skeleton_result.boneDifference[8] / UserInfo.summary_update_count).ToString("F2");
            tb_right_arm.Text = (UserInfo.user_skeleton_result.boneDifference[9] / UserInfo.summary_update_count).ToString("F2");
            tb_right_hand.Text = (UserInfo.user_skeleton_result.boneDifference[10] / UserInfo.summary_update_count).ToString("F2");
            tb_left_elbow.Text = (UserInfo.user_skeleton_result.boneDifference[12] / UserInfo.summary_update_count).ToString("F2");
            tb_left_arm.Text = (UserInfo.user_skeleton_result.boneDifference[13] / UserInfo.summary_update_count).ToString("F2");
            tb_left_hand.Text = (UserInfo.user_skeleton_result.boneDifference[14] / UserInfo.summary_update_count).ToString("F2");
            tb_right_thigh.Text = (UserInfo.user_skeleton_result.boneDifference[16] / UserInfo.summary_update_count).ToString("F2");
            tb_right_leg.Text = (UserInfo.user_skeleton_result.boneDifference[17] / UserInfo.summary_update_count).ToString("F2");
            tb_left_thigh.Text = (UserInfo.user_skeleton_result.boneDifference[19] / UserInfo.summary_update_count).ToString("F2");
            tb_left_leg.Text = (UserInfo.user_skeleton_result.boneDifference[20] / UserInfo.summary_update_count).ToString("F2");

            this.newImage.Render(dv);
        }


        /// <summary>
        /// INotifyPropertyChangedPropertyChanged event to allow window controls to bind to changeable data
        /// </summary>
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>
        /// Gets the bitmap to display
        /// </summary>
        public ImageSource ImageSource
        {
            get
            {
                return this.newImage;
            }
        }

        /// <summary>
        /// Called when disposed of
        /// </summary>
        public void Dispose()
        {
            GC.SuppressFinalize(this);
        }



        private void Back_Button_Click(object sender, RoutedEventArgs e)
        {
            HomePage page2 = new HomePage();
            this.NavigationService.Navigate(page2);
            //this.NavigationService.Navigate(new Uri("HomePage.xaml", UriKind.Relative));
        }

        private void View_History_Button_Click(object sender, RoutedEventArgs e)
        {
            UserHistory page2 = new UserHistory();
            this.NavigationService.Navigate(page2);
            //this.NavigationService.Navigate(new Uri("UserHistory.xaml", UriKind.Relative));
        }

        private void Start_Btn_Checked(object sender, RoutedEventArgs e)
        {
            //cpb_uc.Visibility = Visibility.Visible;
            StartAnimation();
        }

        private void Start_Btn_Unchecked(object sender, RoutedEventArgs e)
        {
            StopAnimation();
            //cpb_uc.Visibility = Visibility.Collapsed;
        }
        private void StartAnimation()
        {
            //((Storyboard)cpb_uc.Resources["ProgressBarAnimation"]).Begin();
        }

        private void StopAnimation()
        {
            //((Storyboard)cpb_uc.Resources["ProgressBarAnimation"]).Stop();
        }

    }
}
