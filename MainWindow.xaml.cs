using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace GhostPro
{
    public partial class MainWindow : Window
    {
        private DispatcherTimer _statusTimer;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _statusTimer = new DispatcherTimer();
            _statusTimer.Interval = TimeSpan.FromSeconds(2);
            _statusTimer.Tick += StatusTimer_Tick;
            _statusTimer.Start();
            StatusTimer_Tick(null, null);
            Log("System initialized. Waiting for user command...", Brushes.Gray);
        }

        private void Log(string message, Brush color)
        {
            Dispatcher.Invoke(() =>
            {
                string time = DateTime.Now.ToString("HH:mm:ss");

                txtConsole.Inlines.Add(new System.Windows.Documents.LineBreak());

                System.Windows.Documents.Run runTime = new System.Windows.Documents.Run($"[{time}] ");
                runTime.Foreground = Brushes.Gray;

                System.Windows.Documents.Run runMsg = new System.Windows.Documents.Run(message);
                runMsg.Foreground = color;

                txtConsole.Inlines.Add(runTime);
                txtConsole.Inlines.Add(runMsg);

                ConsoleScroll.ScrollToBottom();
            });
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) { if (e.ButtonState == MouseButtonState.Pressed) this.DragMove(); }
        private void CloseButton_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();
        private void MinimizeButton_Click(object sender, RoutedEventArgs e) => this.WindowState = WindowState.Minimized;

        private void SiteLink_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
        {
            try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); }
            catch { }
            e.Handled = true;
        }

        private void Tab_Click(object sender, MouseButtonEventArgs e)
        {
            TextBlock clickedTab = sender as TextBlock;
            if (clickedTab == null) return;

            TabInfo.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
            TabChangelog.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
            clickedTab.Foreground = Brushes.White;

            if (clickedTab == TabInfo)
            {
                GridInfo.Visibility = Visibility.Visible;
                GridChangelog.Visibility = Visibility.Collapsed;
            }
            else
            {
                GridInfo.Visibility = Visibility.Collapsed;
                GridChangelog.Visibility = Visibility.Visible;
            }
        }

        private void StatusTimer_Tick(object sender, EventArgs e)
        {
            int pid = GetGamePID();
            if (pid > 0)
            {
                lblStatus.Text = "Game Found (Ready)";
                lblStatus.Foreground = Brushes.LimeGreen;
            }
            else
            {
                lblStatus.Text = "Waiting for ProjectG.exe...";
                lblStatus.Foreground = Brushes.Yellow;
            }
        }

        private int GetGamePID()
        {
            var processes = Process.GetProcessesByName("ProjectG");
            if (processes.Length > 0) return processes[0].Id;
            return 0;
        }

        private async void BtnInject_Click(object sender, RoutedEventArgs e)
        {
            Log("Starting injection sequence...", Brushes.White);

            int pid = GetGamePID();
            if (pid == 0)
            {
                Log("Error: ProjectG.exe not found! Open the game first.", Brushes.Red);
                return;
            }

            if (treeServers.SelectedItem == null)
            {
                Log("Warning: Select a server from the list.", Brushes.Orange);
                return;
            }

            TreeViewItem selectedItem = (TreeViewItem)treeServers.SelectedItem;

            if (selectedItem.Tag == null)
            {
                Log("Warning: Please select a specific sub-server.", Brushes.Orange);
                return;
            }

            string serverTag = selectedItem.Tag.ToString();
            string serverName = selectedItem.Header.ToString();

            if (serverTag == "LOCKED_NewGen")
            {
                Log("⛔ ACCESS DENIED: Your account plan does not support New Gen.", Brushes.Red);
                Log("Please upgrade your subscription to access this server.", Brushes.Gray);
                return;
            }

            Log($"Target: {serverName} | PID: {pid}", Brushes.Cyan);

            try
            {
                switch (serverTag)
                {
                    case "S8_Reborn":
                    case "S8_Takumi":
                    case "S8_Debug":
                        Log($"Opening Calculator for {serverName}...", Brushes.Yellow);
                        Dispatcher.Invoke(() =>
                        {
                            if (GhostPro.App.ViewWindow == null)
                            {
                                GhostPro.App.ViewWindow = new ViewerWindow();
                                GhostPro.App.ViewWindow.Show();
                            }
                            Calc_S8 calcS8 = new Calc_S8();
                            calcS8.Show();
                        });
                        Log("Calculator Subsystem Linked (Memory Mode).", Brushes.LimeGreen);
                        break;
                    case "S4_Brasil":
                    case "S4_Legends":
                        Log("Opening Calculator for S4...", Brushes.Yellow);
                        Dispatcher.Invoke(() =>
                        {
                            if (GhostPro.App.ViewWindow == null)
                            {
                                GhostPro.App.ViewWindow = new ViewerWindow();
                                GhostPro.App.ViewWindow.Show();
                            }
                            Calc_S4 calcS4 = new Calc_S4();
                            calcS4.Show();
                        });
                        Log("Calculator Loaded.", Brushes.LimeGreen);
                        break;

                    case "NewGen_Main":
                        break;

                    default:
                        Log("Error: Server configuration not found.", Brushes.Red);
                        return;
                }
            }
            catch (Exception ex)
            {
                Log($"Fatal Error: {ex.Message}", Brushes.Red);
            }
        }
    }
}
