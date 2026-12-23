using System.Globalization;

namespace VisionSelection.Core;

public static class Format
{
    public const double JsEpsilon = 2.220446049250313e-16;

    /// <summary>与 TypeScript 版 <c>round(value, digits)</c> 完全一致的十进制四舍五入（JS Math.round 语义）。</summary>
    public static double Round(double value, int digits = 2)
    {
        var factor = Math.Pow(10, digits);
        return Math.Floor((value + JsEpsilon) * factor + 0.5) / factor;
    }

    public static double Clamp(double value, double min, double max) => Math.Min(Math.Max(value, min), max);

    /// <summary>模拟 JS 模板字符串中的数字输出（去除多余尾零）。</summary>
    public static string N(double value, int digits = 2)
    {
        var rounded = Round(value, digits);
        if (rounded == 0) rounded = 0;
        return rounded.ToString(digits <= 0 ? "0" : "0." + new string('#', digits), CultureInfo.InvariantCulture);
    }

    /// <summary>直接输出数值（不额外取整），对应 TS 模板中的裸变量或裸表达式。</summary>
    public static string Raw(double value) => value == 0 ? "0" : value.ToString("G15", CultureInfo.InvariantCulture);

    /// <summary>人民币金额格式（千分位、四舍五入到元）。</summary>
    public static string Money(double value) => Math.Round(value).ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>百分比整数（对应 Math.round(x*100)）。</summary>
    public static string PctInt(double ratio) => ((int)Math.Floor(ratio * 100 + 0.5)).ToString(CultureInfo.InvariantCulture);
}
