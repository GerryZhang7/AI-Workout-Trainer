#define CROP

namespace SmartWorkoutAssistant
{
    using Microsoft.Kinect;
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Timers;
    using System.Web.Script.Serialization;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Data;
    using System.Windows.Documents;
    using System.Windows.Forms;
    using System.Windows.Input;
    using System.Windows.Media;
    using System.Windows.Media.Imaging;
    using System.Windows.Media.Media3D;
    using System.Windows.Navigation;
    using System.Windows.Shapes;
    using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;
    using Path = System.IO.Path;

    /// <summary>
    /// Interaction logic for WorkSession.xaml
    /// </summary>
    public partial class WorkSession : Page, INotifyPropertyChanged
    {


        System.Timers.Timer aTimer = new System.Timers.Timer();
        private int seconds_count = 0;
        private readonly string workout_path = Directory.GetParent(System.IO.Directory.GetCurrentDirectory()).Parent.Parent.FullName + "\\data\\";

        public WorkSession()
        {
            this.statusText = "System Not Started";

            // populate body colors, one for each BodyIndex
            this.bodyColors = new List<Pen>();

            this.bodyColors.Add(new Pen(Brushes.LightGray, 16));
            this.bodyColors.Add(new Pen(Brushes.LightGray, 16));
            this.bodyColors.Add(new Pen(Brushes.LightGray, 16));
            this.bodyColors.Add(new Pen(Brushes.LightGray, 16));
            this.bodyColors.Add(new Pen(Brushes.LightGray, 16));
            this.bodyColors.Add(new Pen(Brushes.LightGray, 16));


            SmartWorkoutUtils.SetupBonePen();

            // Create the drawing group we'll use for drawing
            this.drawingGroup = new DrawingGroup();

            //Create an image source that we can use in our image control
            this.imageSource = new DrawingImage(this.drawingGroup);

            // use the window object as the view model in this simple example
            this.DataContext = this;

            // get the kinectSensor object
            this.kinectSensor = KinectSensor.GetDefault();

            // create the colorFrameDescription from the ColorFrameSource using Bgra format
            FrameDescription colorFrameDescription = this.kinectSensor.ColorFrameSource.CreateFrameDescription(ColorImageFormat.Bgra);

            // create the bitmap to display
#if CROP
            colorBitmap = new WriteableBitmap(732, 1080, 96.0, 96.0, PixelFormats.Bgr32, null);
#else
            colorBitmap = new WriteableBitmap(colorFrameDescription.Width, colorFrameDescription.Height, 96.0, 96.0, PixelFormats.Bgr32, null);
#endif

            // For displaying output image

#if CROP
            this.newImage = new RenderTargetBitmap(732, colorFrameDescription.Height, 96.0, 96.0, PixelFormats.Pbgra32);
#else 
            newImage = new RenderTargetBitmap(colorFrameDescription.Width, colorFrameDescription.Height, 96.0, 96.0, PixelFormats.Pbgra32);
#endif

            // get the coordinate mapper
            this.coordinateMapper = this.kinectSensor.CoordinateMapper;

            // open the reader for the body frames
            //this.bodyFrameReader = this.kinectSensor.BodyFrameSource.OpenReader();



            // initialize the components (controls) of the window
            this.InitializeComponent();
            SmartWorkoutUtils.SetupBody(true);
            num_bones = SmartWorkoutUtils.bones.Count;

            this.textWorkoutName.Text = UserInfo.workout_name;


            // set IsAvailableChanged event notifier
            this.kinectSensor.IsAvailableChanged += this.Sensor_IsAvailableChanged;

            // open the sensor
            this.kinectSensor.Open();

            // open the reader for the multiple type of frames
            //this.reader = this.kinectSensor.OpenMultiSourceFrameReader(FrameSourceTypes.Depth | FrameSourceTypes.Color );
            this.reader = this.kinectSensor.OpenMultiSourceFrameReader(FrameSourceTypes.Color | FrameSourceTypes.Body);

            // Add an event handler to be called whenever depth and color both have new data
            this.reader.MultiSourceFrameArrived += Reader_MultiSourceFrameArrived;

            // set the status text
            this.StatusText = this.kinectSensor.IsAvailable ? Properties.Resources.RunningStatusText
                                                            : Properties.Resources.NoSensorStatusText;


            if(UserInfo.recording_new)
            {
                btnStop.Visibility = Visibility.Visible;
                btnStop.IsEnabled = true;

                btnPause.Visibility = Visibility.Hidden;
                btnPause.IsEnabled = false;

                btnStart.Visibility = Visibility.Hidden;
                btnStart.IsEnabled  = false;

                Exit_Button.Visibility = Visibility.Hidden;
                Exit_Button.IsEnabled = false;

                this.textWorkoutName.Text = UserInfo.recording_new_workout;

                HideLegend();

                lb_workout.Content = "Recording Begins in...";
            }
            else
            {
                btnStop.Visibility = Visibility.Hidden;
                btnStop.IsEnabled = false;

                btnPause.Visibility = Visibility.Visible;
                btnPause.IsEnabled = true;

                PerformSearch = false;

                lb_workout.Content = "Workout Begins in...";
                //TODO: change to load from db - get name from db and open file 
                Loadexercise();  // Getting SmartWorkoutUtils.exercise from the choosen file.
            }



            aTimer.Elapsed += new ElapsedEventHandler(OnTimedEvent);
            aTimer.Interval = 1000;
            aTimer.Enabled = true;
        }

