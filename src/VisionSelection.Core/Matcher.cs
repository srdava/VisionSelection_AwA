using static VisionSelection.Core.Format;

namespace VisionSelection.Core;

public static class Matcher
{
    static double Flange(CameraMount m) => m switch
    {
        CameraMount.CS => 12.5,
        CameraMount.C => 17.526,
        CameraMount.M42 => 45.46,
        CameraMount.F => 46.5,
        CameraMount.M58 => 46.5,
        _ => 0,
    };

    static bool IsMountDirectlyCompatible(CameraMount camMount, CameraMount lensMount) => camMount == lensMount;

    static bool CanMountWithAdapter(CameraMount camMount, CameraMount lensMount)
    {
        if (camMount == lensMount) return true;
        return Flange(lensMount) >= Flange(camMount);
    }

    static List<AccessoryItem> BuildAccessories(
        Requirement req,
        CameraSpec camera,
        LensSpec lens,
        LightSpec light,
        LightingRecommendation lightingRec,
        int cameraCount,
        double extensionTubeMm,
        bool mountAdapterNeeded)
    {
        var accessories = new List<AccessoryItem>();

        // 1. Light controller
        if (light.LightType == LightType.LineBright)
        {
            accessories.Add(new AccessoryItem
            {
                Id = "acc-ctrl-line",
                Category = AccessoryCategory.Controller,
                Name = "大功率恒流线扫光源控制器",
                Spec = "24V/48V 大功率单通道恒流输出，支持触发联动",
                Quantity = 1,
                UnitPriceCny = 1650,
            });
        }
        else if (lightingRec.StrobeRecommended || lightingRec.SecondaryType is not null)
        {
            accessories.Add(new AccessoryItem
            {
                Id = "acc-ctrl-strobe",
                Category = AccessoryCategory.Controller,
                Name = lightingRec.SecondaryType is not null ? "4通道分时高频闪光源控制器" : "高频闪增亮光源控制器",
                Spec = $"{lightingRec.ControllerChannels}通道数字频闪，脉宽 10µs~10ms，2~4× 过驱增亮",
                Quantity = 1,
                UnitPriceCny = lightingRec.SecondaryType is not null ? 1680 : 1380,
            });
        }
        else
        {
            accessories.Add(new AccessoryItem
            {
                Id = "acc-ctrl-std",
                Category = AccessoryCategory.Controller,
                Name = "数字调光光源控制器",
                Spec = "2通道 24V 256级数字亮度调节，支持 RS232/外触发",
                Quantity = 1,
                UnitPriceCny = 580,
            });
        }

        // 2. Polarizer / Bandpass filter
        if (lightingRec.UsePolarizer)
        {
            accessories.Add(new AccessoryItem
            {
                Id = "acc-polarizer",
                Category = AccessoryCategory.Filter,
                Name = "镜头偏振镜 + 光源偏振片套装",
                Spec = "正交偏振组合，滤除高反光镜面眩光",
                Quantity = cameraCount,
                UnitPriceCny = 360,
            });
        }
        if (lightingRec.UseBandpassFilter)
        {
            accessories.Add(new AccessoryItem
            {
                Id = "acc-bandpass",
                Category = AccessoryCategory.Filter,
                Name = $"窄带带通滤光片 ({Raw(lightingRec.WavelengthNm)}nm)",
                Spec = $"中心波长 {Raw(lightingRec.WavelengthNm)}nm，半带宽 ±15nm，抗环境光干扰",
                Quantity = cameraCount,
                UnitPriceCny = 280,
            });
        }

        // 3. Extension tube / Mount adapter
        if (extensionTubeMm > 0.3)
        {
            accessories.Add(new AccessoryItem
            {
                Id = "acc-ext-tube",
                Category = AccessoryCategory.Adapter,
                Name = "微距增距环 (接圈套装)",
                Spec = $"需垫高约 {N(extensionTubeMm, 1)}mm（标准组合 0.5/1/2/5mm）",
                Quantity = cameraCount,
                UnitPriceCny = 120,
            });
        }
        if (mountAdapterNeeded)
        {
            accessories.Add(new AccessoryItem
            {
                Id = "acc-mount-adapter",
                Category = AccessoryCategory.Adapter,
                Name = $"{lens.Mount} 转 {camera.Mount} 镜头转接环",
                Spec = $"精密法兰距补偿转接环 ({lens.Mount}→{camera.Mount})",
                Quantity = cameraCount,
                UnitPriceCny = 260,
            });
        }

        // 4. Cables & Frame Grabber
        if (camera.Interface == CameraInterface.TenGigE || camera.Interface == CameraInterface.FiveGigE)
        {
            accessories.Add(new AccessoryItem
            {
                Id = "acc-nic-10g",
                Category = AccessoryCategory.Framegrabber,
                Name = $"工业高速采集网卡 ({Presets.InterfaceLabel(camera.Interface)} PCIe)",
                Spec = "Intel 方案高速网卡，支持巨帧与硬件卸载",
                Quantity = 1,
                UnitPriceCny = 1800,
            });
        }
        else if (camera.Interface == CameraInterface.CoaXPress || camera.Interface == CameraInterface.CameraLink)
        {
            accessories.Add(new AccessoryItem
            {
                Id = "acc-fg-cxp",
                Category = AccessoryCategory.Framegrabber,
                Name = $"{Presets.InterfaceLabel(camera.Interface)} 高速图像采集卡",
                Spec = "PCIe Gen3 x8 工业采集卡，带板载缓存与编码器接入",
                Quantity = 1,
                UnitPriceCny = 6500,
            });
        }

        accessories.Add(new AccessoryItem
        {
            Id = "acc-cable-kit",
            Category = AccessoryCategory.Cable,
            Name = $"{Presets.InterfaceLabel(camera.Interface)} 高柔拖链数据线 + I/O触发供电线",
            Spec = "5m 工业带锁紧螺钉高柔电缆套装",
            Quantity = cameraCount,
            UnitPriceCny = camera.Interface == CameraInterface.CoaXPress ? 680 : 240,
        });

        if (req.AcquisitionMode == AcquisitionMode.LineScan)
        {
            accessories.Add(new AccessoryItem
            {
                Id = "acc-encoder",
                Category = AccessoryCategory.Bracket,
                Name = "增量式工业编码器 + 联轴支架",
                Spec = "差分输出，用于线阵行触发同步消除速度波动拉伸",
                Quantity = 1,
                UnitPriceCny = 750,
            });
        }

        if (cameraCount > 1)
        {
            accessories.Add(new AccessoryItem
            {
                Id = "acc-multicam-bracket",
                Category = AccessoryCategory.Bracket,
                Name = $"多相机拼接精密微调支架 ({cameraCount}工位)",
                Spec = "带 XYZ 与倾斜微调，辅助多相机共面拼接标定",
                Quantity = 1,
                UnitPriceCny = 1200 * cameraCount,
            });
        }

        return accessories;
    }

