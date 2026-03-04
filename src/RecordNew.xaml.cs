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

namespace Microsoft.Samples.Kinect.BodyBasics
{
    /// <summary>
    /// Interaction logic for RecordNew.xaml
    /// </summary>
    public partial class RecordNew : Page
    {
        public RecordNew()
        {
            InitializeComponent();
        }

        // TODO: add text box for name

        private void Exit_Button_Click(object sender, RoutedEventArgs e)
        {
            this.NavigationService.GoBack();
        }

        private void Play_Button_Click(object sender, RoutedEventArgs e)
        {
            // TODO: add code for play button
        }

        private void Pause_Button_Click(object sender, RoutedEventArgs e)
        {
            // TODO: add code for pause button
        }

        private void Restart_Button_Click(object sender, RoutedEventArgs e)
        {
            // TODO: add code for restart button
        }
    }
}