        private void HideLegend()
        {
            lb_color_legend.Visibility = Visibility.Hidden;
            lb_workout.Visibility = Visibility.Hidden;
            lb_workout_count.Visibility = Visibility.Hidden;
            lb_correct_bone.Visibility = Visibility.Hidden;
            lb_ok_bone.Visibility = Visibility.Hidden;
            lb_incorrect_bone.Visibility = Visibility.Hidden;
            lb_expected_bone.Visibility = Visibility.Hidden;

            rc_green.Visibility = Visibility.Hidden;
            rc_orange.Visibility = Visibility.Hidden;
            rc_red.Visibility = Visibility.Hidden;
            rc_blue.Visibility = Visibility.Hidden;
        }

        // Specify what you want to happen when the Elapsed event is raised.
        private void OnTimedEvent(object source, ElapsedEventArgs e)
        {
            seconds_count++;
            if(seconds_count == 5)
            {
                aTimer.Stop();
                aTimer.Dispose();
                this.Dispatcher.Invoke(() =>
                {
                    PerformSearch = true;
                    frameCount = 0;

                    lb_workout_count.IsEnabled = false;
                    lb_workout.IsEnabled = false;
                    lb_workout.Visibility = Visibility.Hidden;
                    lb_workout_count.Visibility = Visibility.Hidden;

                    summary_percentage[0] = 0;
                    summary_percentage[1] = 0;
                    SmartWorkoutUtils.summary_body = new BodyV(true);
                    SmartWorkoutUtils.summary_update_count = 0;
                    HideLegend();

                    if (UserInfo.recording_new)
                    {
                        writingexercise = true;
                        ShowUser = true;
                        PerformSearch = false;
                        tb_rep_count.IsEnabled = false;
                        tb_rep_count.Visibility = Visibility.Hidden;
                        SmartWorkoutUtils.exercise = new Exercise();
                    }

                });
            }
            else
            {
                this.Dispatcher.Invoke(() =>
                {
                    lb_workout_count.Content = 5 - seconds_count;
                });
            }
        }

        private void Back_Button_Click(object sender, RoutedEventArgs e)
        {
            ResetWorkout();
            CloseKinect();
            this.NavigationService.Navigate(new HomePage());
        }

        private void Exit_Button_Click(object sender, RoutedEventArgs e)
        {
            UserInfo.Workout_Accuracy = 0;
            if (summary_percentage[1] > 0)
            {
                UserInfo.Workout_Accuracy = summary_percentage[0] / summary_percentage[1];
            }
            UserInfo.user_skeleton_result = SmartWorkoutUtils.summary_body;
            UserInfo.summary_update_count = SmartWorkoutUtils.summary_update_count;
            if (UserInfo.summary_update_count == 0)
            {
                UserInfo.summary_update_count = 1;
            }
            CloseKinect();
            ResetWorkout();
            // TODO: fix NaN

            this.NavigationService.Navigate(new WorkoutSummary());
            //this.NavigationService.Navigate(new Uri("WorkoutSummary.xaml", UriKind.Relative));
        }

        private void CloseKinect()
        {
            if (this.kinectSensor != null)
            {
                // set IsAvailableChanged event notifier
                this.kinectSensor.IsAvailableChanged -= this.Sensor_IsAvailableChanged;

                this.kinectSensor.Close();
                this.kinectSensor = null;

            }
            Debug.WriteLine("Overall percentage is: " + (summary_percentage[0] / summary_percentage[1]));
            Debug.WriteLine("Summary body: " + SmartWorkoutUtils.summary_body.boneDifference[0]);
            Debug.WriteLine("Summary body count: " + SmartWorkoutUtils.summary_update_count);

            this.StatusText = "System Stopped";
            }

        private void ResetWorkout()
        {
            //SmartWorkoutUtils.exercise = null;
            SmartWorkoutUtils.repCount = 0;
            SmartWorkoutUtils.prev_body_index = -1;
            SmartWorkoutUtils.midpointReached = false;

            summary_percentage[0] = 0;
            summary_percentage[1] = 0;
            SmartWorkoutUtils.summary_body = new BodyV(true);
            SmartWorkoutUtils.summary_update_count = 0;
            PerformSearch = false;
        }

        private void Play_Button_Click(object sender, RoutedEventArgs e)
        {

            PerformSearch = true;
            if (this.reader != null)
            {
                this.reader.IsPaused = false;
            }
        }

