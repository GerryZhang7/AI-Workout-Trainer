using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Accord.Diagnostics;
using Accord.Math;
using Accord.Math.Decompositions;
using MathNet.Numerics.LinearAlgebra;
using Vector3 = System.Numerics.Vector3;

namespace SmartWorkoutAssistant
{
    internal static class FaceComparer
    {
        private static Matrix3x3 covarianceMatrix = new Matrix3x3();
        private static Matrix3x3 rotationMatrix = new Matrix3x3();
        private static float scalingFactor;

        public static double AreFacesEqual(List<Vector3> face1, List<Vector3> face2)
        {
            if (face1.Count != face2.Count)
            {
                return 0;
            }

            // Compute the centroid of each face
            Vector3 centroid2 = ComputeCentroid(face2);

            // Translate both faces to the origin
            TranslateToOrigin(face2, centroid2);

            // Compute the rotation and scaling between the two faces
            ComputeRotationAndScaling(face1, face2, out Matrix3x3 rotation, out float scaling);

            // Apply the rotation and scaling to face2
            ScaleFace(face2, scaling);
            RotateFace(face2, rotation);



            // Compute the distances between the corresponding points
            float[] distances = new float[face2.Count];
            for (int i = 0; i < face2.Count; i++)
            {
                distances[i] = Vector3.Distance(face1[i], face2[i]);
            }

            // Compute the mean distance
            double meanDistance = distances.Average();
            Console.WriteLine("Mean Distance: " + meanDistance);


            int equalCount = 0;

            double tempMaxDiff = 0;
            for (int i = 0; i < face1.Count; i++)
            {
                if (ArePointsEqual(face1[i], face2[i], 0.1f, ref tempMaxDiff))
                {
                    equalCount++;
                }
            }

            Console.WriteLine("Difference: " + (double)equalCount / (double)face1.Count);
            
            if(meanDistance <= 0.04)
            {
                return meanDistance;
            }
            else
            {
                return 10;
            }
            return meanDistance;

            //Check if the two faces are the same
            return ((double)equalCount/(double)face1.Count);
        }

        private static bool ArePointsEqual(Vector3 pointA, Vector3 pointB, float tolerance,ref double tempMaxDiff)
        {
            if (Math.Abs(pointA.X - pointB.X) > tempMaxDiff)
            {
                tempMaxDiff = Math.Abs(pointA.X - pointB.X);
            }
            if (Math.Abs(pointA.Y - pointB.Y) > tempMaxDiff)
            {
                tempMaxDiff = Math.Abs(pointA.Y - pointB.Y);
            }
            if (Math.Abs(pointA.Z - pointB.Z) > tempMaxDiff)
            {
                tempMaxDiff = Math.Abs(pointA.Z - pointB.Z);
            }
            return (Math.Abs(pointA.X - pointB.X) < tolerance) &&
                   (Math.Abs(pointA.Y - pointB.Y) < tolerance) &&
                   (Math.Abs(pointA.Z - pointB.Z) < tolerance);
        }

        private static void ScaleFace(List<Vector3> face, float scalingFactor)
        {
            for (int i = 0; i < face.Count; i++)
            {
                face[i] *= scalingFactor;
            }
        }

        private static void RotateFace(List<Vector3> face, Matrix3x3 rotationMatrix)
        {
            for (int i = 0; i < face.Count; i++)
            {
                Vector3 rotatedPoint = new Vector3();
                rotatedPoint.X = rotationMatrix.V00 * face[i].X + rotationMatrix.V01 * face[i].Y + rotationMatrix.V02 * face[i].Z;
                rotatedPoint.Y = rotationMatrix.V20 * face[i].X + rotationMatrix.V11 * face[i].Y + rotationMatrix.V12 * face[i].Z;
                rotatedPoint.Z = rotationMatrix.V20 * face[i].X + rotationMatrix.V21 * face[i].Y + rotationMatrix.V22 * face[i].Z;
                face[i] = rotatedPoint;
            }
        }

