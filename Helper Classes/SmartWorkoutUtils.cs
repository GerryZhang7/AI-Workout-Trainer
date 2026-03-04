namespace SmartWorkoutAssistant
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using System.Windows;
    using System.Windows.Media;
    using System.Windows.Media.Imaging;
    using Microsoft.Kinect;
    using System.Windows.Media.Media3D;
    using System.Drawing.Drawing2D;

    using System.Windows.Forms;
    using System.Web.Script.Serialization;
    using System.Timers;
    using System.Windows.Controls;
    using System.Linq;
    using System.Threading;

    /// <summary>
    /// Static Helper Functions
    /// </summary>
    public static class SmartWorkoutUtils
    {
        private static double ANGLE_TOLERENCE = 10;

        internal static int prev_body_index = -1; // previous body index

        internal static bool midpointReached = false;

        internal static Exercise exercise = null;

        internal static int repCount = 0;

        internal static int summary_update_count = 0;

        internal static BodyV summary_body = new BodyV(true);

        /// <summary>
        /// Radius of drawn hand circles
        /// </summary>
        private const double HandSize = 30;

        /// <summary>
        /// Thickness of drawn joint lines
        /// </summary>
        private const double JointThickness = 3;


        /// <summary>
        /// Brush used for drawing hands that are currently tracked as closed
        /// </summary>
        private static readonly Brush handClosedBrush = new SolidColorBrush(Color.FromArgb(128, 255, 0, 0));

        /// <summary>
        /// Brush used for drawing hands that are currently tracked as opened
        /// </summary>
        private static readonly Brush handOpenBrush = new SolidColorBrush(Color.FromArgb(128, 0, 255, 0));

        /// <summary>
        /// Brush used for drawing hands that are currently tracked as in lasso (pointer) position
        /// </summary>
        private static readonly Brush handLassoBrush = new SolidColorBrush(Color.FromArgb(128, 0, 0, 255));

        /// <summary>
        /// Brush used for drawing joints that are currently tracked
        /// </summary>
        private static readonly Brush trackedJointBrush = new SolidColorBrush(Color.FromArgb(255, 68, 192, 68));

        /// <summary>
        /// Brush used for drawing joints that are currently inferred
        /// </summary>        
        private static readonly Brush inferredJointBrush = Brushes.Yellow;

        private static Pen correctBone = new Pen(Brushes.Green, 15);
        private static Pen orrangeBone = new Pen(Brushes.Orange, 15);
        private static Pen wrongBone = new Pen(Brushes.Red, 15);
        private static Pen correctPosition = new Pen(Brushes.Blue, 15);



        /// <summary>
        /// Pen used for drawing bones that are currently inferred
        /// </summary>        
        private static readonly Pen inferredBonePen = new Pen(Brushes.Gray, 1);

        /// <summary>
        /// definition of bones
        /// </summary>
        internal static List<Tuple<JointType, JointType>> bones;


        #region Comparing Body


        /// <summary>
        /// Find difference between current bone and correct bone vectors
        /// </summary>
        /// <param name="b1"></param>
        /// <param name="b2"></param>
        /// <returns></returns>
        internal static double BoneDifference(Vector3D b1, Vector3D b2)
        {
            // if bone is 'null' in correct posture, we assign score of 1
            if (b2 == null) return 1;

            if (Vector3D.AngleBetween(b1, b2) <= ANGLE_TOLERENCE)
            {
                //Two vectors are almost equal
                return 1;
            }

            // otherwise assign score as follows (between 0-1)
            // find percent difference: |a - b| / ((a + b) / 2)

            return Math.Abs(Vector3D.AngleBetween(b1, b2) - 180.0) / 180.0;
        }


        /// <summary>
        /// Difference between two bodies, by comparing difference between each bone
        /// </summary>
        /// <param name="body"></param>
        /// <param name="frameBodyToSearch"></param>
        /// <returns></returns>
        internal static double ComputeDifference(BodyV body, BodyV frameBodyToSearch,bool storeSummary=false)
        {
            // create a sum (highest = 24, each bone = {0-1})
            // 0: no similarity, 1: 100% similarity

            double total = 0.0;
            for (int i = 0; i < body.bones.Count; i++)
            {
                // check difference for each bone
                double boneDiff = 0.0;
                if (body.bones[i].Length != 0)
                {
                    boneDiff = BoneDifference(body.bones[i], frameBodyToSearch.bones[i]);
                }
                else
                {
                    boneDiff = 1.0;
                }
                total = total + boneDiff;
                body.boneDifference[i] = boneDiff;
                if(storeSummary)
                { 
                    summary_body.boneDifference[i] += boneDiff;
                }
            }
            if(storeSummary)
            {
                summary_update_count++;
            }
            return total;
        }

        #endregion

        #region Drawing Skeleton

        /// <summary>
        /// Draws a body
        /// </summary>
        /// <param name="joints">joints to draw</param>
        /// <param name="jointPoints">translated positions of joints to draw</param>
        /// <param name="drawingContext">drawing context to draw to</param>
        /// <param name="drawingPen">specifies color to draw a specific body</param>
        internal static void DrawBody(IReadOnlyDictionary<JointType, Joint> joints, IDictionary<JointType, Point> jointPoints, DrawingContext drawingContext, Pen drawingPen)
        {
            // Draw the bones
            foreach (var bone in bones)
            {
                DrawBone(joints, jointPoints, bone.Item1, bone.Item2, drawingContext, drawingPen);
            }


            // Draw the joints
            foreach (JointType jointType in joints.Keys)
            {
                Brush drawBrush = null;

                TrackingState trackingState = joints[jointType].TrackingState;

                if (trackingState == TrackingState.Tracked)
                {
                    drawBrush = trackedJointBrush;
                }
                else if (trackingState == TrackingState.Inferred)
                {
                    drawBrush = inferredJointBrush;
                }

                if (drawBrush != null)
                {
                    drawingContext.DrawEllipse(drawBrush, null, jointPoints[jointType], JointThickness, JointThickness);
                }
            }
        }

        /// <summary>
        /// Draws one bone of a body (joint to joint)
        /// </summary>
        /// <param name="joints">joints to draw</param>
        /// <param name="jointPoints">translated positions of joints to draw</param>
        /// <param name="jointType0">first joint of bone to draw</param>
        /// <param name="jointType1">second joint of bone to draw</param>
        /// <param name="drawingContext">drawing context to draw to</param>
        /// /// <param name="drawingPen">specifies color to draw a specific bone</param>
        internal static void DrawBone(IReadOnlyDictionary<JointType, Joint> joints, IDictionary<JointType, Point> jointPoints, JointType jointType0, JointType jointType1, DrawingContext drawingContext, Pen drawingPen)
        {
            Joint joint0 = joints[jointType0];
            Joint joint1 = joints[jointType1];

            // If we can't find either of these joints, exit
            if (joint0.TrackingState == TrackingState.NotTracked ||
                joint1.TrackingState == TrackingState.NotTracked)
            {
                return;
            }

            // We assume all drawn bones are inferred unless BOTH joints are tracked
            Pen drawPen = inferredBonePen;
            if ((joint0.TrackingState == TrackingState.Tracked) && (joint1.TrackingState == TrackingState.Tracked))
            {
                drawPen = drawingPen;
            }
            drawingContext.DrawLine(drawPen, jointPoints[jointType0], jointPoints[jointType1]);
        }

        /// <summary>
        /// Draws a hand symbol if the hand is tracked: red circle = closed, green circle = opened; blue circle = lasso
        /// </summary>
        /// <param name="handState">state of the hand</param>
        /// <param name="handPosition">position of the hand</param>
        /// <param name="drawingContext">drawing context to draw to</param>
        internal static void DrawHand(HandState handState, Point handPosition, DrawingContext drawingContext)
        {
            switch (handState)
            {
                case HandState.Closed:
                    drawingContext.DrawEllipse(handClosedBrush, null, handPosition, HandSize, HandSize);
                    break;

                case HandState.Open:
                    drawingContext.DrawEllipse(handOpenBrush, null, handPosition, HandSize, HandSize);
                    break;

                case HandState.Lasso:
                    drawingContext.DrawEllipse(handLassoBrush, null, handPosition, HandSize, HandSize);
                    break;
            }
        }


        internal static void DrawBody(BodyV bodyMatched, Dictionary<JointType, Point> jointPointsexercise, Dictionary<JointType, Point> jointPoints, DrawingContext drawingContext, Pen drawingPen)
        {
            for (int i = 0; i < bones.Count; i++)
            {
                double diff = bodyMatched.boneDifference[i];

                if (diff > 0.85)
                {
                    DrawBone(jointPoints, bones[i].Item1, bones[i].Item2, drawingContext, correctBone);
                    //DrawBone(jointPointsSmartWorkoutUtils.exercise, bones[i].Item1, bones[i].Item2, drawingContext, correctBone);
                }
                else if (diff < 0.85 && diff > 0.78)
                {
                    DrawBone(jointPoints, bones[i].Item1, bones[i].Item2, drawingContext, orrangeBone);
                    //DrawBone(jointPointsSmartWorkoutUtils.exercise, bones[i].Item1, bones[i].Item2, drawingContext, orrangeBone);
                }
                else
                {
                    DrawBone(jointPoints, bones[i].Item1, bones[i].Item2, drawingContext, wrongBone);
                    FindAndDrawInferredWrongBones(ref i,jointPoints, jointPointsexercise, bones[i].Item1, bones[i].Item2, drawingContext);
                    //DrawBone(jointPointsexercise, bones[i].Item1, bones[i].Item2, drawingContext, wrongBone);
                }

            }
        }

        internal static void DrawBody(BodyV userSkeleton,DrawingContext drawingContext)
        {
            for (int i = 0; i < bones.Count; i++)
            {
                double diff = userSkeleton.boneDifference[i]/UserInfo.summary_update_count;

                var b1 = userSkeleton.joints.IndexOf(bones[i].Item1);
                var b2 = userSkeleton.joints.IndexOf(bones[i].Item2);

                if (diff > 0.85)
                {
                    DrawBone(userSkeleton.points[b1], userSkeleton.points[b2], drawingContext, correctBone);
                }
                else if (diff < 0.85 && diff > 0.78)
                {
                    DrawBone(userSkeleton.points[b1], userSkeleton.points[b2], drawingContext, orrangeBone);
                }
                else
                {
                    DrawBone(userSkeleton.points[b1], userSkeleton.points[b2], drawingContext, wrongBone);
                }
            }
        }

        private static void FindAndDrawInferredWrongBones(ref int i, Dictionary<JointType, Point> joint_Points, Dictionary<JointType, Point> expected_joint_Points, JointType item1, JointType item2, DrawingContext drawingContext)
        {
            if (item1 == JointType.ShoulderRight && item2 == JointType.ElbowRight)
            {
                DrawBone(joint_Points, JointType.ElbowRight, JointType.WristRight, drawingContext, wrongBone);
                DrawBone(joint_Points, JointType.WristRight, JointType.HandRight, drawingContext, wrongBone);
                DrawBone(joint_Points, JointType.HandRight, JointType.HandTipRight, drawingContext, wrongBone);

                DrawBone(expected_joint_Points, JointType.ShoulderRight, JointType.ElbowRight, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.ElbowRight, JointType.WristRight, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.WristRight, JointType.HandRight, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.HandRight, JointType.HandTipRight, drawingContext, correctPosition);
                i = 11;
            }
            else if(item1 == JointType.ShoulderLeft && item2 == JointType.ElbowLeft)
            { 
                DrawBone(joint_Points, JointType.ElbowLeft, JointType.WristLeft, drawingContext, wrongBone);
                DrawBone(joint_Points, JointType.WristLeft, JointType.HandLeft,drawingContext, wrongBone);
                DrawBone(joint_Points, JointType.HandLeft, JointType.HandTipLeft, drawingContext, wrongBone);

                DrawBone(expected_joint_Points, JointType.ShoulderLeft, JointType.ElbowLeft, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.ElbowLeft, JointType.WristLeft, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.WristLeft, JointType.HandLeft, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.HandLeft, JointType.HandTipLeft, drawingContext, correctPosition);
                i = 15;
            }
            else if(item1 == JointType.HipRight && item2 == JointType.KneeRight)
            {
                DrawBone(joint_Points, JointType.KneeRight, JointType.AnkleRight,drawingContext, wrongBone);
                DrawBone(joint_Points, JointType.AnkleRight, JointType.FootRight, drawingContext, wrongBone);

                DrawBone(expected_joint_Points, JointType.HipRight, JointType.KneeRight, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.KneeRight, JointType.AnkleRight, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.AnkleRight, JointType.FootRight, drawingContext, correctPosition);
                i = 18;
            }
            else if (item1 == JointType.HipLeft && item2 == JointType.KneeLeft)
            {
                DrawBone(joint_Points, JointType.KneeLeft, JointType.AnkleLeft, drawingContext, wrongBone);
                DrawBone(joint_Points, JointType.AnkleLeft, JointType.FootLeft, drawingContext, wrongBone);

                DrawBone(expected_joint_Points, JointType.HipLeft, JointType.KneeLeft, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.KneeLeft, JointType.AnkleLeft, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.AnkleLeft, JointType.FootLeft, drawingContext, correctPosition);
                i = 21;
            }
            else if (item1 == JointType.ElbowRight && item2 == JointType.WristRight)
            {
                DrawBone(joint_Points, JointType.WristRight, JointType.HandRight, drawingContext, wrongBone);
                DrawBone(joint_Points, JointType.HandRight, JointType.HandTipRight, drawingContext, wrongBone);

                DrawBone(expected_joint_Points, JointType.ElbowRight, JointType.WristRight, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.WristRight, JointType.HandRight, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.HandRight, JointType.HandTipRight, drawingContext, correctPosition);
                i = 11;
            }
            else if (item1 == JointType.ElbowLeft && item2 == JointType.WristLeft)
            {
                DrawBone(joint_Points, JointType.WristLeft, JointType.HandLeft, drawingContext, wrongBone);
                DrawBone(joint_Points, JointType.HandLeft, JointType.HandTipLeft, drawingContext, wrongBone);

                DrawBone(expected_joint_Points, JointType.ElbowLeft, JointType.WristLeft, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.WristLeft, JointType.HandLeft, drawingContext, correctPosition);
                DrawBone(expected_joint_Points, JointType.HandLeft, JointType.HandTipLeft, drawingContext, correctPosition);
                i = 15;
            }
            else if (item1 == JointType.WristRight && item2 == JointType.HandRight)
            {
                DrawBone(joint_Points, JointType.HandRight, JointType.HandTipRight, drawingContext, wrongBone);

                //DrawBone(expected_joint_Points, JointType.HandRight, JointType.HandTipRight, drawingContext, correctPosition);
                i = 11;
            }
            else if (item1 == JointType.WristLeft && item2 == JointType.HandLeft)
            {
                DrawBone(joint_Points, JointType.HandLeft, JointType.HandTipLeft, drawingContext, wrongBone);

                //DrawBone(expected_joint_Points, JointType.HandLeft, JointType.HandTipLeft, drawingContext, correctPosition);
                i = 15;
            }
        }

        internal static void DrawBone(IDictionary<JointType, Point> jointPoints, JointType jointType0, JointType jointType1, DrawingContext drawingContext, Pen drawingPen)
        {
            drawingContext.DrawLine(drawingPen, jointPoints[jointType0], jointPoints[jointType1]);
        }

        internal static void DrawBone(Point p1, Point p2,DrawingContext drawingContext, Pen drawingPen)
        {
            drawingContext.DrawLine(drawingPen,p1, p2);
        }

        #endregion


        #region Body Vector Functions
        internal static BodyV GetBodyVectors(IReadOnlyDictionary<JointType, Joint> joints, Dictionary<JointType, CameraSpacePoint> jointPoints3D)
        {
            BodyV tbody = new BodyV();
            foreach (var bone in SmartWorkoutUtils.bones)
            {
                tbody.bones.Add(BoneVector(joints, jointPoints3D, bone.Item1, bone.Item2));
            }
            return tbody;
        }


        internal static Vector3D BoneVector(IReadOnlyDictionary<JointType, Joint> joints, Dictionary<JointType, CameraSpacePoint> jointPoints, JointType jointType0, JointType jointType1)
        {
            var p1 = jointPoints[jointType0];
            var p2 = jointPoints[jointType1];

            return new Vector3D(p2.X - p1.X, p2.Y - p1.Y, p2.Z - p1.Z);
        }
        #endregion

        /// <summary>
        /// Ensure user doing whole exercise
        /// </summary>
        /// <param name="index"></param>
        /// <param name="dc"></param>
        /// <param name="perc"></param>
        internal static void TrackExercise(int index, DrawingContext dc, double perc)
        {
            string message = "bindex: " + index.ToString();
            string message2 = "prev_body_index: " + prev_body_index.ToString();
            //Console.WriteLine("Index : " + index.ToString());
            // if increasing index, continue tracking
            if (index > prev_body_index - 12 && index < prev_body_index + 24)
            {
                prev_body_index = index;
                message += " continue tracking exercise";
            }
            // if detect random movement, user did not reach end - restart exercise
            else if (40 >= Math.Abs(prev_body_index - index))
            {
                midpointReached = false;
                index = 0;
                prev_body_index = 0;
                message += " DID NOT COMPLETE -- RESTART EXERCISE";
            }

            // if we reach 20 frames within midway point, set flag
            if (!midpointReached && index > (exercise.body.Count / 2 - 20))
            {
                midpointReached = true;
            }
            // reset flag when near end of exercise
            else if (midpointReached && index > exercise.body.Count - 15)
            {
                midpointReached = false;
                index = 0;
                prev_body_index = 0;
                message += " RESTART EXERCISE";
                if (perc > 89)
                {
                    repCount += 1;
                }
            }
            //message2 += " repcount: " + repCount.ToString();

            //FormattedText formattedText1 = new FormattedText(message, CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight, new Typeface("Verdana"), 30, Brushes.Red);
            //dc.DrawText(formattedText1, new Point(0, 200));

            //FormattedText formattedText2 = new FormattedText(message2, CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight, new Typeface("Verdana"), 30, Brushes.Red);
            //dc.DrawText(formattedText2, new Point(0, 230));
            // check if reached end
        }

        internal static void SetupBonePen()
        {
            correctBone.EndLineCap = PenLineCap.Round;
            correctBone.StartLineCap = PenLineCap.Round;

            orrangeBone.EndLineCap = PenLineCap.Round;
            orrangeBone.StartLineCap = PenLineCap.Round;

            wrongBone.EndLineCap = PenLineCap.Round;
            wrongBone.StartLineCap = PenLineCap.Round;

            correctPosition.StartLineCap = PenLineCap.Round;
            correctPosition.EndLineCap = PenLineCap.Round;
        }

        internal static void SetupBody(bool fullBody)
        {
            // a bone defined as a line between two joints
            bones = new List<Tuple<JointType, JointType>>();

            // Torso
            bones.Add(new Tuple<JointType, JointType>(JointType.Head, JointType.Neck));                   //0
            bones.Add(new Tuple<JointType, JointType>(JointType.Neck, JointType.SpineShoulder));          //1
            bones.Add(new Tuple<JointType, JointType>(JointType.SpineShoulder, JointType.SpineMid));      //2
            bones.Add(new Tuple<JointType, JointType>(JointType.SpineMid, JointType.SpineBase));          //3
            bones.Add(new Tuple<JointType, JointType>(JointType.SpineShoulder, JointType.ShoulderRight)); //4
            bones.Add(new Tuple<JointType, JointType>(JointType.SpineShoulder, JointType.ShoulderLeft));  //5
            bones.Add(new Tuple<JointType, JointType>(JointType.SpineBase, JointType.HipRight));          //6
            bones.Add(new Tuple<JointType, JointType>(JointType.SpineBase, JointType.HipLeft));           //7

            // Right Arm                                                                                                    
            bones.Add(new Tuple<JointType, JointType>(JointType.ShoulderRight, JointType.ElbowRight));    //8
            bones.Add(new Tuple<JointType, JointType>(JointType.ElbowRight, JointType.WristRight));       //9
            bones.Add(new Tuple<JointType, JointType>(JointType.WristRight, JointType.HandRight));        //10
            bones.Add(new Tuple<JointType, JointType>(JointType.HandRight, JointType.HandTipRight));      //11
            //bones.Add(new Tuple<JointType, JointType>(JointType.WristRight, JointType.ThumbRight));     

            // Left Arm                                                                                                     
            bones.Add(new Tuple<JointType, JointType>(JointType.ShoulderLeft, JointType.ElbowLeft));      //12
            bones.Add(new Tuple<JointType, JointType>(JointType.ElbowLeft, JointType.WristLeft)); //      //13
            bones.Add(new Tuple<JointType, JointType>(JointType.WristLeft, JointType.HandLeft));          //14
            bones.Add(new Tuple<JointType, JointType>(JointType.HandLeft, JointType.HandTipLeft));        //15
            //bones.Add(new Tuple<JointType, JointType>(JointType.WristLeft, JointType.ThumbLeft));

            if (fullBody)
            {
                // Right Leg
                bones.Add(new Tuple<JointType, JointType>(JointType.HipRight, JointType.KneeRight));      //16
                bones.Add(new Tuple<JointType, JointType>(JointType.KneeRight, JointType.AnkleRight));    //17
                bones.Add(new Tuple<JointType, JointType>(JointType.AnkleRight, JointType.FootRight));    //18

                // Left Leg                                                                                                 
                bones.Add(new Tuple<JointType, JointType>(JointType.HipLeft, JointType.KneeLeft));        //19
                bones.Add(new Tuple<JointType, JointType>(JointType.KneeLeft, JointType.AnkleLeft));      //20
                bones.Add(new Tuple<JointType, JointType>(JointType.AnkleLeft, JointType.FootLeft));      //21
            }

        }

        internal static void TrimExercise()
        {
            exercise.frames.RemoveRange(exercise.frames.Count - 11, 10);
            exercise.body.RemoveRange(exercise.body.Count - 11, 10);
        }
    }
}
