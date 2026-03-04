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
using System.Data.Sql;
using System.Data.SqlClient;
using System.Data;
using System.Security.Policy;
using static System.Windows.Forms.AxHost;
using System.Diagnostics;
using System.IO;

namespace SmartWorkoutAssistant
{
    /// <summary>
    /// Interaction logic for SignUpPage.xaml
    /// </summary>
    public partial class SignUpPage : Page
    {
        public SignUpPage()
        {
            InitializeComponent();
            
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        public static SqlConnection Get_DB_Connection()
        {
            var test = File.Exists("sql.mdf");
            string cn_String = Properties.Settings.Default.connection_String;
            SqlConnection cn_connection = new SqlConnection(cn_String);
            if (cn_connection.State != ConnectionState.Open) cn_connection.Open();

            return cn_connection;
        }



        private void Login_Button_Click(object sender, RoutedEventArgs e)
        {

            //string OMG = "Hello from the other side";
            string username = text1.Text;
            string password = text2.Password;

            SqlConnection cn_connection = Get_DB_Connection();


            string createAccountSql = "SELECT TOP 1 * FROM login_tbl WHERE [UserName] Like '" + username + "'";
            DataTable tbl = clsDB.Get_DataTable(createAccountSql);

            // if created new account
            if (tbl.Rows.Count == 0) 
            {
                TurnOffOSK();

                string sql_Add = "INSERT INTO login_tbl ([UserName], [Password]) VALUES('" + username + "','" + password + "'" + ")";
                clsDB.Execute_SQL(sql_Add);

                UserInfo.user_name = username;

                this.NavigationService.Navigate(new HomePage());

                Debug.WriteLine("It should be uploaded");


            }
            // else username already exists
            else
            {
                MessageBox.Show("try again, that username exists already, try another username please");
            }

        }

        private void Login_Button_Copy_Click(object sender, RoutedEventArgs e)
        {

        }
        
        private void TextBox_TextChanged_2(object sender, TextChangedEventArgs e)
        {

        }

        private void TextBlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            TurnOffOSK();
            this.NavigationService.Navigate(new LoginPage());
            //this.NavigationService.Navigate(new Uri("LoginPage.xaml", UriKind.Relative));
        }

        private void btnFaceRegister_Click(object sender, RoutedEventArgs e)
        {
            string _username = text1.Text;
            string _password = text2.Password;
            if(_username != "" && _username != "Enter Username")
            {

                SqlConnection cn_connection = Get_DB_Connection();
                string createAccountSql = "SELECT TOP 1 * FROM login_tbl WHERE [UserName] Like '" + _username + "'";
                DataTable tbl = clsDB.Get_DataTable(createAccountSql);

                // if created new account
                if (tbl.Rows.Count == 0)
                {

                    string sql_Add = "INSERT INTO login_tbl ([UserName], [Password]) VALUES('" + _username + "','" + _password + "'" + ")";
                    clsDB.Execute_SQL(sql_Add);

                    UserInfo.user_name = _username;

                    this.NavigationService.Navigate(new HomePage());

                    Debug.WriteLine("It should be uploaded");

                    TurnOffOSK();
                    this.NavigationService.Navigate(new RegisterFacePage());

                }
                // else username already exists
                else
                {
                    MessageBox.Show("try again, that username exists already, try another username please");
                }




            }
        }
        private void text2_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            System.Diagnostics.Process.Start("osk.exe");
        }

        private void text1_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            System.Diagnostics.Process.Start("osk.exe");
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
