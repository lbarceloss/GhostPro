using System;

namespace SmartCalculator
{
    public enum ClubType
    {
        Wood = 0,
        Iron = 1,
        PW = 2,
        PT = 3
    }

    public enum TypeDistance
    {
        Less10 = 0,
        Less15 = 1,
        Less28 = 2,
        Less58 = 3,
        BiggerOrEqual58 = 4
    }

    public enum PowerShotFactory
    {
        NoPowerShot = 0,
        OnePowerShot = 1,
        TwoPowerShot = 2,
        Item15PowerShot = 3
    }

    public enum ShotType
    {
        Dunk = 0,
        Tomahawk = 1,
        Spike = 2,
        Cobra = 3
    }

    public class PowerOptions
    {
        public double Auxpart { get; set; }
        public double Mascot { get; set; }
        public double Card { get; set; }
        public double PsAuxpart { get; set; }
        public double PsMascot { get; set; }
        public double PsCard { get; set; }

        public double Total(int option)
        {
            double pwr = Auxpart + Mascot + Card;
            if (option == 1 || option == 2 || option == 3)
                pwr += PsAuxpart + PsMascot + PsCard;
            return pwr;
        }
    }

    public class PowerPlayer
    {
        public double Pwr { get; set; }
        public PowerOptions Options { get; set; } = new PowerOptions();
    }

    public class ClubInfo
    {
        public ClubType Type { get; set; }
        public double RotationSpin { get; set; }
        public double RotationCurve { get; set; }
        public double PowerFactor { get; set; }
        public double Degree { get; set; }
        public double PowerBase { get; set; }

        public ClubInfo(ClubType type, double rotationSpin, double rotationCurve, double powerFactor, double degree, double powerBase)
        {
            Type = type;
            RotationSpin = rotationSpin;
            RotationCurve = rotationCurve;
            PowerFactor = powerFactor;
            Degree = degree;
            PowerBase = powerBase;
        }

        public ClubInfo Clone()
        {
            return new ClubInfo(Type, RotationSpin, RotationCurve, PowerFactor, Degree, PowerBase);
        }
    }

    public class Club
    {
        public ClubType Type { get; set; } = ClubType.Wood;
        public TypeDistance TypeDist { get; set; } = TypeDistance.BiggerOrEqual58;
        public double RotationSpin { get; set; } = 0.55;
        public double RotationCurve { get; set; } = 1.61;
        public double PowerFactor { get; set; } = 236;
        public double Degree { get; set; } = 10;
        public double PowerBase { get; set; } = 230;

        private const double _00D17908 = 0.349065847694874;
        private const double _00D19B98 = 0.0698131695389748;

        public void Init(ClubInfo info)
        {
            Type = info.Type;
            RotationSpin = info.RotationSpin;
            RotationCurve = info.RotationCurve;
            PowerFactor = info.PowerFactor;
            Degree = info.Degree;
            PowerBase = info.PowerBase;
        }

        public double GetDegRad()
        {
            return Degree * Math.PI / 180.0;
        }

        public double GetPower(PowerOptions extraPower, double pwrSlot, int ps, double spin)
        {
            double pwrjard = 0.0;

            switch (Type)
            {
                case ClubType.Wood:
                    pwrjard = extraPower.Total(ps) + GetPowerShotFactory(ps) + ((pwrSlot - 15) * 2);
                    pwrjard *= 1.5;
                    pwrjard /= PowerBase;
                    pwrjard += 1;
                    pwrjard *= PowerFactor;
                    break;

                case ClubType.Iron:
                    pwrjard = ((GetPowerShotFactory(ps) / PowerBase + 1.0) * PowerFactor) + (extraPower.Total(ps) * PowerFactor * 1.3) / PowerBase;
                    break;

                case ClubType.PW:
                    double degRad = GetDegRad();
                    double getPowerByDegree(double degree, double sp)
                    {
                        return 0.5 + ((0.5 * (degree + (sp * _00D19B98))) / (56.0 / 180.0 * Math.PI));
                    }

                    switch (TypeDist)
                    {
                        case TypeDistance.Less10:
                        case TypeDistance.Less15:
                        case TypeDistance.Less28:
                            pwrjard = (getPowerByDegree(degRad, spin) * (52.0 + (ps != 0 ? 28.0 : 0))) + (extraPower.Total(ps) * PowerFactor) / PowerBase;
                            break;
                        case TypeDistance.Less58:
                            pwrjard = (getPowerByDegree(degRad, spin) * (80.0 + (ps != 0 ? 18.0 : 0))) + (extraPower.Total(ps) * PowerFactor) / PowerBase;
                            break;
                        case TypeDistance.BiggerOrEqual58:
                            pwrjard = ((GetPowerShotFactory(ps) / PowerBase + 1.0) * PowerFactor) + (extraPower.Total(ps) * PowerFactor) / PowerBase;
                            break;
                    }
                    break;

                case ClubType.PT:
                    pwrjard = PowerFactor;
                    break;
            }

            return pwrjard;
        }

