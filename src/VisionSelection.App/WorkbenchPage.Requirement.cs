using AwAUI.Controls.Primitives;

namespace VisionSelection.App;

public sealed partial class WorkbenchPage
{
    static readonly IReadOnlyDictionary<LightType, string> LightTypeShort = new Dictionary<LightType, string>
    {
        [LightType.RingHigh] = "高角环形光",
        [LightType.RingLow] = "低角暗场环光",
        [LightType.Bar] = "组合条形光",
        [LightType.Backlight] = "平行背光源",
        [LightType.Coaxial] = "同轴光源",
        [LightType.Dome] = "穹顶无影光",
        [LightType.LineBright] = "线扫高亮条光",
    };

    static readonly (LightColor Color, string Label, string Hex)[] LightColorDots =
    [
        (LightColor.White, "白 550", "#f59e0b"),
        (LightColor.Red, "红 630", "#ef4444"),
        (LightColor.Blue, "蓝 465", "#3b82f6"),
        (LightColor.Green, "绿 525", "#10b981"),
        (LightColor.Ir, "IR 850", "#a855f7"),
        (LightColor.Uv, "UV 365", "#6366f1"),
    ];

    Node BuildRequirementPanel(Ctx ctx)
    {
        var sk = ctx.Sk;
        var req = ctx.Req;
        var isLine = req.AcquisitionMode == AcquisitionMode.LineScan;
        var isMoving = req.AcquisitionMode != AcquisitionMode.AreaStatic;

        Node Section(string title, params Node[] children) => new Div
        {
            Style = $"display:flex; flex-direction:column; gap:10px; padding:14px; border-bottom:1px solid {sk.Border};",
            Children = new NodeList(children) { Ui.SectionTitle(title, sk) },
        };
        // NodeList 初始化器无法在末尾追加到开头，这里使用显式拼装
        Node Section2(string title, params Node[] children)
        {
            var list = new NodeList { Ui.SectionTitle(title, sk) };
            foreach (var c in children) list.Add(c);
            return new Div
            {
                Style = $"display:flex; flex-direction:column; gap:10px; padding:14px; border-bottom:1px solid {sk.Border};",
                Children = list,
            };
        }

        // ---------------- Station title ----------------
        var nameInput = new Input
        {
            Value = ctx.Station.Name,
            Placeholder = "输入工位名称...",
            Size = ControlSize.Small,
            ValueChanged = v => _store.UpdateStationMeta(ctx.Station.Id, name: v),
        };
        var header = new Div
        {
            Style = $"display:flex; flex-direction:row; align-items:center; gap:8px; padding:12px 14px; border-bottom:1px solid {sk.Border}; flex-shrink:0;",
            Children = new NodeList
            {
                new Badge { Variant = BadgeVariant.Accent, Children = [new Text(ctx.Station.Code)] },
                nameInput,
            },
        };

        // ---------------- 1. Application & acquisition ----------------
        var appSelect = new Select
        {
            Value = Ui.EnumKey(req.Application),
            Size = ControlSize.Small,
            Options = Presets.ApplicationLabels.Select(kv => new SelectOption(Ui.EnumKey(kv.Key), kv.Value)).ToList(),
            ValueChanged = key =>
            {
                if (!Ui.TryParseEnum<ApplicationType>(key, out var app)) return;
                ctx.UpdateReq(r => r with
                {
                    Application = app,
                    PixelsPerFeature = Presets.ApplicationDefaultPixelsPerFeature[app],
                    FeatureType = app switch
                    {
                        ApplicationType.Measurement => FeatureType.Contour,
                        ApplicationType.Barcode or ApplicationType.Ocr => FeatureType.CodeText,
                        ApplicationType.Alignment => FeatureType.TexturePattern,
                        _ => r.FeatureType,
                    },
                });
            },
        };
        var acqSelect = new SegmentedControl
        {
            Value = Ui.EnumKey(req.AcquisitionMode),
            FullWidth = true,
            Size = ControlSize.Small,
            Options =
            [
                new SegmentedOption("area_static", "面阵静止"),
                new SegmentedOption("area_flying", "面阵飞拍"),
                new SegmentedOption("line_scan", "线阵扫描"),
            ],
            ValueChanged = key =>
            {
                if (!Ui.TryParseEnum<AcquisitionMode>(key, out var mode)) return;
                ctx.UpdateReq(r => r with
                {
                    AcquisitionMode = mode,
                    LineSpeedMmPerSec = mode == AcquisitionMode.AreaStatic
                        ? 0
                        : r.LineSpeedMmPerSec > 0
                            ? r.LineSpeedMmPerSec
                            : mode == AcquisitionMode.LineScan ? 1000 : 500,
                });
            },
        };

        var sec1 = Section2("1. 应用与采集模式",
            Ui.Field("检测应用类型", sk, appSelect),
            Ui.Field("图像采集方式", sk, acqSelect));

        // ---------------- 2. Workpiece FOV & precision ----------------
        var precisionControl = new SegmentedControl
        {
            Value = Ui.EnumKey(req.PrecisionMode),
            Size = ControlSize.Small,
            Options =
            [
                new SegmentedOption("feature", "按最小特征"),
                new SegmentedOption("pixel", "直接指像素"),
            ],
            ValueChanged = key =>
            {
                if (Ui.TryParseEnum<PrecisionMode>(key, out var pm))
                    ctx.UpdateReq(r => r with { PrecisionMode = pm });
            },
        };

        Node precisionBody;
        if (req.PrecisionMode == PrecisionMode.Feature)
        {
            var unit = _featureUnit.Value;
            var displayFeatureVal = unit == "mm" ? req.MinFeatureMm : Format.Round(req.MinFeatureMm * 1000, 1);
            var unitToggle = new Button
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                OnClick = _ => _featureUnit.Value = unit == "mm" ? "um" : "mm",
                Children = [new Text(unit == "mm" ? "mm" : "µm")],
            };
            var featureField = new Div
            {
                Style = "display:flex; flex-direction:column; gap:4px; min-width:0;",
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between;",
                        Children = new NodeList
                        {
                            Ui.Lab("最小缺陷/公差", sk, 11),
                            unitToggle,
                        },
                    },
                    new NumberField
                    {
                        Value = displayFeatureVal,
                        Min = unit == "mm" ? 0.005 : 5,
                        Step = unit == "mm" ? 0.01 : 10,
                        Size = ControlSize.Small,
                        Format = unit == "mm" ? "0.####" : "0.#",
                        ValueChanged = v =>
                        {
                            if (v <= 0) return;
                            var mm = unit == "mm" ? v : Format.Round(v / 1000, 5);
                            ctx.UpdateReq(r => r with { MinFeatureMm = mm });
                        },
                    },
                },
            };
            precisionBody = new Div
            {
                Style = "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:10px;",
                Children = new NodeList
                {
                    featureField,
                    Ui.NumField("覆盖像素数 (px)", req.PixelsPerFeature, v => ctx.UpdateReq(r => r with { PixelsPerFeature = v }), sk, 1, 12, 0.5),
                },
            };
        }
        else
        {
            precisionBody = Ui.NumField("目标单像素精度 (mm/px)", req.TargetPixelResolutionMm,
                v => ctx.UpdateReq(r => r with { TargetPixelResolutionMm = v }), sk, 0.001, null, 0.005, "0.####");
        }

        var fovGrid = new Div
        {
            Style = "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:10px;",
            Children = new NodeList
            {
                Ui.NumField(isLine ? "扫描幅宽 X (mm)" : "工件长度 X (mm)", req.WorkpieceLengthMm,
                    v => ctx.UpdateReq(r => r with { WorkpieceLengthMm = v }), sk, 1, null, 5),
                Ui.NumField(isLine ? "单帧长度 Y (mm)" : "工件宽度 Y (mm)", req.WorkpieceWidthMm,
                    v => ctx.UpdateReq(r => r with { WorkpieceWidthMm = v }), sk, 1, null, 5),
                Ui.NumField("高度差 / 景深需求 (mm)", req.WorkpieceHeightDiffMm,
                    v => ctx.UpdateReq(r => r with { WorkpieceHeightDiffMm = v }), sk, 0.1, null, 0.5),
                Ui.NumField("视野余量系数", req.FovMarginRatio,
                    v => ctx.UpdateReq(r => r with { FovMarginRatio = v }), sk, 1.0, 1.6, 0.05),
            },
        };

        var sec2 = Section2("2. 工件视野与精度目标",
            fovGrid,
            new Div
            {
                Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
                Children = new NodeList { Ui.Lab("精度定义方式", sk, 11.5), precisionControl },
            },
            precisionBody);

        // ---------------- 3. Working distance, space & optics ----------------
        var fNumSlider = new Slider
        {
            Value = req.FNumber,
            Min = 2,
            Max = 16,
            Step = 0.2,
            ValueChanged = v => ctx.UpdateReq(r => r with { FNumber = Math.Round(v, 1) }),
        };
        var fNumRow = new Div
        {
            Style = "display:flex; flex-direction:column; gap:4px;",
            Children = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; justify-content:space-between; align-items:center;",
                    Children = new NodeList
                    {
                        Ui.Lab("工作光圈 F#", sk, 11.5),
                        new Text($"F{Format.Raw(req.FNumber)}") { Style = $"font-size:11.5px; font-weight:600; color:{sk.Accent}; font-family:Consolas, monospace;" },
                    },
                },
                fNumSlider,
                new Div
                {
                    Style = "display:flex; flex-direction:row; justify-content:space-between;",
                    Children = new NodeList
                    {
                        new Text("F2.0 (亮/浅景深)") { Style = $"font-size:10px; color:{sk.Muted};" },
                        new Text("F5.6") { Style = $"font-size:10px; color:{sk.Muted};" },
                        new Text("F8") { Style = $"font-size:10px; color:{sk.Muted};" },
                        new Text("F16 (深景深/衍射)") { Style = $"font-size:10px; color:{sk.Muted};" },
                    },
                },
            },
        };
        var teleRow = isLine
            ? null
            : Ui.CheckRow("强制启用双远心镜头（消除透视误差）", req.RequireTelecentric,
                v => ctx.UpdateReq(r => r with { RequireTelecentric = v }), sk);

        var sec3List = new NodeList
        {
            Ui.SectionTitle("3. 安装空间与光学约束", sk),
            new Div
            {
                Style = "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:10px;",
                Children = new NodeList
                {
                    Ui.NumField("期望工作距离 WD (mm)", req.WorkingDistanceMm, v => ctx.UpdateReq(r => r with { WorkingDistanceMm = v }), sk, 30, null, 10),
                    Ui.NumField("安装总限高 (0=不限)", req.MaxInstallHeightMm, v => ctx.UpdateReq(r => r with { MaxInstallHeightMm = v }), sk, 0, null, 20),
                    Ui.NumField("允许最小 WD (mm)", req.MinWorkingDistanceMm, v => ctx.UpdateReq(r => r with { MinWorkingDistanceMm = v }), sk, 20, null, 10),
                    Ui.NumField("允许最大 WD (mm)", req.MaxWorkingDistanceMm, v => ctx.UpdateReq(r => r with { MaxWorkingDistanceMm = v }), sk, 50, null, 20),
                },
            },
            fNumRow,
        };
        if (teleRow is not null) sec3List.Add(teleRow);
        var sec3 = new Div
        {
            Style = $"display:flex; flex-direction:column; gap:10px; padding:14px; border-bottom:1px solid {sk.Border};",
            Children = sec3List,
        };

        // ---------------- 4. Motion & cycle time ----------------
        var bitDepthSelect = new Select
        {
            Value = req.BitDepth.ToString(CultureInfo.InvariantCulture),
            Size = ControlSize.Small,
            Options =
            [
                new SelectOption("8", "8 bit"),
                new SelectOption("10", "10 bit"),
                new SelectOption("12", "12 bit"),
            ],
            ValueChanged = key =>
            {
                if (int.TryParse(key, out var bits)) ctx.UpdateReq(r => r with { BitDepth = bits });
            },
        };
        var sec4List = new NodeList
        {
            Ui.SectionTitle("4. 节拍与运动参数", sk),
            new Div
            {
                Style = "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:10px; align-items:end;",
                Children = new NodeList
                {
                    Ui.NumField("检测节拍 CT (s/件)", req.CycleTimeSec, v => ctx.UpdateReq(r => r with { CycleTimeSec = v }), sk, 0.02, null, 0.1, "0.##"),
                    Ui.Field("图像位深", sk, bitDepthSelect),
                },
            },
        };
        if (isMoving)
        {
            var speedUnit = _speedUnit.Value;
            var displaySpeed = speedUnit == "mm_s" ? req.LineSpeedMmPerSec : Format.Round((req.LineSpeedMmPerSec * 60) / 1000, 2);
            var speedToggle = new Button
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                OnClick = _ => _speedUnit.Value = speedUnit == "mm_s" ? "m_min" : "mm_s",
                Children = [new Text(speedUnit == "mm_s" ? "mm/s" : "m/min")],
            };
            var speedField = new Div
            {
                Style = "display:flex; flex-direction:column; gap:4px; min-width:0;",
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between;",
                        Children = new NodeList { Ui.Lab("产线速度", sk, 11), speedToggle },
                    },
                    new NumberField
                    {
                        Value = displaySpeed,
                        Min = 0,
                        Step = speedUnit == "mm_s" ? 50 : 5,
                        Size = ControlSize.Small,
                        Format = "0.##",
                        ValueChanged = v =>
                        {
                            if (v < 0) return;
                            var mmS = speedUnit == "mm_s" ? v : Format.Round((v * 1000) / 60, 1);
                            ctx.UpdateReq(r => r with { LineSpeedMmPerSec = mmS });
                        },
                    },
                },
            };
            sec4List.Add(new Div
            {
                Style = "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:10px;",
                Children = new NodeList
                {
                    speedField,
                    Ui.NumField("允许运动模糊 (px)", req.MaxMotionBlurPx, v => ctx.UpdateReq(r => r with { MaxMotionBlurPx = v }), sk, 0.1, 2, 0.1),
                },
            });
        }
        var sec4 = new Div
        {
            Style = $"display:flex; flex-direction:column; gap:10px; padding:14px; border-bottom:1px solid {sk.Border};",
            Children = sec4List,
        };

        // ---------------- 5. Material & feature ----------------
        var sec5 = Section2("5. 工件材质与光学特征（驱动打光推荐）",
            Ui.SelectField("工件表面材质", req.Material, Presets.MaterialLabels,
                m => ctx.UpdateReq(r => r with { Material = m }), sk),
            Ui.SelectField("目标特征类型", req.FeatureType, Presets.FeatureLabels,
                f => ctx.UpdateReq(r => r with { FeatureType = f }), sk),
            Ui.CheckRow("需要识别颜色 / 彩色异色信息", req.NeedColorInfo,
                v => ctx.UpdateReq(r => r with { NeedColorInfo = v }), sk));

        // ---------------- 6. Lighting mode & constraints ----------------
        var lightingMode = req.LightingMode ?? LightingMode.Auto;
        var modeSwitch = new SegmentedControl
        {
            Value = Ui.EnumKey(lightingMode),
            Size = ControlSize.Small,
            Options =
            [
                new SegmentedOption("auto", "智能推荐"),
                new SegmentedOption("manual", "手动自选"),
            ],
            ValueChanged = key =>
            {
                if (key == "manual")
                {
                    ctx.UpdateReq(r => r with
                    {
                        LightingMode = LightingMode.Manual,
                        CustomLighting = r.CustomLighting ?? Lighting.CreateCustomLightingFromRecommendation(
                            ctx.E.LightingRec, ctx.E.ActiveSolution.Light.PowerW),
                    });
                }
                else
                {
                    ctx.UpdateReq(r => r with { LightingMode = LightingMode.Auto });
                }
            },
        };

        Node lightingBody;
        if (lightingMode == LightingMode.Manual)
        {
            var cfg = req.CustomLighting ?? Lighting.CreateCustomLightingFromRecommendation(ctx.E.LightingRec, ctx.E.ActiveSolution.Light.PowerW);
            void PatchCustom(Func<CustomLightingConfig, CustomLightingConfig> patch) =>
                ctx.UpdateReq(r => r with
                {
                    LightingMode = LightingMode.Manual,
                    CustomLighting = patch(r.CustomLighting ?? cfg),
                });

            var isBack = cfg.PrimaryType == LightType.Backlight;
            var showAngle = cfg.PrimaryType is LightType.RingHigh or LightType.RingLow or LightType.Bar;

            // Primary type grid
            var typeGrid = new Div { Style = "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:6px;" };
            foreach (var lt in LightTypeShort.Keys)
            {
                var active = cfg.PrimaryType == lt;
                var ltKey = lt;
                typeGrid.Children.Add(new Button
                {
                    Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => PatchCustom(c =>
                    {
                        var defaultHeight = c.MountHeightMm > 0 ? c.MountHeightMm : 90;
                        var newHeight = ltKey switch
                        {
                            LightType.Backlight => 0,
                            LightType.RingLow => 25,
                            LightType.Dome => 30,
                            _ => defaultHeight,
                        };
                        var angle = ltKey switch
                        {
                            LightType.RingLow => 15,
                            LightType.RingHigh => 60,
                            LightType.Bar => 45,
                            _ => 0,
                        };
                        return c with { PrimaryType = ltKey, MountHeightMm = newHeight, IrradiationAngleDeg = angle };
                    }),
                    Children = [new Text(LightTypeShort[ltKey])],
                });
            }

            // Color grid
            var colorGrid = new Div { Style = "display:grid; grid-template-columns:repeat(3, minmax(0,1fr)); gap:6px;" };
            foreach (var item in LightColorDots)
            {
                var active = cfg.Color == item.Color;
                var color = item.Color;
                var dot = new Div
                {
                    Style = $"width:7px; height:7px; border-radius:999px; background-color:{item.Hex}; flex-shrink:0;",
                };
                var btn = new Button
                {
                    Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => PatchCustom(c => c with
                    {
                        Color = color,
                        UseBandpassFilter = color == LightColor.White ? false : c.UseBandpassFilter,
                    }),
                    Children = new NodeList { dot, new Text(item.Label) },
                };
                colorGrid.Children.Add(btn);
            }

            var heightText = isBack ? "0 mm (底部)" : $"{Format.N(cfg.MountHeightMm, 0)} mm";
            var mountSlider = new Slider
            {
                Value = isBack ? 0 : cfg.MountHeightMm,
                Min = 10,
                Max = 300,
                Step = 5,
                Disabled = isBack,
                ValueChanged = v => PatchCustom(c => c with { MountHeightMm = v }),
            };

            var grdStyle = showAngle ? "display:grid; grid-template-columns:repeat(3, minmax(0,1fr)); gap:8px;" : "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:8px;";
            var sizePowerGrid = new Div
            {
                Style = grdStyle,
                Children = new NodeList
                {
                    Ui.NumField("发光尺寸 (mm)", cfg.SizeMm, v => PatchCustom(c => c with { SizeMm = v }), sk, 20, null, 10),
                    Ui.NumField("功率 (W)", cfg.PowerW, v => PatchCustom(c => c with { PowerW = v }), sk, 2, null, 2),
                },
            };
            if (showAngle)
            {
                sizePowerGrid.Children.Add(Ui.NumField("倾角 (°)", cfg.IrradiationAngleDeg ?? 45,
                    v => PatchCustom(c => c with { IrradiationAngleDeg = v }), sk, 5, 85, 5));
            }

            var secondaryOptions = new List<SelectOption> { new("none", "无（单路主光源）") };
            foreach (var lt in Presets.LightTypeLabels.Keys.Where(k => k != cfg.PrimaryType))
            {
                secondaryOptions.Add(new SelectOption(Ui.EnumKey(lt), $"+ {Presets.LightTypeLabels[lt]}"));
            }
            var secondarySelect = new Select
            {
                Value = cfg.SecondaryType is null ? "none" : Ui.EnumKey(cfg.SecondaryType.Value),
                Size = ControlSize.Small,
                Options = secondaryOptions,
                ValueChanged = key =>
                {
                    if (key == "none") PatchCustom(c => c with { SecondaryType = null });
                    else if (Ui.TryParseEnum<LightType>(key, out var st)) PatchCustom(c => c with { SecondaryType = st });
                },
            };

            var colorShort = Presets.LightColorLabels[cfg.Color].Split(' ')[0];

            lightingBody = new Div
            {
                Style = "display:flex; flex-direction:column; gap:10px;",
                Children = new NodeList
                {
                    Ui.Field("主光源形态（点击切换并联动光路图）", sk, typeGrid),
                    Ui.Field("光源颜色 / 波长（联动衍射与滤光）", sk, colorGrid),
                    new Div
                    {
                        Style = "display:flex; flex-direction:column; gap:4px;",
                        Children = new NodeList
                        {
                            new Div
                            {
                                Style = "display:flex; flex-direction:row; justify-content:space-between;",
                                Children = new NodeList
                                {
                                    Ui.Lab(isBack ? "背光贴合安装高度" : "光源距工件高度 H", sk, 11),
                                    new Text(heightText) { Style = $"font-size:11px; font-weight:600; color:{sk.Accent}; font-family:Consolas, monospace;" },
                                },
                            },
                            mountSlider,
                        },
                    },
                    sizePowerGrid,
                    Ui.Field("分时第 2 路辅光源（可选）", sk, secondarySelect),
                    Ui.CheckRow("加装正交偏振片（滤眩光，光损~68%）", cfg.UsePolarizer,
                        v => PatchCustom(c => c with { UsePolarizer = v }), sk),
                    Ui.CheckRow($"加装{colorShort}窄带滤光片", cfg.UseBandpassFilter,
                        v => PatchCustom(c => c with { UseBandpassFilter = v }), sk),
                    Ui.CheckRow("启用高频闪过驱增亮（飞拍推荐）", cfg.StrobeEnabled,
                        v => PatchCustom(c => c with { StrobeEnabled = v }), sk),
                },
            };
        }
        else
        {
            var lc = req.LightingConstraints ?? new LightingConstraints();
            var autoList = new NodeList();
            foreach (var (key, label) in new[]
            {
                ("bottomBlocked", "底部治具/传送带遮挡（禁用背光）"),
                ("topSpaceTight", "上方机械手/限高干涉（禁用近距穹顶）"),
                ("strongAmbientLight", "车间强环境光干扰（强推窄带滤光）"),
                ("multiFeatureDualLight", "轮廓+划痕复合检测（分时双光源）"),
            })
            {
                var k = key;
                var checkedValue = k switch
                {
                    "bottomBlocked" => lc.BottomBlocked ?? false,
                    "topSpaceTight" => lc.TopSpaceTight ?? false,
                    "strongAmbientLight" => lc.StrongAmbientLight ?? false,
                    _ => lc.MultiFeatureDualLight ?? false,
                };
                autoList.Add(Ui.CheckRow(label, checkedValue, v =>
                    ctx.UpdateReq(r =>
                    {
                        var cur = r.LightingConstraints ?? new LightingConstraints();
                        return r with
                        {
                            LightingConstraints = k switch
                            {
                                "bottomBlocked" => cur with { BottomBlocked = v },
                                "topSpaceTight" => cur with { TopSpaceTight = v },
                                "strongAmbientLight" => cur with { StrongAmbientLight = v },
                                _ => cur with { MultiFeatureDualLight = v },
                            },
                        };
                    }), sk));
            }
            if (!req.NeedColorInfo)
            {
                autoList.Add(Ui.Field("工件/背景主色调（色轮互补色推荐）", sk, new Select
                {
                    Value = Ui.EnumKey(lc.TargetHue ?? TargetHue.Neutral),
                    Size = ControlSize.Small,
                    Options = Presets.TargetHueLabels.Select(kv => new SelectOption(Ui.EnumKey(kv.Key), kv.Value)).ToList(),
                    ValueChanged = key =>
                    {
                        if (!Ui.TryParseEnum<TargetHue>(key, out var hue)) return;
                        ctx.UpdateReq(r =>
                        {
                            var cur = r.LightingConstraints ?? new LightingConstraints();
                            return r with { LightingConstraints = cur with { TargetHue = hue } };
                        });
                    },
                }));
            }
            lightingBody = new Div
            {
                Style = "display:flex; flex-direction:column; gap:8px;",
                Children = autoList,
            };
        }

        var aiToggle = new Div
        {
            Style = $"padding-top:8px; border-top:1px solid {sk.BorderSubtle};",
            Children = new NodeList
            {
                Ui.CheckRow("本工位运行 AI 深度学习（自动配 GPU）", req.UseDeepLearning ?? false,
                    v => ctx.UpdateReq(r => r with { UseDeepLearning = v }), sk),
            },
        };

        var sec6 = new Div
        {
            Style = $"display:flex; flex-direction:column; gap:10px; padding:14px;",
            Children = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
                    Children = new NodeList { Ui.SectionTitle("6. 打光方案与现场约束", sk), modeSwitch },
                },
                lightingBody,
                aiToggle,
            },
        };

        return new Div
        {
            Class = "vs-left",
            Style = $"background-color:{sk.Surface}; border-right:1px solid {sk.Border};",
            Children = new NodeList { header, sec1, sec2, sec3, sec4, sec5, sec6 },
        };
    }
}
