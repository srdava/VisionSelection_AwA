using static VisionSelection.Core.Format;

namespace VisionSelection.Core;

public sealed record IlluminationInput
{
    public double ExposureUs { get; init; }
    public double FNumber { get; init; }
    public double PixelSizeUm { get; init; }
    public bool UsePolarizer { get; init; }
    public bool UseBandpassFilter { get; init; }
    public bool StrobeEnabled { get; init; }
    public double LightDistanceMm { get; init; }
    public double LightPowerW { get; init; }
    public bool IsBacklight { get; init; }
}

/// <summary>
/// Relative Illumination &amp; Light-Throughput Budget Model:
/// E_rel ∝ (t_exp * p^2 * η_filter * G_strobe * P_light) / (F#^2 * d^1.6)
/// Normalized to 100 at nominal industrial benchmark:
/// 1000µs exposure, F5.6, 3.45µm pixel, 15W LED @ 100mm, no filter, continuous mode.
/// </summary>
public static class Illumination
{
    public static RelativeIlluminationBudget EvaluateRelativeIllumination(IlluminationInput input)
    {
        var exposureUs = Math.Max(5, input.ExposureUs);
        var fNumber = Clamp(input.FNumber, 1.4, 22);
        var pixelAreaUm2 = Round(input.PixelSizeUm * input.PixelSizeUm, 2);

        var polarizerFactor = input.UsePolarizer ? 0.32 : 1.0;
        var bandpassFactor = input.UseBandpassFilter ? 0.82 : 1.0;
        var filterTransmittance = Round(polarizerFactor * bandpassFactor, 3);

        var strobeBoostFactor = input.StrobeEnabled ? 4.5 : 1.0;
        var distanceAttenuation = input.IsBacklight
            ? 1.15
            : Round(Clamp(Math.Pow(100 / Math.Max(30, input.LightDistanceMm), 1.6), 0.1, 2.5), 3);

        var powerFactor = Clamp(input.LightPowerW / 15, 0.5, 4.5);
        var expFactor = exposureUs / 1000;
        var fFactor = Math.Pow(5.6 / fNumber, 2);
        var pixelFactor = pixelAreaUm2 / (3.45 * 3.45);

        var relativeExposureIndex = Round(
            100 *
            expFactor *
            fFactor *
            pixelFactor *
            filterTransmittance *
            strobeBoostFactor *
            distanceAttenuation *
            powerFactor,
            1);

        var status = CheckStatus.Pass;
        var verdictLabel = "进光充裕 (高SNR)";
        var summary = $"综合相对进光指数 {N(relativeExposureIndex, 1)}（基准 100），低增益下即可获得高信噪比图像";
        var suggestions = new List<string>();

        if (relativeExposureIndex < 8)
        {
            status = CheckStatus.Fail;
            verdictLabel = "进光严重不足 (暗噪风险)";
            summary = $"相对进光指数仅 {N(relativeExposureIndex, 1)}（<8），实际拍照可能画面偏黑或被迫拉高增益引发严重噪点";
        }
        else if (relativeExposureIndex < 30)
        {
            status = CheckStatus.Warn;
            verdictLabel = "进光偏紧 (需调优亮度)";
            summary = $"相对进光指数 {N(relativeExposureIndex, 1)}（8~30 临界区），现场打样需重点核验图像灰度均值与信噪比";
        }

        if (status != CheckStatus.Pass)
        {
            if (fNumber >= 8)
            {
                suggestions.Add($"适当开大光圈（如 F{Raw(fNumber)} → F4~F5.6），每开大 1 档进光量翻倍");
            }
            if (input.UsePolarizer)
            {
                suggestions.Add("正交偏振片造成约 68% 光通量损失，请提高光源功率或改用暗场无偏振打光对比");
            }
            if (!input.StrobeEnabled && exposureUs < 500)
            {
                suggestions.Add("开启 3~4× 过驱高频闪控制器，可在微秒级脉宽下显著补足瞬时照度");
            }
            if (!input.IsBacklight && input.LightDistanceMm > 140)
            {
                suggestions.Add(
                    $"光源距工件 {N(input.LightDistanceMm, 0)}mm 衰减较大，建议将光源独立下探靠近工件（距离减半照度提升约 3 倍）");
            }
            if (input.PixelSizeUm < 3.0)
            {
                suggestions.Add(
                    $"当前像元 {Raw(input.PixelSizeUm)}µm 偏小，飞拍低照度优先考虑 ≥3.45µm 或 4.8µm 大像元传感器");
            }
        }

        return new RelativeIlluminationBudget
        {
            ExposureUs = Round(exposureUs, 1),
            FNumber = Round(fNumber, 1),
            PixelAreaUm2 = pixelAreaUm2,
            FilterTransmittance = filterTransmittance,
            StrobeBoostFactor = strobeBoostFactor,
            DistanceAttenuation = distanceAttenuation,
            RelativeExposureIndex = relativeExposureIndex,
            Status = status,
            VerdictLabel = verdictLabel,
            Summary = summary,
            Suggestions = suggestions,
        };
    }
}
