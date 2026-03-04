using Microsoft.Kinect;
using Microsoft.Kinect.Face;

namespace SmartWorkoutAssistant
{
    using System;
    using System.ComponentModel;
    using System.IO;
    using System.Windows;
    using System.Windows.Media;
    using System.Windows.Media.Media3D;
    using System.Collections.Generic;
    using System.Linq;
    using System.Web.Script.Serialization;
    using System.Windows.Input;
    using System.Windows.Shell;
    using System.Numerics;
    using System.Diagnostics;
    using System.Threading;
    using System.Windows.Controls;
    using System.Windows.Media.Imaging;

    /// <summary>
    /// Interaction logic for RegisterFacePage.xaml
    /// </summary>
    public partial class RegisterFacePage : Page, INotifyPropertyChanged, IDisposable
    {
        /// <summary>
        /// Currently used KinectSensor
        /// </summary>
        private KinectSensor sensor = null;

        /// <summary>
        /// Reader for color frames
        /// </summary>
        private ColorFrameReader colorFrameReader = null;

        /// <summary>
        /// Body frame source to get a BodyFrameReader
        /// </summary>
        private BodyFrameSource bodySource = null;

        /// <summary>
        /// Body frame reader to get body frames
        /// </summary>
        private BodyFrameReader bodyReader = null;

        /// <summary>
        /// HighDefinitionFaceFrameSource to get a reader and a builder from.
        /// Also to set the currently tracked user id to get High Definition Face Frames of
        /// </summary>
        private HighDefinitionFaceFrameSource highDefinitionFaceFrameSource = null;

        /// <summary>
        /// HighDefinitionFaceFrameReader to read HighDefinitionFaceFrame to get FaceAlignment
        /// </summary>
        private HighDefinitionFaceFrameReader highDefinitionFaceFrameReader = null;

        /// <summary>
        /// Coordinate mapper to map one type of point to another
        /// </summary>
        private CoordinateMapper coordinateMapper = null;

        /// <summary>
        /// FaceAlignment is the result of tracking a face, it has face animations location and orientation
        /// </summary>
        private FaceAlignment currentFaceAlignment = null;

        /// <summary>
        /// FaceModel is a result of capturing a face
        /// </summary>
        private FaceModel currentFaceModel = null;

        /// <summary>
        /// FaceModelBuilder is used to produce a FaceModel
        /// </summary>
        private FaceModelBuilder faceModelBuilder = null;

        /// <summary>
        /// The currently tracked body
        /// </summary>
        private Body currentTrackedBody = null;

        /// <summary>
        /// The currently tracked body
        /// </summary>
        private ulong currentTrackingId = 0;

        /// <summary>
        /// Gets or sets the current tracked user id
        /// </summary>
        private string currentBuilderStatus = string.Empty;

        /// <summary>
        /// Gets or sets the current status text to display
        /// </summary>
        private string statusText = "Ready To Start Capture";

        /// <summary>
        /// Bitmap to display
        /// </summary>
        private WriteableBitmap colorBitmap = null;

        /// <summary>
        /// Object to render the user and saved skeleton
        /// </summary>
        private RenderTargetBitmap newImage = null;

        //private double CROP_OFFSET = 545;
        //private double CROP_OFFSET_2 = 400;
        private double CROP_OFFSET = 672;
        private double CROP_OFFSET_2 = 0;


        private readonly string user_path = Directory.GetParent(System.IO.Directory.GetCurrentDirectory()).Parent.Parent.FullName + "\\users\\";


        Dictionary<string, Face> users = new Dictionary<string, Face> { };

        private bool find_user = false;

        private Pen face_color = new Pen(Brushes.Blue, 0.0001);