    static LightSpec PickLightByType(
        IReadOnlyList<LightSpec> lights,
        LightType targetType,
        LightColor preferredColor,
        double targetSizeMm,
        bool strobeRecommended)
    {
        var scored = lights.Select(light =>
        {
            var s = 0.0;
            if (light.LightType == targetType) s += 55;
            if (light.Color == preferredColor) s += 16;
            else if (light.Color == LightColor.White) s += 7;
            var sizeRatio = light.SizeMm / Math.Max(1, targetSizeMm);
            if (sizeRatio >= 0.9 && sizeRatio <= 1.6) s += 20;
            else if (sizeRatio >= 0.75 && sizeRatio <= 2.2) s += 10;
            else s -= Math.Abs(sizeRatio - 1.1) * 8;
            if (strobeRecommended && light.StrobeSupported) s += 8;
            return (light, s);
        }).OrderByDescending(x => x.s).ToList();
        return scored.Count > 0 ? scored[0].light : lights[0];
    }

    static LightSpec PickBestLight(IReadOnlyList<LightSpec> lights, LightingRecommendation rec, string? lockedLightId)
    {
        if (lockedLightId is not null)
        {
            var found = lights.FirstOrDefault(l => l.Id == lockedLightId);
            if (found is not null) return found;
        }
        var scored = lights.Select(light =>
        {
            var s = 0.0;
            if (light.LightType == rec.PrimaryType) s += 50;
            else if (rec.AlternativeTypes.Any(a => a.Type == light.LightType)) s += 20;
            if (light.Color == rec.Color) s += 18;
            else if (light.Color == LightColor.White) s += 8;
            var sizeRatio = light.SizeMm / Math.Max(1, rec.RecommendedLightSizeMm);
            if (sizeRatio >= 0.9 && sizeRatio <= 1.6) s += 20;
            else if (sizeRatio >= 0.75 && sizeRatio <= 2.2) s += 10;
            else s -= Math.Abs(sizeRatio - 1.1) * 8;
            if (rec.StrobeRecommended && light.StrobeSupported) s += 8;
            return (light, s);
        }).OrderByDescending(x => x.s).ToList();
        return scored.Count > 0 ? scored[0].light : lights[0];
    }

