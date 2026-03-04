
namespace SmartWorkoutAssistant
{
    using Microsoft.Kinect;
    using System.Collections.Generic;
    using System.Windows;
    using System.Windows.Media.Media3D;

    class BodyV
    {
        /// <summary>
        /// List to store all the "bones" as vectors
        /// </summary>
        public List<Vector3D> bones { get; set; }

        /// <summary>
        /// List to store all the percentange Difference for each bone
        /// </summary>
        public List<double> boneDifference  { get; set; }

        /// <summary>
        /// List of joints on body
        /// </summary>
        public List<JointType> joints { get; set; }

        /// <summary>
        /// List of points of joints
        /// </summary>
        public List<Point> points { get; set; }

        /// <summary>
        /// Default constructor
        /// </summary>
        public BodyV() 
        { 
            this.bones = new List<Vector3D> { };
            this.joints = new List<JointType> { };
            this.points = new List<Point> { };
            this.boneDifference = new List<double>(new double[22]) { };
        }
        public BodyV(bool reporting)
        {
            this.bones = new List<Vector3D> { };
            this.joints = new List<JointType> { };
            for (int i = 0; i <= 24; i++)
            {
                this.joints.Add((JointType)i);
            }
            this.points = new List<Point> { };
            this.boneDifference = new List<double>(new double[22]) { };
        }

        public BodyV(List<Vector3D> mbones, List<JointType> mjoints, List<Point> mpoints )
        {
            this.bones = mbones;
            this.joints = mjoints;
            this.points = mpoints;
        }

        public BodyV(BodyV bodyV)
        {
            this.bones = bodyV.bones;
            this.joints = bodyV.joints;
            this.points = bodyV.points;
        }
    }
}