        internal static Vector3 ComputeCentroid(List<Vector3> face)
        {
            Vector3 centroid = new Vector3();
            for (int i = 0; i < face.Count; i++)
            {
                centroid += face[i];
            }
            centroid /= face.Count;
            return centroid;
        }

        internal static void TranslateToOrigin(List<Vector3> face, Vector3 centroid)
        {
            for (int i = 0; i < face.Count; i++)
            {
                face[i] -= centroid;
            }
        }

        private static void ComputeRotationAndScaling(List<Vector3> face1, List<Vector3> face2, out Matrix3x3 rotation, out float scaling)
        {
            // Compute the covariance matrix
            for (int i = 0; i < face1.Count; i++)
            {
                Vector3 diff = face2[i] - face1[i];
                covarianceMatrix.V00 += diff.X * diff.X;
                covarianceMatrix.V01 += diff.X * diff.Y;
                covarianceMatrix.V02 += diff.X * diff.Z;
                covarianceMatrix.V10 += diff.Y * diff.X;
                covarianceMatrix.V11 += diff.Y * diff.Y;
                covarianceMatrix.V12 += diff.Y * diff.Z;
                covarianceMatrix.V20 += diff.Z * diff.X;
                covarianceMatrix.V21 += diff.Z * diff.Y;
                covarianceMatrix.V22 += diff.Z * diff.Z;
            }

            covarianceMatrix.V00 = covarianceMatrix.V00/ face1.Count;
            covarianceMatrix.V01 = covarianceMatrix.V01/ face1.Count;
            covarianceMatrix.V02 = covarianceMatrix.V02/ face1.Count;
            covarianceMatrix.V10 = covarianceMatrix.V10/ face1.Count;
            covarianceMatrix.V11 = covarianceMatrix.V11/ face1.Count;
            covarianceMatrix.V12 = covarianceMatrix.V12/ face1.Count;
            covarianceMatrix.V20 = covarianceMatrix.V20/ face1.Count;
            covarianceMatrix.V21 = covarianceMatrix.V21/ face1.Count;
            covarianceMatrix.V22 = covarianceMatrix.V22/ face1.Count;

            // Compute the singular value decomposition (SVD) of the covariance matrix
            covarianceMatrix.SVD(out var u, out var e,out var v);

            // Convert the covariance matrix to a double[,] array
            double[,] covarianceArray2 = new double[3, 3];
            covarianceArray2[0,0] = covarianceMatrix.V00;
            covarianceArray2[0,1] = covarianceMatrix.V01;
            covarianceArray2[0,2] = covarianceMatrix.V02;
            covarianceArray2[1,0] = covarianceMatrix.V10;
            covarianceArray2[1,1] = covarianceMatrix.V11;
            covarianceArray2[1,2] = covarianceMatrix.V12;
            covarianceArray2[2,0] = covarianceMatrix.V20;
            covarianceArray2[2,1] = covarianceMatrix.V21;
            covarianceArray2[2,2] = covarianceMatrix.V22;

            SingularValueDecomposition svd = new SingularValueDecomposition(covarianceArray2);
            // Compute the rotation matrix
            rotationMatrix.V00 = (float)u.V00;
            rotationMatrix.V01 = (float)u.V10;
            rotationMatrix.V02 = (float)u.V20;
            rotationMatrix.V10 = (float)u.V01;
            rotationMatrix.V11 = (float)u.V11;
            rotationMatrix.V12 = (float)u.V21;
            rotationMatrix.V20 = (float)u.V02;
            rotationMatrix.V21 = (float)u.V12;
            rotationMatrix.V22 = (float)u.V22;

            // Compute the scaling factor from the singular values of the covariance matrix
            
            // Compute the scaling factor
            var sum = (e.X + e.Y + e.Z);
            if(Math.Abs(sum) <= 0.01f)
            {
                scalingFactor = 1;
            }
            else
            {
                scalingFactor = sum / 3; ;
            }

            //scalingFactor = (float)svd.W[0] / (float)svd.W[1];

            // Set the output parameters
            rotation = rotationMatrix;
            scaling = scalingFactor;
        }
    }
}