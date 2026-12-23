namespace VisionSelection.App;

public sealed partial class WorkbenchPage
{
    Node BuildSolutionPanel(Ctx ctx)
    {
        var sk = ctx.Sk;
        var sol = ctx.E.ActiveSolution;
        var lighting = ctx.E.LightingRec;
        var catalog = ctx.S.Catalog;
        var locked = ctx.Station.LockedHardware;
        var hasLocks = locked.CameraId is not null || locked.LensId is not null || locked.LightId is not null;

        var root = new Div
        {
            Class = "vs-right",
            Style = $"background-color:{sk.Surface}; border-left:1px solid {sk.Border};",
        };

        Node Section(Node[] children, bool bottomBorder = true) => new Div
        {
            Style = $"display:flex; flex-direction:column; gap:10px; padding:14px; {(bottomBorder ? $"border-bottom:1px solid {sk.Border};" : "")}",
            Children = new NodeList(children),
        };

        // ---------------- 1. Tier selector ----------------
        var tierHeader = new Div
        {
            Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
            Children = new NodeList { Ui.SectionTitle("推荐方案对比", sk) },
        };
        if (hasLocks)
        {
            tierHeader.Children.Add(Ui.Btn("解除锁定重算", _ => _store.ClearLockedHardware(), ButtonVariant.Ghost, ControlSize.Small, ArcIcons.LockOpen));
        }

        var tierList = new NodeList();
        foreach (var s in ctx.E.Solutions)
        {
            var item = s;
            var active = s.Tier == sol.Tier;
            var statusNode = s.FailCount > 0
                ? new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:3px;",
                    Children = new NodeList { Ui.IconNode(ArcIcons.CircleX, 12, sk.Danger), new Text($"{s.FailCount}异常") { Style = $"font-size:10px; color:{sk.Danger};" } },
                }
                : s.WarnCount > 0
                    ? new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; gap:3px;",
                        Children = new NodeList { Ui.IconNode(ArcIcons.TriangleAlert, 12, sk.Warning), new Text($"{s.WarnCount}预警") { Style = $"font-size:10px; color:{sk.Warning};" } },
                    }
                    : new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; gap:3px;",
                        Children = new NodeList { Ui.IconNode(ArcIcons.CircleCheck, 12, sk.Success), new Text("全过") { Style = $"font-size:10px; color:{sk.Success};" } },
                    };

            tierList.Add(new Div
            {
                Style = $"display:flex; flex-direction:column; gap:4px; padding:10px; border-radius:{Ui.N(sk.RadiusControl)}px; border:1px solid {(active ? sk.Accent : sk.Border)}; background-color:{(active ? sk.AccentSubtle : sk.Bg)}; cursor:pointer;",
                OnClick = _ => _store.SetSelectedTier(item.Tier),
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
                        Children = new NodeList
                        {
                            new Div
                            {
                                Style = "display:flex; flex-direction:row; align-items:center; gap:6px;",
                                Children = new NodeList
                                {
                                    new Text(item.TierLabel) { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                                    new Badge { Variant = BadgeVariant.Accent, Children = [new Text($"{Format.N(item.Score, 0)}分")] },
                                },
                            },
                            new Text($"¥{Format.Money(item.TotalPriceCny)}") { Style = $"font-size:12px; font-weight:700; color:{sk.Fg}; font-family:Consolas, monospace;" },
                        },
                    },
                    new Text($"{item.Camera.Model} ×{item.CameraCount} + {item.Lens.Model}") { Style = $"font-size:11px; color:{sk.Secondary};" },
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:6px;",
                        Children = new NodeList
                        {
                            new Text($"{Format.N(item.Metrics.ActualPixelResMm, 4)}mm/px · WD {Format.N(item.Metrics.ActualWdMm, 0)}mm · DoF {Format.N(item.Metrics.DofMm, 2)}mm")
                            {
                                Style = $"font-size:10px; color:{sk.Muted}; font-family:Consolas, monospace;",
                            },
                            statusNode,
                        },
                    },
                },
            });
        }
        var tierSection = Section([tierHeader, new Div { Style = "display:flex; flex-direction:column; gap:8px;", Children = tierList }]);

        // ---------------- 2. Hardware lock & swap ----------------
        Node LockRow(string title, SvgDocument icon, bool isLocked, Action onToggle) => new Div
        {
            Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
            Children = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:6px;",
                    Children = new NodeList
                    {
                        Ui.IconNode(icon, 14, sk.Accent),
                        new Text(title) { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                    },
                },
                new Button
                {
                    Variant = isLocked ? ButtonVariant.Primary : ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    OnClick = _ => onToggle(),
                    Children = new NodeList
                    {
                        new Icon { Document = isLocked ? ArcIcons.Lock : ArcIcons.LockOpen, Size = "12px" },
                        new Text(isLocked ? "已锁定" : "自动"),
                    },
                },
            },
        };

        // Camera
        var camOptions = catalog.Cameras.Select(c => new SelectOption(c.Id,
            $"{c.Model} · {(c.SensorType == SensorKind.Line ? $"{c.ResolutionX}px线阵" : $"{c.ResolutionX}×{c.ResolutionY}")} · {Presets.InterfaceLabel(c.Interface)} (¥{Format.N(c.PriceCny, 0)})")).ToList();
        var camSelect = new Select
        {
            Value = sol.Camera.Id,
            Options = camOptions,
            Size = ControlSize.Small,
            ValueChanged = v => _store.SetLockedHardware(locked with { CameraId = v }),
        };
        var camBlock = new Div
        {
            Style = "display:flex; flex-direction:column; gap:4px;",
            Children = new NodeList
            {
                LockRow(sol.CameraCount > 1 ? $"工业相机 (×{sol.CameraCount} 拼接)" : "工业相机", ArcIcons.Camera, locked.CameraId is not null,
                    () => _store.SetLockedHardware(locked with { CameraId = locked.CameraId is not null ? null : sol.Camera.Id })),
                camSelect,
                new Text($"{sol.Camera.Brand} · {sol.Camera.SensorFormatLabel} · 像元 {Format.Raw(sol.Camera.PixelSizeUm)}µm · {(sol.Camera.Shutter == ShutterType.Global ? "全局快门" : "卷帘快门")}")
                {
                    Style = $"font-size:11px; color:{sk.Muted};",
                },
            },
        };

        // Lens
        var lensOptions = catalog.Lenses.Select(l => new SelectOption(l.Id,
            $"{l.Model} · {(l.LensType == LensType.Telecentric ? $"{Format.Raw(l.Magnification ?? 0)}x远心" : $"f={Format.Raw(l.FocalLengthMm)}mm")} · {l.SensorFormatLabel} (¥{Format.N(l.PriceCny, 0)})")).ToList();
        var lensBlock = new Div
        {
            Style = "display:flex; flex-direction:column; gap:4px;",
            Children = new NodeList
            {
                LockRow("工业镜头", ArcIcons.CircleDot, locked.LensId is not null,
                    () => _store.SetLockedHardware(locked with { LensId = locked.LensId is not null ? null : sol.Lens.Id })),
                new Select
                {
                    Value = sol.Lens.Id,
                    Options = lensOptions,
                    Size = ControlSize.Small,
                    ValueChanged = v => _store.SetLockedHardware(locked with { LensId = v }),
                },
                new Text($"{sol.Lens.Brand} · 像圆 {Format.Raw(sol.Lens.MaxImageCircleMm)}mm · 畸变 <{Format.Raw(sol.Lens.DistortionPct)}% · {sol.Lens.Mount}口")
                {
                    Style = $"font-size:11px; color:{sk.Muted};",
                },
            },
        };

        // Light
        var lightOptions = catalog.Lights.Select(l => new SelectOption(l.Id,
            $"{l.Model} · {Format.Raw(l.SizeMm)}mm · {Format.Raw(l.PowerW)}W (¥{Format.N(l.PriceCny, 0)})")).ToList();
        var lightSub = new System.Text.StringBuilder();
        lightSub.Append(lighting.Mode == LightingMode.Manual ? "自选：" : "推荐：");
        lightSub.Append(lighting.PrimaryLabel).Append(" · ").Append(lighting.ColorLabel);
        if (lighting.CustomPowerW is not null) lightSub.Append($" · {Format.Raw(lighting.CustomPowerW.Value)}W");
        if (lighting.UsePolarizer) lightSub.Append(" · 正交偏振");
        if (lighting.UseBandpassFilter) lightSub.Append($" · {Format.Raw(lighting.WavelengthNm)}nm滤光片");

        var lightBlockChildren = new NodeList
        {
            LockRow("视觉光源", ArcIcons.Lightbulb, locked.LightId is not null,
                () => _store.SetLockedHardware(locked with { LightId = locked.LightId is not null ? null : sol.Light.Id })),
            new Select
            {
                Value = sol.Light.Id,
                Options = lightOptions,
                Size = ControlSize.Small,
                ValueChanged = v => _store.SetLockedHardware(locked with { LightId = v }),
            },
            new Text(lightSub.ToString()) { Style = $"font-size:11px; color:{sk.Muted};" },
        };
        if (sol.SecondaryLight is not null && lighting.SecondaryLabel is not null)
        {
            lightBlockChildren.Add(new Div
            {
                Style = $"padding:8px; border:1px solid {sk.Accent}; background-color:{sk.AccentSubtle}; border-radius:{Ui.N(sk.RadiusControl)}px; font-size:11px; color:{sk.Accent};",
                Children = new NodeList
                {
                    new Text($"分时辅光源：{sol.SecondaryLight.Model}（{lighting.SecondaryLabel}）") { Style = $"font-size:11px; color:{sk.Accent};" },
                },
            });
        }
        var lightBlock = new Div { Style = "display:flex; flex-direction:column; gap:4px;", Children = lightBlockChildren };

        var hardwareSection = Section([
            Ui.SectionTitle("核心硬件搭配（支持手动指定并锁定）", sk),
            camBlock,
            lensBlock,
            lightBlock,
        ]);

        // ---------------- 3. Lighting strategy ----------------
        var illumColor = sk.StatusColor(sol.Illumination.Status);
        var lightingHeader = new Div
        {
            Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
            Children = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:6px; flex-wrap:wrap;",
                    Children = new NodeList
                    {
                        Ui.SectionTitle(lighting.Mode == LightingMode.Manual ? "自选打光参数与风险校验" : "打光策略、约束排除与打样清单", sk),
                        lighting.Mode == LightingMode.Manual
                            ? Ui.Btn("切回推荐", _ => ctx.UpdateReq(r => r with { LightingMode = LightingMode.Auto }), ButtonVariant.Ghost, ControlSize.Small)
                            : new Div(),
                    },
                },
                new Div
                {
                    Style = $"padding:2px 7px; border-radius:999px; background-color:{sk.StatusSubtle(sol.Illumination.Status)};",
                    Children = new NodeList { new Text($"进光指数 {Format.N(sol.Illumination.RelativeExposureIndex, 1)}") { Style = $"font-size:10px; font-weight:600; color:{illumColor}; font-family:Consolas, monospace;" } },
                },
            },
        };

        var lightingChildren = new NodeList { lightingHeader };
        var rationaleList = new NodeList();
        foreach (var r in lighting.Rationale)
        {
            rationaleList.Add(new Div
            {
                Style = "display:flex; flex-direction:row; gap:5px; align-items:flex-start;",
                Children = new NodeList
                {
                    new Text("•") { Style = $"font-size:11px; color:{sk.Accent};" },
                    new Text(r) { Style = $"font-size:11px; color:{sk.Secondary}; flex:1;" },
                },
            });
        }
        lightingChildren.Add(new Div { Style = "display:flex; flex-direction:column; gap:5px;", Children = rationaleList });

        if (lighting.EliminatedTypes.Count > 0)
        {
            var elimList = new NodeList { new Text("因现场物理约束已排除：") { Style = $"font-size:11px; font-weight:600; color:{sk.Secondary};" } };
            foreach (var e in lighting.EliminatedTypes)
            {
                elimList.Add(new Text($"✕ {e.Label}：{e.Reason}") { Style = $"font-size:11px; color:{sk.Muted};" });
            }
            lightingChildren.Add(new Div
            {
                Style = $"display:flex; flex-direction:column; gap:4px; padding:8px; background-color:{sk.Bg}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusControl)}px;",
                Children = elimList,
            });
        }
        if (lighting.RiskTips.Count > 0)
        {
            var tipList = new NodeList();
            foreach (var tip in lighting.RiskTips) tipList.Add(new Text($"⚠ {tip}") { Style = $"font-size:11px; color:{sk.Warning};" });
            lightingChildren.Add(new Div
            {
                Style = $"display:flex; flex-direction:column; gap:4px; padding:8px; background-color:{sk.WarningSubtle}; border:1px solid {sk.Warning}; border-radius:{Ui.N(sk.RadiusControl)}px;",
                Children = tipList,
            });
        }

        lightingChildren.Add(Ui.Btn($"{( _showChecklist.Value ? "收起" : "展开")}现场打样验证 Checklist ({lighting.SamplingChecklist.Count} 项)",
            _ => _showChecklist.Value = !_showChecklist.Value, ButtonVariant.Ghost, ControlSize.Small));
        if (_showChecklist.Value)
        {
            var checkList = new NodeList();
            foreach (var item in lighting.SamplingChecklist)
            {
                checkList.Add(new Text($"☐ {item}") { Style = $"font-size:11px; color:{sk.Secondary};" });
            }
            lightingChildren.Add(new Div { Style = "display:flex; flex-direction:column; gap:4px;", Children = checkList });
        }
        var lightingSection = Section(ToNodeArray(lightingChildren));

        // ---------------- 4. BOM ----------------
        var bomList = new NodeList();
        foreach (var item in sol.Bom)
        {
            bomList.Add(new Div
            {
                Style = $"display:flex; flex-direction:row; align-items:flex-start; justify-content:space-between; gap:8px; padding:7px 0; border-top:1px solid {sk.BorderSubtle};",
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:column; gap:2px; min-width:0; flex:1;",
                        Children = new NodeList
                        {
                            new Div
                            {
                                Style = "display:flex; flex-direction:row; gap:4px; flex-wrap:wrap;",
                                Children = new NodeList
                                {
                                    new Text($"[{item.Category}]") { Style = $"font-size:11px; color:{sk.Muted};" },
                                    new Text(item.Model) { Style = $"font-size:11px; font-weight:500; color:{sk.Fg};" },
                                },
                            },
                            new Text(item.SpecSummary) { Style = $"font-size:10px; color:{sk.Muted};" },
                        },
                    },
                    new Div
                    {
                        Style = "display:flex; flex-direction:column; align-items:flex-end; gap:1px; flex-shrink:0;",
                        Children = new NodeList
                        {
                            new Text($"¥{Format.Money(item.SubtotalCny)}") { Style = $"font-size:11px; color:{sk.Fg}; font-family:Consolas, monospace;" },
                            new Text($"×{Format.Raw(item.Quantity)}") { Style = $"font-size:10px; color:{sk.Muted};" },
                        },
                    },
                },
            });
        }
        var bomSection = Section([
            new Div
            {
                Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between;",
                Children = new NodeList
                {
                    Ui.SectionTitle("本工位硬件 BOM 明细", sk),
                    new Text($"¥{Format.Money(sol.TotalPriceCny)}") { Style = $"font-size:12px; font-weight:700; color:{sk.Accent}; font-family:Consolas, monospace;" },
                },
            },
            new Div { Style = "display:flex; flex-direction:column;", Children = bomList },
        ]);

        // ---------------- 5. Notes ----------------
        var notesSection = Section([
            Ui.SectionTitle("工位工程备注（将同步写入导出报告）", sk),
            new Textarea
            {
                Value = ctx.Station.Notes,
                Placeholder = "记录现场安装干涉、打样结论或客户指定品牌要求...",
                Rows = 3,
                ValueChanged = v => _store.UpdateStationMeta(ctx.Station.Id, notes: v),
            },
        ], bottomBorder: false);

        root.Children.Add(tierSection);
        root.Children.Add(hardwareSection);
        root.Children.Add(lightingSection);
        root.Children.Add(bomSection);
        root.Children.Add(notesSection);
        return root;
    }
}
