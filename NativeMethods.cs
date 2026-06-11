using System;
using System.Runtime.InteropServices;

public static class NativeMethods
{
    private const string DllName = "PangyaCalcDLL.dll";


    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    public struct CalcPowerOptions
    {
        public double auxpart;
        public double mascot;
        public double card;
        public double ps_card;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    public struct CalcInput
    {
        public CalcPowerOptions power_options;
        public int player_pwr_slot;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 10)]
        public string club_name;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 20)]
        public string shot_name;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 30)]
        public string ps_name;

        public double distancia;
        public double altura;
        public double vento;
        public double angulo_vento;
        public double terreno;
        public double spin;
        public double curva;
        public double slope_break;
        public double console_res_width;
        public double console_res_height;
        [MarshalAs(UnmanagedType.U1)]
        public bool console_auto_fit;
        public double console_smart_dev_limit;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    public struct CalcOutput
    {
        [MarshalAs(UnmanagedType.U1)]
        public bool found;
        public double power_percent;
        public double power_yards;
        public double desvio_pb_real;
        public double desvio_pb_raw;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string smart_desvio_str;
    }


    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void InitializeCalculator();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void CalculateShot(ref CalcInput input, out CalcOutput output);
}