using System;

namespace SmartCalculator
{
    public class ShotOptions
    {
        public double Distance { get; set; }
        public double PercentShot { get; set; } = 1.0;
        public double Ground { get; set; } = 100.0;
        public double MiraRad { get; set; } = 0.0;
        public double SlopeMiraRad { get; set; } = 0.0;
        public double Spin { get; set; } = 0.0;
        public double Curva { get; set; } = 0.0;
        public Vector3D Position { get; set; } = new Vector3D(0, 0, 0);
        public ShotType Shot { get; set; } = ShotType.Dunk;
        public int Ps { get; set; } = 0;
        public PowerPlayer Power { get; set; } = new PowerPlayer();
    }

    public class ValuesMatrix
    {
        public double Cos { get; set; }
        public double Rad { get; set; }
        public double Sin { get; set; }
        public double _C { get; set; }
        public double _10 { get; set; }
        public double _14 { get; set; }
        public double NegSin { get; set; }
        public double NegRad { get; set; }
        public double Cos2 { get; set; }
        public double _24 { get; set; }
        public double _28 { get; set; }
        public double _2C { get; set; }
    }

    public class Matrix4
    {
        public Vector3D V1 { get; set; }
        public Vector3D V2 { get; set; }
        public Vector3D V3 { get; set; }
        public Vector3D V4 { get; set; }
    }

    public class QuadTree
    {
        private const double _00D046A8 = -1.0;
        private const double _00D00190 = 0.75;
        private const double _00D083A0 = 0.02;
        private const double _00D66CF8 = 3.0;
        private const double _00D3D028 = 0.00008;
        private const double _00D1A888 = 12.566371;
        private const double _00D3D210 = 25.132742;
        private const double _00CFF040 = 0.1;
        private const double _00D66CA0 = 0.5;
        private const double _00D16928 = 0.002;
        private const double _00D17908 = 0.349065847694874;
        private const double _00D19B98 = 0.0698131695389748;
        private const double _00D16758 = 0.01;

        public static readonly Vector3D _00E42544_vect_slope = new Vector3D(0.0, 0.0, 1.0);

        public double GravityFactor { get; set; } = 1;
        public double Gravity { get; set; } = 34.295295715332;

        private Vector3D _21D8_vect = new Vector3D(0.0, 0.0, 0.0);

        public Ball TheBall { get; set; }
        public Club TheClub { get; set; }
        public Wind TheWind { get; set; }

        private Vector3D ball_position_init = new Vector3D(0.0, 0.0, 0.0);
        private double power_range_shot = 0.0;

        private ShotType shot = ShotType.Dunk;
        private double power_factor_shot = 0.0;
        private double percentShot_sqrt = 0.0;
        private int spike_init = -1;
        private int spike_med = -1;
        private double power_factor = 0.0;
        private int cobra_init = -1;

        public QuadTree()
        {
            TheBall = new Ball();
            TheClub = new Club();
            TheWind = new Wind();
        }

        public double GetGravity()
        {
            return Gravity * GravityFactor;
        }

