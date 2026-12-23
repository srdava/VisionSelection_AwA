namespace VisionSelection.App;

public sealed partial class WorkbenchPage
{
    Node BuildTopBar(Ctx ctx, bool app3D)
    {
        var sk = ctx.Sk;
        var state = ctx.S;

        // Brand
        var brand = new Div
        {
            Style = "display:flex; flex-direction:row; align-items:center; gap:8px; flex-shrink:0;",
            Children = new NodeList
            {
                new Div
                {
                    Style = $"width:30px; height:30px; border-radius:{Ui.N(sk.RadiusControl)}px; background-color:{sk.Accent}; display:flex; align-items:center; justify-content:center;",
                    Children = new NodeList { Ui.IconNode(ArcIcons.ScanText, 16, sk.AccentFg) },
                },
                new Div
                {
                    Style = "display:flex; flex-direction:column; line-height:1.15;",
                    Children = new NodeList
                    {
                        new Text("VisionSelection") { Style = $"font-size:13.5px; font-weight:700; color:{sk.Fg};" },
                        new Text("机器视觉方案选型台") { Style = $"font-size:10px; color:{sk.Muted};" },
                    },
                },
            },
        };

        // 2D / 3D mode switcher
        var modeSwitch = new SegmentedControl
        {
            Value = app3D ? "3d" : "2d",
            Size = ControlSize.Small,
            Options =
            [
                new SegmentedOption("2d", "2D 选型"),
                new SegmentedOption("3d", "3D · BETA"),
            ],
            ValueChanged = key => _app3D.Value = key == "3d",
        };

        var leftParts = new NodeList { brand, Ui.VSep(sk), modeSwitch };

        if (!app3D)
        {
            // Project switcher button（名称过长时截断，避免挤压顶栏）
            var pname = ctx.Project.Name.Length > 11 ? ctx.Project.Name[..11] + "…" : ctx.Project.Name;
            var projBtn = new Button
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ => _projectsOpen.Value = true,
                Children = new NodeList
                {
                    new Icon { Document = ArcIcons.FolderOpen, Size = "14px" },
                    new Text(pname),
                    new Text($"{ctx.Project.Stations.Count}工位") { Style = $"font-size:10px; color:{sk.Muted};" },
                },
            };
            leftParts.Add(projBtn);

            // Station chips
            var stationRow = new Div
            {
                Style = "display:flex; flex-direction:row; align-items:center; gap:4px; overflow:hidden; width:236px; flex-shrink:0;",
            };
            foreach (var st in ctx.Project.Stations)
            {
                var active = st.Id == ctx.Station.Id;
                var stationId = st.Id;
                stationRow.Children.Add(new Button
                {
                    Variant = active ? ButtonVariant.Primary : ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    OnClick = _ => _store.SelectStation(stationId),
                    Children = new NodeList
                    {
                        new Text(st.Code) { Style = "font-family:Consolas, monospace; font-size:10.5px;" },
                        new Text(st.Name),
                    },
                });
            }
            leftParts.Add(stationRow);
        }

        var left = new Div
        {
            Style = "display:flex; flex-direction:row; align-items:center; gap:8px; min-width:0; flex:1; overflow:hidden;",
            Children = leftParts,
        };

        // Actions (right)
        var actions = new Div
        {
            Style = "display:flex; flex-direction:row; align-items:center; gap:8px; flex-shrink:0;",
        };

        if (!app3D)
        {
            var presetBtn = new Button
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ => _presetOpen.Value = !_presetOpen.Value,
                Children = new NodeList
                {
                    new Icon { Document = ArcIcons.Sparkles, Size = "14px" },
                    new Text("工况模板"),
                    new Icon { Document = ArcIcons.ChevronDown, Size = "13px" },
                },
            };
            actions.Children.Add(presetBtn);
            actions.Children.Add(Ui.Btn("器件库", _ => _catalogOpen.Value = true, ButtonVariant.Secondary, ControlSize.Small, ArcIcons.Database));
            actions.Children.Add(Ui.Btn("导出 / BOM", _ => _exportOpen.Value = true, ButtonVariant.Primary, ControlSize.Small, ArcIcons.Download));
        }

        var darkBtn = new Button
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => _store.ToggleDarkMode(),
            Children = new NodeList
            {
                new Icon { Document = state.DarkMode ? ArcIcons.Sun : ArcIcons.Moon, Size = "14px" },
            },
        };
        actions.Children.Add(darkBtn);

        var barChildren = new NodeList { left, actions };

        // Preset dropdown overlay
        if (!app3D && _presetOpen.Value)
        {
            var list = new NodeList();
            foreach (var p in Presets.ScenarioPresets)
            {
                var preset = p;
                list.Add(new Div
                {
                    Style = "display:flex; flex-direction:column; gap:2px; padding:8px 12px; cursor:pointer; border-radius:6px;",
                    OnClick = _ =>
                    {
                        _store.ApplyPreset(preset.Id);
                        _presetOpen.Value = false;
                    },
                    Children = new NodeList
                    {
                        new Div
                        {
                            Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
                            Children = new NodeList
                            {
                                new Text(preset.Name) { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                                new Badge { Variant = BadgeVariant.Accent, Children = [new Text(preset.Badge)] },
                            },
                        },
                        new Text(preset.Description) { Style = $"font-size:11px; color:{sk.Muted};" },
                    },
                });
            }
            var panel = new Div
            {
                Style = $"position:absolute; right:0; top:38px; width:352px; z-index:40; display:flex; flex-direction:column; gap:2px; padding:6px; background-color:{sk.Surface}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusPanel)}px; box-shadow:{sk.T.ShadowFloating};",
                Children = new NodeList
                {
                    new Text("一键填入行业经典检测场景") { Style = $"font-size:11px; font-weight:600; color:{sk.Muted}; padding:4px 6px;" },
                },
            };
            foreach (var n in list) panel.Children.Add(n);

            barChildren.Add(new Div
            {
                Style = "position:fixed; left:0; top:0; right:0; bottom:0; z-index:30;",
                OnClick = _ => _presetOpen.Value = false,
            });
            barChildren.Add(panel);
        }

        return new Div
        {
            Style = $"height:46px; flex-shrink:0; width:100%; display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px; padding:0 10px; background-color:{sk.Surface}; border-bottom:1px solid {sk.Border}; position:relative; z-index:20;",
            Children = barChildren,
        };
    }
}
