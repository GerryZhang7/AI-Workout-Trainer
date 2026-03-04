// -----------------------------------------------------------------------------------------------Microsoft.Samples.Kinect.HDFaceBasics.App---------------------
// <copyright file="MainWindow.xaml.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace FaceRecognition
{
    using System;
    using System.ComponentModel;
    using System.IO;
    using System.Windows;
    using System.Windows.Media;
    using System.Windows.Media.Media3D;
    using Microsoft.Kinect;
    using Microsoft.Kinect.Face;

    using System.Collections.Generic;
    using System.Linq;
    using System.Web.Script.Serialization;
    using System.Windows.Input;
    using System.Windows.Shell;
    using System.Numerics;
    using System.Diagnostics;
    using System.Threading;

    /// <summary>
    /// Main Window
    /// </summary>
    public partial class MainWindow : Window, INotifyPropertyChanged, IDisposable
    {
        /// <summary>
        /// Currently used KinectSensor
        /// </summary>
        private KinectSensor sensor = null;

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
        /// Drawing image that we will display
        /// </summary>
        private DrawingImage imageSource;

        /// <summary>
        /// Drawing group for body rendering output
        /// </summary>
        private DrawingGroup drawingGroup;

        private string userPaths = @"C:\Users\Rajro\OneDrive\Documents\UW - ECE\ECE 4A\ECE 498A - Engineering Design Project\Data\Users";

        Dictionary<string, Face> users = new Dictionary<string, Face> { };

        private bool find_user = false;

        private Pen face_color = new Pen(Brushes.Blue,0.0001);


        /// <summary>
        /// Initializes a new instance of the MainWindow class.
        /// </summary>
        public MainWindow()
        {
            this.InitializeComponent();
            
            // Create the drawing group we'll use for drawing
            this.drawingGroup = new DrawingGroup();

            // Create an image source that we can use in our image control
            this.imageSource = new DrawingImage(this.drawingGroup);


            this.DataContext = this;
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
                return this.imageSource;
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
        /// Returns the length of a vector from origin
        /// </summary>
        /// <param name="point">Point in space to find it's distance from origin</param>
        /// <returns>Distance from origin</returns>
        private static double VectorLength(CameraSpacePoint point)
        {
            var result = Math.Pow(point.X, 2) + Math.Pow(point.Y, 2) + Math.Pow(point.Z, 2);

            result = Math.Sqrt(result);

            return result;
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
        /// Helper function to format a status message
        /// </summary>
        /// <returns>Status text</returns>
        private string MakeStatusText()
        {
            string status = string.Format(System.Globalization.CultureInfo.CurrentCulture, "Builder Status: {0}, Current Tracking ID: {1}", this.CurrentBuilderStatus, this.CurrentTrackingId);

            return status;
        }

        /// <summary>
        /// Fires when Window is Loaded
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            this.InitializeHDFace();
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

            this.highDefinitionFaceFrameSource = new HighDefinitionFaceFrameSource(this.sensor);
            this.highDefinitionFaceFrameSource.TrackingIdLost += this.HdFaceSource_TrackingIdLost;

            this.highDefinitionFaceFrameReader = this.highDefinitionFaceFrameSource.OpenReader();
            this.highDefinitionFaceFrameReader.FrameArrived += this.HdFaceReader_FrameArrived;

            this.coordinateMapper = this.sensor.CoordinateMapper;


            //// open the reader for the depth frames
            //this.depthFrameReader = this.sensor.DepthFrameSource.OpenReader();

            //// wire handler for frame arrival
            //this.depthFrameReader.FrameArrived += this.Reader_FrameArrived;


            this.currentFaceModel = new FaceModel();
            this.currentFaceAlignment = new FaceAlignment();

            this.InitializeMesh();
            this.UpdateMesh();

            this.sensor.Open();

            this.LoadUsers();

            //this.StartCapture();
        }


        private void LoadUsers()
        {
            var files = Directory.GetFiles(userPaths);
            users.Clear();

            foreach (string path in files)
            {
                using(StreamReader r = new StreamReader(path))
                {
                    string json = r.ReadToEnd();
                    JavaScriptSerializer jss = new JavaScriptSerializer();
                    jss.MaxJsonLength = int.MaxValue;
                    var temp = jss.Deserialize<Face>(json);
                    users.Add(temp.name, temp);
                }
            }
        }

        /// <summary>
        /// Initializes a 3D mesh to deform every frame
        /// </summary>
        private void InitializeMesh()
        {

        }

        /// <summary>
        /// Sends the new deformed mesh to be drawn
        /// </summary>
        private void UpdateMesh()
        {
            var vertices = this.currentFaceModel.CalculateVerticesForAlignment(this.currentFaceAlignment);
            var value = this.currentFaceModel.SkinColor;
            face_color.Brush = new SolidColorBrush(Color.FromArgb((byte)((value >> 24) & 0xFF), (byte)((value >> 16) & 0xFF), (byte)((value >> 8) & 0xFF), (byte)(value & 0xFF)));
            using (DrawingContext dc = this.drawingGroup.Open())
            {
                //dc.DrawRectangle(Brushes.White, null, new Rect(0.0, 0.0, 30, 30));
                for (int i = 0; i < vertices.Count; i+=4)
                {
                    var vert = vertices[i];
                    //this.theGeometry.Positions[i] = new Point3D(vert.X, vert.Y, -vert.Z);
                    dc.DrawEllipse(Brushes.Blue, face_color, new Point(vert.X,-1*vert.Y), 0.001, 0.001);
                }
            }

            if(find_user)
            {
                this.FindUser();
            }
        }

        private void FindUser()
        {
            List<Vector3> currentUser = new List<Vector3> { };
            GetUserVectors(ref currentUser);
            //NormalizeFace(ref tempList);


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
                    gotUser= user.Key;
                    mean_dist = temp_dist;
                }
                perMap.Add(user.Key, temp_dist);
            }

            lb_name.Content = gotUser + " " + mean_dist.ToString();
        }

        private bool IsMatching(ref List<Vector3> savedUser, ref List<Vector3> currentFrame, ref double percantege)
        {
            List<float> tempdelete = new List<float> { };

            for (int i = 0; i < savedUser.Count; i++)
            {
                var p1 = savedUser[i];
                var p2 = currentFrame[i];
                percantege += VectorDifference(p1, p2);
            }
            percantege = (percantege / currentFrame.Count)*100;

            return true;
            if(percantege > 95)
            {
                return true;
            }
            else
            {
                return false;
            }

        }
        /// <summary>
        /// Find difference between two vectors
        /// </summary>
        /// <param name="b1"></param>
        /// <param name="b2"></param>
        /// <returns></returns>
        internal static double VectorDifference(Vector3 p1, Vector3 p2)
        {
            var v1 = new Vector3D(p1.X, p1.Y, p1.Z);
            var v2 = new Vector3D(p2.X,p2.Y,p2.Z);
            if (Vector3D.AngleBetween(v1, v2) <= 10)
            {
                //Two vectors are almost equal
                return 1;
            }
            // otherwise assign score as follows (between 0-1)
            // find percent difference: |a - b| / ((a + b) / 2)
            return Math.Abs(Vector3D.AngleBetween(v1, v2) - 180.0) / 180.0;
        }

        private float VectorPercentage(double p1, double p2)
        {
            var val = (float)((Math.Abs(p1 - p2) / ((p1 + p2) / 2)));
            if (val > 1)
            {
                return 0.0f;
            }
            return 1- (float)((Math.Abs(p1 - p2) / ((p1 + p2) / 2)));
        }

        private float PointPercentage(CameraSpacePoint p1, CameraSpacePoint p2)
        {
            float X_PERC = 0;
            float Y_PERC = 0;

            if((Math.Abs(p1.X) < 0.01) || ( Math.Abs(p2.X) < 0.01) )
            {
                X_PERC = (p1.X +10) /( p2.X +10);
                if (X_PERC > 1)
                {
                    X_PERC = 1 / X_PERC;
                }
            }
            else
            {
                X_PERC = p1.X / p2.X;
                if(X_PERC > 1)
                {
                    X_PERC = 1 / X_PERC;
                }
            }

            if ((Math.Abs(p1.Y) < 0.01) || (Math.Abs(p2.Y) < 0.01))
            {
                Y_PERC = (p1.Y +10) / (p2.Y +10);
                if (Y_PERC > 1)
                {
                    Y_PERC = 1 / Y_PERC;
                }
            }
            else
            {
                Y_PERC = p1.Y / p2.Y;
                if (Y_PERC > 1)
                {
                    Y_PERC = 1 / Y_PERC;
                }
            }
            var value = (X_PERC + Y_PERC) / 2;
            if (value >= 0.82)
            {
                return value;
            }
            else
            {
                return 0.1f;
            }

        }

        /// <summary>
        /// Start a face capture on clicking the button
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private void StartCapture_Button_Click(object sender, RoutedEventArgs e)
        {
            this.StartCapture();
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
            var modelData = e.ModelData;

            this.currentFaceModel = modelData.ProduceFaceModel();

            List<Vector3> faceVectors = new List<Vector3>();
            GetUserVectors(ref faceVectors);


            Vector3 centroid1 = FaceComparer.ComputeCentroid(faceVectors);
            FaceComparer.TranslateToOrigin(faceVectors, centroid1);
            
            Face userFace = new Face(tb_name.Text, faceVectors);
            var serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            string serializedResult = serializer.Serialize(userFace);
            File.WriteAllText(userPaths + userFace.name + ".json", serializedResult);

            this.LoadUsers();

            this.faceModelBuilder.Dispose();
            this.faceModelBuilder = null;
            this.CurrentBuilderStatus = "Capture Complete";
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


        private void GetUserVectors(ref List<Vector3> vectorList)
        {
            var vertices = this.currentFaceModel.CalculateVerticesForAlignment(this.currentFaceAlignment);

            for (int i = 0; i < vertices.Count; i++)
            {
                vectorList.Add(new Vector3(vertices[i].X, vertices[i].Y, vertices[i].Z));
                //for (int j = i+1; j < vertices.Count; j++)
                //{
                //    vectorList.Add(GetVector(vertices[i], vertices[j]));
                //    //vectorList.Add(GetVector(vertices[i], vertices[j]));
                //}
            }
        }

        private Vector3 GetVector(CameraSpacePoint p1, CameraSpacePoint p2)
        {
            //var tempVector = new Vector3D(p2.X - p1.X, p2.Y - p1.Y, p2.Z - p1.Z);
            return new Vector3(p2.X - p1.X, p2.Y - p1.Y, p2.Z - p1.Z);
        }

        private float GetAbsoluteVector(CameraSpacePoint p1, CameraSpacePoint p2)
        {
            return (float)Math.Sqrt(Math.Pow(p2.X - p1.X, 2) + Math.Pow(p2.Y - p1.Y, 2) + Math.Pow(p2.Z - p1.Z, 2));
        }

        private void NormalizeFace(ref List<CameraSpacePoint> tempList)
        {
            float MAX_X = float.MinValue;
            float MAX_Y = float.MinValue;

            for (int i = 0; i < tempList.Count; i++)
            {
                var p1 = tempList[i];

                MAX_X = Math.Max(MAX_X, p1.X);
                MAX_Y = Math.Max(MAX_Y, p1.Y);
            }


            for (int i = 0; i < tempList.Count; i++)
            {
                var temp = new CameraSpacePoint();
                temp.Y = (tempList[i].Y - MAX_Y)/1;
                temp.X = (tempList[i].X - MAX_X)/ 1;
                temp.Z = tempList[i].Z;
                tempList[i] = temp;
            }
        }

        private void chb_Searching_Click(object sender, RoutedEventArgs e)
        {
            if (chb_Searching.IsChecked == true)
            {
                find_user = true;
            }
            else
            {
                find_user = false;
            }
        }
    }
}