        public void InitShot(Ball ball, Club club, Wind wind, ShotOptions options)
        {
            TheBall = ball;
            TheClub = club;
            TheWind = wind;

            shot = options.Shot;
            spike_init = -1;
            spike_med = -1;
            cobra_init = -1;

            TheBall.Position = options.Position.Clone();

            ball_position_init = options.Position.Clone();

            TheClub.TypeDist = Club.CalculeTypeDistance(options.Distance);

            TheBall.MaxHeight = TheBall.Position.Y;

            TheBall.Count = 0;
            TheBall.NumMaxHeight = -1;

            double pwr = TheClub.GetPower(options.Power.Options, options.Power.Pwr, options.Ps, options.Spin);

            power_range_shot = TheClub.GetRange(options.Power.Options, options.Power.Pwr, options.Ps);

            power_factor = pwr;

            pwr *= Math.Sqrt(options.PercentShot);

            if (options.Shot == ShotType.Tomahawk || options.Shot == ShotType.Spike)
                pwr *= 1.3;
            else
                pwr *= 1.0;

            pwr *= Math.Sqrt(options.Ground * 0.01);

            power_factor_shot = pwr;
            percentShot_sqrt = Math.Sqrt(options.PercentShot);

            TheBall.Curva = options.Curva;
            TheBall.Spin = options.Spin;

            var value1 = GetValuesDegree(options.MiraRad + (0 - (TheBall.Curva * _00D17908)), 1);
            var value2 = GetValuesDegree(
                (TheClub.TypeDist == TypeDistance.BiggerOrEqual58 ? TheClub.GetDegRad() : TheClub.GetDegRad() + (TheBall.Spin * _00D19B98)),
                0);

            TheBall.Curva -= GetSlope(options.MiraRad - options.SlopeMiraRad, 0.0);

            pwr *= ((Math.Abs(TheBall.Curva) * 0.1) + 1);

            var vectA = new Vector3D(value2.NegSin, value2.NegRad, value2.Cos2);
            vectA.MultiplyScalar(pwr);

            var v1 = new Vector3D(value1.Cos, value1.Rad, value1.Sin);
            var v2 = new Vector3D(value1._C, value1._10, value1._14);
            var v3 = new Vector3D(value1.NegSin, value1.NegRad, value1.Cos2);
            var v4 = new Vector3D(value1._24, value1._28, value1._2C);

            TheBall.Velocity.X = v2.X * vectA.Y + vectA.X * v1.X + v3.X * vectA.Z + v4.X;
            TheBall.Velocity.Y = v1.Y * vectA.X + v2.Y * vectA.Y + v3.Y * vectA.Z + v4.Y;
            TheBall.Velocity.Z = v1.Z * vectA.X + v2.Z * vectA.Y + v3.Z * vectA.Z + v4.Z;

            TheBall.RotationCurve = TheBall.Curva * options.PercentShot;
            TheBall.RotationSpin = TheClub.TypeDist == TypeDistance.BiggerOrEqual58
                ? (TheClub.GetPower2(options.Power.Options, options.Power.Pwr, options.Ps) * options.PercentShot) * options.PercentShot
                : 0.0;

            TheBall.Ball48 = TheBall.Ball44;        }

        public double GetSlope(double mira, double line_ball)
        {
            var ball_slope_cross_const_vect = TheBall.Slope.Clone().Cross(_00E42544_vect_slope.Clone());

            var slope_matrix = new Matrix4
            {
                V1 = ball_slope_cross_const_vect.Clone().Normalize(),
                V2 = TheBall.Slope.Clone(),
                V3 = ball_slope_cross_const_vect.Clone().Cross(TheBall.Slope.Clone()).Normalize(),
                V4 = new Vector3D(0.0, 0.0, 0.0)
            };

            var value1 = GetValuesDegree(mira * -1, 1);
            var value2 = GetValuesDegree(line_ball * -2.0, 1);

            var m1 = ApplyMatrix(ValuesDegreeToMatrix(value2), slope_matrix);
            var m2 = ApplyMatrix(m1, ValuesDegreeToMatrix(value1));

            return m2.V2.X * _00D66CA0;
        }

        private Matrix4 ValuesDegreeToMatrix(ValuesMatrix value)
        {
            return new Matrix4
            {
                V1 = new Vector3D(value.Cos, value.Rad, value.Sin),
                V2 = new Vector3D(value._C, value._10, value._14),
                V3 = new Vector3D(value.NegSin, value.NegRad, value.Cos2),
                V4 = new Vector3D(value._24, value._28, value._2C)
            };
        }

        private Matrix4 ApplyMatrix(Matrix4 m1, Matrix4 m2)
        {
            return new Matrix4
            {
                V1 = new Vector3D(
                    m1.V1.X * m2.V1.X + m1.V1.Y * m2.V2.X + m1.V1.Z * m2.V3.X,
                    m1.V1.X * m2.V1.Y + m1.V1.Y * m2.V2.Y + m1.V1.Z * m2.V3.Y,
                    m1.V1.X * m2.V1.Z + m1.V1.Y * m2.V2.Z + m1.V1.Z * m2.V3.Z
                ),
                V2 = new Vector3D(
                    m1.V2.X * m2.V1.X + m1.V2.Y * m2.V2.X + m1.V2.Z * m2.V3.X,
                    m1.V2.X * m2.V1.Y + m1.V2.Y * m2.V2.Y + m1.V2.Z * m2.V3.Y,
                    m1.V2.X * m2.V1.Z + m1.V2.Y * m2.V2.Z + m1.V2.Z * m2.V3.Z
                ),
                V3 = new Vector3D(
                    m1.V3.X * m2.V1.X + m1.V3.Y * m2.V2.X + m1.V3.Z * m2.V3.X,
                    m1.V3.X * m2.V1.Y + m1.V3.Y * m2.V2.Y + m1.V3.Z * m2.V3.Y,
                    m1.V3.X * m2.V1.Z + m1.V3.Y * m2.V2.Z + m1.V3.Z * m2.V3.Z
                ),
                V4 = new Vector3D(
                    m1.V4.X * m2.V1.X + m1.V4.Y * m2.V2.X + m1.V4.Z * m2.V3.X + m2.V4.X,
                    m1.V4.X * m2.V1.Y + m1.V4.Y * m2.V2.Y + m1.V4.Z * m2.V3.Y + m2.V4.Y,
                    m1.V4.X * m2.V1.Z + m1.V4.Y * m2.V2.Z + m1.V4.Z * m2.V3.Z + m2.V4.Z
                )
            };
        }

