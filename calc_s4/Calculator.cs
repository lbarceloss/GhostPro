using System;

namespace SmartCalculator
{
    public class FindPowerResult
    {
        public double Power { get; set; } = -1;
        public double Desvio { get; set; } = 0.0;
        public double PowerRange { get; set; } = 0.0;
        public SmartData SmartData { get; set; }
    }

    public class SmartData
    {
        public double Desvio { get; set; }
        public double Altura { get; set; }
        public Club Club { get; set; }
        public ShotOptions Options { get; set; }
    }

    public static class Calculator
    {
        public const double DESVIO_SCALE_PANGYA_TO_YARD = 0.3125 / 1.5;
        public const double SLOPE_BREAK_TO_CURVE_SLOPE = 0.00875;
        private const double _00D083A0 = 0.02;
        public const double YARDS_TO_PB = 0.2167;
        public const double YARDS_TO_PBA = 0.8668;
        public const double YARDS_TO_PBA_PLUS = 1.032;

        public static FindPowerResult FindPower(
            PowerPlayer powerPlayer,
            ClubInfo clubInfo,
            ShotType shot,
            int powerShot,
            double distancia,
            double altura,
            double vento,
            double angulo,
            double terreno,
            double spin,
            double curva,
            object slope,
            double? mira = null,
            double? percent = null)
        {
            double alturaColision = altura * 1.094 * 3.2;
            double distanciaScale = distancia * 3.2;

            var vball = new Ball();
            var vclub = new Club();

            vclub.Init(clubInfo);

            vclub.TypeDist = Club.CalculeTypeDistance(distancia);

            double slopeMiraRad = 0.0;

            if (slope is Vector3D slopeVec)
            {
                slopeMiraRad = slopeVec.Y;
                vball.Slope = slopeVec.Clone();
                vball.Slope.Y = 1.0;
            }
            else if (slope is double slopeNum)
            {
                vball.Slope = new Vector3D(slopeNum * SLOPE_BREAK_TO_CURVE_SLOPE * -1, 1.0, 0.0);
            }

            const double margin = 0.05;
            const int limitChecking = 1500;
            int count = 0;
            bool isFind = false;

            var found = new FindPowerResult();

            double minError = 100000.0;
            double bestShotPercent = 0.0;

            var wind = new Wind { WindSpeed = vento, Degree = angulo };

            var options = new ShotOptions
            {
                Distance = distancia,
                PercentShot = percent ?? 1.0,
                Ground = terreno,
                MiraRad = mira ?? 0.0,
                SlopeMiraRad = slopeMiraRad,
                Spin = spin / 30.0,
                Curva = curva / 30.0,
                Position = new Vector3D(0.0, 0.0, 0.0),
                Shot = shot,
                Ps = powerShot,
                Power = powerPlayer
            };

            double powerRange = vclub.GetRange(options.Power.Options, options.Power.Pwr, options.Ps);

            var qt = new QuadTree();

            double ret = 0;
            int lado = 0;
            double feed = 0.00006;

            do
            {
                if (options.PercentShot > 1.3)
                    options.PercentShot = 1.3;
                else if (options.PercentShot < 0.0)
                    options.PercentShot = 0.1;

                qt.InitShot(vball, vclub, wind, options);

                ret = FindAlturaColision(qt, vball, alturaColision, distanciaScale, margin);

                if (Math.Abs(ret) < minError)
                {
                    minError = Math.Abs(ret);
                    bestShotPercent = options.PercentShot;
                }

                if (ret == 0)
                    isFind = true;
                else
                {
                    if (options.PercentShot == 1.3 && ret > 0) break;
                    if (options.PercentShot == 0.1 && ret < 0) break;

                    if (lado == 0)
                        lado = (ret < 0 ? -1 : 1);
                    else if ((ret < 0 && lado == 1) || (ret > 0 && lado == -1))
                        feed *= 0.5;

                    options.PercentShot += ret * feed;
                }

            } while (!isFind && (count++) < limitChecking);

            if (!isFind && bestShotPercent > 0)
            {
                options.PercentShot = bestShotPercent;
                qt.InitShot(vball, vclub, wind, options);
                FindAlturaColision(qt, vball, alturaColision, distanciaScale, margin);
                isFind = true;
            }

            if (isFind)
            {
                found.Power = options.PercentShot;
                found.Desvio = (vball.Position.X + (options.Position.X + (Math.Tan(options.MiraRad) * distanciaScale))) * DESVIO_SCALE_PANGYA_TO_YARD;
                found.PowerRange = powerRange;
                found.SmartData = new SmartData
                {
                    Desvio = found.Desvio,
                    Altura = alturaColision,
                    Club = vclub,
                    Options = options
                };
            }

            return found;
        }