        public double GetPower2(PowerOptions extraPower, double pwrSlot, int ps)
        {
            double pwrjard = (extraPower.Auxpart + extraPower.Mascot + extraPower.Card) / 2.0 + (pwrSlot - 15);
            if (ps != 0)
                pwrjard += (extraPower.PsCard / 2.0);
            pwrjard /= 170.0;
            return pwrjard + 1.5;
        }

        public double GetRange(PowerOptions extraPower, double pwrSlot, int ps)
        {
            double pwr_range = PowerBase + extraPower.Total(ps) + GetPowerShotFactory(ps);

            if (Type == ClubType.Wood)
                pwr_range += ((pwrSlot - 15) * 2);

            if (Type == ClubType.PW)
            {
                switch (TypeDist)
                {
                    case TypeDistance.Less10:
                    case TypeDistance.Less15:
                    case TypeDistance.Less28:
                        pwr_range = 30.0 + (ps != 0 ? 30.0 : 0.0) + extraPower.Total(ps);
                        break;
                    case TypeDistance.Less58:
                        pwr_range = 60.0 + (ps != 0 ? 20.0 : 0.0) + extraPower.Total(ps);
                        break;
                    case TypeDistance.BiggerOrEqual58:
                        pwr_range = PowerBase + extraPower.Total(ps) + GetPowerShotFactory(ps);
                        break;
                }
            }

            return pwr_range;
        }

        public static double GetPowerShotFactory(int ps)
        {
            switch ((PowerShotFactory)ps)
            {
                case PowerShotFactory.OnePowerShot: return 10.0;
                case PowerShotFactory.TwoPowerShot: return 20.0;
                case PowerShotFactory.Item15PowerShot: return 15.0;
                default: return 0.0;
            }
        }

        public static TypeDistance CalculeTypeDistance(double distance)
        {
            if (distance >= 58.0) return TypeDistance.BiggerOrEqual58;
            else if (distance < 10.0) return TypeDistance.Less10;
            else if (distance < 15.0) return TypeDistance.Less15;
            else if (distance < 28.0) return TypeDistance.Less28;
            else return TypeDistance.Less58;
        }
    }

    public static class ClubData
    {
        public static readonly ClubInfo[] Clubs = new ClubInfo[]
        {
            new ClubInfo(ClubType.Wood, 0.55, 1.61, 236.0, 10.0, 230.0),            new ClubInfo(ClubType.Wood, 0.50, 1.41, 204.0, 13.0, 210.0),            new ClubInfo(ClubType.Wood, 0.45, 1.26, 176.0, 16.0, 190.0),            new ClubInfo(ClubType.Iron, 0.45, 1.07, 161.0, 20.0, 180.0),            new ClubInfo(ClubType.Iron, 0.45, 0.95, 149.0, 24.0, 170.0),            new ClubInfo(ClubType.Iron, 0.45, 0.83, 139.0, 28.0, 160.0),            new ClubInfo(ClubType.Iron, 0.45, 0.73, 131.0, 32.0, 150.0),            new ClubInfo(ClubType.Iron, 0.41, 0.67, 124.0, 36.0, 140.0),            new ClubInfo(ClubType.Iron, 0.36, 0.61, 118.0, 40.0, 130.0),            new ClubInfo(ClubType.Iron, 0.30, 0.57, 114.0, 44.0, 120.0),            new ClubInfo(ClubType.Iron, 0.25, 0.53, 110.0, 48.0, 110.0),            new ClubInfo(ClubType.PW,   0.18, 0.49, 107.0, 52.0, 100.0),            new ClubInfo(ClubType.PW,   0.17, 0.42,  93.0, 56.0,  80.0),        };

        public static readonly string[] ClubNames = new string[]
        {
            "1W", "2W", "3W", "2I", "3I", "4I", "5I", "6I", "7I", "8I", "9I", "PW", "SW"
        };
    }
}