    public static CandidateEvaluation EvaluateCandidate(
        Requirement req,
        OpticalCalculation calc,
        LightingRecommendation lightingRec,
        CameraSpec camera,
        LensSpec lens,
        LightSpec light,
        SolutionTier tier,
        string tierLabel,
        string summaryTag,
        LightSpec? secondaryLight = null)
    {
        var isLine = req.AcquisitionMode == AcquisitionMode.LineScan;

        // Determine camera count if single camera cannot reach required resolution
        var cameraCount = 1;
        if (isLine && camera.ResolutionX < calc.RequiredResX * 0.92)
        {
            cameraCount = Math.Min(4, (int)Math.Ceiling(calc.RequiredResX / (camera.ResolutionX * 0.92)));
        }
        else if (!isLine)
        {
            var camMaxDim = Math.Max(camera.ResolutionX, camera.ResolutionY);
            var camMinDim = Math.Min(camera.ResolutionX, camera.ResolutionY);
            var reqMaxDim = Math.Max(calc.RequiredResX, calc.RequiredResY);
            var reqMinDim = Math.Min(calc.RequiredResX, calc.RequiredResY);
            if (camMaxDim < reqMaxDim * 0.85 || camMinDim < reqMinDim * 0.85)
            {
                var nx = (int)Math.Ceiling(reqMaxDim / Math.Max(1, camMaxDim * 0.9));
                var ny = (int)Math.Ceiling(reqMinDim / Math.Max(1, camMinDim * 0.9));
                cameraCount = Math.Min(4, Math.Max(1, nx * ny));
            }
        }

        var effectiveFovX = cameraCount > 1 ? (calc.FovXMm / cameraCount) * 1.08 : calc.FovXMm;
        var effectiveFovY = calc.FovYMm;

        var sensorLong = Math.Max(camera.SensorWidthMm, camera.SensorHeightMm);
        var sensorShort = Math.Min(camera.SensorWidthMm, camera.SensorHeightMm);
        var resLong = Math.Max(camera.ResolutionX, camera.ResolutionY);
        var resShort = Math.Min(camera.ResolutionX, camera.ResolutionY);
        var fovLong = isLine ? effectiveFovX : Math.Max(effectiveFovX, effectiveFovY);
        var fovShort = isLine ? effectiveFovY : Math.Min(effectiveFovX, effectiveFovY);

        var sensorDiagonalMm = Round(
            isLine ? camera.SensorWidthMm : Math.Sqrt(camera.SensorWidthMm * camera.SensorWidthMm + camera.SensorHeightMm * camera.SensorHeightMm),
            2);

        // Compute optical magnification, actual FOV and actual WD
        double magnification;
        double actualWdMm;
        double actualFovXMm;
        double actualFovYMm;
        var extensionTubeMm = 0.0;

        if (lens.LensType == LensType.Telecentric && lens.Magnification is not null)
        {
            magnification = lens.Magnification.Value;
            actualWdMm = lens.FixedWorkingDistanceMm ?? lens.MinWorkingDistanceMm;
            actualFovXMm = (isLine ? camera.SensorWidthMm : sensorLong) / magnification;
            actualFovYMm = isLine ? effectiveFovY : sensorShort / magnification;
        }
        else
        {
            var mx = (isLine ? camera.SensorWidthMm : sensorLong) / Math.Max(1, fovLong);
            var my = isLine ? mx : sensorShort / Math.Max(1, fovShort);
            magnification = Math.Min(mx, my);
            actualFovXMm = (isLine ? camera.SensorWidthMm : sensorLong) / magnification;
            actualFovYMm = isLine ? effectiveFovY : sensorShort / magnification;
            actualWdMm = lens.FocalLengthMm * (1 + 1 / Math.Max(1e-5, magnification));

            if (actualWdMm < lens.MinWorkingDistanceMm)
            {
                var mAtMod = lens.FocalLengthMm / Math.Max(1, lens.MinWorkingDistanceMm - lens.FocalLengthMm);
                extensionTubeMm = Math.Max(0, lens.FocalLengthMm * (magnification - mAtMod));
            }
        }

        var actualPixelResMm = isLine
            ? actualFovXMm / camera.ResolutionX
            : Math.Max(actualFovXMm / resLong, actualFovYMm / resShort);

        var effectiveFNumber = Clamp(req.FNumber, lens.MinFNumber, lens.MaxFNumber);
        var cocMm = (camera.PixelSizeUm * 2) / 1000;
        var dofMm = lens.LensType == LensType.Telecentric
            ? (2 * effectiveFNumber * cocMm) / Math.Max(1e-6, magnification * magnification)
            : (2 * effectiveFNumber * cocMm * (magnification + 1)) / Math.Max(1e-6, magnification * magnification);

        var wavelengthUm = Math.Max(0.365, lightingRec.WavelengthNm / 1000);
        var airyDiskUm = 2.44 * wavelengthUm * effectiveFNumber;
        var nyquistLpMm = 1000 / (2 * camera.PixelSizeUm);

        var mountAdapterNeeded = !IsMountDirectlyCompatible(camera.Mount, lens.Mount);
        var mountCompatible = CanMountWithAdapter(camera.Mount, lens.Mount);
        var totalStackHeightMm = actualWdMm + lens.LengthMm + camera.BodyLengthMm + extensionTubeMm;

        var wpArea = req.WorkpieceLengthMm * req.WorkpieceWidthMm;
        var totalActualFovArea =
            Math.Max(1, actualFovXMm * (cameraCount > 1 ? cameraCount / 1.08 : 1)) *
            Math.Max(1, actualFovYMm);
        var fovUtilizationPct = Round(Clamp((wpArea / totalActualFovArea) * 100, 1, 100), 1);

        // Bandwidth & motion check
        var bytesPerPx = (req.BitDepth / 8.0) * (camera.ColorType == ColorType.Color && isLine ? 3 : 1);
        double? effectiveLineRateKhz = null;
        double bandwidthMBps;
        double? recommendedExposureUs = null;
        var actualMotionBlurPx = 0.0;

        if (isLine)
        {
            var speed = Math.Max(1, req.LineSpeedMmPerSec);
            effectiveLineRateKhz = speed / actualPixelResMm / 1000;
            bandwidthMBps = (camera.ResolutionX * bytesPerPx * (effectiveLineRateKhz.Value * 1000)) / 1_000_000;
            recommendedExposureUs = (1000 / Math.Max(0.01, effectiveLineRateKhz.Value)) * 0.85;
            actualMotionBlurPx = 0.5;
        }
        else
        {
            var frameMultiplier = lightingRec.SecondaryType is not null ? 2 : 1;
            bandwidthMBps =
                (camera.ResolutionX * camera.ResolutionY * bytesPerPx * calc.RequiredFps * frameMultiplier) / 1_000_000;
            if (req.AcquisitionMode == AcquisitionMode.AreaFlying && req.LineSpeedMmPerSec > 0)
            {
                recommendedExposureUs = ((req.MaxMotionBlurPx * actualPixelResMm) / req.LineSpeedMmPerSec) * 1_000_000;
                actualMotionBlurPx = ((recommendedExposureUs.Value / 1_000_000) * req.LineSpeedMmPerSec) / actualPixelResMm;
            }
        }

        var interfaceMaxMBps = Optics.InterfaceBandwidthMBps[camera.Interface];
        var bandwidthUtilizationPct = (bandwidthMBps / interfaceMaxMBps) * 100;

        var metrics = new SolutionMetrics
        {
            ActualPixelResMm = Round(actualPixelResMm, 5),
            ActualFovXMm = Round(actualFovXMm, 1),
            ActualFovYMm = Round(actualFovYMm, 1),
            ActualWdMm = Round(actualWdMm, 1),
            Magnification = Round(magnification, 4),
            DofMm = Round(dofMm, 2),
            AiryDiskUm = Round(airyDiskUm, 2),
            NyquistLpMm = Round(nyquistLpMm, 1),
            SensorDiagonalMm = sensorDiagonalMm,
            ExtensionTubeMm = Round(extensionTubeMm, 1),
            MountAdapterNeeded = mountAdapterNeeded,
            TotalStackHeightMm = Round(totalStackHeightMm, 1),
            BandwidthMBps = Round(bandwidthMBps, 1),
            InterfaceMaxMBps = interfaceMaxMBps,
            BandwidthUtilizationPct = Round(bandwidthUtilizationPct, 1),
            RecommendedExposureUs = recommendedExposureUs is not null ? Round(recommendedExposureUs.Value, 1) : null,
            ActualMotionBlurPx = Round(actualMotionBlurPx, 2),
            EffectiveLineRateKhz = effectiveLineRateKhz is not null ? Round(effectiveLineRateKhz.Value, 2) : null,
            FovUtilizationPct = fovUtilizationPct,
        };

        // Relative Illumination / Light-Throughput Budget
        var evalExposureUs = recommendedExposureUs is not null
            ? recommendedExposureUs.Value
            : Math.Min(8000, Math.Max(1500, req.CycleTimeSec * 15000));
        var activeLightType = lightingRec.Mode == LightingMode.Manual ? lightingRec.PrimaryType : light.LightType;
        var activeLightPowerW = lightingRec.Mode == LightingMode.Manual && lightingRec.CustomPowerW is not null
            ? lightingRec.CustomPowerW.Value
            : light.PowerW;
        var activeLightSizeMm = lightingRec.Mode == LightingMode.Manual ? lightingRec.RecommendedLightSizeMm : light.SizeMm;
        var illumination = Illumination.EvaluateRelativeIllumination(new IlluminationInput
        {
            ExposureUs = evalExposureUs,
            FNumber = effectiveFNumber,
            PixelSizeUm = camera.PixelSizeUm,
            UsePolarizer = lightingRec.UsePolarizer,
            UseBandpassFilter = lightingRec.UseBandpassFilter,
            StrobeEnabled = lightingRec.Mode == LightingMode.Manual
                ? lightingRec.StrobeRecommended
                : lightingRec.StrobeRecommended && light.StrobeSupported,
            LightDistanceMm = activeLightType == LightType.Backlight ? 30 : Math.Max(10, lightingRec.RecommendedLightHeightMm),
            LightPowerW = activeLightPowerW,
            IsBacklight = activeLightType == LightType.Backlight,
        });

        // Precision Measurement Error Budget & Calibration Board Recommendation
        var errorBudget = ErrorBudget.EvaluateMeasurementErrorBudget(req, camera, lens, metrics, activeLightType);

        // Run comprehensive engineering checks
        var checks = new List<EngineeringCheck>();

        // 1. Pixel Resolution Check
        var resRatio = actualPixelResMm / calc.RequiredPixelResMm;
        checks.Add(new EngineeringCheck
        {
            Id = "res",
            Category = "resolution",
            Title = "像素精度达标校核",
            Status = resRatio <= 1.02 ? CheckStatus.Pass : resRatio <= 1.2 ? CheckStatus.Warn : CheckStatus.Fail,
            Actual = $"{N(actualPixelResMm, 4)} mm/px",
            Target = $"≤ {N(calc.RequiredPixelResMm, 4)} mm/px",
            Detail = resRatio <= 1.02
                ? $"当前实际精度满足需求（裕量 {N((1 - resRatio) * 100, 1)}%）"
                : $"像素精度略粗于目标 {N((resRatio - 1) * 100, 1)}%",
            Suggestion = resRatio > 1.02 ? "建议升级更高分辨率相机或采用多相机拼接方案" : null,
        });

        // 2. FOV Coverage Check
        var fovCoveredX = actualFovXMm * (cameraCount > 1 ? cameraCount / 1.08 : 1);
        var fovOk = fovCoveredX >= calc.FovXMm * 0.96 && (isLine || actualFovYMm >= calc.FovYMm * 0.96);
        checks.Add(new EngineeringCheck
        {
            Id = "fov-cover",
            Category = "optics",
            Title = "视场覆盖完整性",
            Status = fovOk ? CheckStatus.Pass : CheckStatus.Fail,
            Actual = isLine
                ? $"{N(fovCoveredX, 1)} mm 幅宽"
                : $"{N(fovCoveredX, 1)} × {N(actualFovYMm, 1)} mm (利用率 {N(fovUtilizationPct, 1)}%)",
            Target = isLine
                ? $"≥ {N(calc.FovXMm, 1)} mm"
                : $"≥ {N(calc.FovXMm, 1)} × {N(calc.FovYMm, 1)} mm",
            Detail = fovOk
                ? "目标视野（含安全余量）完全落入有效成像区"
                : "固定倍率远心镜头视场小于目标工件视野，边缘将被裁切",
            Suggestion = !fovOk ? "请更换更低放大倍率的远心镜头或更大靶面相机" : null,
        });

        // 3. Image Circle & Vignetting Check
        var icOk = lens.MaxImageCircleMm >= sensorDiagonalMm * 0.98;
        checks.Add(new EngineeringCheck
        {
            Id = "image-circle",
            Category = "optics",
            Title = "靶面像圆匹配（防暗角）",
            Status = icOk ? CheckStatus.Pass : CheckStatus.Fail,
            Actual = $"像圆 {Raw(lens.MaxImageCircleMm)}mm / 靶面 {N(sensorDiagonalMm, 2)}mm",
            Target = $"像圆 ≥ {N(sensorDiagonalMm, 2)}mm",
            Detail = icOk
                ? $"镜头最大像圆完全覆盖相机 {camera.SensorFormatLabel} 靶面，四周无暗角"
                : "镜头像圆小于相机靶面对角线，成像四角将出现严重暗角与画质塌陷",
            Suggestion = !icOk ? "请更换 1.1\" / 1.2\" / 全画幅大靶面镜头" : null,
        });

        // 4. Mount & Resolution Class Check
        var camMp = isLine ? camera.ResolutionX / 1000.0 : (camera.ResolutionX * (double)camera.ResolutionY) / 1_000_000;
        var lensResOk = isLine ? lens.ResolutionClassMp >= 25 : lens.ResolutionClassMp >= camMp * 0.8;
        checks.Add(new EngineeringCheck
        {
            Id = "mount-res",
            Category = "optics",
            Title = "接口兼容与镜头解析力",
            Status = !mountCompatible ? CheckStatus.Fail : !lensResOk || mountAdapterNeeded ? CheckStatus.Warn : CheckStatus.Pass,
            Actual = $"{lens.Mount}口 · {Raw(lens.ResolutionClassMp)}MP级",
            Target = $"{camera.Mount}口 · ≥{N(camMp, 1)}MP级",
            Detail = !mountCompatible
                ? $"{lens.Mount} 口镜头法兰距过短，无法机械转接至 {camera.Mount} 口相机"
                : mountAdapterNeeded
                    ? $"需加配 {lens.Mount}→{camera.Mount} 精密转接环；镜头解析力 {Raw(lens.ResolutionClassMp)}MP"
                    : lensResOk
                        ? "接口直连免转接，镜头解析力充分匹配相机像元"
                        : $"镜头标称解析力 ({Raw(lens.ResolutionClassMp)}MP) 低于相机像素 ({N(camMp, 1)}MP)，边缘锐度可能受限",
            Suggestion = !lensResOk ? "推荐选用 12MP/25MP 高解析力 FA 镜头释放高像素潜力" : null,
        });

        // 5. Working Distance & Install Height Check
        var wdInBounds =
            actualWdMm >= req.MinWorkingDistanceMm * 0.92 &&
            actualWdMm <= req.MaxWorkingDistanceMm * 1.08;
        var heightOk =
            req.MaxInstallHeightMm <= 0 || totalStackHeightMm <= req.MaxInstallHeightMm * 1.02;
        checks.Add(new EngineeringCheck
        {
            Id = "space",
            Category = "space",
            Title = "工作距离与安装限高校核",
            Status = !heightOk ? CheckStatus.Fail : !wdInBounds || extensionTubeMm > 0.3 ? CheckStatus.Warn : CheckStatus.Pass,
            Actual = $"WD {N(actualWdMm, 0)}mm / 总高 {N(totalStackHeightMm, 0)}mm",
            Target = req.MaxInstallHeightMm > 0
                ? $"WD {Raw(req.MinWorkingDistanceMm)}~{Raw(req.MaxWorkingDistanceMm)}mm · 总高 ≤{Raw(req.MaxInstallHeightMm)}mm"
                : $"WD {Raw(req.MinWorkingDistanceMm)}~{Raw(req.MaxWorkingDistanceMm)}mm",
            Detail = !heightOk
                ? $"总安装高度 ({N(totalStackHeightMm, 0)}mm) 超出机台限高 ({Raw(req.MaxInstallHeightMm)}mm)"
                : extensionTubeMm > 0.3
                    ? $"工作距离小于镜头最小物距 ({Raw(lens.MinWorkingDistanceMm)}mm)，已自动配置 {N(extensionTubeMm, 1)}mm 增距环"
                    : wdInBounds
                        ? "工作距离与整体安装高度均处于机台空间安全范围内"
                        : $"实际工作距离 ({N(actualWdMm, 0)}mm) 偏离预期区间，请复核机架结构",
            Suggestion = !heightOk ? "可改用更短焦距广角镜头，或加装 45° 平面反射镜折转光路" : null,
        });

        // 6. Depth of Field & Diffraction Check
        var dofOk = dofMm >= req.WorkpieceHeightDiffMm;
        var diffWarn = airyDiskUm > camera.PixelSizeUm * 2.4;
        checks.Add(new EngineeringCheck
        {
            Id = "dof",
            Category = "dof",
            Title = "景深 DoF 与衍射极限校核",
            Status = !dofOk ? CheckStatus.Warn : diffWarn ? CheckStatus.Warn : CheckStatus.Pass,
            Actual = $"DoF {N(dofMm, 2)}mm · 艾里斑 {N(airyDiskUm, 1)}µm (F{Raw(effectiveFNumber)})",
            Target = $"DoF ≥ {Raw(req.WorkpieceHeightDiffMm)}mm",
            Detail = !dofOk
                ? $"理论景深 ({N(dofMm, 2)}mm) 小于工件高度起伏 ({Raw(req.WorkpieceHeightDiffMm)}mm)，高低差边缘可能虚焦"
                : diffWarn
                    ? $"景深满足要求，但光圈 F{Raw(effectiveFNumber)} 艾里斑大于 2.4 倍像元，存在轻微衍射软化"
                    : "景深充裕覆盖工件高度公差，且未触发明显光学衍射极限",
            Suggestion = !dofOk
                ? "可适当缩小光圈（提高 F#）、改用更短焦距或增加液态自动对焦镜头"
                : diffWarn
                    ? "可略微开大光圈（如 F5.6→F4）兼顾解析力与通光量"
                    : null,
        });

        // 7. Motion, Shutter, FPS / LineRate & Bandwidth Check
        var motionStatus = CheckStatus.Pass;
        var motionDetail = "静态/节拍满足传输与快门要求";
        string? motionSuggestion = null;

        if (isLine)
        {
            var camLineMax = camera.MaxLineRateKhz ?? 0;
            var reqLine = effectiveLineRateKhz ?? 0;
            if (reqLine > camLineMax)
            {
                motionStatus = CheckStatus.Fail;
                motionDetail = $"所需行频 {N(reqLine, 1)}kHz 超出相机上限 {Raw(camLineMax)}kHz";
                motionSuggestion = "请选用更高行频的万兆网/CoaXPress 线阵相机，或降低传送带线速度";
            }
            else if (bandwidthUtilizationPct > 90)
            {
                motionStatus = CheckStatus.Warn;
                motionDetail = $"行频满足 ({N(reqLine, 1)}/{Raw(camLineMax)}kHz)，但接口带宽占用达 {N(bandwidthUtilizationPct, 0)}%";
                motionSuggestion = "建议升级 10GigE 或 CoaXPress 接口留足传输余量";
            }
            else
            {
                motionDetail = $"行频 {N(reqLine, 1)}/{Raw(camLineMax)}kHz，{Presets.InterfaceLabel(camera.Interface)} 带宽占用 {N(bandwidthUtilizationPct, 1)}%";
            }
        }
        else
        {
            var reqFpsEff = calc.RequiredFps * (lightingRec.SecondaryType is not null ? 2 : 1);
            if (req.AcquisitionMode == AcquisitionMode.AreaFlying && camera.Shutter == ShutterType.Rolling)
            {
                motionStatus = CheckStatus.Fail;
                motionDetail = "运动飞拍使用卷帘快门会产生严重果冻倾斜畸变";
                motionSuggestion = "飞拍必须切换为全局快门 (Global Shutter) 工业相机";
            }
            else if (reqFpsEff > camera.MaxFps)
            {
                motionStatus = CheckStatus.Fail;
                motionDetail = $"需求节拍 {N(reqFpsEff, 1)}fps 超出相机满分辨率上限 {Raw(camera.MaxFps)}fps";
                motionSuggestion = "建议更换 USB3/5GigE/10GigE 高帧率型号，或启用 ROI 裁剪提速";
            }
            else if (bandwidthUtilizationPct > 88)
            {
                motionStatus = CheckStatus.Warn;
                motionDetail = $"接口带宽占用 {N(bandwidthUtilizationPct, 0)}% 接近极限，多相机共口易丢帧";
                motionSuggestion = "建议单独独占网卡口或升级 USB3/5GigE/10GigE";
            }
            else if (recommendedExposureUs is not null && recommendedExposureUs < 80)
            {
                motionStatus = CheckStatus.Warn;
                motionDetail = $"飞拍需极短曝光 {N(recommendedExposureUs.Value, 1)}µs 抑制模糊，已自动搭配高频闪控制器";
                motionSuggestion = "现场打样需验证光源频闪峰值亮度下的图像信噪比 (SNR)";
            }
            else
            {
                motionDetail = $"帧率 {N(reqFpsEff, 1)}/{Raw(camera.MaxFps)}fps · {Presets.InterfaceLabel(camera.Interface)} 占用 {N(bandwidthUtilizationPct, 1)}%";
            }
        }

        checks.Add(new EngineeringCheck
        {
            Id = "motion-bw",
            Category = "bandwidth",
            Title = isLine ? "线阵行频与接口带宽" : "快门、节拍与带宽校核",
            Status = motionStatus,
            Actual = isLine
                ? $"{N(effectiveLineRateKhz ?? 0, 1)}kHz · {N(bandwidthMBps, 1)}MB/s"
                : $"{(camera.Shutter == ShutterType.Global ? "全局" : "卷帘")} · {N(bandwidthMBps, 1)}/{Raw(interfaceMaxMBps)}MB/s",
            Target = isLine
                ? $"≤ {Raw(camera.MaxLineRateKhz ?? 0)}kHz · ≤ {Raw(interfaceMaxMBps)}MB/s"
                : $"{Raw(calc.RequiredFps)}fps · ≤ {Raw(interfaceMaxMBps)}MB/s",
            Detail = motionDetail,
            Suggestion = motionSuggestion,
        });

        // 8. Relative Illumination / Light-Throughput Check
        checks.Add(new EngineeringCheck
        {
            Id = "illumination",
            Category = "illumination",
            Title = "相对照度与进光量校核",
            Status = illumination.Status,
            Actual = $"指数 {N(illumination.RelativeExposureIndex, 1)} ({N(illumination.ExposureUs, 1)}µs · F{N(illumination.FNumber, 1)})",
            Target = "指数 ≥ 30 (基准 100)",
            Detail = illumination.Summary,
            Suggestion = illumination.Suggestions.Count > 0 ? illumination.Suggestions[0] : null,
        });

        // 9. Lighting & Color Compatibility Check
        var colorOk = !req.NeedColorInfo || camera.ColorType == ColorType.Color;
        var lightSizeOk = activeLightSizeMm >= Math.Max(calc.FovXMm, isLine ? 0 : calc.FovYMm) * 0.85;
        var hasManualWarn = lightingRec.ManualMismatchWarnings.Count > 0;
        checks.Add(new EngineeringCheck
        {
            Id = "lighting",
            Category = "lighting",
            Title = lightingRec.Mode == LightingMode.Manual ? "自选打光与色彩匹配" : "打光形态与色彩匹配",
            Status = !colorOk ? CheckStatus.Fail : !lightSizeOk || hasManualWarn ? CheckStatus.Warn : CheckStatus.Pass,
            Actual = $"{(camera.ColorType == ColorType.Color ? "彩色" : "黑白")}相机 · {lightingRec.PrimaryLabel} ({Raw(activeLightSizeMm)}mm · {Raw(activeLightPowerW)}W)",
            Target = $"{(lightingRec.CameraColorAdvice == ColorType.Color ? "彩色" : "黑白")} · ≥{Math.Ceiling(Math.Max(calc.FovXMm, isLine ? 0 : calc.FovYMm))}mm",
            Detail = !colorOk
                ? "工况需要辨别颜色特征，但当前选择了黑白相机"
                : hasManualWarn
                    ? lightingRec.ManualMismatchWarnings[0]
                    : !lightSizeOk
                        ? $"光源有效尺寸 ({Raw(activeLightSizeMm)}mm) 偏小于视野，边缘照度可能衰减"
                        : $"{(lightingRec.Mode == LightingMode.Manual ? "自选" : "推荐")} {lightingRec.PrimaryLabel} ({lightingRec.ColorLabel}) 与工件工况匹配良好",
            Suggestion = !colorOk
                ? "请切换为彩色型号相机配高显指白光"
                : !lightSizeOk
                    ? $"建议选用尺寸 ≥ {Math.Ceiling(Math.Max(calc.FovXMm, isLine ? 0 : calc.FovYMm) * 1.15)}mm 的同类型光源"
                    : null,
        });

        // 10. Measurement Error Budget Check (shown prominently for measurement / alignment)
        if (req.Application == ApplicationType.Measurement || req.Application == ApplicationType.Alignment)
        {
            checks.Add(new EngineeringCheck
            {
                Id = "error-budget",
                Category = "error_budget",
                Title = "测量误差链合成预算",
                Status = errorBudget.Status,
                Actual = $"RSS ±{N(errorBudget.RssTotalErrorMm, 4)}mm (裕量 {Raw(errorBudget.SafetyRatio)}×)",
                Target = $"公差 ±{Raw(errorBudget.TargetToleranceMm)}mm",
                Detail = $"{errorBudget.VerdictLabel}，推荐配 {errorBudget.CalibrationBoard.GridCols}×{errorBudget.CalibrationBoard.GridRows} ({Raw(errorBudget.CalibrationBoard.CellPitchMm)}mm格距) 标定板",
                Suggestion = errorBudget.Status != CheckStatus.Pass
                    ? "误差主要来源见下方误差链拆解，优先消除透视误差（改远心）或提高像素密度"
                    : null,
            });
        }

        var passCount = checks.Count(c => c.Status == CheckStatus.Pass);
        var warnCount = checks.Count(c => c.Status == CheckStatus.Warn);
        var failCount = checks.Count(c => c.Status == CheckStatus.Fail);

        // Build accessories & BOM
        var accessories = BuildAccessories(req, camera, lens, light, lightingRec, cameraCount, extensionTubeMm, mountAdapterNeeded);

        var bom = new List<BomLineItem>
        {
            new()
            {
                Category = "工业相机",
                Brand = camera.Brand,
                Model = camera.Model,
                SpecSummary = camera.SensorType == SensorKind.Line
                    ? $"{camera.ResolutionX}px 线阵 · {Raw(camera.PixelSizeUm)}µm · {Raw(camera.MaxLineRateKhz ?? 0)}kHz · {Presets.InterfaceLabel(camera.Interface)}"
                    : $"{camera.ResolutionX}×{camera.ResolutionY} ({N((camera.ResolutionX * (double)camera.ResolutionY) / 1e6, 1)}MP) · {Raw(camera.PixelSizeUm)}µm · {(camera.Shutter == ShutterType.Global ? "全局" : "卷帘")} · {Presets.InterfaceLabel(camera.Interface)}",
                Quantity = cameraCount,
                UnitPriceCny = camera.PriceCny,
                SubtotalCny = camera.PriceCny * cameraCount,
                Note = cameraCount > 1 ? $"{cameraCount}台拼接覆盖视野" : null,
            },
            new()
            {
                Category = "工业镜头",
                Brand = lens.Brand,
                Model = lens.Model,
                SpecSummary = lens.LensType == LensType.Telecentric
                    ? $"{Raw(lens.Magnification ?? 0)}x 双远心 · WD {Raw(lens.FixedWorkingDistanceMm ?? 0)}mm · {lens.SensorFormatLabel} · {lens.Mount}口"
                    : $"f={Raw(lens.FocalLengthMm)}mm · F{Raw(lens.MinFNumber)}~{Raw(lens.MaxFNumber)} · 像圆{Raw(lens.MaxImageCircleMm)}mm · {Raw(lens.ResolutionClassMp)}MP级 · {lens.Mount}口",
                Quantity = cameraCount,
                UnitPriceCny = lens.PriceCny,
                SubtotalCny = lens.PriceCny * cameraCount,
            },
            new()
            {
                Category = "主视觉光源",
                Brand = light.Brand,
                Model = light.Model,
                SpecSummary = $"{lightingRec.PrimaryLabel} · 尺寸 {Raw(light.SizeMm)}mm · {Raw(light.PowerW)}W",
                Quantity = 1,
                UnitPriceCny = light.PriceCny,
                SubtotalCny = light.PriceCny,
            },
        };

        if (secondaryLight is not null && lightingRec.SecondaryLabel is not null)
        {
            bom.Add(new BomLineItem
            {
                Category = "分时辅光源",
                Brand = secondaryLight.Brand,
                Model = secondaryLight.Model,
                SpecSummary = $"{lightingRec.SecondaryLabel} · 尺寸 {Raw(secondaryLight.SizeMm)}mm · {Raw(secondaryLight.PowerW)}W",
                Quantity = 1,
                UnitPriceCny = secondaryLight.PriceCny,
                SubtotalCny = secondaryLight.PriceCny,
                Note = "双帧分时频闪触发",
            });
        }

        foreach (var acc in accessories)
        {
            bom.Add(new BomLineItem
            {
                Category = "配套附件",
                Brand = "标准配套",
                Model = acc.Name,
                SpecSummary = acc.Spec,
                Quantity = acc.Quantity,
                UnitPriceCny = acc.UnitPriceCny,
                SubtotalCny = acc.UnitPriceCny * acc.Quantity,
            });
        }

        var totalPriceCny = bom.Sum(item => item.SubtotalCny);

        // Scoring algorithm (0 ~ 100)
        var score = 100.0;
        score -= failCount * 22;
        score -= warnCount * 5;
        var wdErrorPct = Math.Abs(actualWdMm - req.WorkingDistanceMm) / Math.Max(50, req.WorkingDistanceMm);
        score -= Math.Min(12, wdErrorPct * 14);
        if (calc.RecommendTelecentric && lens.LensType == LensType.Telecentric) score += 6;
        if (calc.RecommendTelecentric && lens.LensType != LensType.Telecentric) score -= 8;
        if (resRatio >= 0.55 && resRatio <= 1.0) score += 4;
        if (resRatio < 0.35) score -= 4;
        if (cameraCount > 1) score -= (cameraCount - 1) * 5;
        score = Clamp(Math.Floor(score + 0.5), 15, 99);

        var thinLensMagWarn = lens.LensType != LensType.Telecentric && magnification > 0.3;

        // Solution-specific exact formulas with basis & validity boundaries
        var formulas = new List<FormulaEntry>();
        formulas.AddRange(calc.Formulas.Take(3));
        formulas.Add(new FormulaEntry
        {
            Id = "sol-mag",
            Name = "实际光学倍率 M",
            Expression = lens.LensType == LensType.Telecentric ? "M = M_telecentric (定倍率)" : "M = Sensor / FOV",
            Substituted = lens.LensType == LensType.Telecentric
                ? $"{Raw(lens.Magnification ?? 0)}x"
                : $"{N(isLine ? camera.SensorWidthMm : sensorLong, 2)} / {N(actualFovXMm, 1)}",
            Result = $"{N(magnification, 4)}",
            Unit = "x",
            Basis = "以相机有效靶面长短边中较严苛一侧定倍率，确保工件不被裁切",
            Boundary = "若 FOV 利用率 < 45% 说明靶面长宽比与工件差异过大，存在像素浪费",
            BoundaryStatus = !isLine && fovUtilizationPct < 45 ? CheckStatus.Warn : CheckStatus.Pass,
            BoundaryWarning = !isLine && fovUtilizationPct < 45
                ? $"当前视野利用率仅 {N(fovUtilizationPct, 1)}%，可旋转相机方向或考虑多相机拼接"
                : null,
        });
        formulas.Add(new FormulaEntry
        {
            Id = "sol-wd",
            Name = "核算工作距离 WD",
            Expression = lens.LensType == LensType.Telecentric ? "WD = WD_fixed" : "WD = f · (1 + 1/M)",
            Substituted = lens.LensType == LensType.Telecentric
                ? $"{Raw(lens.FixedWorkingDistanceMm ?? 0)}"
                : $"{Raw(lens.FocalLengthMm)} × (1 + 1/{N(magnification, 4)})",
            Result = $"{N(actualWdMm, 1)}",
            Unit = "mm",
            Basis = lens.LensType == LensType.Telecentric
                ? "双远心镜头由光学结构决定固定工作距离（典型允许 ±2~5% 调焦）"
                : "薄透镜物距关系 u = f(1 + 1/M)，低于 MOD 时叠加接圈 ΔL = f·ΔM",
            Boundary = lens.LensType == LensType.Telecentric
                ? "WD 不可随意大幅调整，安装机架必须按标称 WD 预留"
                : "M ≤ 0.3 时估算误差 < 8%；若 M > 0.3 或长焦厚透镜，实际前镜片到工件距离需查镜头原厂图",
            BoundaryStatus = thinLensMagWarn ? CheckStatus.Warn : CheckStatus.Pass,
            BoundaryWarning = thinLensMagWarn
                ? $"大倍率 M={N(magnification, 3)}x 处于薄透镜误差敏感区，请核对镜头前镜面实际 WD"
                : null,
            Note = extensionTubeMm > 0.3
                ? $"低于 MOD({Raw(lens.MinWorkingDistanceMm)}mm)，已补 {N(extensionTubeMm, 1)}mm 接圈"
                : $"系统总栈高 {N(totalStackHeightMm, 0)}mm",
        });
        formulas.Add(new FormulaEntry
        {
            Id = "sol-res",
            Name = "实际单像素精度",
            Expression = "Res_actual = FOV_actual / R_cam",
            Substituted = $"{N(actualFovXMm, 1)} / {(isLine ? camera.ResolutionX : resLong)}",
            Result = $"{N(actualPixelResMm, 4)}",
            Unit = "mm/px",
            Basis = "单像素对应的物理物方尺寸，是缺陷检测与亚像素测量的基础分辨率",
            Boundary = "实际可分辨细节还受镜头 MTF 与衍射制约，不能把单像素精度直接等同于最终测量公差",
            BoundaryStatus = lensResOk ? CheckStatus.Pass : CheckStatus.Warn,
            BoundaryWarning = lensResOk
                ? null
                : $"镜头标称解析力 ({Raw(lens.ResolutionClassMp)}MP) 低于相机像素，边缘分辨率会打折",
        });
        formulas.Add(new FormulaEntry
        {
            Id = "sol-dof",
            Name = "核算景深 DoF",
            Expression = lens.LensType == LensType.Telecentric
                ? "DoF = 2 · F# · (2p) / M²"
                : "DoF = 2 · F# · (2p) · (M+1) / M²",
            Substituted = $"F{Raw(effectiveFNumber)}, p={Raw(camera.PixelSizeUm)}µm, M={N(magnification, 4)}",
            Result = $"{N(dofMm, 2)}",
            Unit = "mm",
            Basis = "取 2 倍真实像元尺寸作为允许弥散圆，严于传统人眼摄影标准",
            Boundary = $"需同时满足艾里斑 d_Airy({N(airyDiskUm, 1)}µm) ≤ 2.4×像元 ({N(camera.PixelSizeUm * 2.4, 1)}µm)",
            BoundaryStatus = diffWarn || !dofOk ? CheckStatus.Warn : CheckStatus.Pass,
            BoundaryWarning = !dofOk
                ? $"景深不足以覆盖 ΔH={Raw(req.WorkpieceHeightDiffMm)}mm"
                : diffWarn
                    ? "小光圈衍射已开始限制实际清晰度"
                    : null,
        });
        formulas.Add(new FormulaEntry
        {
            Id = "sol-illum",
            Name = "相对进光量指数 E_rel",
            Expression = "E_rel ∝ (t_exp · p² · η_filter · G_strobe · P) / (F#² · d^1.6)",
            Substituted = $"{N(illumination.ExposureUs, 1)}µs, p={Raw(camera.PixelSizeUm)}µm, η={Raw(illumination.FilterTransmittance)}, F{Raw(effectiveFNumber)}",
            Result = $"{N(illumination.RelativeExposureIndex, 1)}",
            Unit = "(基准100)",
            Basis = "归一化至 1000µs / F5.6 / 3.45µm / 15W @ 100mm 无滤片工况，用于预警暗噪风险",
            Boundary = "E_rel ≥ 35 充裕，12~35 临界，＜12 易欠曝；深色吸光橡胶/碳纤维工件需再乘 0.2~0.3 反射率系数",
            BoundaryStatus = illumination.Status,
            BoundaryWarning = illumination.Status != CheckStatus.Pass ? illumination.Summary : null,
        });
        formulas.Add(new FormulaEntry
        {
            Id = "sol-bw",
            Name = "接口传输带宽",
            Expression = isLine ? "BW = Rx · Bpp · f_line" : "BW = Rx · Ry · Bpp · FPS",
            Substituted = isLine
                ? $"{camera.ResolutionX} × {Raw(bytesPerPx)}B × {N(effectiveLineRateKhz ?? 0, 1)}kHz"
                : $"{camera.ResolutionX}×{camera.ResolutionY} × {Raw(bytesPerPx)}B × {N(calc.RequiredFps * (lightingRec.SecondaryType is not null ? 2 : 1), 1)}fps",
            Result = $"{N(bandwidthMBps, 1)} / {Raw(interfaceMaxMBps)}",
            Unit = "MB/s",
            Basis = "按工业总线有效持续吞吐上限（扣除协议开销：GigE 115MB/s、USB3 380MB/s、10GigE 1100MB/s）核算",
            Boundary = "建议单通道持续带宽占用 ≤ 80%，多台 GigE 相机严禁共用普通千兆交换机上联口",
            BoundaryStatus = bandwidthUtilizationPct > 88 ? CheckStatus.Warn : CheckStatus.Pass,
            BoundaryWarning = bandwidthUtilizationPct > 88 ? $"带宽占用达 {N(bandwidthUtilizationPct, 0)}%，存在丢帧风险" : null,
            Note = $"带宽利用率 {N(bandwidthUtilizationPct, 1)}%",
        });

        return new CandidateEvaluation
        {
            Tier = tier,
            TierLabel = tierLabel,
            SummaryTag = summaryTag,
            Score = score,
            Camera = camera,
            Lens = lens,
            Light = light,
            SecondaryLight = secondaryLight,
            CameraCount = cameraCount,
            Accessories = accessories,
            Bom = bom,
            TotalPriceCny = totalPriceCny,
            Metrics = metrics,
            Illumination = illumination,
            ErrorBudget = errorBudget,
            Checks = checks,
            PassCount = passCount,
            WarnCount = warnCount,
            FailCount = failCount,
            Formulas = formulas,
        };
    }

