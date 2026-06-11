using GhostPro;
using SmartCalculator;
using System;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace GhostPro
{
    public partial class Calc_S8 : Window
    {

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        private const int GWL_STYLE = -16;
        private const long WS_BORDER = 0x00800000L;
        private const long WS_CAPTION = 0x00C00000L;
        private const long WS_THICKFRAME = 0x00040000L;

        private static readonly IntPtr HWND_TOP = new IntPtr(0);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        private const uint SWP_FRAMECHANGED = 0x0020;
        private const uint SWP_SHOWWINDOW = 0x0040;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int HOTKEY_ID_1 = 9001;
        private const int HOTKEY_ID_2 = 9002;
        private const int HOTKEY_ID_3 = 9003;
        private const int HOTKEY_ID_4 = 9004;
        private const int HOTKEY_ID_F9 = 9005;

        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_NONE = 0x0000;
        private const uint VK_D1 = 0x31;
        private const uint VK_D2 = 0x32;
        private const uint VK_D3 = 0x33;
        private const uint VK_D4 = 0x34;
        private const uint VK_F9 = 0x78;
        private const uint VK_S = 0x53;
        private const int WM_HOTKEY = 0x0312;

        private IntPtr _windowHandle;
        private HwndSource _source;

        private bool _isFakeFullscreen = false;
        private IntPtr _gameHWnd = IntPtr.Zero;
        private int _originalStyle;
        private RECT _originalRect;

        private readonly Mem m = new Mem();
        private readonly BackgroundWorker BGW = new BackgroundWorker();
        private bool Aberto = false;

        private readonly string[] _clubNames = {
            "1W", "2W", "3W", "2I", "3I", "4I", "5I", "6I", "7I", "8I", "9I", "PW", "SW"
        };
        private readonly string[] _shotNames = { "DUNK", "TOMAHAWK", "SPIKE", "COBRA" };
        private readonly string[] _psNames = { "NO_POWER_SHOT", "ONE_POWER_SHOT", "TWO_POWER_SHOT", "ITEM_15_POWER_SHOT" };

        private double tee1Mem, tee2Mem, tee3Mem;
        private double pin1Mem, pin2Mem, pin3Mem;
        private double eixoxMem, eixoyMem;
        private double cosBolaMem, senoBolaMem;
        private double spinMem, curvaMem;
        private double gridPersonagemMem;
        private string ventoMem;
        private int terrenoMem, driverMem, psAutoMem;
        private int clubMemIndex;

        private float windSinMem, windCosMem;
        private float camSinMem, camCosMem;

        private string _lastCalcOutput = "0% 0y 0pb";
        private string _lastShotInfo = "";

        public Calc_S8()
        {
            InitializeComponent();

            resultadoTEXT.Text = "Calculadora Pronta.";

            BGW.DoWork += BGW_DoWork;
            BGW.RunWorkerCompleted += BGW_RunWorkerCompleted;
            BGW.WorkerReportsProgress = true;
            BGW.WorkerSupportsCancellation = true;
        }

        private const bool INVERT_Y = false;
        private const bool INVERT_ROTATION = true;
        private const double UI_OFFSET_DEG = 90.0;

        private static double ToUiAngle(double angleDeg, double uiOffsetDeg, bool invertRotation)
        {
            var a = Normalize360(angleDeg + uiOffsetDeg);
            if (invertRotation) a = Normalize360(360.0 - a);
            return a;
        }

        private static double Normalize360(double deg)
        {
            deg %= 360.0;
            if (deg < 0) deg += 360.0;
            return deg;
        }

        private static double AngleDegFromSinCos(double sin, double cos, bool invertY)
        {
            if (invertY) sin = -sin;
            return Normalize360(Math.Atan2(sin, cos) * (180.0 / Math.PI));
        }

        private static double AimRelativeToWind(double windDirDeg, double aimDirDeg)
        {
            return Normalize360(windDirDeg - aimDirDeg);
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            BGW.RunWorkerAsync();

            try
            {
                if (App.Overlay == null)
                {
                    App.Overlay = new OverlayWindow();
                    App.Overlay.Show();
                }
            }
            catch { }

            try
            {
                _windowHandle = new WindowInteropHelper(this).Handle;
                _source = HwndSource.FromHwnd(_windowHandle);
                _source.AddHook(HwndHook);

                bool c1 = RegisterHotKey(_windowHandle, HOTKEY_ID_1, MOD_CONTROL, VK_D1);
                bool c2 = RegisterHotKey(_windowHandle, HOTKEY_ID_2, MOD_CONTROL, VK_D2);
                bool c3 = RegisterHotKey(_windowHandle, HOTKEY_ID_3, MOD_CONTROL, VK_D3);
                bool c4 = RegisterHotKey(_windowHandle, HOTKEY_ID_4, MOD_CONTROL, VK_D4);
                bool cF9 = RegisterHotKey(_windowHandle, HOTKEY_ID_F9, MOD_NONE, VK_F9);

                if (!c1 || !c2 || !c3 || !c4 || !cF9)
                {
                    resultadoTEXT.Text = "Falha ao registrar\num ou mais Hotkeys";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Falha ao registrar hotkey: " + ex.Message);
            }
            ResetShotButtons();

            btnShotType_Click(btnDunk, null);
            ClubAutocb_Click(null, null);
            PsAutocb_Click(null, null);

            ApplySettings();
            AppSettings.SettingsChanged += ApplySettings;
        }

        private void btnSettings_Click(object sender, RoutedEventArgs e)
        {
            var sw = new SettingsWindow();
            sw.Owner = this;
            sw.ShowDialog();
        }

        private void ApplySettings()
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.Invoke(ApplySettings); return; }
            try
            {
                var s = AppSettings.Current;
                var bgColor = (Color)ColorConverter.ConvertFromString(s.BackgroundColor);
                var snowColor = (Color)ColorConverter.ConvertFromString(s.SnowColor);

                MainBorder.Background = new SolidColorBrush(bgColor);
                SnowBg.SnowColor = snowColor;
                SnowBg.RefreshColors();
                this.Opacity = s.WindowOpacity;

                if (App.ViewWindow != null)
                {
                    App.ViewWindow.ApplySettings();
                }

                if (App.Overlay != null)
                {
                    App.Overlay.ApplySettings();
                }
            }
            catch { }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            try
            {
                if (App.Overlay != null)
                {
                    App.Overlay.Close();
                    App.Overlay = null;
                }
            }
            catch { }

            if (_isFakeFullscreen)
            {
                ToggleFakeFullscreen();
            }

            if (_source != null)
            {
                _source.RemoveHook(HwndHook);
                UnregisterHotKey(_windowHandle, HOTKEY_ID_1);
                UnregisterHotKey(_windowHandle, HOTKEY_ID_2);
                UnregisterHotKey(_windowHandle, HOTKEY_ID_3);
                UnregisterHotKey(_windowHandle, HOTKEY_ID_4);
                UnregisterHotKey(_windowHandle, HOTKEY_ID_F9);
            }
            base.OnClosing(e);
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY)
            {
                switch (wParam.ToInt32())
                {
                    case HOTKEY_ID_1:
                        HotkeyCalcular_Click("DUNK");
                        handled = true;
                        break;

                    case HOTKEY_ID_2:
                        HotkeyCalcular_Click("TOMAHAWK");
                        handled = true;
                        break;

                    case HOTKEY_ID_3:
                        HotkeyCalcular_Click("SPIKE");
                        handled = true;
                        break;

                    case HOTKEY_ID_4:
                        HotkeyCalcular_Click("COBRA");
                        handled = true;
                        break;

                    case HOTKEY_ID_F9:
                        ToggleFakeFullscreen();
                        handled = true;
                        break;
                }
            }
            return IntPtr.Zero;
        }

        private void ToggleFakeFullscreen()
        {
            _gameHWnd = FindWindow("Pangya", null);
            if (_gameHWnd == IntPtr.Zero)
            {
                resultadoTEXT.Text = "Erro: Jogo (Pangya)\nnão encontrado.";
                return;
            }

            if (!_isFakeFullscreen)
            {

                _originalStyle = GetWindowLong(_gameHWnd, GWL_STYLE);
                GetWindowRect(_gameHWnd, out _originalRect);

                int newStyle = (int)(_originalStyle & ~WS_CAPTION & ~WS_THICKFRAME & ~WS_BORDER);
                SetWindowLong(_gameHWnd, GWL_STYLE, newStyle);

                int screenWidth = (int)SystemParameters.PrimaryScreenWidth;
                int screenHeight = (int)SystemParameters.PrimaryScreenHeight;
                SetWindowPos(_gameHWnd, HWND_TOP, 0, 0, screenWidth, screenHeight, SWP_FRAMECHANGED | SWP_SHOWWINDOW);

                _isFakeFullscreen = true;
            }
            else
            {

                SetWindowLong(_gameHWnd, GWL_STYLE, _originalStyle);

                int width = _originalRect.Right - _originalRect.Left;
                int height = _originalRect.Bottom - _originalRect.Top;
                SetWindowPos(_gameHWnd, HWND_NOTOPMOST, _originalRect.Left, _originalRect.Top, width, height, SWP_FRAMECHANGED | SWP_SHOWWINDOW);

                _isFakeFullscreen = false;
            }
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void Grid_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void BGW_DoWork(object sender, DoWorkEventArgs e)
        {
            if (m.TheProcess == null || m.TheProcess.HasExited)
            {
                Aberto = m.OpenProcess("ProjectG");
                if (!Aberto)
                {
                    Thread.Sleep(1000);                    return;
                }
            }
            else
            {
                Aberto = true;
            }

            Thread.Sleep(20);            BGW.ReportProgress(0);
        }

        private void BGW_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            BGW.RunWorkerAsync();

            if (Aberto)
            {
                Memorias();
                if (tee1Mem != 0 && tee3Mem != 0 && pin1Mem != 0 && pin3Mem != 0)
                {
                    AtualizarValores();
                }
                else
                {
                    ResetarValoresUI();
                }
            }
            else
            {
                ResetarValoresUI();
                resultadoTEXT.Foreground = Brushes.Red;
                resultadoTEXT.Text = "Esperando Jogo...";
            }
        }

        private int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private static readonly Regex _onlyFloat = new Regex(@"^[0-9]*(?:\.[0-9]*)?$");

        private void OnlyFloat(object sender, TextCompositionEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox == null) return;

            string currentText = textBox.Text;
            string newText = e.Text;

            if (newText == ",")
            {
                if (currentText.Contains("."))
                {
                    e.Handled = true;
                    return;
                }

                int caret = textBox.CaretIndex;
                textBox.Text = currentText.Insert(caret, ".");
                textBox.CaretIndex = caret + 1;
                e.Handled = true;
                return;
            }

            string futureText = currentText.Insert(textBox.CaretIndex, newText);

            e.Handled = !_onlyFloat.IsMatch(futureText);
        }

        private double ParseDouble(object content)
        {
            var s = Convert.ToString(content);
            if (string.IsNullOrWhiteSpace(s)) return 0.0;
            s = s.Replace(",", ".");
            var cleaned = "";
            foreach (var ch in s)
                if (char.IsDigit(ch) || ch == '.' || ch == '-') cleaned += ch;
            return double.TryParse(cleaned, System.Globalization.NumberStyles.Float,
                                         System.Globalization.CultureInfo.InvariantCulture, out var v)
                                         ? v : 0.0;
        }

        private int ParseInt(string s) => int.TryParse(s, out var v) ? v : 0;

        private void btnSync_Click(object sender, RoutedEventArgs e)
        {
            double dist = Distancia(pin1Mem, tee1Mem, pin3Mem, tee3Mem);
            double alt = Altura(tee2Mem, pin2Mem);
            double slope = quebraBola(senoBolaMem, cosBolaMem, eixoxMem, eixoyMem);
            int terreno = Terreno(terrenoMem);
            string ventoForca = ventoMem;

            double windDir = AngleDegFromSinCos(windSinMem, windCosMem, false);
            double aimDir = AngleDegFromSinCos(camSinMem, camCosMem, false);
            double anguloFinal = Normalize360(windDir - aimDir);

            tbDist.Text = Format(dist);
            tbHeight.Text = Format(alt);
            tbWind.Text = ventoForca;
            tbAng.Text = Format(Math.Round(anguloFinal, 2));
            tbSlope.Text = Format(slope);
            tbGround.Text = terreno.ToString();
            tbSpin.Text = Format(Math.Round(spinMem, 2));
            tbCurve.Text = Format(Math.Round(curvaMem, 2));

            if (clubMemIndex >= 0 && clubMemIndex < cbClub.Items.Count)
            {
                cbClub.SelectedIndex = clubMemIndex;
            }
        }

        private void btnCalcular_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int pwr = ParseInt(tbPower.Text);
                int ring = ParseInt(tbRingPower.Text);
                int card = ParseInt(tbCardPower.Text);
                int mascot = ParseInt(tbMascotPower.Text);
                int cardPs = ParseInt(tbCardPsPower.Text);

                string clubName = GetStringFromComboBox(cbClub, _clubNames, "1W");
                string shotName = GetStringFromComboBox(cbShot, _shotNames, "DUNK");
                string psName = GetStringFromComboBox(cbPowerShot, _psNames, "NO_POWER_SHOT");

                double distance = ParseDouble(tbDist.Text);
                double height = ParseDouble(tbHeight.Text);
                double wind = ParseDouble(tbWind.Text);
                double degree = ParseDouble(tbAng.Text);
                double ground = ParseDouble(tbGround.Text);
                double spin = ParseDouble(tbSpin.Text);
                double curva = ParseDouble(tbCurve.Text);
                double slopeBreak = ParseDouble(tbSlope.Text);

                var result = CalculateWithSmartCalc(
                    pwr, ring, card, mascot, cardPs,
                    cbClub.SelectedIndex, cbShot.SelectedIndex, cbPowerShot.SelectedIndex,
                    distance, height, wind, degree, ground, spin, curva, slopeBreak);

                if (result.Found)
                {
                    double caliperExato = result.PowerYards;
                    string calLabel = GetNearestCaliperLabel(result.PowerPercent, caliperExato, out bool badRounding);

                    var normalBrush = new SolidColorBrush(Color.FromRgb(0xAA, 0xAA, 0xAA));

                    resultadoTEXT.Inlines.Clear();

                    string prefix = string.Format(
                        "{0:F1}% {1:F1}y {2:F2}pb ",
                        result.PowerPercent,
                        result.PowerYards,
                        result.DesvioPbReal
                    );

                    resultadoTEXT.Inlines.Add(new Run(prefix)
                    {
                        Foreground = normalBrush
                    });

                    resultadoTEXT.Inlines.Add(new Run($"S4:{calLabel}")
                    {
                        Foreground = badRounding ? Brushes.Red : normalBrush
                    });

                    string output = prefix + $"S4:{calLabel}";
                    _lastCalcOutput = output;

                    shotInfoTEXT.Foreground = new SolidColorBrush(Color.FromRgb(0x87, 0xCE, 0xFA));
                    shotInfoTEXT.Text = $"{shotName} {clubName} {psName}";
                    _lastShotInfo = $"{clubName} {shotName} {psName}";
                }
                else
                {
                    resultadoTEXT.Inlines.Clear();
                    resultadoTEXT.Text = "Falha: Não foi possível calcular.";
                    shotInfoTEXT.Text = "-";
                }
            }
            catch (Exception ex)
            {
                resultadoTEXT.Inlines.Clear();
                resultadoTEXT.Text = $"Erro: {ex.Message}";
            }
        }

        private void HotkeyCalcular_Click(string shotName)
        {
            if (App.ViewWindow == null)
            {
                resultadoTEXT.Inlines.Clear();
                resultadoTEXT.Text = "Erro: Viewer não encontrado.";
                shotInfoTEXT.Text = "-";
                return;
            }

            int shotIndex = Array.IndexOf(_shotNames, shotName);
            if (shotIndex < 0) shotIndex = 0;
            if (shotIndex < cbShot.Items.Count)
            {
                cbShot.SelectedIndex = shotIndex;
            }

            ResetShotButtons();
            switch (shotName)
            {
                case "DUNK": SetButtonVisual(btnDunk, new SolidColorBrush(Color.FromRgb(14, 165, 233)), Brushes.White); break;
                case "TOMAHAWK": SetButtonVisual(btnTomahawk, new SolidColorBrush(Color.FromRgb(14, 165, 233)), Brushes.White); break;
                case "SPIKE": SetButtonVisual(btnSpike, new SolidColorBrush(Color.FromRgb(14, 165, 233)), Brushes.White); break;
                case "COBRA": SetButtonVisual(btnCobra, new SolidColorBrush(Color.FromRgb(14, 165, 233)), Brushes.White); break;
            }

            double dist = Distancia(pin1Mem, tee1Mem, pin3Mem, tee3Mem);
            double alt = Altura(tee2Mem, pin2Mem);
            double slope = quebraBola(senoBolaMem, cosBolaMem, eixoxMem, eixoyMem);
            int terreno = Terreno(terrenoMem);
            string ventoForca = ventoMem;

            double windDir = AngleDegFromSinCos(windSinMem, windCosMem, false);
            double aimDir = AngleDegFromSinCos(camSinMem, camCosMem, false);
            double anguloFinal = Normalize360(windDir - aimDir);

            tbDist.Text = Format(dist);
            tbHeight.Text = Format(alt);
            tbWind.Text = ventoForca;
            tbAng.Text = Format(Math.Round(anguloFinal, 2));
            tbSlope.Text = Format(slope);
            tbGround.Text = terreno.ToString();
            tbSpin.Text = Format(Math.Round(spinMem, 2));
            tbCurve.Text = Format(Math.Round(curvaMem, 2));

            if (clubMemIndex >= 0 && clubMemIndex < cbClub.Items.Count)
            {
                cbClub.SelectedIndex = clubMemIndex;
            }

            try
            {
                int pwr = ParseInt(tbPower.Text);
                int ring = ParseInt(tbRingPower.Text);
                int card = ParseInt(tbCardPower.Text);
                int mascot = ParseInt(tbMascotPower.Text);
                int cardPs = ParseInt(tbCardPsPower.Text);

                string clubName = GetStringFromComboBox(cbClub, _clubNames, "1W");
                string psName = GetStringFromComboBox(cbPowerShot, _psNames, "NO_POWER_SHOT");

                double distance = ParseDouble(tbDist.Text);
                double height = ParseDouble(tbHeight.Text);
                double wind = ParseDouble(tbWind.Text);
                double degree = ParseDouble(tbAng.Text);
                double ground = ParseDouble(tbGround.Text);
                double spin = ParseDouble(tbSpin.Text);
                double curva = ParseDouble(tbCurve.Text);
                double slopeBreak = ParseDouble(tbSlope.Text);

                var result = CalculateWithSmartCalc(
                    pwr, ring, card, mascot, cardPs,
                    cbClub.SelectedIndex, shotIndex, cbPowerShot.SelectedIndex,
                    distance, height, wind, degree, ground, spin, curva, slopeBreak);

                if (result.Found)
                {
                    double caliperExato = result.PowerYards;
                    string calLabel = GetNearestCaliperLabel(result.PowerPercent, caliperExato, out bool badRounding);

                    var normalBrush = new SolidColorBrush(Color.FromRgb(0xAA, 0xAA, 0xAA));

                    resultadoTEXT.Inlines.Clear();

                    string prefix = string.Format(
                        "{0:F1}% {1:F1}y {2:F2}pb ",
                        result.PowerPercent,
                        result.PowerYards,
                        result.DesvioPbReal
                    );

                    resultadoTEXT.Inlines.Add(new Run(prefix)
                    {
                        Foreground = normalBrush
                    });

                    resultadoTEXT.Inlines.Add(new Run($"S4:{calLabel}")
                    {
                        Foreground = badRounding ? Brushes.Red : normalBrush
                    });

                    string output = prefix + $"S4:{calLabel}";
                    _lastCalcOutput = output;

                    shotInfoTEXT.Foreground = new SolidColorBrush(Color.FromRgb(0x87, 0xCE, 0xFA));
                    shotInfoTEXT.Text = $"{shotName} {clubName} {psName}";
                    _lastShotInfo = $"{clubName} {shotName} {psName}";
                }
                else
                {
                    resultadoTEXT.Inlines.Clear();
                    resultadoTEXT.Text = "Falha: Não foi possível calcular.";
                    shotInfoTEXT.Text = "-";
                }
            }
            catch (Exception ex)
            {
                resultadoTEXT.Inlines.Clear();
                resultadoTEXT.Text = $"Erro: {ex.Message}";
            }
        }

        private class SmartCalcResult
        {
            public bool Found { get; set; }
            public double PowerPercent { get; set; }
            public double PowerYards { get; set; }
            public double DesvioPbReal { get; set; }
        }

        private SmartCalcResult CalculateWithSmartCalc(
            int pwr, int ring, int card, int mascot, int cardPs,
            int clubIndex, int shotIndex, int psIndex,
            double distance, double height, double wind, double degree,
            double ground, double spin, double curva, double slopeBreak)
        {
            var result = new SmartCalcResult { Found = false };

            ClubInfo clubInfo = ClubData.Clubs[clubIndex];
            ShotType shot = (ShotType)shotIndex;
            int powerShot = psIndex;

            if (ground == 0.0) ground = 100.0;

            var powerPlayer = new PowerPlayer
            {
                Pwr = pwr,
                Options = new PowerOptions
                {
                    Auxpart = ring,
                    Mascot = mascot,
                    Card = card,
                    PsAuxpart = 0,
                    PsMascot = 0,
                    PsCard = cardPs
                }
            };

            object slope = Calculator.ParseSlopeBreak(slopeBreak.ToString(CultureInfo.InvariantCulture));

            var found = Calculator.FindPower(powerPlayer, clubInfo, shot, powerShot,
                distance, height, wind, degree, ground, spin, curva, slope);

            var f = new System.Collections.Generic.List<FindPowerResult> { found };
            int indexF = 0;

            if (found.Power != -1)
            {
                do
                {
                    indexF++;
                    var prev = f[indexF - 1];

                    f.Add(Calculator.FindPower(powerPlayer, clubInfo, shot, powerShot,
                        distance, height, wind, degree, ground, spin, curva, slope,
                        Math.Atan2(prev.Desvio * 1.5, distance),
                        prev.Power));

                } while (f[indexF].Power != -1 && f[indexF - 1].Power != -1 &&
                         Math.Abs(f[indexF - 1].Desvio - f[indexF].Desvio) >= 0.05);
            }

            if (f[indexF].Power != -1)
            {
                var final = f[indexF];
                double desvioByDeg = Calculator.DesvioByDegree(final.Desvio, distance);
                double pbReal = final.Desvio / Calculator.YARDS_TO_PB * -1;

                result.Found = true;
                result.PowerPercent = final.Power * 100.0;
                result.PowerYards = final.PowerRange * final.Power;
                result.DesvioPbReal = desvioByDeg / Calculator.YARDS_TO_PB;
            }

            return result;
        }

        private string FormatPsName(string psName)
        {
            return psName.Replace("NO_POWER_SHOT", "No Power")
                         .Replace("No Power Shot", "No Power")
                         .Replace("ONE_POWER_SHOT", "1 Power")
                         .Replace("1 Power Shot", "1 Power")
                         .Replace("TWO_POWER_SHOT", "2 Power")
                         .Replace("2 Power Shot", "2 Power")
                         .Replace("ITEM_15_POWER_SHOT", "15y Power")
                         .Replace("15y Power Shot", "15y Power");
        }

        private string FormatShotName(string shotName)
        {
            if (string.IsNullOrEmpty(shotName)) return "";
            if (shotName.Length == 1) return shotName.ToUpper();
            return char.ToUpper(shotName[0]) + shotName.Substring(1).ToLower();
        }

        private void btnShotType_Click(object sender, RoutedEventArgs e)
        {
            Button clicado = sender as Button;
            if (clicado == null) return;

            string shotType = clicado.Tag.ToString();

            ResetShotButtons();
            clicado.Background = new SolidColorBrush(Color.FromRgb(0, 122, 204));
            clicado.Foreground = Brushes.White;

            foreach (ComboBoxItem item in cbShot.Items)
            {
                if (item.Content.ToString() == shotType)
                {
                    cbShot.SelectedItem = item;
                    break;
                }
            }
        }

        private void ResetShotButtons()
        {
            SolidColorBrush corFundo = new SolidColorBrush(Color.FromRgb(30, 41, 59));
            SolidColorBrush corTexto = new SolidColorBrush(Color.FromRgb(148, 163, 184));

            SetButtonVisual(btnDunk, corFundo, corTexto);
            SetButtonVisual(btnTomahawk, corFundo, corTexto);
            SetButtonVisual(btnSpike, corFundo, corTexto);
            SetButtonVisual(btnCobra, corFundo, corTexto);
        }

        private void SetButtonVisual(Button b, Brush bg, Brush fg)
        {
            if (b != null)
            {
                b.Background = bg;
                b.Foreground = fg;
            }
        }

        private string GetStringFromComboBox(ComboBox cb, string[] mappingArray, string defaultValue)
        {
            try
            {
                int index = cb.SelectedIndex;
                if (index >= 0 && index < mappingArray.Length) { return mappingArray[index]; }
                if (!string.IsNullOrEmpty(cb.Text)) { return cb.Text; }
            }
            catch { }
            return defaultValue;
        }

        private void AtualizarValores()
        {

            if (ClubAutocb.IsChecked == true)
            {
                if (driverMem >= 0 && driverMem < cbClub.Items.Count)
                {
                    if (cbClub.SelectedIndex != driverMem)
                    {
                        cbClub.SelectedIndex = driverMem;
                    }
                }
            }

            if (PsAutocb.IsChecked == true)
            {
                int novoIndex = psAutoMem;
                if (novoIndex < 0) novoIndex = 0;
                if (novoIndex >= cbPowerShot.Items.Count) novoIndex = cbPowerShot.Items.Count - 1;

                if (cbPowerShot.SelectedIndex != novoIndex)
                {
                    cbPowerShot.SelectedIndex = novoIndex;
                }
            }

            if (App.ViewWindow == null) return;

            double windDir = AngleDegFromSinCos(windSinMem, windCosMem, false);
            double aimDir = AngleDegFromSinCos(camSinMem, camCosMem, false);
            double anguloFinal = Normalize360(windDir - aimDir);

            App.ViewWindow.distanciaTEXT.Text = Format(Distancia(pin1Mem, tee1Mem, pin3Mem, tee3Mem));
            App.ViewWindow.alturaTEXT.Text = Format(Altura(tee2Mem, pin2Mem));
            App.ViewWindow.ventoTEXT.Text = ventoMem;

            App.ViewWindow.anguloTEXT.Text = Format(Math.Round(anguloFinal, 2));

            App.ViewWindow.quebraTEXT.Text = Format(quebraBola(senoBolaMem, cosBolaMem, eixoxMem, eixoyMem));
            App.ViewWindow.terrenoTEXT.Text = $"{Terreno(terrenoMem)}";
            App.ViewWindow.spinTEXT.Text = $"{Format(Math.Round(spinMem, 2))}";
            App.ViewWindow.curvaTEXT.Text = $"{Format(Math.Round(curvaMem, 2))}";

            App.ViewWindow.angleTEXT.Text = Format(Math.Round(anguloFinal, 2));

            double pb = pbTirado(pin1Mem, tee1Mem, pin3Mem, tee3Mem);
            App.ViewWindow.pbTEXT.Text = Format(pb);
            App.ViewWindow.pbTEXT.Foreground = pb > 0 ? Brushes.Green : Brushes.Red;

            if (App.Overlay != null)
            {
                App.Overlay.UpdateOverlay(pb, _lastCalcOutput, _lastShotInfo);
            }
        }

        private void ResetarValoresUI()
        {
            if (App.ViewWindow != null)
            {
                App.ViewWindow.distanciaTEXT.Text = "0";
                App.ViewWindow.alturaTEXT.Text = "0";
                App.ViewWindow.ventoTEXT.Text = "0";
                App.ViewWindow.anguloTEXT.Text = "0";
                App.ViewWindow.quebraTEXT.Text = "0";
                App.ViewWindow.terrenoTEXT.Text = "0";
                App.ViewWindow.spinTEXT.Text = "0";
                App.ViewWindow.curvaTEXT.Text = "0";
                App.ViewWindow.pbTEXT.Text = "0";
                App.ViewWindow.angleTEXT.Text = "0";
                App.ViewWindow.angleTEXT.Foreground = Brushes.Gold;
                App.ViewWindow.pbTEXT.Foreground = Brushes.White;
            }

            resultadoTEXT.Text = "0% 0y 0pb";
        }

        private uint ReadUInt(IntPtr addr)
        {
            try
            {
                byte[] b = m.ReadBytes(addr, 4);
                if (b == null || b.Length < 4) return 0;
                return BitConverter.ToUInt32(b, 0);
            }
            catch { return 0; }
        }

        private int ReadInt(IntPtr addr)
        {
            try
            {
                byte[] b = m.ReadBytes(addr, 4);
                if (b == null || b.Length < 4) return 0;
                return BitConverter.ToInt32(b, 0);
            }
            catch { return 0; }
        }

        private float ReadFloat(IntPtr addr)
        {
            try
            {
                byte[] b = m.ReadBytes(addr, 4);
                if (b == null || b.Length < 4) return 0f;
                return BitConverter.ToSingle(b, 0);
            }
            catch { return 0f; }
        }

        private float DecryptFloat(uint val1, uint val2)
        {
            uint xor = val1 ^ val2;
            uint inverted = ~xor;
            return BitConverter.ToSingle(BitConverter.GetBytes(inverted), 0);
        }

        private IntPtr GetModuleAddress(int offset)
        {
            return IntPtr.Add(m.MainModuleBase, offset);
        }

        private int GetMapEntry()
        {
            IntPtr constAddr = GetModuleAddress(0xA73E60);
            int addr = ReadInt(constAddr);
            if (addr <= 0) return 0;

            int[] offsets = { 0x34, 0x30, 0x10, 0x2C, 0x18 };
            foreach (var offset in offsets)
            {
                addr = ReadInt(new IntPtr(addr + offset));
                if (addr <= 0) return 0;
            }
            return addr;
        }

        private int FindMap(string name)
        {
            int mapEntry = GetMapEntry();
            if (mapEntry <= 0) return 0;

            int allocedElement = 0;
            int safety = 0;
            while (mapEntry != 0 && allocedElement == 0 && safety < 200)
            {
                safety++;
                int strPtr = ReadInt(new IntPtr(mapEntry + 4));
                if (strPtr <= 0) break;

                byte[] nameBytes = m.ReadBytes(new IntPtr(strPtr), 16);
                if (nameBytes == null) break;

                string n = System.Text.Encoding.UTF8.GetString(nameBytes).Split('\0')[0];
                if (n != null && n.StartsWith(name))
                {
                    allocedElement = ReadInt(new IntPtr(mapEntry));
                }
                else
                {
                    mapEntry = ReadInt(new IntPtr(mapEntry + 0x14));
                }
            }
            return allocedElement;
        }

        private void Memorias()
        {
            try
            {
                IntPtr teeAddr = GetModuleAddress(0xA47EFC);
                tee1Mem = ReadFloat(teeAddr);
                tee2Mem = ReadFloat(IntPtr.Add(teeAddr, 4));
                tee3Mem = ReadFloat(IntPtr.Add(teeAddr, 8));

                IntPtr pinAddr = GetModuleAddress(0xAFD154);
                pin1Mem = ReadFloat(pinAddr);
                pin2Mem = ReadFloat(IntPtr.Add(pinAddr, 4));
                pin3Mem = ReadFloat(IntPtr.Add(pinAddr, 8));

                IntPtr miraAddr = GetModuleAddress(0xB024A0);
                camCosMem = ReadFloat(miraAddr);
                camSinMem = ReadFloat(IntPtr.Add(miraAddr, 8));

                senoBolaMem = camSinMem;
                cosBolaMem = camCosMem;

                int screenMap = FindMap("Screen");
                if (screenMap != 0)
                {
                    int screenBase = ReadInt(new IntPtr(screenMap));                    if (screenBase != 0)
                    {
                        int screenThis = ReadInt(new IntPtr(screenBase + 0x21C));                        if (screenThis != 0)
                        {
                            eixoxMem = ReadFloat(new IntPtr(screenThis + 0x1C));
                            eixoyMem = ReadFloat(new IntPtr(screenThis + 0x24));
                            terrenoMem = ReadInt(new IntPtr(screenThis + 0xAC));
                        }
                    }
                }

                int gridMap = FindMap("Grid");
                if (gridMap != 0)
                {
                    int gridThis = ReadInt(new IntPtr(gridMap));
                    if (gridThis != 0)
                    {
                        gridPersonagemMem = ReadFloat(new IntPtr(gridThis + 0x6944));
                    }
                }

                int spinMap = FindMap("Spin");
                if (spinMap != 0)
                {
                    int spinThis = ReadInt(new IntPtr(spinMap));
                    if (spinThis != 0)
                    {
                        curvaMem = ReadFloat(new IntPtr(spinThis + 0x18));
                        spinMem = ReadFloat(new IntPtr(spinThis + 0x1C));
                    }
                }

                IntPtr windBase = GetModuleAddress(0xA79064);
                uint first_ptr = ReadUInt(windBase);
                if (first_ptr != 0)
                {
                    first_ptr = ReadUInt(new IntPtr((int)first_ptr));
                    if (first_ptr != 0)
                    {
                        first_ptr = ReadUInt(new IntPtr((int)first_ptr));
                        uint index_1 = ReadUInt(IntPtr.Add(windBase, 0x0C));
                        uint index_2 = ReadUInt(IntPtr.Add(windBase, 0x10));
                        uint index = index_1 + index_2 - 1;

                        uint bracket = ReadUInt(new IntPtr((int)first_ptr));
                        if (bracket == 0) goto windEnd;

                        uint max_element = ReadUInt(new IntPtr((int)(bracket + 8)));
                        if (max_element == 0) goto windEnd;
                        if (index >= max_element) index -= max_element;

                        uint table_ptr = ReadUInt(new IntPtr((int)(bracket + 4)));
                        if (table_ptr != 0)
                        {
                            uint st = ReadUInt(new IntPtr((int)(table_ptr + (index * 4))));
                            if (st != 0)
                            {
                                uint addr = ReadUInt(new IntPtr((int)st)) ^ ReadUInt(new IntPtr((int)(st + 8)));
                                addr = ~addr & 0xFFFFFFFF;

                                byte[] checkByte = m.ReadBytes(new IntPtr((int)(addr + 0x170)), 1);
                                uint table_wind_value_ptr = (checkByte != null && checkByte[0] == 0) ? addr + 0xD8 : addr + 0x114;

                                if (table_wind_value_ptr != 0)
                                {
                                    uint s1_1 = ReadUInt(new IntPtr((int)table_wind_value_ptr));
                                    uint s1_2 = ReadUInt(new IntPtr((int)(table_wind_value_ptr + 8)));
                                    float v1 = DecryptFloat(s1_1, s1_2);

                                    uint s2_1 = ReadUInt(new IntPtr((int)(table_wind_value_ptr + 0x10)));
                                    uint s2_2 = ReadUInt(new IntPtr((int)(table_wind_value_ptr + 0x18)));
                                    float v2 = DecryptFloat(s2_1, s2_2);

                                    uint s3_1 = ReadUInt(new IntPtr((int)(table_wind_value_ptr + 0x20)));
                                    uint s3_2 = ReadUInt(new IntPtr((int)(table_wind_value_ptr + 0x28)));
                                    float v3 = DecryptFloat(s3_1, s3_2);

                                    double windSpeed = Math.Round(Math.Sqrt((v1 * v1) + (v2 * v2) + (v3 * v3)), 1);
                                    ventoMem = windSpeed.ToString("0.0", CultureInfo.InvariantCulture) + "";

                                    windSinMem = -v1;
                                    windCosMem = v3;
                                }
                            }
                        }
                    }
                }
                windEnd:;

                try
                {
                    IntPtr windStrBase = GetModuleAddress(0xB006E8);
                    uint wp = ReadUInt(windStrBase);
                    if (wp != 0)
                    {
                        wp = ReadUInt(new IntPtr((int)(wp + 8)));
                        if (wp != 0)
                        {
                            wp = ReadUInt(new IntPtr((int)(wp + 0x10)));
                            if (wp != 0)
                            {
                                wp = ReadUInt(new IntPtr((int)(wp + 0x30)));
                                if (wp != 0)
                                {
                                    wp = ReadUInt(new IntPtr((int)wp));
                                    if (wp != 0)
                                    {
                                        wp = ReadUInt(new IntPtr((int)(wp + 0x220)));
                                        if (wp != 0)
                                        {
                                            wp = ReadUInt(new IntPtr((int)(wp + 0x28)));
                                            if (wp != 0)
                                            {
                                                byte[] windStrBytes = m.ReadBytes(new IntPtr((int)wp), 1);
                                                if (windStrBytes != null && windStrBytes.Length >= 1)
                                                {
                                                    string windStr = System.Text.Encoding.UTF8.GetString(windStrBytes).TrimEnd('\0');
                                                    if (!string.IsNullOrEmpty(windStr))
                                                    {
                                                        ventoMem = windStr;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                catch { }

                IntPtr clubAddr = GetModuleAddress(0xA78FE0);
                int tempDriver = ReadInt(clubAddr);
                driverMem = tempDriver & 0xFF;
                IntPtr psBase = GetModuleAddress(0xA78FE4);
                byte[] encBytes = m.ReadBytes(IntPtr.Add(psBase, 4), 1);
                byte[] seedBytes = m.ReadBytes(IntPtr.Add(psBase, 8), 1);
                if (encBytes != null && encBytes.Length >= 1 && seedBytes != null && seedBytes.Length >= 1)
                {
                    byte encrypted = encBytes[0];
                    byte seed = seedBytes[0];
                    byte al = (byte)(psBase.ToInt32() & 0xFF);
                    byte decrypted = (byte)(~(encrypted ^ al) & 0xFF);
                    psAutoMem = decrypted ^ seed;                }

            }
            catch (Exception)
            {
            }
        }

        #region Caliper S4
        private const int CALIPER_STEPS = 360;

        private static int RoundExcel(double value)
        {
            return (int)Math.Round(value, 0, MidpointRounding.AwayFromZero);
        }

        private static int ClampInt(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        private static string GetNearestCaliperLabel(double percentEx, double caliperExato, out bool badRounding)
        {
            badRounding = false;

            if (percentEx <= 0.0 || caliperExato == 0.0)
                return "0";

            double p = percentEx / 100.0;
            int i = ClampInt(RoundExcel(p * CALIPER_STEPS), 0, CALIPER_STEPS);

            double pTabela = (double)i / CALIPER_STEPS;
            if (pTabela <= 0.0) return "0";

            int forceFinal = RoundExcel(caliperExato / pTabela);

            int v = RoundExcel(forceFinal * pTabela);

            double finalCalValue = forceFinal * pTabela;            double diff = Math.Abs(caliperExato - v);
            if (diff > 0.1)
            {
                badRounding = true;
            }

            int vPrev = (i > 0) ? RoundExcel(forceFinal * ((double)(i - 1) / CALIPER_STEPS)) : int.MinValue;
            int vNext = (i < CALIPER_STEPS) ? RoundExcel(forceFinal * ((double)(i + 1) / CALIPER_STEPS)) : int.MaxValue;

            if (i < CALIPER_STEPS && v == vNext && v != vPrev) return v + "L";
            if (i > 0 && v == vPrev && v != vNext) return v + "R";
            return v.ToString();
        }
        #endregion

        private double quebraBola(double sinVal, double cosVal, double ballX, double ballZ)
        {
            const double PIXEL_CONST = 1.0 / 0.00875;

            if (sinVal == 0.0 || cosVal == 0.0 || ballX == 0.0 || ballZ == 0.0)
                return 0.0;

            sinVal = Math.Max(-1.0, Math.Min(1.0, sinVal));
            cosVal = Math.Max(-1.0, Math.Min(1.0, cosVal));

            double graus_sin = Math.Round(Math.Asin(sinVal) * (180.0 / Math.PI) * 100.0) / 100.0;
            double graus_cos = Math.Round(Math.Acos(cosVal) * (180.0 / Math.PI) * 100.0) / 100.0;

            if (double.IsNaN(graus_sin) || double.IsInfinity(graus_sin)) graus_sin = 0.0;
            if (double.IsNaN(graus_cos) || double.IsInfinity(graus_cos)) graus_cos = 0.0;

            double mira = (graus_sin < 0.0) ? 180.0 - (graus_cos - 180.0) : graus_cos;

            double mira_radiano = -mira * Math.PI / 180.0;
            double c = Math.Cos(mira_radiano);
            double s_neg = -Math.Sin(mira_radiano);

            double result = ((ballX * c) + (ballZ * s_neg)) * -1.0 * PIXEL_CONST;

            if (result == -0.0) result = 0.0;
            return Math.Round(result, 2);
        }

        double pbTirado(double x1, double x2, double z1, double z2)
        {
            double anguloCamera, distanciaRaiz, rad2, rad, pb2;
            anguloCamera = Math.Atan2(x2 - x1, z2 - z1);
            distanciaRaiz = Math.Sqrt(Math.Pow(x2 - x1, 2) + Math.Pow(z2 - z1, 2));
            rad2 = gridPersonagemMem;
            rad = Math.Abs(rad2) % 6.28318530717659;
            rad *= rad2 <= 0 ? -1 : 1;
            pb2 = ((distanciaRaiz * 0.3125) * Math.Tan(rad + anguloCamera)) / (1.5 * 0.2167) * -1;

            return Math.Round(pb2, 2);
        }

        private double Distancia(double x1, double x2, double y1, double y2)
        {
            return Math.Round(Math.Sqrt(Math.Pow(x2 - x1, 2) + Math.Pow(y2 - y1, 2)) * 0.312495, 2);
        }

        private double Altura(double x1, double x2)
        {
            return Math.Round((x2 - x1 + 0.14) * (0.312495 * 0.914), 1);
        }

        private int Terreno(int x)
        {
            if (x < 0) return 100;
            int pct = 100 - x;
            if (pct < 0) pct = 0;
            return pct;
        }

        private static string Format(double valor)
        {
            return valor.ToString(CultureInfo.InvariantCulture);
        }

        private void BtnMinus_Click(object sender, RoutedEventArgs e)
        {
            ModifyValue(sender, -1);
        }

        private void BtnPlus_Click(object sender, RoutedEventArgs e)
        {
            ModifyValue(sender, 1);
        }

        private void ModifyValue(object sender, double amount)
        {
            try
            {
                Button btn = sender as Button;
                if (btn == null || btn.Tag == null) return;

                string targetName = btn.Tag.ToString();
                TextBox txtBox = this.FindName(targetName) as TextBox;

                if (txtBox != null)
                {
                    if (txtBox.IsEnabled == false) return;

                    double val = ParseDouble(txtBox.Text);
                    val += amount;
                    txtBox.Text = val.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
            }
            catch { }
        }

        private void TogglePower_MouseDown(object sender, MouseButtonEventArgs e)
        {
            ToggleSection(AreaPower, ArrowPower);
        }

        private void ToggleSetup_MouseDown(object sender, MouseButtonEventArgs e)
        {
            ToggleSection(AreaSetup, ArrowSetup);
        }

        private void ToggleConditions_MouseDown(object sender, MouseButtonEventArgs e)
        {
            ToggleSection(AreaConditions, ArrowConditions);
        }

        private void ToggleSection(UIElement area, TextBlock arrow)
        {
            if (area.Visibility == Visibility.Visible)
            {
                area.Visibility = Visibility.Collapsed;
                arrow.Text = "▶ ";
            }
            else
            {
                area.Visibility = Visibility.Visible;
                arrow.Text = "▼ ";
            }
        }

        #region Autos
        private void ClubAutocb_Click(object sender, RoutedEventArgs e)
        {
            bool permitirManual = ClubAutocb.IsChecked == false;
            cbClub.IsEnabled = permitirManual;
        }

        private void PsAutocb_Click(object sender, RoutedEventArgs e)
        {
            bool permitirManual = PsAutocb.IsChecked == false;
            cbPowerShot.IsEnabled = permitirManual;
        }

        #endregion
    }
}
