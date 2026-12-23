using static VisionSelection.Core.Format;

namespace VisionSelection.Core;

public static class Lighting
{
    static readonly IReadOnlyDictionary<LightColor, double> ColorWavelength = new Dictionary<LightColor, double>
    {
        [LightColor.White] = 550,
        [LightColor.Red] = 630,
        [LightColor.Blue] = 465,
        [LightColor.Green] = 525,
        [LightColor.Ir] = 850,
        [LightColor.Uv] = 365,
    };

    static string Lt(LightType t) => Presets.LightTypeLabels[t];
    static string Lc(LightColor c) => Presets.LightColorLabels[c];

    public static CustomLightingConfig CreateCustomLightingFromRecommendation(LightingRecommendation rec, double defaultPowerW = 16)
    {
        return new CustomLightingConfig
        {
            PrimaryType = rec.PrimaryType,
            SecondaryType = rec.SecondaryType,
            Color = rec.Color,
            MountHeightMm = rec.PrimaryType == LightType.Backlight ? 0 : rec.RecommendedLightHeightMm,
            SizeMm = rec.RecommendedLightSizeMm,
            PowerW = rec.CustomPowerW ?? defaultPowerW,
            IrradiationAngleDeg = rec.PrimaryType switch
            {
                LightType.RingLow => 15,
                LightType.RingHigh => 60,
                LightType.Bar => 45,
                _ => 0,
            },
            UsePolarizer = rec.UsePolarizer,
            UseBandpassFilter = rec.UseBandpassFilter,
            StrobeEnabled = rec.StrobeRecommended,
        };
    }