        public RegisterFacePage()
        {

            this.InitializeComponent();

            find_user = UserInfo.login_user;

            if (find_user)
            {
                txt_Status.Visibility = Visibility.Hidden;
                txt_Status.IsEnabled = false;

                btn_StartCapture.IsEnabled = false;
                btn_StartCapture.Visibility = Visibility.Hidden;

                txt_setup_desc.Visibility = Visibility.Hidden;
                txt_setup_desc.IsEnabled = false;

                txt_setup_title.IsEnabled = false;
                txt_setup_title.Visibility = Visibility.Hidden;

            }


            //this.newImage = new RenderTargetBitmap(732, colorFrameDescription.Height, 96.0, 96.0, PixelFormats.Pbgra32);

            newImage = new RenderTargetBitmap(374, 374, 96.0, 96.0, PixelFormats.Pbgra32);
            colorBitmap = new WriteableBitmap(374, 374, 96.0, 96.0, PixelFormats.Bgr32, null);

            //newImage = new RenderTargetBitmap(1920, 1080, 96.0, 96.0, PixelFormats.Pbgra32);
            //this.colorBitmap = new WriteableBitmap(374, 374, 96.0, 96.0, PixelFormats.Bgr32, null);
            slider.Value = 672;
            slider_Copy.Value = 0;
            this.DataContext = this;
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            this.InitializeHDFace();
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
        /// Gets the bitmap to display
        /// </summary>
        public ImageSource ImageSource2
        {
            get
            {
                return colorBitmap;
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
        /// Gets or sets the current tracked user id
        /// </summary>
        private ulong CurrentTrackingId
        {
            get
            {
                return this.currentTrackingId;
            }

            set
            {
                this.currentTrackingId = value;

                this.StatusText = this.MakeStatusText();
            }
        }

        /// <summary>
        /// Gets or sets the current Face Builder instructions to user
        /// </summary>
        private string CurrentBuilderStatus
        {
            get
            {
                return this.currentBuilderStatus;
            }

            set
            {
                this.currentBuilderStatus = value;

                this.StatusText = this.MakeStatusText();
            }
        }

        /// <summary>
        /// Called when disposed of
        /// </summary>
        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Dispose based on whether or not managed or native resources should be freed
        /// </summary>
        /// <param name="disposing">Set to true to free both native and managed resources, false otherwise</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (this.currentFaceModel != null)
                {
                    this.currentFaceModel.Dispose();
                    this.currentFaceModel = null;
                }
            }
        }

        /// <summary>
        /// Helper function to format a status message
        /// </summary>
        /// <returns>Status text</returns>
        private string MakeStatusText()
        {
            string status = string.Format(System.Globalization.CultureInfo.CurrentCulture, "Builder Status: {0}, Current Tracking ID: {1}", this.CurrentBuilderStatus, this.CurrentTrackingId);

            return status;
        }


        /// <summary>
        /// Initialize Kinect object
        /// </summary>
        private void InitializeHDFace()
        {
            this.CurrentBuilderStatus = "Ready To Start Capture";

            this.sensor = KinectSensor.GetDefault();

            this.bodySource = this.sensor.BodyFrameSource;
            this.bodyReader = this.bodySource.OpenReader();
            this.bodyReader.FrameArrived += this.BodyReader_FrameArrived;

            // open the reader for the color frames
            this.colorFrameReader = this.sensor.ColorFrameSource.OpenReader();
            this.colorFrameReader.FrameArrived += this.Reader_ColorFrameArrived;

            // create the colorFrameDescription from the ColorFrameSource using Bgra format
            FrameDescription colorFrameDescription = this.sensor.ColorFrameSource.CreateFrameDescription(ColorImageFormat.Bgra);

            this.highDefinitionFaceFrameSource = new HighDefinitionFaceFrameSource(this.sensor);
            this.highDefinitionFaceFrameSource.TrackingIdLost += this.HdFaceSource_TrackingIdLost;

            this.highDefinitionFaceFrameReader = this.highDefinitionFaceFrameSource.OpenReader();
            this.highDefinitionFaceFrameReader.FrameArrived += this.HdFaceReader_FrameArrived;

            this.coordinateMapper = this.sensor.CoordinateMapper;

            this.currentFaceModel = new FaceModel();
            this.currentFaceAlignment = new FaceAlignment();

            //this.UpdateMesh();
            this.sensor.Open();

            //TODO: Link DB to search for users.
            this.LoadUsers();

            //this.StartCapture();
        }


        private void LoadUsers()
        {
            var files = Directory.GetFiles(user_path);
            users.Clear();

            foreach (string path in files)
            {
                using (StreamReader r = new StreamReader(path))
                {
                    string json = r.ReadToEnd();
                    JavaScriptSerializer jss = new JavaScriptSerializer();
                    jss.MaxJsonLength = int.MaxValue;
                    var temp = jss.Deserialize<Face>(json);
                    users.Add(temp.name, temp);
                }
            }
        }


        #region Helpher Function

        /// <summary>
        /// Sends the new deformed mesh to be drawn
        /// </summary>
        private void UpdateMesh()
        {
            if(currentFaceModel != null)
            {
                if (find_user)
                {
                    this.FindUser();
                }
                else
                {
                    var vertices = this.currentFaceModel.CalculateVerticesForAlignment(this.currentFaceAlignment);

                    // Use a DrawingVisual and DrawingContext for drawing
                    DrawingVisual dv = new DrawingVisual();
                    this.newImage.Clear();
                    dv.Opacity = 0.8;
                    using (DrawingContext dc = dv.RenderOpen())
                    {
                        for (int i = 0; i < vertices.Count; i += 1)
                        {
                            ColorSpacePoint colorPoint = this.coordinateMapper.MapCameraPointToColorSpace(vertices[i]);
                            dc.DrawEllipse(Brushes.DarkRed, null, new Point(colorPoint.X - CROP_OFFSET, colorPoint.Y - CROP_OFFSET_2), 2, 2);
                        }
                    }
                    this.newImage.Render(dv);
                }
            }
        }

        private void FindUser()
        {
            List<Vector3> currentUser = new List<Vector3> { };
            GetUserVectors(ref currentUser);

            List<Vector3> tempUser = currentUser;

            string gotUser = "";
            double mean_dist = 5;
            Dictionary<string, double> perMap = new Dictionary<string, double> { };

            foreach (var user in users)
            {
                Debug.WriteLine("comparing " + user.Key);

                var temp_dist = FaceComparer.AreFacesEqual(user.Value.face_vectors, currentUser);
                if (temp_dist < mean_dist)
                {
                    gotUser = user.Key;
                    mean_dist = temp_dist;
                }
                perMap.Add(user.Key, temp_dist);
            }

            var here = true;
            if(gotUser != "")
            {
                find_user = false;
                if (this.faceModelBuilder != null)
                {
                    this.sensor.Close();
                    this.faceModelBuilder.Dispose();
                    this.faceModelBuilder = null;
                    this.highDefinitionFaceFrameReader.FrameArrived -= this.HdFaceReader_FrameArrived;
                    this.highDefinitionFaceFrameReader.Dispose();
                }
                UserInfo.user_name = gotUser;
                this.NavigationService.Navigate(new HomePage());
                this.Dispose();

            }
            //TODO: Set matched user
            //lb_name.Content = gotUser + " " + mean_dist.ToString();
        }

        private void GetUserVectors(ref List<Vector3> vectorList)
        {
            if(currentFaceModel != null)
            {
                var vertices = this.currentFaceModel.CalculateVerticesForAlignment(this.currentFaceAlignment);

                for (int i = 0; i < vertices.Count; i++)
                {
                    vectorList.Add(new Vector3(vertices[i].X, vertices[i].Y, vertices[i].Z));
                }
            }
        }


        /// <summary>
        /// Find if there is a body tracked with the given trackingId
        /// </summary>
        /// <param name="bodyFrame">A body frame</param>
        /// <param name="trackingId">The tracking Id</param>
        /// <returns>The body object, null of none</returns>
        private static Body FindBodyWithTrackingId(BodyFrame bodyFrame, ulong trackingId)
        {
            Body result = null;

            Body[] bodies = new Body[bodyFrame.BodyCount];
            bodyFrame.GetAndRefreshBodyData(bodies);

            foreach (var body in bodies)
            {
                if (body.IsTracked)
                {
                    if (body.TrackingId == trackingId)
                    {
                        result = body;
                        break;
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// This event fires when a BodyFrame is ready for consumption
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private void BodyReader_FrameArrived(object sender, BodyFrameArrivedEventArgs e)
        {
            this.CheckOnBuilderStatus();
            var frameReference = e.FrameReference;
            using (var frame = frameReference.AcquireFrame())
            {
                if (frame == null)
                {
                    // We might miss the chance to acquire the frame, it will be null if it's missed
                    return;
                }

                if (this.currentTrackedBody != null)
                {
                    this.currentTrackedBody = FindBodyWithTrackingId(frame, this.CurrentTrackingId);

                    if (this.currentTrackedBody != null)
                    {
                        return;
                    }
                }

                Body selectedBody = FindClosestBody(frame);

                if (selectedBody == null)
                {
                    return;
                }

                this.currentTrackedBody = selectedBody;
                this.CurrentTrackingId = selectedBody.TrackingId;

                this.highDefinitionFaceFrameSource.TrackingId = this.CurrentTrackingId;
            }
        }

        /// <summary>
        /// Handles the color frame data arriving from the sensor
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private void Reader_ColorFrameArrived(object sender, ColorFrameArrivedEventArgs e)
        {
            // ColorFrame is IDisposable
            using (ColorFrame colorFrame = e.FrameReference.AcquireFrame())
            {
                if (colorFrame != null)
                {
                    FrameDescription colorFrameDescription = colorFrame.FrameDescription;

                    using (KinectBuffer colorBuffer = colorFrame.LockRawImageBuffer())
                    {

                        byte[] tempArray = new byte[(uint)(colorFrameDescription.Width * colorFrameDescription.Height * 4)];
                        colorFrame.CopyConvertedFrameDataToArray(tempArray, ColorImageFormat.Bgra);

                        //int stride = (1920 - (int)CROP_OFFSET) * (PixelFormats.Pbgra32).BitsPerPixel / 8; //1920
                        //var rect = new Int32Rect((int)CROP_OFFSET, 0, 1920, 1080);

                        int stride = 374 * (PixelFormats.Pbgra32).BitsPerPixel / 8; //1920
                        var rect = new Int32Rect((int)CROP_OFFSET, (int)CROP_OFFSET_2, 374, 374);
                        //var rect = new Int32Rect((int)545, (int)400, 374, 374);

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
                            //colorBitmap.WritePixels(new Int32Rect(0, 0, 1920, 1080), outputPixels, stride, 0);
                            colorBitmap.WritePixels(new Int32Rect(0, 0, 374, 374), outputPixels, stride, 0);
                        });
                    }
                }
            }
        }

        /// <summary>
        /// Finds the closest body from the sensor if any
        /// </summary>
        /// <param name="bodyFrame">A body frame</param>
        /// <returns>Closest body, null of none</returns>
        private static Body FindClosestBody(BodyFrame bodyFrame)
        {
            Body result = null;
            double closestBodyDistance = double.MaxValue;

            Body[] bodies = new Body[bodyFrame.BodyCount];
            bodyFrame.GetAndRefreshBodyData(bodies);

            foreach (var body in bodies)
            {
                if (body.IsTracked)
                {
                    var currentLocation = body.Joints[JointType.SpineBase].Position;

                    var currentDistance = VectorLength(currentLocation);

                    if (result == null || currentDistance < closestBodyDistance)
                    {
                        result = body;
                        closestBodyDistance = currentDistance;
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Returns the length of a vector from origin
        /// </summary>
        /// <param name="point">Point in space to find it's distance from origin</param>
        /// <returns>Distance from origin</returns>
        private static double VectorLength(CameraSpacePoint point)
        {
            return Math.Sqrt(Math.Pow(point.X, 2) + Math.Pow(point.Y, 2) + Math.Pow(point.Z, 2));
        }

        /// <summary>
        /// Check the face model builder status
        /// </summary>
        private void CheckOnBuilderStatus()
        {
            if (this.faceModelBuilder == null)
            {
                return;
            }

            string newStatus = string.Empty;

            var captureStatus = this.faceModelBuilder.CaptureStatus;
            newStatus += captureStatus.ToString();

            var collectionStatus = this.faceModelBuilder.CollectionStatus;

            newStatus += ", " + GetCollectionStatusText(collectionStatus);

            this.CurrentBuilderStatus = newStatus;
        }

        /// <summary>
        /// Gets the current collection status
        /// </summary>
        /// <param name="status">Status value</param>
        /// <returns>Status value as text</returns>
        private static string GetCollectionStatusText(FaceModelBuilderCollectionStatus status)
        {
            string res = string.Empty;

            if ((status & FaceModelBuilderCollectionStatus.FrontViewFramesNeeded) != 0)
            {
                res = "FrontViewFramesNeeded";
                return res;
            }

            if ((status & FaceModelBuilderCollectionStatus.LeftViewsNeeded) != 0)
            {
                res = "LeftViewsNeeded";
                return res;
            }

            if ((status & FaceModelBuilderCollectionStatus.RightViewsNeeded) != 0)
            {
                res = "RightViewsNeeded";
                return res;
            }

            if ((status & FaceModelBuilderCollectionStatus.TiltedUpViewsNeeded) != 0)
            {
                res = "TiltedUpViewsNeeded";
                return res;
            }

            if ((status & FaceModelBuilderCollectionStatus.Complete) != 0)
            {
                res = "Complete";
                return res;
            }

            if ((status & FaceModelBuilderCollectionStatus.MoreFramesNeeded) != 0)
            {
                res = "TiltedUpViewsNeeded";
                return res;
            }

            return res;
        }


        /// <summary>
        /// This event is fired when a tracking is lost for a body tracked by HDFace Tracker
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private void HdFaceSource_TrackingIdLost(object sender, TrackingIdLostEventArgs e)
        {
            var lostTrackingID = e.TrackingId;

            if (this.CurrentTrackingId == lostTrackingID)
            {
                this.CurrentTrackingId = 0;
                this.currentTrackedBody = null;
                if (this.faceModelBuilder != null)
                {
                    this.faceModelBuilder.Dispose();
                    this.faceModelBuilder = null;
                }

                this.highDefinitionFaceFrameSource.TrackingId = 0;
            }
        }

        /// <summary>
        /// This event is fired when a new HDFace frame is ready for consumption
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private void HdFaceReader_FrameArrived(object sender, HighDefinitionFaceFrameArrivedEventArgs e)
        {
            using (var frame = e.FrameReference.AcquireFrame())
            {
                // We might miss the chance to acquire the frame; it will be null if it's missed.
                // Also ignore this frame if face tracking failed.
                if (frame == null || !frame.IsFaceTracked)
                {
                    return;
                }

                frame.GetAndRefreshFaceAlignmentResult(this.currentFaceAlignment);
                this.UpdateMesh();
            }
        }



        #endregion

        private void btn_StartCapture_Click(object sender, RoutedEventArgs e)
        {
            this.StartCapture();
            btn_StartCapture.Content = "Stop Capture";
        }

        /// <summary>
        /// Start a face capture operation
        /// </summary>
        private void StartCapture()
        {
            this.StopFaceCapture();

            this.faceModelBuilder = null;

            this.faceModelBuilder = this.highDefinitionFaceFrameSource.OpenModelBuilder(FaceModelBuilderAttributes.None);

            this.faceModelBuilder.BeginFaceDataCollection();

            this.faceModelBuilder.CollectionCompleted += this.HdFaceBuilder_CollectionCompleted;
        }

        /// <summary>
        /// Cancel the current face capture operation
        /// </summary>
        private void StopFaceCapture()
        {
            if (this.faceModelBuilder != null)
            {
                this.faceModelBuilder.Dispose();
                this.faceModelBuilder = null;
            }
        }

        /// <summary>
        /// This event fires when the face capture operation is completed
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private void HdFaceBuilder_CollectionCompleted(object sender, FaceModelBuilderCollectionCompletedEventArgs e)
        {
            btn_StartCapture.Content = "Start Capture";

            var modelData = e.ModelData;
            this.currentFaceModel = modelData.ProduceFaceModel();

            //TODO: Save user face to DB
            List<Vector3> faceVectors = new List<Vector3>();
            GetUserVectors(ref faceVectors);

            Vector3 centroid1 = FaceComparer.ComputeCentroid(faceVectors);
            FaceComparer.TranslateToOrigin(faceVectors, centroid1);

            Face userFace = new Face(UserInfo.user_name, faceVectors);
            var serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            string serializedResult = serializer.Serialize(userFace);
            File.WriteAllText(user_path + userFace.name + ".json", serializedResult);

            this.LoadUsers();

            this.faceModelBuilder.Dispose();
            this.faceModelBuilder = null;
            this.CurrentBuilderStatus = "Capture Complete";
            this.NavigationService.Navigate(new HomePage());
        }



        private void Back_Button_Click(object sender, RoutedEventArgs e)
        {
            this.NavigationService.GoBack();
        }

        private void slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            CROP_OFFSET = slider.Value;
        }

        private void slider_Copy_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            CROP_OFFSET_2 = slider_Copy.Value;
        }
    }


}
