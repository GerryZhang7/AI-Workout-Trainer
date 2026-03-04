using System;
using System.Collections.Generic;
using System.Numerics;
using System.Windows;
using Microsoft.Kinect.Face;

namespace FaceRecognition
{
    public class Face
    {
        public string name { get; set; }

        //testing new method
        public List<Vector3> face_vectors { get; set; }

        public Face()
        {

        }
        //public Face(string mname, List<List<Microsoft.Kinect.CameraSpacePoint>> mPointsList)
        //{
        //    if(mPointsList != null)
        //    {
        //        this.name = mname;
        //        this.points = new List<List<Microsoft.Kinect.CameraSpacePoint>> { };
        //        foreach (var item in mPointsList)
        //        {
        //            var tempList = new List<Microsoft.Kinect.CameraSpacePoint> { };
        //            foreach (var item2 in item)
        //            {
        //                tempList.Add(item2);
        //            }
        //            points.Add(tempList);
        //        }
        //    }
        //}

        public Face(string mname, List<Vector3> mVectors)
        {
            if (mVectors != null)
            {
                this.name = mname;
                this.face_vectors = new List<Vector3> { };
                foreach (var item in mVectors)
                {
                    this.face_vectors.Add(item);
                }
            }
        }

    }
}