        private void Pause_Button_Click(object sender, RoutedEventArgs e)
        {
            PerformSearch = false;

            if (this.reader != null)
            {
                this.reader.IsPaused = true;
            }

            // TODO: add code for pause button
        }
        private void Restart_Button_Click(object sender, RoutedEventArgs e)
        {
            aTimer.Elapsed += new ElapsedEventHandler(OnTimedEvent);
            aTimer.Interval = 1000;
            aTimer.Enabled = true;
            seconds_count = 0;

            if (UserInfo.recording_new)
            {
                SmartWorkoutUtils.exercise = null;
                writingexercise = false;
            }
            else
            {
                //TODO: Reset frame,rep and etc values
                PerformSearch = false;
                SmartWorkoutUtils.midpointReached = false;
                SmartWorkoutUtils.repCount = 0;
                SmartWorkoutUtils.summary_update_count = 0;
                SmartWorkoutUtils.prev_body_index = -1;
                SmartWorkoutUtils.summary_body = new BodyV(true);
                summary_percentage[0] = 0;
                summary_percentage[1] = 0;
            }
        }
        private void btnStop_Click_1(object sender, RoutedEventArgs e)
        {
            writingexercise = false;
            var serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            //exercise to store
            //SmartWorkoutUtils.TrimExercise();
            string serializedResult = serializer.Serialize(SmartWorkoutUtils.exercise);


            
            // insert newly recorded workout to db
            string sqlInsertRecordNewWorkout = "INSERT INTO Workouts ([workout_type], [created_by]) VALUES('" + UserInfo.recording_new_workout + "','" + UserInfo.user_id.ToString() + "'" + ")";
            clsDB.Execute_SQL(sqlInsertRecordNewWorkout);

            File.WriteAllText(workout_path+ UserInfo.recording_new_workout + ".json", serializedResult);

            SmartWorkoutUtils.exercise = null;
            UserInfo.recording_new = false;
            UserInfo.recording_new_workout = "";
            frameCount = 0;

            
            CloseKinect();
            this.NavigationService.Navigate(new HomePage());
        }


        #region copied over stuff


        /// <summary>
        /// Thickness of clip edge rectangles
        /// </summary>
        private const double ClipBoundsThickness = 10;

        /// <summary>
        /// Constant for clamping Z values of camera space points from being negative
        /// </summary>
        private const float InferredZPositionClamp = 0.1f;

        /// <summary>
        /// Drawing group for body rendering output
        /// </summary>
        private DrawingGroup drawingGroup;

        /// <summary>
        /// Drawing image that we will display
        /// </summary>
        private DrawingImage imageSource;

        /// <summary>
        /// Active Kinect sensor
        /// </summary>
        private KinectSensor kinectSensor = null;

        /// <summary>
        /// Coordinate mapper to map one type of point to another
        /// </summary>
        private CoordinateMapper coordinateMapper = null;

        /// <summary>
        /// Array for the bodies
        /// </summary>
        private Body[] bodies = null;

        /// <summary>
        /// List of colors for each body tracked
        /// </summary>
        private List<Pen> bodyColors;

        /// <summary>
        /// Current status text to display
        /// </summary>
        private string statusText = null;

        /// <summary>
        /// Flag to indicate program we are writing an exercise
        /// </summary>
        private bool writingexercise = false;

        /// <summary>
        /// Counting Frames Processed
        /// </summary>
        private int frameCount = 0;


        /// <summary>
        /// Flag to indicate programe to start comparing the live user with the saved exercise
        /// </summary>
        private bool PerformSearch = false;

        /// <summary>
        /// count to delay skeleton rendering by, to make the out more smooth to the user.
        /// </summary>
        private readonly int RENDER_DELAY = 6;

        /// <summary>
        /// Number of bones we are comparing, i.e for half body and full body.
        /// </summary>
        private int num_bones = 22;

        /// <summary>
        /// summary_percentage keeps an ongoing performance avg for the UI to display [percentage_sum, # updates]
        /// </summary>
        private double[] summary_percentage = { 0.0, 0.0 };

        /// <summary>
        /// Bitmap to display
        /// </summary>
        private static WriteableBitmap colorBitmap = null;

        /// <summary>
        /// Reader for depth/color/body index frames
        /// </summary>
        private MultiSourceFrameReader reader;

        /// <summary>
        /// Lock object for raw pixel access
        /// </summary>
        private object rawDataLock = new object();

        /// <summary>
        /// Object to render the user and saved skeleton
        /// </summary>
        private RenderTargetBitmap newImage = null;

