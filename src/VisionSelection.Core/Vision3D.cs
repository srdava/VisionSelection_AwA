using static VisionSelection.Core.Format;

namespace VisionSelection.Core;

/// <summary>3D 视觉选型模块（Beta）：3D 线激光轮廓仪与 3D 结构光面阵双技术路线核算。</summary>
public static class Vision3D
{
    public static Solution3DEvaluation Evaluate3DSensor(
        Requirement3D req,
        Sensor3DSpec sensor,
        SolutionTier tier,
        string tierLabel)
    {
        var isLaser = sensor.Technology == Technology3D.LaserProfiler;
        var targetFovX = req.ScanWidthXMm * 1.08;

        // Multi-head X stitching for laser profilers if single FOV_ref is narrower than scan width
        var sensorCount =
            isLaser && sensor.FovRefMm < targetFovX
                ? Math.Min(3, (int)Math.Ceiling(targetFovX / (sensor.FovRefMm * 0.9)))
                : 1;
        var totalFovXMm =
            sensorCount > 1 ? Round(sensor.FovRefMm * sensorCount * 0.92, 1) : sensor.FovRefMm;

        var actualXPitchMm = Round(sensor.FovRefMm / sensor.ProfilePointsX, 4);

        double? requiredScanRateHz = null;
        double actualYPitchMm;
        double totalAcqTimeSec;

        if (isLaser)
        {
            var speed = Math.Max(1, req.LineSpeedMmPerSec);
            requiredScanRateHz = Round(speed / Math.Max(0.005, req.TargetXYPitchMm), 0);
            var effectiveRate = Math.Min(sensor.MaxScanRateHz ?? 4000, Math.Max(100, requiredScanRateHz.Value));
            actualYPitchMm = Round(speed / effectiveRate, 4);
            totalAcqTimeSec = Round(req.ScanLengthYMm / speed, 2);
        }
        else
        {
            actualYPitchMm = Round((sensor.FovYMm ?? sensor.FovRefMm * 0.75) / (sensor.PointsY ?? 1200), 4);
            totalAcqTimeSec = Round((sensor.AcqTimeMs ?? 450) / 1000, 2);
        }

        var zRepeatabilityMm = Round(sensor.ZRepeatabilityUm / 1000, 5);
        var zSafetyRatio = Round(req.ZToleranceMm / Math.Max(1e-6, zRepeatabilityMm), 1);

        // Triangulation occlusion shadow length: L = h_step * tan(alpha)
        var rad = (sensor.TriangulationAngleDeg * Math.PI) / 180;
        var shadowLengthMm = Round(req.StepHeightMm * Math.Tan(rad), 2);
        var minClearanceWdMm = Round(sensor.ReferenceDistanceMm - sensor.MeasurementRangeZMm / 2, 1);
        var totalStackHeightMm = Round(sensor.ReferenceDistanceMm + sensor.BodyHeightMm, 1);

        var checks = new List<EngineeringCheck>();

        // 1. Z Repeatability vs Tolerance (industrial rule: Z_repeatability <= tol / 5)
        checks.Add(new EngineeringCheck
        {
            Id = "3d-z-tol",
            Category = "error_budget",
            Title = "Z 轴重复精度与公差裕量",
            Status = zSafetyRatio >= 5 ? CheckStatus.Pass : zSafetyRatio >= 2.5 ? CheckStatus.Warn : CheckStatus.Fail,
            Actual = $"{Raw(sensor.ZRepeatabilityUm)} µm (裕量 {N(zSafetyRatio, 1)}×)",
            Target = $"≤ {N((req.ZToleranceMm * 1000) / 5, 1)} µm (公差 1/5)",
            Detail = zSafetyRatio >= 5
                ? "Z 轴重复精度远优于公差要求（≥5倍安全裕量），满足稳定 GR&R 量产"
                : zSafetyRatio >= 2.5
                    ? "Z 轴重复精度处于公差 1/5~1/2.5 临界区，建议启用多次平均滤波或升级高精度头"
                    : $"Z 轴重复精度不足以支撑 ±{Raw(req.ZToleranceMm)}mm 公差要求",
            Suggestion = zSafetyRatio < 5 ? "请选用更高精度的蓝光微米级传感器（如 ≤1µm 档位）" : null,
        });

        // 2. Z Measurement Range (MR)
        var mrOk = sensor.MeasurementRangeZMm >= req.HeightRangeZMm * 1.15;
        checks.Add(new EngineeringCheck
        {
            Id = "3d-mr",
            Category = "dof",
            Title = "Z 轴量程 (MR) 覆盖校核",
            Status = mrOk ? CheckStatus.Pass : sensor.MeasurementRangeZMm >= req.HeightRangeZMm ? CheckStatus.Warn : CheckStatus.Fail,
            Actual = $"MR {Raw(sensor.MeasurementRangeZMm)} mm",
            Target = $"≥ {N(req.HeightRangeZMm * 1.15, 1)} mm (含余量)",
            Detail = mrOk
                ? $"传感器 Z 量程充裕覆盖工件 {Raw(req.HeightRangeZMm)}mm 高度起伏"
                : "Z 量程偏紧，工件超量程点将出现无效点云缺失",
            Suggestion = !mrOk ? "建议选用更大 Z 轴量程型号或严格控制来料 Z 向定位基准" : null,
        });

        // 3. X/Y Point Spacing & FOV Coverage
        var fovOk =
            totalFovXMm >= req.ScanWidthXMm * 1.02 &&
            (isLaser || (sensor.FovYMm ?? 0) >= req.ScanLengthYMm * 1.02);
        var xyOk =
            actualXPitchMm <= req.TargetXYPitchMm * 1.15 && actualYPitchMm <= req.TargetXYPitchMm * 1.15;
        checks.Add(new EngineeringCheck
        {
            Id = "3d-xy",
            Category = "resolution",
            Title = "X/Y 点云间距与幅宽覆盖",
            Status = !fovOk ? CheckStatus.Fail : !xyOk ? CheckStatus.Warn : CheckStatus.Pass,
            Actual = $"FOV {N(totalFovXMm, 1)}mm · ΔX={N(actualXPitchMm, 4)} / ΔY={N(actualYPitchMm, 4)}mm",
            Target = $"≥ {Raw(req.ScanWidthXMm)}mm · ≤ {Raw(req.TargetXYPitchMm)}mm",
            Detail = !fovOk
                ? "单头视场小于目标幅宽/长度，边缘点云将被裁切"
                : sensorCount > 1
                    ? $"需 {sensorCount} 台 3D 线激光横向拼接（含 8% 重叠标定区）覆盖全幅宽"
                    : xyOk
                        ? "单头完全覆盖目标区域且 X/Y 点云密度达标"
                        : "点云间距略粗于目标，微小局部特征可能采样不足",
            Suggestion = !xyOk ? "可选用 3200/4192 点更高横向点数型号或适当降低扫描速度" : null,
        });

        // 4. Scan Rate / Cycle Time
        if (isLaser)
        {
            var maxHz = sensor.MaxScanRateHz ?? 4000;
            var rateOk = (requiredScanRateHz ?? 0) <= maxHz;
            checks.Add(new EngineeringCheck
            {
                Id = "3d-rate",
                Category = "motion",
                Title = "线激光扫描帧频与节拍",
                Status = !rateOk ? CheckStatus.Fail : totalAcqTimeSec > req.CycleTimeSec ? CheckStatus.Warn : CheckStatus.Pass,
                Actual = $"需 {N(requiredScanRateHz ?? 0, 0)} Hz / 上限 {Raw(maxHz)} Hz · 扫完 {N(totalAcqTimeSec, 2)}s",
                Target = $"≤ {Raw(maxHz)} Hz · CT ≤ {Raw(req.CycleTimeSec)}s",
                Detail = !rateOk
                    ? $"在 {Raw(req.LineSpeedMmPerSec)}mm/s 速度下满足 {Raw(req.TargetXYPitchMm)}mm 行距需 {N(requiredScanRateHz ?? 0, 0)}Hz，超出满幅帧频"
                    : "扫描帧频与产线速度匹配良好，需配置编码器实现等间距触发",
                Suggestion = !rateOk ? "可缩小 Z 轴 ROI 测量窗口提升帧频，或选用 10~16kHz 高速型号" : null,
            });
        }
        else
        {
            var movingErr = req.LineSpeedMmPerSec > 0;
            var ctOk = totalAcqTimeSec <= req.CycleTimeSec * 0.65;
            checks.Add(new EngineeringCheck
            {
                Id = "3d-rate",
                Category = "motion",
                Title = "结构光采集耗时与运动限制",
                Status = movingErr ? CheckStatus.Fail : !ctOk ? CheckStatus.Warn : CheckStatus.Pass,
                Actual = $"采图 {Raw(sensor.AcqTimeMs ?? 0)}ms · 线速 {Raw(req.LineSpeedMmPerSec)}mm/s",
                Target = $"静止拍照 · 耗时 ≤ {N(req.CycleTimeSec * 650, 0)}ms",
                Detail = movingErr
                    ? "结构光需投射多幅编码条纹，工件连续运动会产生严重条纹相位错位"
                    : ctOk
                        ? "单次结构光点云采集耗时满足节拍要求"
                        : "采图耗时占节拍比例较高，需预留算法处理时间",
                Suggestion = movingErr ? "连续运动产线请切换「3D 线激光轮廓仪」或改为停顿拍照" : null,
            });
        }

        // 5. Laser Triangulation Occlusion Blind Zone
        var occlusionRatio = req.GrooveWidthMm > 0 ? shadowLengthMm / req.GrooveWidthMm : 0;
        checks.Add(new EngineeringCheck
        {
            Id = "3d-occlusion",
            Category = "boundary",
            Title = "三角法遮挡阴影盲区评估",
            Status = occlusionRatio >= 0.75 ? CheckStatus.Fail : occlusionRatio >= 0.4 ? CheckStatus.Warn : CheckStatus.Pass,
            Actual = $"盲区 {N(shadowLengthMm, 2)}mm (α={Raw(sensor.TriangulationAngleDeg)}° · 占槽宽 {PctInt(occlusionRatio)}%)",
            Target = $"盲区 < 槽宽 40% ({N(req.GrooveWidthMm * 0.4, 2)}mm)",
            Detail = occlusionRatio >= 0.75
                ? $"深槽/高密 Pin 针 ({Raw(req.StepHeightMm)}mm 高 / {Raw(req.GrooveWidthMm)}mm 宽) 激光遮挡严重，槽底将大面积丢点"
                : occlusionRatio >= 0.4
                    ? $"存在局部单侧阴影盲区 ({N(shadowLengthMm, 2)}mm)，需调整传感器安装方向使激光线沿槽道方向或双头对射"
                    : "台阶/凹槽遮挡盲区较小，点云完整性良好",
            Suggestion = occlusionRatio >= 0.4 ? "建议旋转扫描方向避开遮挡，或采用双接收光学头 / 光谱共焦方案" : null,
        });

        // 6. Wavelength & Surface Material Boundary
        var matStatus = CheckStatus.Pass;
        var matDetail = $"{sensor.LightLabel}与目标表面材质匹配良好";
        string? matSug = null;
        if (req.Surface == Surface3D.TransparentMirror)
        {
            matStatus = CheckStatus.Warn;
            matDetail = "透明玻璃/镜面易触发激光穿透与二次反射噪点（Beta 重要边界提示）";
            matSug = "强烈建议现场实测或改用光谱共焦传感器 / 白光干涉仪";
        }
        else if (req.Surface == Surface3D.MetalReflective && sensor.WavelengthNm >= 600)
        {
            matStatus = CheckStatus.Warn;
            matDetail = "金属高反光/焊点使用 650nm 红光易出现多重反射鬼影与散斑噪点";
            matSug = "金属高反光与焊缝优先选用 405nm 蓝紫光 3D 线激光";
        }
        else if (req.Surface == Surface3D.DarkRubber)
        {
            matDetail = "深黑吸光材质激光反射率低，建议开启 HDR 多次曝光与高功率激光档位";
        }
        checks.Add(new EngineeringCheck
        {
            Id = "3d-surface",
            Category = "lighting",
            Title = "激光波长与表面材质适配",
            Status = matStatus,
            Actual = $"{sensor.LightLabel}",
            Target = req.Surface == Surface3D.MetalReflective ? "优先 405nm 蓝光" : "常规激光/结构光",
            Detail = matDetail,
            Suggestion = matSug,
        });

        // 7. Install Height Space Check
        var heightOk = req.MaxInstallHeightMm <= 0 || totalStackHeightMm <= req.MaxInstallHeightMm * 1.02;
        checks.Add(new EngineeringCheck
        {
            Id = "3d-space",
            Category = "space",
            Title = "基准距离与安装总高校核",
            Status = heightOk ? CheckStatus.Pass : CheckStatus.Fail,
            Actual = $"CD {Raw(sensor.ReferenceDistanceMm)}mm · 总高 {N(totalStackHeightMm, 1)}mm",
            Target = req.MaxInstallHeightMm > 0 ? $"总高 ≤ {Raw(req.MaxInstallHeightMm)}mm" : "空间不限",
            Detail = heightOk
                ? $"安装总高处于机台允许范围内（最近防撞净空 {N(minClearanceWdMm, 1)}mm）"
                : $"总安装高度 ({N(totalStackHeightMm, 1)}mm) 超出机台限高 ({Raw(req.MaxInstallHeightMm)}mm)",
            Suggestion = !heightOk ? "请选用更短基准距离 CD 的型号或抬高机架横梁" : null,
        });

        var passCount = checks.Count(c => c.Status == CheckStatus.Pass);
        var warnCount = checks.Count(c => c.Status == CheckStatus.Warn);
        var failCount = checks.Count(c => c.Status == CheckStatus.Fail);

        // Build 3D BOM
        var bom = new List<BomLineItem>
        {
            new()
            {
                Category = isLaser ? "3D 线激光传感器" : "3D 结构光相机",
                Brand = sensor.Brand,
                Model = sensor.Model,
                SpecSummary = $"{sensor.LightLabel} · {sensor.ProfilePointsX}点 · FOV {Raw(sensor.FovRefMm)}mm · MR {Raw(sensor.MeasurementRangeZMm)}mm · Z重复 {Raw(sensor.ZRepeatabilityUm)}µm",
                Quantity = sensorCount,
                UnitPriceCny = sensor.PriceCny,
                SubtotalCny = sensor.PriceCny * sensorCount,
                Note = sensorCount > 1 ? $"{sensorCount}头拼接同步扫描" : null,
            },
        };
        if (sensor.Interface == Sensor3DInterface.Controller)
        {
            bom.Add(new BomLineItem
            {
                Category = "3D 专用控制器",
                Brand = sensor.Brand,
                Model = "LJ-X8000A 高速控制器 (参考配套)",
                SpecSummary = "支持 16kHz 点云实时重构与多头同步",
                Quantity = 1,
                UnitPriceCny = 28000,
                SubtotalCny = 28000,
            });
        }
        if (isLaser)
        {
            bom.Add(new BomLineItem
            {
                Category = "同步触发附件",
                Brand = "工业标准",
                Model = "高精度增量编码器 + 差分同步电缆套装",
                SpecSummary = "消除传送带/模组加减速造成的 Y 向点云拉伸",
                Quantity = 1,
                UnitPriceCny = 1200,
                SubtotalCny = 1200,
            });
        }
        bom.Add(new BomLineItem
        {
            Category = "标定与支架",
            Brand = "工业标准",
            Model = isLaser ? "3D 阶梯块标定治具 + 重载微调安装架" : "3D 圆点标定板 + 刚性安装支架",
            SpecSummary = "保障 Z 向高度基准溯源与防震动刚性",
            Quantity = 1,
            UnitPriceCny = isLaser ? 1800 : 1500,
            SubtotalCny = isLaser ? 1800 : 1500,
        });

        var totalPriceCny = bom.Sum(i => i.SubtotalCny);

        var score = 100.0;
        score -= failCount * 24;
        score -= warnCount * 6;
        if (zSafetyRatio >= 8) score += 4;
        if (sensorCount > 1) score -= (sensorCount - 1) * 6;
        score = Clamp(Math.Floor(score + 0.5), 15, 99);

        var formulas = new List<FormulaEntry>
        {
            new()
            {
                Id = "3d-f-xpitch",
                Name = "X 方向点云间距",
                Expression = "ΔX = FOV_ref / Points_X",
                Substituted = $"{Raw(sensor.FovRefMm)} / {sensor.ProfilePointsX}",
                Result = $"{N(actualXPitchMm, 4)}",
                Unit = "mm/pt",
                Basis = "由基准距离 CD 处激光线有效幅宽与单轮廓传感器横向像素数决定",
                Boundary = "近端 FOV 较窄点更密、远端 FOV 较宽点略疏（梯形测量空间）",
                BoundaryStatus = actualXPitchMm <= req.TargetXYPitchMm * 1.15 ? CheckStatus.Pass : CheckStatus.Warn,
            },
            new()
            {
                Id = "3d-f-ypitch",
                Name = isLaser ? "Y 方向扫描帧频需求" : "结构光纵向分辨率",
                Expression = isLaser ? "f_scan = v / ΔY_target" : "ΔY = FOV_Y / Points_Y",
                Substituted = isLaser
                    ? $"{Raw(req.LineSpeedMmPerSec)} / {Raw(req.TargetXYPitchMm)}"
                    : $"{Raw(sensor.FovYMm ?? 0)} / {sensor.PointsY ?? 1200}",
                Result = isLaser ? $"{N(requiredScanRateHz ?? 0, 0)}" : $"{N(actualYPitchMm, 4)}",
                Unit = isLaser ? "Hz" : "mm/pt",
                Basis = isLaser
                    ? "保证运动方向相邻两条激光轮廓间距达到目标点云密度"
                    : "单帧 3D 点云纵向采样间距",
                Boundary = isLaser
                    ? $"不可超出满幅扫描上限 ({Raw(sensor.MaxScanRateHz ?? 0)}Hz)，或需裁切 Z 轴 ROI 提频"
                    : "结构光要求采图期间工件严格静止",
                BoundaryStatus = isLaser && (requiredScanRateHz ?? 0) > (sensor.MaxScanRateHz ?? 4000)
                    ? CheckStatus.Fail
                    : CheckStatus.Pass,
            },
            new()
            {
                Id = "3d-f-z",
                Name = "Z 轴精度裕量比",
                Expression = "Ratio_Z = Tol_Z / Z_repeatability",
                Substituted = $"{N(req.ZToleranceMm * 1000, 1)}µm / {Raw(sensor.ZRepeatabilityUm)}µm",
                Result = $"{N(zSafetyRatio, 1)}",
                Unit = "×",
                Basis = "工业 3D 量产 GR&R 经验要求传感器重复精度优于公差的 1/5 (Ratio ≥ 5×)",
                Boundary = "标称重复精度通常在白色哑光标准块上测得，高反光/黑胶件实测会劣化 1.5~3×",
                BoundaryStatus = zSafetyRatio >= 5 ? CheckStatus.Pass : zSafetyRatio >= 2.5 ? CheckStatus.Warn : CheckStatus.Fail,
                BoundaryWarning = zSafetyRatio < 5 ? "实际高反光/吸光工况下安全裕量不足，建议留足 5× 以上余量" : null,
            },
            new()
            {
                Id = "3d-f-shadow",
                Name = "激光三角法遮挡阴影盲区",
                Expression = "L_shadow = h_step · tan(α)",
                Substituted = $"{Raw(req.StepHeightMm)} × tan({Raw(sensor.TriangulationAngleDeg)}°)",
                Result = $"{N(shadowLengthMm, 2)}",
                Unit = "mm",
                Basis = "激光发射轴与相机接收轴存在三角夹角 α，高台阶会在单侧形成接收镜头看不见的盲区",
                Boundary = "要求单侧盲区 < 凹槽宽度 40%；大深宽比微孔/窄缝不适用常规三角法",
                BoundaryStatus = occlusionRatio >= 0.75 ? CheckStatus.Fail : occlusionRatio >= 0.4 ? CheckStatus.Warn : CheckStatus.Pass,
                BoundaryWarning = occlusionRatio >= 0.4 ? $"盲区占槽宽 {PctInt(occlusionRatio)}%，槽底存在丢点风险" : null,
            },
        };

        return new Solution3DEvaluation
        {
            Tier = tier,
            TierLabel = tierLabel,
            Score = score,
            Sensor = sensor,
            SensorCount = sensorCount,
            Metrics = new Solution3DMetrics
            {
                ActualXPitchMm = actualXPitchMm,
                ActualYPitchMm = actualYPitchMm,
                RequiredScanRateHz = requiredScanRateHz,
                ZRepeatabilityMm = zRepeatabilityMm,
                ZSafetyRatio = zSafetyRatio,
                ShadowLengthMm = shadowLengthMm,
                MinClearanceWdMm = minClearanceWdMm,
                TotalStackHeightMm = totalStackHeightMm,
                TotalFovXMm = totalFovXMm,
                TotalAcqTimeSec = totalAcqTimeSec,
            },
            Bom = bom,
            TotalPriceCny = totalPriceCny,
            Checks = checks,
            PassCount = passCount,
            WarnCount = warnCount,
            FailCount = failCount,
            Formulas = formulas,
        };
    }