        private static double FindAlturaColision(QuadTree qt, Ball vball, double alturaColision, double distanciaScale, double margin)
        {
            int count = 0;
            var copyBall = new Ball();

            do
            {
                copyBall.Copy(vball);
                qt.BallProcess(_00D083A0);
            } while ((vball.Position.Y > alturaColision || vball.NumMaxHeight == -1) && (count++) < 3000);

            double lastStep = Math.Abs((alturaColision - copyBall.Position.Y) / (vball.Position.Y - copyBall.Position.Y));

            vball.Copy(copyBall);
            qt.BallProcess(_00D083A0, _00D083A0 * lastStep);

            if (Math.Abs(distanciaScale - vball.Position.Z) <= margin)
                return 0;

            return distanciaScale - vball.Position.Z;
        }

        public static double DesvioByDegree(double yards, double distance)
        {
            return Math.Sin(Math.Atan2(yards * -1.5, distance)) * distance / 1.5;
        }

        public static double Fix(double value)
        {
            if (value < 0)
                value = Math.Ceiling(value);
            else
                value = Math.Floor(value);
            return value;
        }

        public static double GetSlopeByResolution(double resWidth, double resHeight, bool autoFit)
        {
            if (resHeight < 480)
                return 1.0;

            double value = resHeight / 480.0;

            if (!autoFit)
                value = Fix(value);

            if (value == 0)
                value = 1.0;

            return value;
        }

        public static double GetResolutionPBLimit(double resWidth, double resHeight)
        {
            double value = ((480.0 / resHeight * 0.006) * (resWidth / 2.0)) / YARDS_TO_PB;

            if (value <= 0)
                value = 1.0;

            return value;
        }

        public static string SmartDesvio(SmartData smartData, double maxPBInput, double resWidth, double resHeight)
        {
            double MAX_PB = maxPBInput;

            if (MAX_PB <= 0)
                MAX_PB = Math.Floor(GetResolutionPBLimit(resWidth, resHeight) * 10) / 10.0;

            double yards = DesvioByDegree(smartData.Desvio, smartData.Options.Distance);
            double pbSample = yards / YARDS_TO_PB;

            if (Math.Abs(pbSample) <= MAX_PB)
                return $"{pbSample:F2}pb";

            pbSample = yards / YARDS_TO_PBA;

            if (Math.Abs(pbSample) <= MAX_PB)
                return $"{pbSample:F2}pba";

            pbSample = yards / YARDS_TO_PBA_PLUS;

            if (Math.Abs(pbSample) <= MAX_PB)
                return $"{pbSample:F2}pba+";

            double powerRange = 230;
            var tempClub = new Club();

            for (int i = 12; i >= 0; --i)
            {
                tempClub.Init(ClubData.Clubs[i]);

                powerRange = tempClub.GetRange(smartData.Options.Power.Options, smartData.Options.Power.Pwr, smartData.Options.Ps);

                pbSample = (yards / YARDS_TO_PB) / ((powerRange * 3.2 * 1.4 - smartData.Altura) * 0.0625);

                if (Math.Abs(pbSample) <= MAX_PB)
                    return $"{pbSample:F2}pba{powerRange}";
            }

            return $"{pbSample:F2}pba{powerRange}";
        }

        public static double CalcMycella(double shotDegree, double alignDegree, double slopeBreak, double resWidth, double resHeight, bool autoFit)
        {
            double slopeReal = Math.Abs(Math.Cos(Math.Abs(Math.PI / 180.0 * (shotDegree - alignDegree)))) * slopeBreak;
            double slopeByRes = GetSlopeByResolution(resWidth, resHeight, autoFit);
            return slopeReal / slopeByRes;
        }

        public static object ParseSlopeBreak(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return 0.0;

            if (double.TryParse(value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double num))
                return num;

            string[] split = value.Split(',');
            if (split.Length == 3 &&
                double.TryParse(split[0].Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double s0) &&
                double.TryParse(split[1].Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double s1) &&
                double.TryParse(split[2].Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double s2))
            {
                return new Vector3D(s0 * SLOPE_BREAK_TO_CURVE_SLOPE, s1 * Math.PI / 180.0, s2 * SLOPE_BREAK_TO_CURVE_SLOPE);
            }

            return 0.0;
        }
    }
}