        private int counter = 0;
        private bool AlwaysShow = true;
        private bool ShowUser = false;


#if CROP
        private double CROP_OFFSET = 594;
#else
        private double CROP_OFFSET = 0;
#endif
        private bool MultiUser = false;
        private int renderCounter = 0;
        private bool first_launched = true;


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
                return colorBitmap;
            }
        }

        /// <summary>
        /// Gets the bitmap to display
        /// </summary>
        public ImageSource ImageSource2
        {
            get
            {
                return this.newImage;
            }
        }

        /// <summary>
        /// Gets or sets the current status text to display
        /// </summary>
        public string StatusText
        {
            get
            {
                return this.statusText;
            }

            set
            {
                if (this.statusText != value)
                {
                    this.statusText = value;

                    // notify any bound elements that the text has changed
                    if (this.PropertyChanged != null)
                    {
                        this.PropertyChanged(this, new PropertyChangedEventArgs("StatusText"));
                    }
                }
            }
        }



        /// <summary>
        /// Execute start up tasks
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {

        }

        /// <summary>
        /// Execute shutdown tasks
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            //if (this.bodyFrameReader != null)
            //{
            //    // BodyFrameReader is IDisposable
            //    this.bodyFrameReader.Dispose();
            //    this.bodyFrameReader = null;
            //}

            if (this.kinectSensor != null)
            {
                this.kinectSensor.Close();
                this.kinectSensor = null;
            }
        }

        private void StoreFrame(IReadOnlyDictionary<JointType, Joint> joints, Dictionary<JointType, CameraSpacePoint> jointPoints3D)
        {
            BodyV tbody = SmartWorkoutUtils.GetBodyVectors(joints, jointPoints3D);

            foreach (var item in jointPoints3D)
            {
                tbody.joints.Add(item.Key);
            }

            SmartWorkoutUtils.exercise.frames.Add(frameCount);
            SmartWorkoutUtils.exercise.body.Add(tbody);
            frameCount++;
        }

        private IReadOnlyDictionary<JointType, Joint> FilterJoints(IReadOnlyDictionary<JointType, Joint> joints)
        {
            Dictionary<JointType, Joint> tempMap = new Dictionary<JointType, Joint> { };

            foreach (var item in joints)
            {
                if (item.Key == JointType.KneeLeft || item.Key == JointType.KneeRight || item.Key == JointType.FootRight || item.Key == JointType.FootLeft || item.Key == JointType.AnkleLeft || item.Key == JointType.AnkleRight)
                {
                    tempMap.Add(item.Key, item.Value);
                }
                else
                {
                    tempMap.Add(item.Key, item.Value);
                }
            }

            return tempMap;
        }


        /// <summary>
        /// Draws indicators to show which edges are clipping body data
        /// </summary>
        /// <param name="body">body to draw clipping information for</param>
        /// <param name="drawingContext">drawing context to draw to</param>
        private void DrawClippedEdges(Body body, DrawingContext drawingContext)
        {
            FrameEdges clippedEdges = body.ClippedEdges;

            if (clippedEdges.HasFlag(FrameEdges.Bottom))
            {
                drawingContext.DrawRectangle(
                    Brushes.Red,
                    null,
                    new Rect(0, this.ActualHeight - ClipBoundsThickness, this.ActualWidth, ClipBoundsThickness));
            }

            if (clippedEdges.HasFlag(FrameEdges.Top))
            {
                drawingContext.DrawRectangle(
                    Brushes.Red,
                    null,
                    new Rect(0, 0, this.ActualWidth, ClipBoundsThickness));
            }

            if (clippedEdges.HasFlag(FrameEdges.Left))
            {
                drawingContext.DrawRectangle(
                    Brushes.Red,
                    null,
                    new Rect(0, 0, ClipBoundsThickness, this.ActualHeight));
            }

            if (clippedEdges.HasFlag(FrameEdges.Right))
            {
                drawingContext.DrawRectangle(
                    Brushes.Red,
                    null,
                    new Rect(this.ActualWidth - ClipBoundsThickness, 0, ClipBoundsThickness, this.ActualHeight));
            }
        }

        /// <summary>
        /// Handles the event which the sensor becomes unavailable (E.g. paused, closed, unplugged).
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private void Sensor_IsAvailableChanged(object sender, IsAvailableChangedEventArgs e)
        {
            try
            {
                if(kinectSensor!= null)
                {
                    // on failure, set the status text
                    this.StatusText = this.kinectSensor.IsAvailable ? Properties.Resources.RunningStatusText
                                                                    : Properties.Resources.SensorNotAvailableStatusText;
                }
            }
            catch (Exception)
            {

            }
        }



        //TODO: Move to record new exercise
        /// <summary>
        /// Save the exercise vectors for the next 10 seconds
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        //private void btnExercise_Click(object sender, RoutedEventArgs e)
        //{
        //    if (kinectSensor != null)
        //    {
        //        if (!writingexercise)
        //        {
        //            writingexercise = true;
        //            btnExercise.Content = "Stop Write exercise";
        //            frameCount = 0;
        //            SmartWorkoutUtils.exercise = new Exercise();

        //        }
        //        else
        //        {
        //            writingexercise = false;
        //            btnExercise.Content = "Start Write exercise";

        //            using (SaveFileDialog dialog = new SaveFileDialog())
        //            {
        //                dialog.InitialDirectory = @"\data\";
        //                dialog.DefaultExt = ".json";
        //                dialog.Title = "Select Location and exercise Name";
        //                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        //                {
        //                    if (dialog.CheckPathExists)
        //                    {
        //                        var serializer = new JavaScriptSerializer();
        //                        serializer.MaxJsonLength = int.MaxValue;
        //                        string serializedResult = serializer.Serialize(SmartWorkoutUtils.exercise);
        //                        File.WriteAllText(dialog.FileName, serializedResult);
        //                    }
        //                }
        //            }


        //            SmartWorkoutUtils.exercise = null;
        //            frameCount = 0;
        //        }
        //    }
        //}


        private void Reader_MultiSourceFrameArrived(object sender, MultiSourceFrameArrivedEventArgs e)
        {
            MultiSourceFrameReference frameReference = e.FrameReference;

            MultiSourceFrame multiSourceFrame = null;
            ColorFrame colorFrame = null;
            BodyFrame bodyFrame = null;

            Thread clrProccess = new Thread(() => ProcessColorFrame(colorFrame));
            Thread bdrProccess = new Thread(() => ProcessBodyFrame(bodyFrame));
            bdrProccess.IsBackground = false;
            clrProccess.IsBackground = false;

            try
            {
                multiSourceFrame = frameReference.AcquireFrame();

                if (multiSourceFrame != null)
                {
                    // MultiSourceFrame is IDisposable
                    lock (this.rawDataLock)
                    {
                        ColorFrameReference colorFrameReference = multiSourceFrame.ColorFrameReference;
                        BodyFrameReference bodyFrameReference = multiSourceFrame.BodyFrameReference;

                        colorFrame = colorFrameReference.AcquireFrame();
                        bodyFrame = bodyFrameReference.AcquireFrame();


                        #region Processing Color Frame Stuff
                        if ((colorFrame != null))
                        {
                            clrProccess.Start();
                        }
                        #endregion

                        #region Processing Body Frame Stuff

                        if ((bodyFrame != null))
                        {
                            bdrProccess.Start();
                        }
                        #endregion

                        #region Processing Depth Frame Stuff

                        #endregion

                    }
                }
            }
            catch (Exception cxe)
            {
            }
            finally
            {
                // MultiSourceFrame, DepthFrame, ColorFrame, BodyIndexFrame are IDispoable

                if (multiSourceFrame != null)
                {
                    multiSourceFrame = null;
                }
            }
        }

        private void ProcessBodyFrame(Object bdFrame)
        {
            BodyFrame bodyFrame = (BodyFrame)bdFrame;
            if (bodyFrame != null && renderCounter == RENDER_DELAY)
            {
                this.Dispatcher.Invoke(() =>
                {
                    bool dataReceived = false;

                    if (this.bodies == null)
                    {
                        this.bodies = new Body[bodyFrame.BodyCount];
                    }

                    // The first time GetAndRefreshBodyData is called, Kinect will allocate each Body in the array.
                    // As long as those body objects are not disposed and not set to null in the array,
                    // those body objects will be re-used.
                    bodyFrame.GetAndRefreshBodyData(this.bodies);
                    dataReceived = true;

                    if (dataReceived)
                    {
                        // Use a DrawingVisual and DrawingContext for drawing
                        DrawingVisual dv = new DrawingVisual();
                        this.newImage.Clear();
                        dv.Opacity = 0.5;
                        //using (DrawingContext dc = this.drawingGroup.Open())
                        using (DrawingContext dc = dv.RenderOpen())
                        {
                            // Draw a transparent background to set the render size
                            //dc.DrawRectangle(Brushes.Black, null, new Rect(new Size(this.ActualWidth, this.ActualHeight)));
                            int penIndex = 0;
                            foreach (Body body in this.bodies)
                            {
                                Pen drawPen = this.bodyColors[penIndex++];

                                if (body.IsTracked)
                                {
                                    //this.DrawClippedEdges(body, dc); //TODO: Uncomment Later

                                    IReadOnlyDictionary<JointType, Joint> joints = FilterJoints(body.Joints);

                                    // convert the joint points to depth (display) space
                                    Dictionary<JointType, Point> jointPoints = new Dictionary<JointType, Point>();
                                    Dictionary<JointType, CameraSpacePoint> jointPoints3D = new Dictionary<JointType, CameraSpacePoint>();
                                    foreach (JointType jointType in joints.Keys)
                                    {
                                        // sometimes the depth(Z) of an inferred joint may show as negative
                                        // clamp down to 0.1f to prevent coordinatemapper from returning (-Infinity, -Infinity)
                                        CameraSpacePoint position = joints[jointType].Position;

                                        if (position.Z < 0)
                                        {
                                            position.Z = InferredZPositionClamp;
                                        }

                                        //DepthSpacePoint depthSpacePoint = this.coordinateMapper.MapCameraPointToDepthSpace(position);
                                        ColorSpacePoint depthSpacePoint = this.coordinateMapper.MapCameraPointToColorSpace(position);


                                        //jointPoints[jointType] = new Point(depthSpacePoint.X , depthSpacePoint.Y) ;
                                        jointPoints[jointType] = new Point(depthSpacePoint.X - CROP_OFFSET, depthSpacePoint.Y);

                                        var temp1 = new CameraSpacePoint();
                                        temp1.X = depthSpacePoint.X;
                                        temp1.Y = depthSpacePoint.Y;
                                        temp1.Z = 0;
                                        jointPoints3D[jointType] = position;
                                    }




                                    if (writingexercise)
                                    {
                                        StoreFrame(joints, jointPoints3D);
                                    }
                                    if (PerformSearch)
                                    {
                                        BodyV tempBody = SmartWorkoutUtils.GetBodyVectors(joints, jointPoints3D);

                                        int bindex = 0;
                                        double percentage = 0.0;
                                        SearchFrame(tempBody, ref bindex, ref percentage, dc);
                                        SmartWorkoutUtils.TrackExercise(bindex, dc, percentage);
                                        tb_rep_count.Text = "Rep Count: " + SmartWorkoutUtils.repCount;

                                        //string message = "Matched Frame: " + bindex.ToString() + " , Percetange: " + percentage.ToString() + "  Counter: " + counter.ToString();
                                        //FormattedText formattedText1 = new FormattedText(message, CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight, new Typeface("Verdana"), 30, Brushes.Red);
                                        //dc.DrawText(formattedText1, new Point(0, 40));

                                        if (percentage < 94 || AlwaysShow)
                                        {
                                            if (renderCounter == RENDER_DELAY)
                                            {
                                                var BodyMatched = SmartWorkoutUtils.exercise.body[bindex];

                                                //Dictionary<JointType, Point> jointPointsUser = new Dictionary<JointType, Point>();
                                                Dictionary<JointType, Point> jointPointsexercise = new Dictionary<JointType, Point>();
                                                List<JointType> tempList = new List<JointType> { };

                                                var headPoint = joints[JointType.SpineMid].Position;
                                                GetExercsieRenderPoints(ref jointPointsexercise, BodyMatched, headPoint);

                                                //max no of incorrect frames
                                                var renderPen = new Pen(Brushes.Black, 14);
                                                renderPen.EndLineCap = PenLineCap.Round;
                                                renderPen.StartLineCap = PenLineCap.Round;

                                                SmartWorkoutUtils.DrawBody(BodyMatched, jointPointsexercise, jointPoints, dc, renderPen);
                                            }
                                            else
                                            {
                                                renderCounter++;
                                            }
                                        }
                                        else
                                        {
                                        }

                                    }

                                    if (ShowUser)
                                    {
                                        SmartWorkoutUtils.DrawBody(joints, jointPoints, dc, drawPen);
                                        SmartWorkoutUtils.DrawHand(body.HandLeftState, jointPoints[JointType.HandLeft], dc);
                                        SmartWorkoutUtils.DrawHand(body.HandRightState, jointPoints[JointType.HandRight], dc);
                                    }

                                    if (!MultiUser)
                                    {
                                        break;
                                    }

                                }

                            }


                            // prevent drawing outside of our render area
                            //this.drawingGroup.ClipGeometry = new RectangleGeometry(new Rect(0.0, 0.0, this.ActualWidth, this.ActualHeight));
                            //this.drawingGroup.ClipGeometry = new RectangleGeometry(new Rect(0.0, 0.0, this.displayWidth, this.displayHeight));

                            //this.drawingGroup.Transform = scaleTransform;
                            //this.drawingGroup.Transform
                        }
                        if (renderCounter == RENDER_DELAY)
                        {
                            this.newImage.Render(dv);
                        }
                    }
                });
            }

            if (bodyFrame != null)
            {
                bodyFrame.Dispose();
                bodyFrame = null;
                renderCounter++;
                if (renderCounter > RENDER_DELAY)
                {
                    renderCounter = RENDER_DELAY;
                }
            }
        }

        private void GetExercsieRenderPoints(ref Dictionary<JointType, Point> jointPointsSaved, BodyV bodyMatched, CameraSpacePoint headPoint)
        {
            Dictionary<JointType, CameraSpacePoint> tempJointPoints = new Dictionary<JointType, CameraSpacePoint> { };

            tempJointPoints[JointType.SpineMid] = headPoint;
            ColorSpacePoint headspPoint = this.coordinateMapper.MapCameraPointToColorSpace(headPoint);
            jointPointsSaved[JointType.SpineMid] = new Point(headspPoint.X - CROP_OFFSET, headspPoint.Y);

            for (int i = 2; i >= 0; i--)
            {
                var boneVector = new Vector3D(-1 * bodyMatched.bones[i].X, -1 * bodyMatched.bones[i].Y, -1 * bodyMatched.bones[i].Z);
                CameraSpacePoint cmSpacePoint = new CameraSpacePoint();
                cmSpacePoint.X = (float)(boneVector.X + tempJointPoints[SmartWorkoutUtils.bones[i].Item2].X);
                cmSpacePoint.Y = (float)(boneVector.Y + tempJointPoints[SmartWorkoutUtils.bones[i].Item2].Y);
                cmSpacePoint.Z = (float)(boneVector.Z + tempJointPoints[SmartWorkoutUtils.bones[i].Item2].Z);

                tempJointPoints[SmartWorkoutUtils.bones[i].Item1] = cmSpacePoint;
                ColorSpacePoint colorPoint = this.coordinateMapper.MapCameraPointToColorSpace(cmSpacePoint);
                jointPointsSaved[SmartWorkoutUtils.bones[i].Item1] = new Point(colorPoint.X - CROP_OFFSET, colorPoint.Y);

            }

            for (int i = 3; i < SmartWorkoutUtils.bones.Count; i++)
            {
                var boneVector = bodyMatched.bones[i];
                CameraSpacePoint cmSpacePoint = new CameraSpacePoint();
                cmSpacePoint.X = (float)(boneVector.X + tempJointPoints[SmartWorkoutUtils.bones[i].Item1].X);
                cmSpacePoint.Y = (float)(boneVector.Y + tempJointPoints[SmartWorkoutUtils.bones[i].Item1].Y);
                cmSpacePoint.Z = (float)(boneVector.Z + tempJointPoints[SmartWorkoutUtils.bones[i].Item1].Z);

                tempJointPoints[SmartWorkoutUtils.bones[i].Item2] = cmSpacePoint;
                ColorSpacePoint colorPoint = this.coordinateMapper.MapCameraPointToColorSpace(cmSpacePoint);
                jointPointsSaved[SmartWorkoutUtils.bones[i].Item2] = new Point(colorPoint.X - CROP_OFFSET, colorPoint.Y);

            }

        }

        private void ProcessColorFrame(Object clFrame)
        {
            ColorFrame colorFrame = (ColorFrame)clFrame;
            if (colorFrame != null)
            {
                FrameDescription colorFrameDescription = colorFrame.FrameDescription;
                using (KinectBuffer colorBuffer = colorFrame.LockRawImageBuffer())
                {
#if CROP

                    byte[] tempArray = new byte[(uint)(colorFrameDescription.Width * colorFrameDescription.Height * 4)];
                    colorFrame.CopyConvertedFrameDataToArray(tempArray, ColorImageFormat.Bgra);

                    int stride = 732 * (PixelFormats.Pbgra32).BitsPerPixel / 8; //1920

                    var rect = new Int32Rect((int)CROP_OFFSET, 0, 732, 1080);
                    int sourceWidth = 1920;
                    var blockSize = (PixelFormats.Pbgra32).BitsPerPixel / 8;
                    var outputPixels = new byte[rect.Width * rect.Height * blockSize];

                    //Create the array of bytes.
                    for (var line = 0; line <= rect.Height - 1; line++)
                    {
                        var sourceIndex = ((rect.Y + line) * sourceWidth + rect.X) * blockSize;
                        var destinationIndex = line * rect.Width * blockSize;

                        Array.Copy(tempArray, sourceIndex, outputPixels, destinationIndex, rect.Width * blockSize);
                    }

                    this.Dispatcher.Invoke(() =>
                    {
                        colorBitmap.WritePixels(new Int32Rect(0, 0, 732, 1080), outputPixels, stride, 0);
                    });

#else
                    this.Dispatcher.Invoke(() =>
                    {

                        colorBitmap.Lock();

                        //verify data and write the new color frame data to the display bitmap
                        if ((colorFrameDescription.Width == colorBitmap.PixelWidth) && (colorFrameDescription.Height == colorBitmap.PixelHeight))
                        {
                            colorFrame.CopyConvertedFrameDataToIntPtr(
                                colorBitmap.BackBuffer,
                                (uint)(colorFrameDescription.Width * colorFrameDescription.Height * 4),
                                ColorImageFormat.Bgra);


                            colorBitmap.AddDirtyRect(new Int32Rect(0, 0, colorBitmap.PixelWidth, colorBitmap.PixelHeight));
                        }
                        colorBitmap.Unlock();
                    });
#endif
                }


                colorFrame.Dispose();
                colorFrame = null;
            }
        }

        /// <summary>
        /// Stop Kinect and system
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            // if system was started before, there will be a bodyFrameReader Object and we should dispose it
            //if (this.bodyFrameReader != null)
            //{
            //    this.bodyFrameReader.FrameArrived -= this.Reader_MultiSourceFrameArrived;

            //    // BodyFrameReader is IDisposable
            //    this.bodyFrameReader.Dispose();
            //    this.bodyFrameReader = null;

            //}

            // if system was started before, there will be a kinectSensor will be open and we should close and dispose it
            if (this.kinectSensor != null)
            {
                // set IsAvailableChanged event notifier
                this.kinectSensor.IsAvailableChanged -= this.Sensor_IsAvailableChanged;

                this.kinectSensor.Close();
                this.kinectSensor = null;

            }
            Debug.WriteLine("Overall percentage is: " + (summary_percentage[0] / summary_percentage[1]));
            Debug.WriteLine("Summary body: " + SmartWorkoutUtils.summary_body.boneDifference[0]);
            Debug.WriteLine("Summary body count: " + SmartWorkoutUtils.summary_update_count);

            this.StatusText = "System Stopped";
        }

        private void Loadexercise()
        {
            string file_path = workout_path + UserInfo.workout_name + ".json";
            if(File.Exists(file_path))
            {
                using (StreamReader r = new StreamReader(file_path))
                {
                    string json = r.ReadToEnd();
                    JavaScriptSerializer jss = new JavaScriptSerializer(new SimpleTypeResolver());
                    jss.MaxJsonLength = int.MaxValue;
                    Exercise temp = jss.Deserialize<Exercise>(json);

                    if (temp != null && temp.body != null)
                    {
                        SmartWorkoutUtils.exercise = temp;
                    }
                }
            }
        }


        private BodyV SearchFrame(BodyV frameBodyToSearch, ref int index, ref double percentage, DrawingContext dc)
        {
            // TODO: check if null brefore return (varName?)
            double maxTotal = 0.0;
            int frameIndex = 0;
            int range = SmartWorkoutUtils.exercise.body.Count / 2;

            int start = 0;
            int end = SmartWorkoutUtils.exercise.body.Count / 2;

            //int start = SmartWorkoutUtils.prev_body_index-15;
            //int end =start + 25;

            //if(start < 0)
            //{
            //    start = 5;
            //    //end = SmartWorkoutUtils.exercise.body.Count / 2;
            //}
            //if(end <= 0)
            //{
            //    end = 30;
            //}
            //else if(end >= SmartWorkoutUtils.exercise.body.Count)
            //{
            //    end = SmartWorkoutUtils.exercise.body.Count;
            //}

            if (SmartWorkoutUtils.midpointReached)
            {
                start = SmartWorkoutUtils.exercise.body.Count / 2;
                end = SmartWorkoutUtils.exercise.body.Count;
                //string message = "HALFWAY REACHED woohoo :D";
                //FormattedText formattedText1 = new FormattedText(message, CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight, new Typeface("Verdana"), 30, Brushes.Red);
                //dc.DrawText(formattedText1, new Point(0, 250));
            }

            for (int i = start; i < end; i++)
            {
                double total = SmartWorkoutUtils.ComputeDifference(SmartWorkoutUtils.exercise.body[i], frameBodyToSearch);
                if (total > maxTotal)
                {
                    maxTotal = total;
                    frameIndex = i;
                }
            }

            SmartWorkoutUtils.ComputeDifference(SmartWorkoutUtils.exercise.body[frameIndex], frameBodyToSearch,true);

            //for (int i; i < SmartWorkoutUtils.exercise.body.Count/2; i++) //TODO: Currently hard to set to 120 for the testing saved SmartWorkoutUtils.exercise1, need to have better stopping method.
            //{
            //    double total = ComputeDifference(SmartWorkoutUtils.exercise.body[i], frameBodyToSearch);

            //    if (total > maxTotal)
            //    {
            //        maxTotal = total;
            //        frameIndex = i;
            //    }
            //    i++;
            //    //if (i == 120) { break; }  // Limit search only to "initial"/"start" portion of the SmartWorkoutUtils.exercise to improve speed and accuracy.
            //}

            percentage = (maxTotal / SmartWorkoutUtils.bones.Count) * 100;
            summary_percentage[0] += percentage;
            summary_percentage[1] += 1;
            //if (SmartWorkoutUtils.prev_body_index > 0 && Math.Abs(SmartWorkoutUtils.prev_body_index - frameIndex) <= 5)
            //{
            //    index = SmartWorkoutUtils.prev_body_index;
            //    return SmartWorkoutUtils.exercise.body[index];
            //}
            index = frameIndex;
            return SmartWorkoutUtils.exercise.body[frameIndex];

            //index = SmartWorkoutUtils.prev_body_index + 2;
            //return SmartWorkoutUtils.exercise.body[index];
        }











        //private void chb_liveSearch_Click(object sender, RoutedEventArgs e)
        //{
        //    if ((bool)chb_liveSearch.IsChecked)
        //    {
        //        if (SmartWorkoutUtils.exercise == null)
        //        {
        //            System.Windows.Forms.MessageBox.Show("Error: No SmartWorkoutUtils.exercise Selected", "Error", MessageBoxButtons.OK);
        //            chb_liveSearch.IsChecked = false;
        //        }
        //        else
        //        {
        //            PerformSearch = true;
        //        }
        //    }
        //    else
        //    {
        //        PerformSearch = false;
        //    }
        //}

        //private void chb_show_Checked(object sender, RoutedEventArgs e)
        //{
        //    if ((bool)chb_show.IsChecked)
        //    {
        //        AlwaysShow = true;
        //    }
        //    else
        //    {
        //        AlwaysShow = false;

        //    }
        //}

        //private void chb_showUser_Click(object sender, RoutedEventArgs e)
        //{
        //    if ((bool)chb_showUser.IsChecked)
        //    {
        //        ShowUser = true;
        //    }
        //    else
        //    {
        //        ShowUser = false;

        //    }
        //}

        #endregion

    }
}