    public static IReadOnlyList<Solution3DEvaluation> Generate3DSolutions(
        Requirement3D req,
        IReadOnlyList<Sensor3DSpec>? sensors = null)
    {
        sensors ??= CatalogData.Default3DSensors;
        var pool = sensors.Where(s => s.Technology == req.Technology).ToList();
        var candidates = (pool.Count > 0 ? pool : sensors.ToList())
            .Select(s => Evaluate3DSensor(req, s, SolutionTier.Recommended, "均衡推荐"))
            .ToList();

        var byScore = candidates
            .OrderBy(a => a.FailCount)
            .ThenByDescending(a => a.Score)
            .ThenBy(a => a.TotalPriceCny)
            .ToList();

        var bestFail = byScore[0].FailCount;
        var recommended = byScore[0] with { Tier = SolutionTier.Recommended, TierLabel = "均衡推荐型" };

        var econPool = candidates
            .Where(c => c.FailCount <= bestFail + 1)
            .OrderBy(c => c.TotalPriceCny)
            .ThenByDescending(c => c.Score)
            .ToList();
        var economyBase = econPool.FirstOrDefault(c => c.Sensor.Id != recommended.Sensor.Id) ?? econPool.FirstOrDefault() ?? recommended;
        var economy = economyBase with { Tier = SolutionTier.Economy, TierLabel = "经济实用型" };

        var precPool = candidates
            .OrderBy(c => c.FailCount)
            .ThenBy(c => c.Sensor.ZRepeatabilityUm)
            .ThenBy(c => c.Metrics.ActualXPitchMm)
            .ToList();
        var precBase =
            precPool.FirstOrDefault(c => c.Sensor.Id != recommended.Sensor.Id && c.Sensor.Id != economy.Sensor.Id)
            ?? precPool.FirstOrDefault(c => c.Sensor.Id != recommended.Sensor.Id)
            ?? recommended;
        var precision = precBase with { Tier = SolutionTier.Precision, TierLabel = "高精度旗舰型" };

        var unique = new List<Solution3DEvaluation>();
        var seen = new HashSet<string>();
        foreach (var item in new[] { economy, recommended, precision })
        {
            if (seen.Add(item.Sensor.Id)) unique.Add(item);
        }
        return unique;
    }

