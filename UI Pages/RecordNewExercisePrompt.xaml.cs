using System;
using System.Collections.Generic;
using System.Diagnostics;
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
using System.Windows.Shapes;

namespace SmartWorkoutAssistant.UI_Pages
{
    /// <summary>
    /// Interaction logic for RecordNewExercisePrompt.xaml
    /// </summary>
    public partial class RecordNewExercisePrompt : Window
    {
        public string exercise_name = "";
        public RecordNewExercisePrompt()
        {
            InitializeComponent();
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            TurnOffOSK();
            this.Close();
        }

        private void btnOk_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
            exercise_name = tb_ex_name.Text;
            TurnOffOSK();
            Close();
        }

        private void TurnOffOSK()
        {
            var onScreenKeyboardProcesses = Process.GetProcesses().Where(pr => pr.ProcessName == "osk"); // without '.exe'
            foreach (var process in onScreenKeyboardProcesses)
            {
                process.Kill();
            }
        }

        private void TextBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            System.Diagnostics.Process.Start("osk.exe");
        }
    }
}