    public static LightingRecommendation RecommendLighting(Requirement req, OpticalCalculation calc)
    {
        var constraints = req.LightingConstraints ?? new LightingConstraints();
        var bottomBlocked = constraints.BottomBlocked ?? false;
        var topSpaceTight = constraints.TopSpaceTight ?? false;
        var strongAmbientLight = constraints.StrongAmbientLight ?? false;
        var multiFeatureDualLight = constraints.MultiFeatureDualLight ?? false;
        var targetHue = constraints.TargetHue ?? TargetHue.Neutral;

        var primaryType = LightType.RingHigh;
        var alternativeTypes = new List<LightingOption>();
        var eliminatedTypes = new List<LightingOption>();
        var color = LightColor.Red;
        var usePolarizer = false;
        var useBandpassFilter = true;
        string? complementaryNote = null;
        var rationale = new List<string>();
        var riskTips = new List<string>();

        var maxFov = Math.Max(calc.FovXMm, calc.FovYMm);

        void AddAlternative(LightType type, string reason) =>
            alternativeTypes.Add(new LightingOption { Type = type, Label = Lt(type), Reason = reason });

        void AddEliminated(LightType type, string reason) =>
            eliminatedTypes.Add(new LightingOption { Type = type, Label = Lt(type), Reason = reason });

        // 1. Base optical geometry selection
        if (req.AcquisitionMode == AcquisitionMode.LineScan)
        {
            primaryType = LightType.LineBright;
            color = LightColor.White;
            useBandpassFilter = strongAmbientLight && !req.NeedColorInfo;
            rationale.Add("线阵连续扫描行频高、单行曝光极短，必须使用高聚光高亮线扫条形光（配圆柱聚光透镜）");
            if (!bottomBlocked)
            {
                AddAlternative(LightType.Backlight, "若为透明薄膜/极片边缘宽度测量，可在底部叠加线阵背光");
            }
            else
            {
                AddEliminated(LightType.Backlight, "已勾选「底部治具/传送带遮挡」，无法从下方透射打背光");
            }
            if (req.Material == SurfaceMaterial.MetalReflective || req.Material == SurfaceMaterial.Mirror)
            {
                usePolarizer = true;
                rationale.Add("金属/镜面卷材建议搭配偏振片或明暗场分时双线扫光源抑制反光饱和");
            }
        }
        else if (req.Application == ApplicationType.Measurement && req.FeatureType == FeatureType.Contour)
        {
            if (!bottomBlocked)
            {
                primaryType = LightType.Backlight;
                color = req.RequireTelecentric ? LightColor.Green : LightColor.Red;
                rationale.Add("外轮廓与孔径精密尺寸测量首选高平行度背光源，可获得最锐利的亚像素边缘梯度");
                if (req.RequireTelecentric)
                {
                    rationale.Add("绿光 (525nm) 处于工业相机 QE 峰值且与远心镜头消色差设计匹配度最高");
                }
                AddAlternative(LightType.Coaxial, "若工装局部遮挡无法全背光，光滑金属表面可改用同轴光从上方照明");
                AddAlternative(LightType.RingLow, "不透明盲孔/台阶轮廓边缘可用低角度环光提亮边缘");
            }
            else
            {
                AddEliminated(LightType.Backlight, "底部被工装/治具遮挡无法透射打光，已自动切换为上方反射轮廓照明");
                primaryType = req.Material == SurfaceMaterial.MetalReflective || req.Material == SurfaceMaterial.Mirror
                    ? LightType.Coaxial
                    : LightType.RingLow;
                color = LightColor.Blue;
                rationale.Add(primaryType == LightType.Coaxial
                    ? "受限于底部遮挡无法打背光，对平整金属轮廓改用平行同轴光提取清晰边界"
                    : "受限于底部遮挡无法打背光，改用低角度暗场环形光勾勒工件边缘轮廓");
                AddAlternative(LightType.Bar, "若边缘存在阴影死角，可用四面低角度条形光均匀补光");
            }
        }
        else if (req.Material == SurfaceMaterial.Transparent)
        {
            if (req.FeatureType == FeatureType.SurfaceScratch || req.FeatureType == FeatureType.HeightBump || bottomBlocked)
            {
                if (bottomBlocked)
                {
                    AddEliminated(LightType.Backlight, "底部遮挡无法透射，改用暗场/同轴反射方案");
                }
                primaryType = topSpaceTight ? LightType.Coaxial : LightType.RingLow;
                color = LightColor.Blue;
                if (topSpaceTight)
                {
                    AddEliminated(LightType.RingLow, "低角度环光需贴近工件 (10~40mm)，受上方机械手/限高干涉限制已改用同轴光");
                    rationale.Add("上方空间受限，采用高安装距离同轴蓝光配合黑色吸光背景检出玻璃表面微划痕");
                }
                else
                {
                    rationale.Add("透明玻璃/薄膜表面微划痕使用低角度暗场照明，正常区域透射发黑，划痕散射呈高对比亮线");
                }
                rationale.Add("短波长蓝光 (465nm) 衍射极限更小且对微小表面划痕散射灵敏度更高");
                AddAlternative(primaryType == LightType.Coaxial ? LightType.Bar : LightType.Coaxial,
                    "可配合黑色哑光吸光背景进一步增强表面脏污对比度");
                riskTips.Add("透明件下方务必铺设低反射黑色绒布或避空结构，避免背景杂物穿透干扰");
            }
            else
            {
                primaryType = LightType.Backlight;
                color = LightColor.Red;
                rationale.Add("透明工件外形轮廓、崩边及内部异物使用均匀面背光对比度最高");
                AddAlternative(LightType.RingLow, "若同时要检表面微划痕，建议开启「多特征分时双光源」");
            }
        }
        else if (req.Material == SurfaceMaterial.Curved)
        {
            if (topSpaceTight)
            {
                AddEliminated(LightType.Dome, "穹顶光需紧贴工件上方 (15~60mm)，已勾选上方空间受限/机械手干涉，自动降级淘汰");
                primaryType = LightType.Bar;
                color = LightColor.White;
                usePolarizer = true;
                rationale.Add("上方空间受限无法安装穹顶光，改用高位四面漫射条形光 + 正交偏振压制曲面局部高光");
                AddAlternative(LightType.RingHigh, "若仅需中小视野，可选用带漫射板的高角度环形光");
            }
            else
            {
                primaryType = LightType.Dome;
                color = LightColor.White;
                usePolarizer = true;
                rationale.Add("曲面/圆柱体易产生局部高光过曝和阴影死角，穹顶无影光可实现近 180° 全向漫射均匀照明");
                AddAlternative(LightType.Bar, "若视野大于 250mm 无法装下穹顶光，可用四面漫射条形光组合替代");
                AddAlternative(LightType.RingLow, "曲面边缘轻微凹坑可辅以低角度暗场打光");
                riskTips.Add("穹顶光需靠近工件（WD 15~60mm），请提前与机械结构确认是否与上料机械手干涉");
            }
        }
        else if (req.Material == SurfaceMaterial.Mirror || req.Material == SurfaceMaterial.MetalReflective)
        {
            if (req.FeatureType == FeatureType.SurfaceScratch || req.FeatureType == FeatureType.HeightBump)
            {
                if (topSpaceTight && req.Material != SurfaceMaterial.Mirror)
                {
                    AddEliminated(LightType.RingLow, "低角度环光安装高度很低 (10~45mm)，因上方干涉限制已改用高位同轴光/低角侧条光");
                    primaryType = LightType.Coaxial;
                }
                else
                {
                    primaryType = req.Material == SurfaceMaterial.Mirror ? LightType.Coaxial : LightType.RingLow;
                }
                color = LightColor.Blue;
                usePolarizer = req.Material == SurfaceMaterial.MetalReflective;
                if (primaryType == LightType.Coaxial)
                {
                    rationale.Add("平整反光/镜面表面划痕使用平行同轴光：平整区域垂直反射高亮，划痕散射失光呈清晰暗纹");
                }
                else
                {
                    rationale.Add("金属高反光表面划痕/压伤首选低角度暗场环形光，镜面反射偏离镜头，划痕凹凸处高亮凸显");
                }
                rationale.Add("蓝光 (465nm) 可提升金属微细纹理/划痕的边缘锐度");
                AddAlternative(primaryType == LightType.Coaxial ? LightType.RingLow : LightType.Coaxial,
                    "建议打样对比明场（同轴）与暗场（低角度）对不同方向划痕的检出率");
                AddAlternative(LightType.Dome, "若工件表面同时存在折弯/焊点高低起伏，穹顶无影光稳定性更好");
                if (usePolarizer)
                {
                    riskTips.Add("启用正交偏振片可大幅滤除金属眩光，但光强会损失约 65%~75%，需重点核对相对照度指数");
                }
            }
            else
            {
                primaryType = LightType.Coaxial;
                color = req.NeedColorInfo ? LightColor.White : LightColor.Red;
                usePolarizer = true;
                rationale.Add("反光金属表面定位/字符/激光打标特征首选同轴光配正交偏振，可压制表面镜面眩光");
                if (!topSpaceTight)
                {
                    AddAlternative(LightType.Dome, "多角度倒角反光工件可用穹顶光替代");
                }
            }
        }
        else
        {
            if (maxFov > 160 || req.AcquisitionMode == AcquisitionMode.AreaFlying || topSpaceTight)
            {
                primaryType = LightType.Bar;
                color = req.NeedColorInfo ? LightColor.White : LightColor.Red;
                rationale.Add(
                    maxFov > 160
                        ? $"大视野 ({N(maxFov, 0)}mm) 下双条形/四条形组合光可灵活调整安装角度，照明均匀性远优于单环形光"
                        : "高速飞拍或高位避让需要高瞬时照度与长工作距离，高亮组合条形光配合频闪效果最佳");
                AddAlternative(LightType.RingHigh, "安装空间充裕时可退而选用大口径高角度环形光");
            }
            else
            {
                primaryType = LightType.RingHigh;
                color = req.NeedColorInfo ? LightColor.White : LightColor.Red;
                rationale.Add("漫反射平面通用定位、读码与字符识别首选高角度环形光，结构紧凑、性价比最高");
                AddAlternative(LightType.Bar, "若需要定向消除局部阴影或侧光突出压印字符，可改为条形光");
            }
        }

        // 2. Color wheel complementary optimization (for mono camera)
        var cameraColorAdvice = req.NeedColorInfo || req.FeatureType == FeatureType.ColorDiff ? ColorType.Color : ColorType.Mono;
        if (cameraColorAdvice == ColorType.Color)
        {
            color = LightColor.White;
            useBandpassFilter = false;
            rationale.Add("需识别颜色/色差信息，采用高显指白光 + 彩色工业相机（取消单色窄带滤光片）");
        }
        else
        {
            if (targetHue != TargetHue.Neutral && req.AcquisitionMode != AcquisitionMode.LineScan)
            {
                (LightColor ruleColor, string note) = targetHue switch
                {
                    TargetHue.Red => (LightColor.Blue, "色轮互补策略：红/橙色特征照射蓝光 (465nm) 吸收变暗，与浅色背景形成极高灰度反差（若需压暗红色背景则用同色红光）"),
                    TargetHue.Green => (LightColor.Red, "色轮互补策略：绿色背景/绿油照射红光 (630nm) 吸收变暗，银白焊盘/丝印亮度凸显"),
                    TargetHue.Blue => (LightColor.Red, "色轮互补策略：蓝色表面/蓝膜照射红光 (630nm) 呈现深暗背景，有效突出浅色异物与划痕"),
                    TargetHue.Yellow => (LightColor.Blue, "色轮互补策略：金黄色/黄铜特征照射互补蓝光 (465nm) 可显著拉大与背景灰度对比度"),
                    _ => (color, ""),
                };
                color = ruleColor;
                complementaryNote = note;
                rationale.Add(note);
            }

            if (strongAmbientLight)
            {
                useBandpassFilter = true;
                rationale.Add($"车间存在强环境杂散光：强制配置 {Raw(ColorWavelength[color])}nm 窄带滤光片（半带宽 ±15nm）并建议加装简易遮光罩");
            }
            else if (useBandpassFilter)
            {
                rationale.Add($"搭配 {Raw(ColorWavelength[color])}nm 中心波长窄带滤光片，可有效隔绝车间日光灯/太阳光环境干扰");
            }
        }

        // 3. Multi-feature time-multiplexed dual lighting plan
        LightType? secondaryType = null;
        string? secondaryLabel = null;
        string? secondaryReason = null;

        if (multiFeatureDualLight && req.AcquisitionMode != AcquisitionMode.LineScan)
        {
            if (primaryType == LightType.Backlight)
            {
                secondaryType = topSpaceTight ? LightType.Coaxial : LightType.RingLow;
                secondaryReason = "第一帧触发背光精测外轮廓尺寸，第二帧分时触发正面暗场/同轴光检出表面划痕与异物";
            }
            else if (primaryType == LightType.RingLow)
            {
                secondaryType = bottomBlocked ? LightType.Coaxial : LightType.RingHigh;
                secondaryReason = "明暗场分时双采：暗场环光突出凹凸划痕，第二路明场/同轴光检出平面污渍、字符与边缘定位";
            }
            else if (primaryType == LightType.Coaxial)
            {
                secondaryType = topSpaceTight ? LightType.Bar : LightType.RingLow;
                secondaryReason = "同轴明场 + 侧向暗场分时触发，同时兼顾镜面字符/色污与微细方向性划痕";
            }
            else
            {
                secondaryType = LightType.RingLow;
                secondaryReason = "主光源完成常规特征/字符定位，第二路低角度暗场光分时突出微细划伤与压痕";
            }
            secondaryLabel = Lt(secondaryType.Value);
            rationale.Add($"已启用分时双光源策略：主光源「{Lt(primaryType)}」+ 辅光源「{secondaryLabel}」（单相机双帧频闪交替触发）");
            riskTips.Add("分时双光源需在单次节拍内连拍 2 帧，PLC/控制器需配置 2 路独立触发输出，并预留双倍采图时间");
        }

        // 4. Sizing, mounting height & strobe power
        var recommendedLightSizeMm =
            primaryType == LightType.Backlight ? Math.Ceiling(maxFov * 1.25)
            : primaryType == LightType.LineBright ? Math.Ceiling(calc.FovXMm * 1.15)
            : primaryType == LightType.Dome ? Math.Ceiling(maxFov * 1.35)
            : Math.Ceiling(Math.Max(80, maxFov * 1.15));

        double recommendedLightHeightMm =
            primaryType == LightType.Backlight ? 0
            : primaryType == LightType.RingLow ? 25
            : primaryType == LightType.Dome ? 30
            : primaryType == LightType.Coaxial ? Math.Min(120, Math.Round(req.WorkingDistanceMm * 0.45))
            : primaryType == LightType.LineBright ? 60
            : Math.Min(220, Math.Round(req.WorkingDistanceMm * 0.65));

        var strobeRecommended =
            calc.RequiresStrobe || req.AcquisitionMode == AcquisitionMode.AreaFlying || secondaryType is not null;
        var controllerChannels = secondaryType is not null ? 4 : 2;
        var controllerChannelPowerW =
            primaryType == LightType.LineBright ? 100 : strobeRecommended ? 48 : 24;

        if (strobeRecommended && secondaryType is null)
        {
            riskTips.Add("飞拍/短曝光场景请务必配置支持微秒级脉宽过驱的频闪光源控制器，并预留触发延迟校准");
        }
        if (req.WorkingDistanceMm > 400 && (primaryType == LightType.RingHigh || primaryType == LightType.RingLow))
        {
            riskTips.Add("工作距离较远时光源衰减显著，建议把光源支架独立下探靠近工件，而非紧贴镜头");
        }

        // 5. Practical On-Site Sampling Validation Checklist
        var samplingChecklist = new List<string>
        {
            "实拍验证目标特征灰度对比度（建议缺陷/背景灰度差 ΔGray ≥ 25~40，且背景不饱和过曝 < 235）",
            $"分别测试明场（{Lt(primaryType)}）与备选光源在不同工件来料批次/表面氧化差异下的稳定性",
        };
        if (usePolarizer)
        {
            samplingChecklist.Add("旋转镜头偏振镜至最暗反光角后锁紧，核验此时曝光与相机增益（建议 Gain ≤ 6dB）");
        }
        if (strobeRecommended)
        {
            samplingChecklist.Add("实测编码器/光电触发信号到光源点亮的同步延迟，确认最高线速下图像无拖影、无明暗条纹");
        }
        if (strongAmbientLight)
        {
            samplingChecklist.Add("对比开/关车间顶灯及昼夜窗光下的灰度均值漂移（漂移应 < ±5 灰阶）");
        }
        else
        {
            samplingChecklist.Add("核对光源发光面四周均匀性（中心与四角亮度差建议 < 15%）及机械夹具防干涉间隙");
        }

        var autoRec = new LightingRecommendation
        {
            Mode = LightingMode.Auto,
            PrimaryType = primaryType,
            PrimaryLabel = Lt(primaryType),
            SecondaryType = secondaryType,
            SecondaryLabel = secondaryLabel,
            SecondaryReason = secondaryReason,
            AlternativeTypes = alternativeTypes,
            EliminatedTypes = eliminatedTypes,
            Color = color,
            ColorLabel = Lc(color),
            WavelengthNm = ColorWavelength[color],
            ComplementaryNote = complementaryNote,
            CameraColorAdvice = cameraColorAdvice,
            UsePolarizer = usePolarizer,
            UseBandpassFilter = useBandpassFilter,
            RecommendedLightSizeMm = recommendedLightSizeMm,
            RecommendedLightHeightMm = recommendedLightHeightMm,
            StrobeRecommended = strobeRecommended,
            ControllerChannels = controllerChannels,
            ControllerChannelPowerW = controllerChannelPowerW,
            Rationale = rationale,
            RiskTips = riskTips,
            ManualMismatchWarnings = [],
            SamplingChecklist = samplingChecklist,
        };

        if (req.LightingMode != LightingMode.Manual || req.CustomLighting is null)
        {
            return autoRec;
        }

        // ==================== MANUAL USER-SELECTED LIGHTING MODE ====================
        var custom = req.CustomLighting;
        var chosenPrimary = custom.PrimaryType;
        LightType? chosenSecondary =
            custom.SecondaryType is not null && custom.SecondaryType != chosenPrimary
                ? custom.SecondaryType
                : null;
        var chosenColor = custom.Color;
        var chosenWavelength = ColorWavelength[chosenColor];
        var chosenHeight = chosenPrimary == LightType.Backlight ? 0 : Math.Max(5, custom.MountHeightMm);
        var chosenSize = Math.Max(20, custom.SizeMm);
        var chosenPower = Math.Max(2, custom.PowerW);

        // Soft engineering guardrails (never block or override user selection)
        var manualMismatchWarnings = new List<string>();
        if (chosenPrimary == LightType.Backlight && bottomBlocked)
        {
            manualMismatchWarnings.Add("您已勾选「底部治具遮挡」，但当前手动自选了背光源，请确认底部是否可开孔透光");
        }
        if ((chosenPrimary == LightType.Dome || chosenPrimary == LightType.RingLow) && topSpaceTight)
        {
            manualMismatchWarnings.Add($"{Lt(chosenPrimary)} 通常需低位靠近工件安装，当前已勾选上方空间受限，请注意防干涉");
        }
        if ((req.Material == SurfaceMaterial.MetalReflective || req.Material == SurfaceMaterial.Mirror) &&
            chosenPrimary == LightType.RingHigh &&
            !custom.UsePolarizer)
        {
            manualMismatchWarnings.Add("金属高反光/镜面采用无偏振高角度环光极易产生镜面炫光过曝，建议开启正交偏振或改试低角度暗场/同轴光");
        }
        if (chosenSize < maxFov * 0.95)
        {
            manualMismatchWarnings.Add($"自选光源有效尺寸 ({Raw(chosenSize)}mm) 小于最大视野 ({N(maxFov, 0)}mm)，视野边缘可能照度衰减，建议 ≥ {Math.Ceiling(maxFov * 1.15)}mm");
        }
        if (req.NeedColorInfo && chosenColor != LightColor.White)
        {
            manualMismatchWarnings.Add($"当前需要识别颜色信息，自选单色光 ({Lc(chosenColor)}) 会导致色彩失真，建议改选白光");
        }
        if (custom.UseBandpassFilter && chosenColor == LightColor.White)
        {
            manualMismatchWarnings.Add("白光为宽光谱光源，搭配窄带单色滤光片会造成大幅光损，通常仅单色 LED 配窄带滤光片");
        }
        if ((calc.RequiresStrobe || req.AcquisitionMode == AcquisitionMode.AreaFlying) && !custom.StrobeEnabled)
        {
            manualMismatchWarnings.Add("高速飞拍/短曝光场景未开启频闪过驱，常亮光源可能进光不足，建议开启频闪或核对相对照度指数");
        }
        if (chosenPrimary != autoRec.PrimaryType)
        {
            manualMismatchWarnings.Add($"参考对比：基于当前材质与特征，系统默认推荐「{autoRec.PrimaryLabel}」，您当前已自定义覆盖为「{Lt(chosenPrimary)}」");
        }

        var manualRationale = new List<string>
        {
            $"当前为【手动自选打光模式】：{Lt(chosenPrimary)} · {Lc(chosenColor)} · 有效尺寸 {Raw(chosenSize)}mm · 额定功率 {Raw(chosenPower)}W",
            chosenPrimary == LightType.Backlight
                ? "安装方式：工件底部平行透射背光（贴合工装底部）"
                : $"安装高度：距工件约 {Raw(chosenHeight)}mm{(custom.IrradiationAngleDeg is not null ? $" · 照射倾角 {Raw(custom.IrradiationAngleDeg.Value)}°" : "")}",
            $"光学附件与触发：{(custom.UsePolarizer ? "正交偏振片" : "无偏振")} · {(custom.UseBandpassFilter ? $"{Raw(chosenWavelength)}nm 窄带滤光片" : "无滤光片")} · {(custom.StrobeEnabled ? "高频闪过驱模式" : "恒流常亮模式")}",
        };
        if (chosenSecondary is not null)
        {
            manualRationale.Add($"已叠加第 2 路分时辅光源：{Lt(chosenSecondary.Value)}（双帧交替频闪触发）");
        }

        return new LightingRecommendation
        {
            Mode = LightingMode.Manual,
            PrimaryType = chosenPrimary,
            PrimaryLabel = Lt(chosenPrimary),
            SecondaryType = chosenSecondary,
            SecondaryLabel = chosenSecondary is not null ? Lt(chosenSecondary.Value) : null,
            SecondaryReason = chosenSecondary is not null ? "用户手动配置的第二路分时辅光源" : null,
            AlternativeTypes = autoRec.AlternativeTypes,
            EliminatedTypes = [],
            Color = chosenColor,
            ColorLabel = Lc(chosenColor),
            WavelengthNm = chosenWavelength,
            CameraColorAdvice = req.NeedColorInfo ? ColorType.Color : ColorType.Mono,
            UsePolarizer = custom.UsePolarizer,
            UseBandpassFilter = custom.UseBandpassFilter,
            RecommendedLightSizeMm = chosenSize,
            RecommendedLightHeightMm = chosenHeight,
            CustomPowerW = chosenPower,
            IrradiationAngleDeg = custom.IrradiationAngleDeg,
            StrobeRecommended = custom.StrobeEnabled,
            ControllerChannels = chosenSecondary is not null ? 4 : 2,
            ControllerChannelPowerW = Math.Max(24, Math.Ceiling(chosenPower * 1.5)),
            Rationale = manualRationale,
            RiskTips = manualMismatchWarnings,
            ManualMismatchWarnings = manualMismatchWarnings,
            SamplingChecklist = samplingChecklist,
        };
    }
}
