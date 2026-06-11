using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GhostPro
{
    public partial class SnowBackground : UserControl
    {
        private DispatcherTimer _timer;
        private List<Snowflake> _snowflakes = new List<Snowflake>();
        private Random _rnd = new Random();

        public static readonly DependencyProperty SnowColorProperty =
            DependencyProperty.Register("SnowColor", typeof(Color), typeof(SnowBackground),
                new PropertyMetadata(Colors.White));

        public Color SnowColor
        {
            get { return (Color)GetValue(SnowColorProperty); }
            set { SetValue(SnowColorProperty, value); }
        }

        public SnowBackground()
        {
            InitializeComponent();
            this.Loaded += SnowBackground_Loaded;
            this.Unloaded += SnowBackground_Unloaded;
            this.SizeChanged += SnowBackground_SizeChanged;
        }

        private void SnowBackground_Loaded(object sender, RoutedEventArgs e)
        {
            if (_timer == null)
            {
                _timer = new DispatcherTimer();
                _timer.Interval = TimeSpan.FromMilliseconds(30);
                _timer.Tick += Timer_Tick;
                _timer.Start();

                for (int i = 0; i < 60; i++)
                {
                    CreateSnowflake(true);
                }
            }
        }

        private void SnowBackground_Unloaded(object sender, RoutedEventArgs e)
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer = null;
            }
            _snowflakes.Clear();
            ParticleCanvas.Children.Clear();
        }

        private void SnowBackground_SizeChanged(object sender, SizeChangedEventArgs e)
        {
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            double width = this.ActualWidth;
            double height = this.ActualHeight;

            if (width <= 0 || height <= 0) return;

            foreach (var flake in _snowflakes)
            {
                flake.Y += flake.Speed;
                flake.X += Math.Sin(flake.Angle) * flake.Sway;
                flake.Angle += flake.SwaySpeed;

                if (flake.Y > height)
                {
                    flake.Y = -10;
                    flake.X = _rnd.NextDouble() * width;
                }

                if (flake.X > width + 10) flake.X = -10;
                else if (flake.X < -10) flake.X = width + 10;

                Canvas.SetLeft(flake.Element, flake.X);
                Canvas.SetTop(flake.Element, flake.Y);
            }
        }

        private void CreateSnowflake(bool randomY = false)
        {
            double size = _rnd.NextDouble() * 3.0 + 1.0;
            Color baseColor = SnowColor;
            byte r, g, b;

            if (_rnd.NextDouble() > 0.85)
            {
                r = 14; g = 165; b = 233;            }
            else
            {
                r = baseColor.R; g = baseColor.G; b = baseColor.B;
            }

            var ellipse = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(Color.FromArgb((byte)_rnd.Next(60, 200), r, g, b)),
                IsHitTestVisible = false
            };

            var flake = new Snowflake
            {
                Element = ellipse,
                X = 0,
                Y = 0,
                Speed = _rnd.NextDouble() * 1.5 + 0.3,
                Sway = _rnd.NextDouble() * 1.2 + 0.2,
                SwaySpeed = _rnd.NextDouble() * 0.04 + 0.01,
                Angle = _rnd.NextDouble() * Math.PI * 2
            };

            this.Dispatcher.InvokeAsync(() =>
            {
                if (this.ActualWidth > 0)
                {
                    flake.X = _rnd.NextDouble() * this.ActualWidth;
                    flake.Y = randomY ? _rnd.NextDouble() * this.ActualHeight : -10;
                }
            }, DispatcherPriority.Background);

            _snowflakes.Add(flake);
            ParticleCanvas.Children.Add(ellipse);
        }

        public void RefreshColors()
        {
            _snowflakes.Clear();
            ParticleCanvas.Children.Clear();
            for (int i = 0; i < 60; i++)
            {
                CreateSnowflake(true);
            }
        }
    }

    class Snowflake
    {
        public UIElement Element { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Speed { get; set; }
        public double Sway { get; set; }
        public double SwaySpeed { get; set; }
        public double Angle { get; set; }
    }
}