        public ValuesMatrix GetValuesDegree(double degree, int option = 0)
        {
            var obj = new ValuesMatrix();

            if (option == 0)
            {
                obj.Cos = 1.0;
                obj.Rad = 0.0;
                obj.Sin = 0.0;
                obj._C = 0.0;
                obj._10 = Math.Cos(degree);
                obj._14 = Math.Sin(degree) * -1;
                obj.NegSin = 0.0;
                obj.NegRad = Math.Sin(degree);
                obj.Cos2 = obj._10;
                obj._24 = 0.0;
                obj._28 = 0.0;
                obj._2C = 0.0;
            }
            else if (option == 1)
            {
                obj.Cos = Math.Cos(degree);
                obj.Rad = 0.0;
                obj.Sin = Math.Sin(degree);
                obj._C = 0.0;
                obj._10 = 1.0;
                obj._14 = 0.0;
                obj.NegSin = obj.Sin * -1;
                obj.NegRad = 0.0;
                obj.Cos2 = obj.Cos;
                obj._24 = 0.0;
                obj._28 = 0.0;
                obj._2C = 0.0;
            }

            return obj;
        }

        public void BallProcess(double steptime, double? final_step = null)
        {
            BounceProcess(steptime, final_step);

            if (shot == ShotType.Cobra && cobra_init < 0)
            {
                if (percentShot_sqrt < Math.Sqrt(0.8))
                    percentShot_sqrt = Math.Sqrt(0.8);

                if (TheBall.Count == 0)
                {
                    TheBall.Velocity.Y = 0.0;
                    TheBall.Velocity.Normalize().MultiplyScalar(power_factor_shot);
                }

                double diff = TheBall.Position.Clone().Sub(ball_position_init).Length();
                double cobra_init_up = ((power_range_shot * percentShot_sqrt) - 100.0) * 3.2;

                if (diff >= cobra_init_up)
                {
                    double power_multiply = 0.0;

                    if (TheClub.Type == ClubType.Wood)
                    {
                        switch ((int)TheClub.PowerBase)
                        {
                            case 230: power_multiply = 74.0; break;
                            case 210: power_multiply = 76.0; break;
                            case 190: power_multiply = 80.0; break;
                        }
                    }

                    cobra_init = TheBall.Count;
                    TheBall.Velocity.Normalize().MultiplyScalar(power_multiply).MultiplyScalar(percentShot_sqrt);
                    TheBall.RotationSpin = 2.5;
                }
            }
            else
            {
                if (spike_init < 0 && cobra_init < 0 && TheClub.TypeDist == TypeDistance.BiggerOrEqual58)
                {
                    TheBall.RotationSpin -= ((_00D66CA0 - (TheBall.Spin * _00CFF040)) * _00D083A0);
                }
                else if ((shot == ShotType.Spike && spike_init >= 0) || (shot == ShotType.Cobra && cobra_init >= 0))
                {
                    TheBall.RotationSpin -= _00D083A0;
                }

                if (shot == ShotType.Spike && TheBall.Count == 0)
                {
                    TheBall.Velocity.Y = 0.0;
                    TheBall.Velocity.Normalize().MultiplyScalar(power_factor_shot);

                    TheBall.Velocity.Normalize().MultiplyScalar(72.5).MultiplyScalar(percentShot_sqrt * 2);
                    TheBall.RotationSpin = 3.1;
                    spike_init = TheBall.Count;
                }

                if (shot == ShotType.Spike && TheBall.NumMaxHeight >= 0 && (TheBall.NumMaxHeight + 0x3C) < TheBall.Count && spike_med < 0)
                {
                    spike_med = TheBall.Count;

                    if (TheClub.Type == ClubType.Wood)
                    {
                        double new_power = 0.0;

                        switch ((int)TheClub.PowerBase)
                        {
                            case 230:
                                new_power = 344.0;
                                if ((power_factor * percentShot_sqrt) < 344.0)
                                    new_power -= (power_factor * percentShot_sqrt);
                                else
                                    new_power = 0.0;
                                new_power = new_power / 112.0 * 21.5;
                                new_power = -8 - new_power;
                                TheBall.Velocity.Y = new_power;
                                break;

                            case 210:
                                new_power = 306.0;
                                if ((power_factor * percentShot_sqrt) < 306.0)
                                    new_power -= (power_factor * percentShot_sqrt);
                                else
                                    new_power = 0.0;
                                new_power = new_power / 105.0 * 20.5;
                                new_power = -10.3 - new_power;
                                TheBall.Velocity.Y = new_power;
                                break;

                            case 190:
                                new_power = 273.0;
                                if ((power_factor * percentShot_sqrt) < 273.0)
                                    new_power -= (power_factor * percentShot_sqrt);
                                else
                                    new_power = 0.0;
                                new_power = new_power / 100.0 * 20.2;
                                new_power = -10.8 - new_power;
                                TheBall.Velocity.Y = new_power;
                                break;
                        }
                    }

                    TheBall.Velocity.MultiplyScalar(percentShot_sqrt * 7);
                    TheBall.RotationSpin = TheBall.Spin;
                }
            }

            if (TheBall.Velocity.Y < 0 && TheBall.NumMaxHeight < 0)
            {
                TheBall.MaxAltura = TheBall.Position.Y;
                TheBall.NumMaxHeight = TheBall.Count;
            }

            TheBall.Count++;
        }

