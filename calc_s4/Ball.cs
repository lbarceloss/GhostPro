namespace SmartCalculator
{
    public class Ball
    {
        public Vector3D Position { get; set; } = new Vector3D(0.0, 0.0, 0.0);
        public Vector3D Slope { get; set; } = new Vector3D(0.0, 1.0, 0.0);

        public int StateProcess { get; set; } = 0;

        public double MaxHeight { get; set; } = 0.0;
        public int NumMaxHeight { get; set; } = -1;

        public int Count { get; set; } = 0;

        public Vector3D Velocity { get; set; } = new Vector3D(0.0, 0.0, 0.0);

        public double Ball28 { get; set; } = 0.0;
        public double Ball2C { get; set; } = 0.0;
        public double Ball30 { get; set; } = 0.0;

        public double Curva { get; set; } = 0.0;
        public double Spin { get; set; } = 0.0;

        public double RotationCurve { get; set; } = 0.0;
        public double RotationSpin { get; set; } = 0.0;

        public int Ball44 { get; set; } = 0;
        public int Ball48 { get; set; } = 0;
        public int Ball70 { get; set; } = -1;
        public int Ball90 { get; set; } = 0;

        public int BallBC { get; set; } = 0;

        public double Mass { get; set; } = 0.045926999;
        public double Diametro { get; set; } = 0.14698039;

        public double Ball3C { get; set; } = 0.0;
        public double Ball40 { get; set; } = 0.0;
        public double Ball_C4 { get; set; } = 0.0;
        public double Ball_C8 { get; set; } = 0.0;

        public double MaxAltura { get; set; } = 0.0;

        public void Copy(Ball other)
        {
            Position = other.Position.Clone();
            Slope = other.Slope.Clone();
            Velocity = other.Velocity.Clone();
            StateProcess = other.StateProcess;
            MaxHeight = other.MaxHeight;
            Spin = other.Spin;
            Curva = other.Curva;
            Count = other.Count;
            NumMaxHeight = other.NumMaxHeight;
            Ball28 = other.Ball28;
            Ball2C = other.Ball2C;
            Ball30 = other.Ball30;
            Ball3C = other.Ball3C;
            Ball40 = other.Ball40;
            Ball44 = other.Ball44;
            Ball48 = other.Ball48;
            Ball70 = other.Ball70;
            Ball90 = other.Ball90;
            BallBC = other.BallBC;
            Ball_C4 = other.Ball_C4;
            Ball_C8 = other.Ball_C8;
            RotationCurve = other.RotationCurve;
            RotationSpin = other.RotationSpin;
            MaxAltura = other.MaxAltura;
            Mass = other.Mass;
            Diametro = other.Diametro;
        }
    }
}
