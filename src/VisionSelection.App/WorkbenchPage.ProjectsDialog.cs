using System.Globalization;
using AwAUI.Controls.Primitives;

namespace VisionSelection.App;

public sealed partial class WorkbenchPage
{
    static string FormatDate(string iso) =>
        DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var dt)
            ? dt.ToLocalTime().ToString("yyyy-MM-dd")
            : iso;

    Node BuildProjectsDialog(Ctx ctx)
    {
        var sk = ctx.Sk;
        var state = ctx.S;
        var project = ctx.Project;
        var report = ctx.Report;

        var header = DialogHeader(ctx,
            "多工位项目管理与整线 BOM 汇总",
            $"当前项目：{project.Name} · 客户：{project.Customer} · 负责人：{project.Owner} · {project.Stations.Count} 个工位",
            () => _projectsOpen.Value = false);

        // ================= left: project list =================
        var left = new Div
        {
            Style = $"width:292px; flex-shrink:0; display:flex; flex-direction:column; gap:10px; padding:14px; border-right:1px solid {sk.Border}; overflow-y:auto; background-color:{sk.Bg};",
        };
        left.Children.Add(new Div
        {
            Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
            Children = new NodeList
            {
                new Text($"全部项目 ({state.Projects.Count})") { Style = $"font-size:12px; font-weight:700; color:{sk.Fg};" },
                Ui.Btn(_projCreating.Value ? "收起" : "新建项目", _ => _projCreating.Value = !_projCreating.Value, ButtonVariant.Primary, ControlSize.Small, ArcIcons.Plus),
            },
        });

        if (_projCreating.Value)
        {
            var createCard = new Div
            {
                Style = $"display:flex; flex-direction:column; gap:8px; padding:12px; background-color:{sk.Surface}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusControl)}px;",
                Children = new NodeList
                {
                    Ui.Field("项目名称 (必填)", sk, new Input { Value = _projName.Value, Placeholder = "项目名称 (必填)", Size = ControlSize.Small, ValueChanged = v => _projName.Value = v }),
                    Ui.Field("客户名称", sk, new Input { Value = _projCustomer.Value, Placeholder = "客户名称", Size = ControlSize.Small, ValueChanged = v => _projCustomer.Value = v }),
                    Ui.Field("负责人", sk, new Input { Value = _projOwner.Value, Placeholder = "负责人", Size = ControlSize.Small, ValueChanged = v => _projOwner.Value = v }),
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; justify-content:flex-end; gap:6px;",
                        Children = new NodeList
                        {
                            Ui.Btn("取消", _ => _projCreating.Value = false, ButtonVariant.Secondary, ControlSize.Small),
                            Ui.Btn("创建", _ =>
                            {
                                _store.AddProject(_projName.Value, _projCustomer.Value, _projOwner.Value);
                                _projName.Value = "";
                                _projCustomer.Value = "";
                                _projOwner.Value = "";
                                _projCreating.Value = false;
                            }, ButtonVariant.Primary, ControlSize.Small),
                        },
                    },
                },
            };
            left.Children.Add(createCard);
        }

        foreach (var p in state.Projects)
        {
            var proj = p;
            var active = proj.Id == state.ActiveProjectId;
            var cardChildren = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:6px;",
                    Children = new NodeList
                    {
                        new Text(proj.Name) { Style = $"font-size:12px; font-weight:600; color:{(active ? sk.Accent : sk.Fg)}; flex:1;" },
                        state.Projects.Count > 1
                            ? new Button
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => _store.DeleteProject(proj.Id),
                                Children = new NodeList { new Icon { Document = ArcIcons.Trash2, Size = "13px" } },
                            }
                            : new Div(),
                    },
                },
                new Text($"{proj.Customer} · {proj.Stations.Count} 个工位") { Style = $"font-size:11px; color:{sk.Secondary};" },
                new Text($"更新于 {FormatDate(proj.UpdatedAt)}") { Style = $"font-size:10px; color:{sk.Muted};" },
            };
            left.Children.Add(new Div
            {
                Style = $"display:flex; flex-direction:column; gap:3px; padding:10px; border:1px solid {(active ? sk.Accent : sk.Border)}; border-radius:{Ui.N(sk.RadiusControl)}px; background-color:{(active ? sk.AccentSubtle : sk.Surface)}; cursor:pointer;",
                OnClick = _ => _store.SelectProject(proj.Id),
                Children = cardChildren,
            });
        }

        // ================= right: detail =================
        var right = new Div
        {
            Style = "flex:1; min-width:0; display:flex; flex-direction:column; gap:16px; padding:16px; overflow-y:auto;",
        };

        // project meta
        var metaGrid = new Div
        {
            Style = "display:grid; grid-template-columns:repeat(3, minmax(0,1fr)); gap:12px;",
            Children = new NodeList
            {
                Ui.Field("项目名称", sk, new Input { Value = project.Name, Size = ControlSize.Small, ValueChanged = v => _store.UpdateProjectMeta(name: v) }),
                Ui.Field("客户名称", sk, new Input { Value = project.Customer, Size = ControlSize.Small, ValueChanged = v => _store.UpdateProjectMeta(customer: v) }),
                Ui.Field("负责人", sk, new Input { Value = project.Owner, Size = ControlSize.Small, ValueChanged = v => _store.UpdateProjectMeta(owner: v) }),
            },
        };
        right.Children.Add(metaGrid);

        // station list
        var bundleByStation = report.Stations.ToDictionary(x => x.StationId, x => x);
        var stationList = new Div { Style = "display:flex; flex-direction:column; gap:8px;" };
        foreach (var st in project.Stations)
        {
            var station = st;
            var req = st.Requirement;
            var bundle = bundleByStation.TryGetValue(st.Id, out var b) ? b : null;
            var sol = bundle?.Solution;
            var activeStation = st.Id == state.ActiveStationId;

            var infoChildren = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:6px;",
                    Children = new NodeList
                    {
                        new Badge { Variant = activeStation ? BadgeVariant.Accent : BadgeVariant.Outline, Children = [new Text(station.Code)] },
                        new Text(station.Name) { Style = $"font-size:12.5px; font-weight:600; color:{sk.Fg};" },
                        activeStation ? new Text("当前") { Style = $"font-size:10px; color:{sk.Accent};" } : new Div(),
                    },
                },
                new Text($"{Presets.ApplicationLabels[req.Application]} · {Presets.AcquisitionLabels[req.AcquisitionMode]} · {Presets.MaterialLabels[req.Material]}")
                {
                    Style = $"font-size:11px; color:{sk.Secondary};",
                },
            };
            if (sol is not null)
            {
                infoChildren.Add(new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:10px; flex-wrap:wrap;",
                    Children = new NodeList
                    {
                        new Text($"实际 {Format.N(sol.Metrics.ActualPixelResMm, 4)} mm/px · WD {Format.N(sol.Metrics.ActualWdMm, 0)}mm · DoF {Format.N(sol.Metrics.DofMm, 2)}mm")
                        {
                            Style = $"font-size:10.5px; color:{sk.Muted}; font-family:Consolas, monospace;",
                        },
                        new Text($"评分 {Format.N(sol.Score, 0)} · ¥{Format.Money(sol.TotalPriceCny)}") { Style = $"font-size:10.5px; color:{sk.Accent}; font-family:Consolas, monospace;" },
                        Ui.StatusTag(sol.FailCount > 0 ? CheckStatus.Fail : sol.WarnCount > 0 ? CheckStatus.Warn : CheckStatus.Pass, sk,
                            sol.FailCount > 0 ? $"{sol.FailCount}异常" : sol.WarnCount > 0 ? $"{sol.WarnCount}预警" : "全过"),
                    },
                });
            }

            stationList.Children.Add(new Div
            {
                Style = $"display:flex; flex-direction:row; align-items:center; gap:8px; padding:10px 12px; border:1px solid {(activeStation ? sk.Accent : sk.Border)}; border-radius:{Ui.N(sk.RadiusControl)}px; background-color:{(activeStation ? sk.AccentSubtle : sk.Surface)};",
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:column; gap:4px; flex:1; min-width:0; cursor:pointer;",
                        OnClick = _ =>
                        {
                            _store.SelectStation(station.Id);
                            _projectsOpen.Value = false;
                        },
                        Children = infoChildren,
                    },
                    new Button
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _store.DuplicateStation(station.Id),
                        Children = new NodeList { new Icon { Document = ArcIcons.Copy, Size = "14px" } },
                    },
                    new Button
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Disabled = project.Stations.Count <= 1,
                        OnClick = _ => _store.DeleteStation(station.Id),
                        Children = new NodeList { new Icon { Document = ArcIcons.Trash2, Size = "14px" } },
                    },
                },
            });
        }

        var stationSection = new Div
        {
            Style = "display:flex; flex-direction:column; gap:8px;",
            Children = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
                    Children = new NodeList
                    {
                        new Text($"视觉工位列表 ({project.Stations.Count})") { Style = $"font-size:12px; font-weight:700; color:{sk.Fg};" },
                        Ui.Btn("新增工位", _ => _store.AddStation(), ButtonVariant.Primary, ControlSize.Small, ArcIcons.Plus),
                    },
                },
                stationList,
            },
        };
        right.Children.Add(stationSection);

        // infrastructure section
        var infra = report.Infrastructure;
        Node MetricLine(string label, string value) => new Div
        {
            Style = "display:flex; flex-direction:row; align-items:center; gap:8px;",
            Children = new NodeList
            {
                new Text(label) { Style = $"font-size:11px; color:{sk.Muted}; width:96px; flex-shrink:0;" },
                new Text(value) { Style = $"font-size:11.5px; color:{sk.Fg}; font-family:Consolas, monospace; flex:1;" },
            },
        };
        var infraChildren = new NodeList
        {
            new Text("整线工控机、采集卡与 24V 电源规划") { Style = $"font-size:12px; font-weight:700; color:{sk.Fg};" },
            new Div
            {
                Style = "display:grid; grid-template-columns:repeat(4, minmax(0,1fr)); gap:8px;",
                Children = new NodeList
                {
                    Ui.Chip(sk, "工位 / 相机", $"{infra.StationCount} 工位 · {infra.TotalCameraCount} 相机"),
                    Ui.Chip(sk, "峰值带宽 / 算力", $"{Format.N(infra.TotalBandwidthMBps, 1)} MB/s · {Format.N(infra.TotalMegapixelsPerSec, 1)} MP/s"),
                    Ui.Chip(sk, "24V 负载 / 推荐电源", $"{Format.N(infra.PowerBudget.TotalLoadW, 1)} W → {Format.N(infra.PowerBudget.RecommendedPsuW, 0)} W"),
                    Ui.Chip(sk, "工控机档位", infra.IpcRecommendation.TierLabel),
                },
            },
            MetricLine("电源规划", $"{infra.PowerBudget.RecommendedPsuSpec} · 参考 ¥{Format.Money(infra.PowerBudget.EstimatedCostCny)}"),
            MetricLine("工控机配置", $"{infra.IpcRecommendation.CpuSpec} · {infra.IpcRecommendation.RamSpec} · {infra.IpcRecommendation.GpuSpec} · {infra.IpcRecommendation.StorageSpec} · 参考 ¥{Format.Money(infra.IpcRecommendation.EstimatedCostCny)}"),
            MetricLine("配套预算", $"配套小计 ¥{Format.Money(infra.InfraTotalCny)} · 整线总计（视觉核心 + 配套）¥{Format.Money(report.TurnkeyTotalCny)}"),
        };
        if (infra.IpcRecommendation.Rationale.Count > 0)
        {
            var ratList = new NodeList();
            foreach (var r in infra.IpcRecommendation.Rationale) ratList.Add(new Text($"• {r}") { Style = $"font-size:11px; color:{sk.Secondary};" });
            infraChildren.Add(new Div { Style = "display:flex; flex-direction:column; gap:3px;", Children = ratList });
        }
        right.Children.Add(Ui.Card(sk, ToNodeArray(infraChildren)));

        // consolidated BOM
        var bomRows = new NodeList();
        foreach (var item in report.ConsolidatedBom)
        {
            bomRows.Add(new Div
            {
                Style = $"display:grid; grid-template-columns:92px 124px 164px minmax(0,1fr) 50px 96px; gap:8px; padding:7px 10px; border-top:1px solid {sk.BorderSubtle}; align-items:center;",
                Children = new NodeList
                {
                    new Text(item.Category) { Style = $"font-size:11px; color:{sk.Secondary};" },
                    new Text(item.Brand) { Style = $"font-size:11px; color:{sk.Secondary};" },
                    new Text(item.Model) { Style = $"font-size:11px; font-weight:600; color:{sk.Fg}; font-family:Consolas, monospace;" },
                    new Text(item.SpecSummary) { Style = $"font-size:10.5px; color:{sk.Muted};" },
                    new Text($"×{Format.Raw(item.Quantity)}") { Style = $"font-size:11px; color:{sk.Fg}; font-family:Consolas, monospace; text-align:right;" },
                    new Text($"¥{Format.Money(item.SubtotalCny)}") { Style = $"font-size:11px; font-weight:600; color:{sk.Fg}; font-family:Consolas, monospace; text-align:right;" },
                },
            });
        }
        var bomSection = Ui.Card(sk, [
            new Div
            {
                Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between;",
                Children = new NodeList
                {
                    new Text("整线视觉核心 BOM 汇总") { Style = $"font-size:12px; font-weight:700; color:{sk.Fg};" },
                    new Text($"核心小计 ¥{Format.Money(report.GrandTotalCny)}") { Style = $"font-size:12px; font-weight:700; color:{sk.Accent}; font-family:Consolas, monospace;" },
                },
            },
            new Div
            {
                Style = $"display:grid; grid-template-columns:92px 124px 164px minmax(0,1fr) 50px 96px; gap:8px; padding:7px 10px; background-color:{sk.Subtle}; border-radius:6px;",
                Children = new NodeList
                {
                    new Text("类别") { Style = $"font-size:11px; font-weight:600; color:{sk.Secondary};" },
                    new Text("品牌") { Style = $"font-size:11px; font-weight:600; color:{sk.Secondary};" },
                    new Text("型号 / 名称") { Style = $"font-size:11px; font-weight:600; color:{sk.Secondary};" },
                    new Text("规格摘要") { Style = $"font-size:11px; font-weight:600; color:{sk.Secondary};" },
                    new Text("数量") { Style = $"font-size:11px; font-weight:600; color:{sk.Secondary}; text-align:right;" },
                    new Text("小计(¥)") { Style = $"font-size:11px; font-weight:600; color:{sk.Secondary}; text-align:right;" },
                },
            },
            new Div { Style = "display:flex; flex-direction:column;", Children = bomRows },
        ]);
        right.Children.Add(bomSection);

        var body = new Div
        {
            Style = "flex:1; min-height:0; display:flex; flex-direction:row; overflow:hidden;",
            Children = new NodeList { left, right },
        };
        var panel = new Div
        {
            Style = "display:flex; flex-direction:column; height:100%; min-height:0;",
            Children = new NodeList { header, body },
        };

        return Overlay(ctx, () => _projectsOpen.Value = false, panel, "width:1140px; height:760px; max-height:92%; max-width:96%;");
    }
}
