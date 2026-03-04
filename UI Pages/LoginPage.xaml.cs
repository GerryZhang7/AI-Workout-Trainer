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
using System.Data.SqlClient;
using System.Data;
using System.Diagnostics;
using System.Globalization;
//using Microsoft.Samples.Kinect.BodyBasics;

namespace SmartWorkoutAssistant
{
    /// <summary>
    /// Interaction logic for LoginPage.xaml
    /// </summary>
    public partial class LoginPage : Page
    {
        private NavigationService ns = null;
        public LoginPage()
        {
            InitializeComponent();

            ns = NavigationService.GetNavigationService(this);
        }

        public static SqlConnection Get_DB_Connection()

        {

            //--------< db_Get_Connection() >--------

            //< db oeffnen >

            string cn_String = Properties.Settings.Default.connection_String;

            SqlConnection cn_connection = new SqlConnection(cn_String);

            if (cn_connection.State != ConnectionState.Open) cn_connection.Open();

            //</ db oeffnen >



            //< output >

            return cn_connection;

            //</ output >

            //--------</ db_Get_Connection() >--------

        }

        string username;
        string password;


        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            SqlConnection cn_connection = Get_DB_Connection();

            username = text1.Text;
            password = text2.Password;


            //TODO: HERE
            string sSQL = "SELECT COUNT(1) FROM login_tbl WHERE UserName=" + "'" + username + "'" + " AND Password=" + "'" + password + "'";
            SqlCommand cmd = new SqlCommand(sSQL, cn_connection);
            int count = Convert.ToInt32(cmd.ExecuteScalar());   
            // DataTable tbl = clsDB.Get_DataTable(sSQL);
           

                //if its correct
            if (count > 0)
            {
                TurnOffOSK();
                UserInfo.user_name = username;
                this.NavigationService.Navigate(new HomePage());

                Debug.WriteLine("It should be uploaded");
            }
            // if its wrong 
            else
            {
                MessageBox.Show("sign-up you don't have an account with us");
            }

        }
        private void TextBox_TextChanged_2(object sender, TextChangedEventArgs e)
        {


        }
        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void TextBlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            TurnOffOSK();
            this.NavigationService.Navigate(new SignUpPage());
        }

        private void TextBlock_MouseLeftButtonUp_1(object sender, MouseButtonEventArgs e)
        {

        }

        private void btn_LoginFace_Click(object sender, RoutedEventArgs e)
        {
            TurnOffOSK();
            UserInfo.login_user = true;
            this.NavigationService.Navigate(new RegisterFacePage());
        }

        private void text2_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            //System.Diagnostics.Process.Start("osk.exe");
        }

        private void text1_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            //System.Diagnostics.Process.Start("osk.exe");
        }

        private void TurnOffOSK()
        {
            var onScreenKeyboardProcesses = Process.GetProcesses().Where(pr => pr.ProcessName == "osk"); // without '.exe'
            foreach (var process in onScreenKeyboardProcesses)
            {
                process.Kill();
            }
        }
    }
}