    public static IReadOnlyList<CandidateEvaluation> GenerateSolutions(
        Requirement req,
        OpticalCalculation calc,
        LightingRecommendation lightingRec,
        HardwareCatalog catalog,
        LockedHardware? locked = null)
    {
        locked ??= new LockedHardware();
        var isLine = req.AcquisitionMode == AcquisitionMode.LineScan;

        var candidateCameras = catalog.Cameras
            .Where(c => isLine ? c.SensorType == SensorKind.Line : c.SensorType == SensorKind.Area)
            .ToList();
        if (locked.CameraId is not null)
        {
            var lockedCam = catalog.Cameras.FirstOrDefault(c => c.Id == locked.CameraId);
            if (lockedCam is not null) candidateCameras = [lockedCam];
        }
        else if (req.NeedColorInfo)
        {
            var colorCams = candidateCameras.Where(c => c.ColorType == ColorType.Color).ToList();
            if (colorCams.Count > 0) candidateCameras = colorCams;
        }
        else
        {
            var monoCams = candidateCameras.Where(c => c.ColorType == ColorType.Mono).ToList();
            if (monoCams.Count > 0) candidateCameras = monoCams;
        }

        var candidateLenses = catalog.Lenses.ToList();
        if (locked.LensId is not null)
        {
            var lockedLens = catalog.Lenses.FirstOrDefault(l => l.Id == locked.LensId);
            if (lockedLens is not null) candidateLenses = [lockedLens];
        }
        else if (isLine)
        {
            candidateLenses = catalog.Lenses.Where(l => l.LensType == LensType.Fa && l.MaxImageCircleMm >= 28).ToList();
        }
        else if (req.RequireTelecentric)
        {
            var tc = catalog.Lenses.Where(l => l.LensType == LensType.Telecentric).ToList();
            if (tc.Count > 0) candidateLenses = tc;
        }

        var chosenLight = PickBestLight(catalog.Lights, lightingRec, locked.LightId);
        var secondaryLight = lightingRec.SecondaryType is not null
            ? PickLightByType(catalog.Lights, lightingRec.SecondaryType.Value, lightingRec.Color, lightingRec.RecommendedLightSizeMm, true)
            : null;

        var allCandidates = new List<CandidateEvaluation>();
        foreach (var cam in candidateCameras)
        {
            foreach (var lens in candidateLenses)
            {
                if (locked.LensId is null && locked.CameraId is null)
                {
                    var diag = isLine
                        ? cam.SensorWidthMm
                        : Math.Sqrt(cam.SensorWidthMm * cam.SensorWidthMm + cam.SensorHeightMm * cam.SensorHeightMm);
                    if (lens.MaxImageCircleMm < diag * 0.72) continue;
                    if (!CanMountWithAdapter(cam.Mount, lens.Mount)) continue;
                }
                var ev = EvaluateCandidate(req, calc, lightingRec, cam, lens, chosenLight, SolutionTier.Recommended, "均衡推荐", "综合最优", secondaryLight);
                allCandidates.Add(ev);
            }
        }

        if (allCandidates.Count == 0)
        {
            var fallbackCam = candidateCameras.Count > 0 ? candidateCameras[0] : catalog.Cameras[0];
            var fallbackLens = candidateLenses.Count > 0 ? candidateLenses[0] : catalog.Lenses[0];
            return
            [
                EvaluateCandidate(req, calc, lightingRec, fallbackCam, fallbackLens, chosenLight, SolutionTier.Recommended, "均衡推荐", "保底匹配", secondaryLight),
            ];
        }

        if (locked.CameraId is not null && locked.LensId is not null)
        {
            return
            [
                allCandidates[0] with
                {
                    Tier = SolutionTier.Custom,
                    TierLabel = "已锁定配置",
                    SummaryTag = "手动锁定器件重算",
                },
            ];
        }

        var byQuality = allCandidates
            .OrderBy(a => a.FailCount)
            .ThenByDescending(a => a.Score)
            .ThenBy(a => a.TotalPriceCny)
            .ToList();

        var bestFailFloor = byQuality[0].FailCount;
        var viable = allCandidates.Where(c => c.FailCount <= bestFailFloor + 1).ToList();

        var recommendedBase = byQuality[0];

        var economyPool = viable
            .Where(c => c.FailCount <= bestFailFloor)
            .OrderBy(c => c.TotalPriceCny)
            .ThenByDescending(c => c.Score)
            .ToList();
        var economyBase =
            economyPool.FirstOrDefault(c => c.Camera.Id != recommendedBase.Camera.Id || c.Lens.Id != recommendedBase.Lens.Id)
            ?? economyPool.FirstOrDefault()
            ?? recommendedBase;

        var precisionPool = viable
            .OrderBy(c => c.FailCount)
            .ThenBy(c =>
            {
                var tcBonus = calc.RecommendTelecentric && c.Lens.LensType == LensType.Telecentric ? -0.35 : 0;
                return c.Metrics.ActualPixelResMm * (1 + tcBonus);
            })
            .ThenByDescending(c => c.Score)
            .ToList();
        var precisionBase =
            precisionPool.FirstOrDefault(c =>
                (c.Camera.Id != recommendedBase.Camera.Id || c.Lens.Id != recommendedBase.Lens.Id) &&
                (c.Camera.Id != economyBase.Camera.Id || c.Lens.Id != economyBase.Lens.Id))
            ?? precisionPool.FirstOrDefault(c => c.Camera.Id != recommendedBase.Camera.Id || c.Lens.Id != recommendedBase.Lens.Id)
            ?? recommendedBase;

        var tiers = new List<CandidateEvaluation>
        {
            economyBase with { Tier = SolutionTier.Economy, TierLabel = "经济实用型", SummaryTag = "成本优先 · 满足核心指标" },
            recommendedBase with { Tier = SolutionTier.Recommended, TierLabel = "均衡推荐型", SummaryTag = "综合评分最高 · 工程均衡" },
            precisionBase with { Tier = SolutionTier.Precision, TierLabel = "高精度裕量型", SummaryTag = "更高解析力与像质裕量" },
        };

        var unique = new List<CandidateEvaluation>();
        var seen = new HashSet<string>();
        foreach (var t in tiers)
        {
            var key = $"{t.Camera.Id}|{t.Lens.Id}|{t.Light.Id}";
            if (seen.Add(key))
            {
                unique.Add(t);
            }
        }
        if (unique.Count == 1 && (locked.CameraId is not null || locked.LensId is not null))
        {
            unique[0] = unique[0] with { TierLabel = "锁定重算方案", SummaryTag = "基于已锁定器件自动匹配" };
        }
        return unique;
    }
}