        public void BounceProcess(double steptime, double? final_step = null)
        {
            if (shot == ShotType.Spike && TheBall.NumMaxHeight >= 0 && (TheBall.NumMaxHeight + 0x3C) > TheBall.Count)
                return;

            var accellVect = ApplyForce();
            var otherVect = accellVect.Clone();

            otherVect.DivideScalar(TheBall.Mass).MultiplyScalar(steptime);
            TheBall.Velocity.Add(otherVect);

            if (TheBall.NumMaxHeight == -1)
            {
                var tmpVect = _21D8_vect.Clone().DivideScalar(TheBall.Mass).MultiplyScalar(steptime);
                TheBall.Velocity.Add(tmpVect);
            }

            TheBall.Ball2C += (TheBall.RotationCurve * _00D1A888 * steptime);
            TheBall.Ball30 += (TheBall.RotationSpin * _00D3D210 * steptime);

            TheBall.Position.Add(TheBall.Velocity.Clone().MultiplyScalar(final_step ?? steptime));
        }

        public Vector3D ApplyForce()
        {
            var retVect = new Vector3D(0.0, 0.0, 0.0);

            if (TheBall.RotationCurve != 0)
            {
                var vectorb = new Vector3D(TheBall.Velocity.Z * _00D046A8, 0, TheBall.Velocity.X);
                vectorb.Normalize();

                if (cobra_init < 0 || spike_init < 0)
                    vectorb.MultiplyScalar(_00D00190 * TheBall.RotationCurve * TheClub.RotationCurve);

                retVect.Add(vectorb);
            }

            if (shot == ShotType.Spike && spike_init < 0)
                return new Vector3D(0.0, 0.0, 0.0);
            else if (shot == ShotType.Cobra && cobra_init < 0)
                return retVect;

            var windVect = TheWind.GetWind();
            windVect.MultiplyScalar(shot == ShotType.Spike ? _00D16758 : _00D083A0);
            retVect.Add(windVect);

            retVect.Y = retVect.Y - (GetGravity() * TheBall.Mass);

            if (TheBall.RotationSpin != 0)
                retVect.Y = retVect.Y + (TheClub.RotationSpin * _00D66CF8 * TheBall.RotationSpin);

            var velVect = TheBall.Velocity.Clone();
            velVect.MultiplyScalar(velVect.Length() * _00D3D028);
            retVect.Sub(velVect);

            return retVect;
        }
    }
}
