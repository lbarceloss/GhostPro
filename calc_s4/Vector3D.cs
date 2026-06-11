using System;

namespace SmartCalculator
{
    public class Vector3D
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }

        public Vector3D(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public Vector3D Normalize()
        {
            return DivideScalar(Length());
        }

        public Vector3D MultiplyScalar(double value)
        {
            X *= value;
            Y *= value;
            Z *= value;
            return this;
        }

        public Vector3D Add(Vector3D v)
        {
            X += v.X;
            Y += v.Y;
            Z += v.Z;
            return this;
        }

        public Vector3D Add3D(double x, double y, double z)
        {
            X += x;
            Y += y;
            Z += z;
            return this;
        }

        public Vector3D Sub(Vector3D v)
        {
            X -= v.X;
            Y -= v.Y;
            Z -= v.Z;
            return this;
        }

        public Vector3D Sub3D(double x, double y, double z)
        {
            X -= x;
            Y -= y;
            Z -= z;
            return this;
        }

        public Vector3D DivideScalar(double value)
        {
            if (value != 0)
            {
                double scalar = 1.0 / value;
                X *= scalar;
                Y *= scalar;
                Z *= scalar;
            }
            else
            {
                X = 0.0;
                Y = 0.0;
                Z = 0.0;
            }
            return this;
        }

        public Vector3D Cross(Vector3D v)
        {
            double x = X, y = Y, z = Z;
            X = y * v.Z - z * v.Y;
            Y = z * v.X - x * v.Z;
            Z = x * v.Y - y * v.X;
            return this;
        }

        public double Length()
        {
            return Math.Sqrt(X * X + Y * Y + Z * Z);
        }

        public Vector3D Clone()
        {
            return new Vector3D(X, Y, Z);
        }
    }
}