    public static string Format3DMarkdownReport(Requirement3D req, Solution3DEvaluation sol)
    {
        var lines = new List<string>
        {
            "# 3D 视觉方案选型评估报告 (Beta)",
            "",
            "> ⚠️ 当前 3D 选型模块处于 **Beta 测试版**，型号参数与价格为参考值，高反光/透明件及深槽遮挡请务必结合原厂打样验证。",
            "",
            "## 1. 3D 检测需求",
            $"- **技术路线**：{Presets.Technology3DLabels[req.Technology]}",
            $"- **应用场景**：{Presets.Application3DLabels[req.Application]}",
            $"- **测量区域**：X={Raw(req.ScanWidthXMm)}mm × Y={Raw(req.ScanLengthYMm)}mm × Z量程={Raw(req.HeightRangeZMm)}mm",
            $"- **精度与节拍**：Z 公差 ±{Raw(req.ZToleranceMm)}mm · 目标点距 {Raw(req.TargetXYPitchMm)}mm · 节拍 {Raw(req.CycleTimeSec)}s{(req.LineSpeedMmPerSec > 0 ? $" · 线速 {Raw(req.LineSpeedMmPerSec)}mm/s" : "")}",
            $"- **遮挡特征**：台阶高 {Raw(req.StepHeightMm)}mm / 槽宽 {Raw(req.GrooveWidthMm)}mm",
            "",
            $"## 2. 推荐配置（{sol.TierLabel} · {N(sol.Score, 0)}/100 分）",
            $"- **3D 传感器**：{sol.Sensor.Brand} `{sol.Sensor.Model}` × {sol.SensorCount}",
            $"- **光学参数**：{sol.Sensor.LightLabel} · 基准距 CD {Raw(sol.Sensor.ReferenceDistanceMm)}mm · 量程 MR {Raw(sol.Sensor.MeasurementRangeZMm)}mm · 视野 {Raw(sol.Sensor.FovNearMm)}~{Raw(sol.Sensor.FovFarMm)}mm",
            $"- **核算能力**：ΔX={N(sol.Metrics.ActualXPitchMm, 4)}mm · ΔY={N(sol.Metrics.ActualYPitchMm, 4)}mm · Z重复 {Raw(sol.Sensor.ZRepeatabilityUm)}µm ({N(sol.Metrics.ZSafetyRatio, 1)}×裕量) · 单侧遮挡盲区 {N(sol.Metrics.ShadowLengthMm, 2)}mm",
            $"- **预估参考预算**：¥{Money(sol.TotalPriceCny)}",
            "",
            "## 3. 工程校核结论",
        };
        lines.AddRange(sol.Checks.Select(c =>
            $"- [{(c.Status == CheckStatus.Pass ? "通过" : c.Status == CheckStatus.Warn ? "预警" : "异常")}] **{c.Title}**：{c.Actual}（目标 {c.Target}）— {c.Detail}"));
        return string.Join("\n", lines);
    }
}
