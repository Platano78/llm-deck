using System;
using System.Windows.Controls;
using System.Net.Sockets;

namespace LLMLauncherWidget
{
    public partial class SettingsUserControl : UserControl
    {
        private LLMLauncherWidgetInstance _instance;

        public SettingsUserControl(LLMLauncherWidgetInstance instance)
        {
            InitializeComponent();
            _instance = instance;
            UpdateStatus();
        }

        private void OnRefreshStatus(object sender, System.Windows.RoutedEventArgs e)
        {
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            string host = _instance != null ? _instance.RouterHost : "127.0.0.1";
            int port = _instance != null ? _instance.RouterPort : 8081;
            bool portInUse = IsPortInUse(host, port);
            StatusText.Text = portInUse ? "Online" : "Offline";
            StatusText.Foreground = portInUse ? System.Windows.Media.Brushes.Lime : System.Windows.Media.Brushes.Red;
        }

        private bool IsPortInUse(string host, int port)
        {
            TcpClient client = new TcpClient();
            try
            {
                IAsyncResult result = client.BeginConnect(host, port, null, null);
                bool connected = result.AsyncWaitHandle.WaitOne(750);
                if (!connected)
                    return false;

                client.EndConnect(result);
                return client.Connected;
            }
            catch
            {
                return false;
            }
            finally
            {
                client.Close();
            }
        }

        private void OnResetDefaults(object sender, System.Windows.RoutedEventArgs e)
        {
            // Reset to default configuration
            if (_instance != null)
            {
                _instance.SaveSettings();
            }
        }
    }
}
