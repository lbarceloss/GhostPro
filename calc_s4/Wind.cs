using System;

namespace SmartCalculator
{
    public class Wind
    {
        public double WindSpeed { get; set; } = 0;
        public double Degree { get; set; } = 0;

        public Vector3D GetWind()
        {
            return new Vector3D(
                WindSpeed * Math.Sin(Degree * Math.PI / 180.0) * -1.0,
                0,
                WindSpeed * Math.Cos(Degree * Math.PI / 180.0)
            );
        }
    }
}
