using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SmartWorkoutAssistant
{
    /// <summary>
    /// Static Helper Functions
    /// </summary>
    internal static class UserInfo
    {
        internal static string user_name = "user name not set";
        internal static int user_id;
        internal static bool login_user = false;


        internal static double Workout_Accuracy;

        internal static int workout_id;
        internal static string workout_name = "workout name not selected";

        internal static string recording_new_workout = "";
        internal static bool recording_new = false;


        internal static int summary_update_count;
        internal static float workout_percentage = 0;
        internal static int rep_count = 0;
        internal static BodyV user_skeleton_result = null;
    }
}
