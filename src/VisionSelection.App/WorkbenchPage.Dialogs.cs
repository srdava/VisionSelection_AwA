using System.Text;
using AwAUI.Platform;

namespace VisionSelection.App;

public sealed partial class WorkbenchPage
{
    // ------------------------------------------------------------------ shared overlay shell
    Node Overlay(Ctx ctx, Action onClose, Node panel, string panelStyle)
    {
        var sk = ctx.Sk;
        return new Div
        {
            Style = "position:absolute; left:0; top:0; right:0; bottom:0; z-index:100; display:flex; align-items:center; justify-content:center; padding:24px;",
            Children = new NodeList
            {
                new Div
                {
                    Style = "position:absolute; left:0; top:0; right:0; bottom:0; background-color:rgba(15,23,42,0.48);",
                    OnClick = _ => onClose(),
                },
                new Div
                {
                    Style = $"position:relative; z-index:1; display:flex; flex-direction:column; overflow:hidden; background-color:{sk.Surface}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusPanel)}px; box-shadow:{sk.T.ShadowFloating}; {panelStyle}",
                    Children = new NodeList { panel },
                },
            },
        };
    }

    Node DialogHeader(Ctx ctx, string title, string? desc, Action onClose)
    {
        var sk = ctx.Sk;
        var textList = new NodeList
        {
            new Text(title) { Style = $"font-size:14px; font-weight:700; color:{sk.Fg};" },
        };
        if (desc is not null) textList.Add(new Text(desc) { Style = $"font-size:11px; color:{sk.Muted}; margin-top:2px;" });
        return new Div
        {
            Style = $"display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:12px; padding:14px 18px; border-bottom:1px solid {sk.Border}; flex-shrink:0;",
            Children = new NodeList
            {
                new Div { Style = "display:flex; flex-direction:column; min-width:0; flex:1;", Children = textList },
                new Button
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    OnClick = _ => onClose(),
                    Children = new NodeList { new Icon { Document = ArcIcons.X, Size = "16px" } },
                },
            },
        };
    }

    // ==================================================================
    // 导出弹窗
    // ==================================================================
    async void RunExport(string kind)
    {
        try
        {
            var s = _store.State.Peek();
            var project = s.Projects.FirstOrDefault(p => p.Id == s.ActiveProjectId) ?? s.Projects[0];
            var dateTag = DateTime.Now.ToString("yyyy-MM-dd");
            var report = Report.BuildProjectReport(project, s.Catalog);
            string? path;
            var platform = Root.Platform;
            switch (kind)
            {
                case "xlsx":
                    path = await Exporters.SaveBytesAsync(platform, $"{project.Name}_BOM报价清单_{dateTag}.xlsx", "xlsx",
                        Exporters.BuildProjectExcelBom(report), "导出 Excel 多表 BOM 报价清单");
                    break;
                case "docx":
                    path = await Exporters.SaveBytesAsync(platform, $"{project.Name}_选型评估方案书_{dateTag}.docx", "docx",
                        Exporters.BuildProjectWordDocx(report), "导出 Word 选型评估方案书");
                    break;
                case "html":
                {
                    var bundle = report.Stations[0];
                    var evalSol = bundle.Solution;
                    var sk = new Skin(ArcTheme.Tokens);
                    var svg = Charts.SideOptical(bundle.Requirement, evalSol, bundle.Lighting, sk, true).Svg;
                    var html = Exporters.BuildPrintableHtml(report, svg);
                    path = await Exporters.SaveBytesAsync(platform, $"{project.Name}_打印版评估报告_{dateTag}.html", "html",
                        Encoding.UTF8.GetBytes(html), "导出打印版报告（浏览器打印 / 另存 PDF）");
                    if (path is not null)
                    {
                        try { await platform.Launcher.LaunchUriAsync(new Uri(path)); } catch { }
                    }
                    break;
                }
                case "md":
                {
                    var st = report.Stations.FirstOrDefault(x => x.StationId == s.ActiveStationId) ?? report.Stations[0];
                    var md = Report.FormatStationMarkdownReport(st.StationName, st.Requirement, st.Calc, st.Lighting, st.Solution);
                    path = await Exporters.SaveBytesAsync(platform, $"{st.StationCode}_{st.StationName}.md", "md",
                        Encoding.UTF8.GetBytes(md), "导出当前工位 Markdown");
                    break;
                }
                default:
                {
                    var csv = Report.FormatBomCsv(report.ConsolidatedBom);
                    path = await Exporters.SaveBytesAsync(platform, $"{project.Name}_BOM.csv", "csv",
                        Encoding.UTF8.GetBytes(csv), "导出整线 BOM CSV");
                    break;
                }
            }
            _exportBusy.Value = path is null ? "已取消导出或保存失败" : $"已导出：{path}";
        }
        catch (Exception ex)
        {
            _exportBusy.Value = "导出失败：" + ex.Message;
        }
    }

    Node BuildExportDialog(Ctx ctx)
    {
        var sk = ctx.Sk;
        var report = ctx.Report;

        Node Option(SvgDocument icon, string color, string title, string desc, Action onClick) => new Div
        {
            Style = $"display:flex; flex-direction:row; align-items:flex-start; gap:12px; padding:12px 14px; background-color:{sk.Bg}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusControl)}px; cursor:pointer;",
            OnClick = _ => onClick(),
            Children = new NodeList
            {
                new Div { Style = $"margin-top:1px;", Children = new NodeList { Ui.IconNode(icon, 20, color) } },
                new Div
                {
                    Style = "display:flex; flex-direction:column; gap:2px; flex:1; min-width:0;",
                    Children = new NodeList
                    {
                        new Text(title) { Style = $"font-size:12.5px; font-weight:600; color:{sk.Fg};" },
                        new Text(desc) { Style = $"font-size:11px; color:{sk.Muted};" },
                    },
                },
            },
        };

        var content = new NodeList
        {
            Option(ArcIcons.FileSpreadsheet, "#059669", "导出 Excel 多表 BOM 报价清单 (.xlsx)",
                "包含「整线BOM汇总」「各工位光学摘要」及每个工位独立明细工作表，直接用于采购与报价。", () => RunExport("xlsx")),
            Option(ArcIcons.FileText, "#2563eb", "导出 Word 选型评估方案书 (.docx)",
                "自动排版输出项目概览、各工位光学核算表、工程校核结论、打光依据与汇总 BOM 表格。", () => RunExport("docx")),
            Option(ArcIcons.Monitor, "#0284c7", "导出打印版 PDF 图文报告（HTML，内嵌 2D 光路图）",
                "将当前实时绘制的高清 2D 光路剖面矢量图、校核结果与 BOM 清单排版为 A4 打印/PDF 页面，并在浏览器中打开。", () => RunExport("html")),
        };

        var mdCard = Option(ArcIcons.FileText, "#0b63ce", "当前工位 Markdown (.md)", "适合粘贴至飞书/钉钉/Notion 文档", () => RunExport("md"));
        var csvCard = Option(ArcIcons.Table, "#0b63ce", "整线 BOM 表格 (.csv)", "轻量纯文本 UTF-8 CSV，直接导入 ERP", () => RunExport("csv"));
        content.Add(new Div { Style = "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:10px;", Children = new NodeList { mdCard, csvCard } });

        if (_exportBusy.Value.Length > 0)
        {
            content.Add(new Div
            {
                Style = $"padding:8px 10px; background-color:{sk.Subtle}; border:1px solid {sk.BorderSubtle}; border-radius:{Ui.N(sk.RadiusControl)}px;",
                Children = new NodeList { new Text(_exportBusy.Value) { Style = $"font-size:11px; color:{sk.Secondary};" } },
            });
        }

        var panel = new NodeList
        {
            DialogHeader(ctx, "一键导出方案书与 BOM 清单",
                $"当前项目：{report.Project.Name}（{report.Stations.Count} 个工位 · 整线预算 ¥{Format.Money(report.GrandTotalCny)}）",
                () => { _exportOpen.Value = false; _exportBusy.Value = ""; }),
            new Div { Style = "display:flex; flex-direction:column; gap:10px; padding:18px; overflow-y:auto;", Children = content },
        };

        return Overlay(ctx, () => { _exportOpen.Value = false; _exportBusy.Value = ""; },
            new Div { Style = "display:flex; flex-direction:column;", Children = panel },
            "width:600px; max-height:88%;");
    }

    // ==================================================================
    // 器件库弹窗
    // ==================================================================
    void ResetCatForm()
    {
        _catBrand.Value = "";
        _catModel.Value = "";
        _catA.Value = "";
        _catB.Value = "";
        _catC.Value = "";
        _catD.Value = "";
    }

    void CreateCatalogItem(string tab)
    {
        var ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var brand = string.IsNullOrWhiteSpace(_catBrand.Value) ? "自定义品牌" : _catBrand.Value.Trim();
        var model = _catModel.Value.Trim();
        if (model.Length == 0) return;
        static double P(string? s) => double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0;

        if (tab == "cameras")
        {
            var resX = (int)(P(_catA.Value) > 0 ? P(_catA.Value) : 2448);
            var resY = (int)(P(_catB.Value) > 0 ? P(_catB.Value) : 2048);
            var pixel = P(_catC.Value) > 0 ? P(_catC.Value) : 3.45;
            var price = P(_catD.Value) > 0 ? P(_catD.Value) : 2500;
            _store.UpsertCamera(new CameraSpec
            {
                Id = $"cam-custom-{ts}",
                Brand = brand,
                Model = model,
                SensorType = SensorKind.Area,
                ResolutionX = resX,
                ResolutionY = resY,
                PixelSizeUm = pixel,
                SensorWidthMm = Format.Round(resX * pixel / 1000, 2),
                SensorHeightMm = Format.Round(resY * pixel / 1000, 2),
                SensorFormatLabel = "2/3\"",
                Mount = CameraMount.C,
                Shutter = ShutterType.Global,
                MaxFps = 24,
                Interface = CameraInterface.GigE,
                ColorType = ColorType.Mono,
                BodyLengthMm = 44,
                PriceCny = price,
            });
        }
        else if (tab == "lenses")
        {
            var lt = _catLensType.Value == "telecentric" ? LensType.Telecentric : _catLensType.Value == "macro" ? LensType.Macro : LensType.Fa;
            var a = P(_catA.Value) > 0 ? P(_catA.Value) : lt == LensType.Telecentric ? 0.5 : 16;
            var imageCircle = P(_catB.Value) > 0 ? P(_catB.Value) : 11;
            var price = P(_catC.Value) > 0 ? P(_catC.Value) : 1200;
            _store.UpsertLens(new LensSpec
            {
                Id = $"lens-custom-{ts}",
                Brand = brand,
                Model = model,
                LensType = lt,
                FocalLengthMm = lt == LensType.Telecentric ? 0 : a,
                Magnification = lt == LensType.Telecentric ? a : null,
                FixedWorkingDistanceMm = lt == LensType.Telecentric ? 65 : null,
                MaxImageCircleMm = imageCircle,
                SensorFormatLabel = "2/3\"",
                MinFNumber = 2.8,
                MaxFNumber = 16,
                Mount = CameraMount.C,
                MinWorkingDistanceMm = 100,
                ResolutionClassMp = 12,
                DistortionPct = 0.15,
                LengthMm = 45,
                PriceCny = price,
            });
        }
        else
        {
            if (!Ui.TryParseEnum<LightType>(_catLightType.Value, out var lt)) lt = LightType.RingHigh;
            var size = P(_catA.Value) > 0 ? P(_catA.Value) : 120;
            var power = P(_catB.Value) > 0 ? P(_catB.Value) : 15;
            var price = P(_catC.Value) > 0 ? P(_catC.Value) : 850;
            _store.UpsertLight(new LightSpec
            {
                Id = $"light-custom-{ts}",
                Brand = brand,
                Model = model,
                LightType = lt,
                Color = LightColor.White,
                SizeMm = size,
                MinWorkingDistanceMm = 30,
                MaxWorkingDistanceMm = 200,
                PowerW = power,
                StrobeSupported = true,
                PriceCny = price,
            });
        }

        ResetCatForm();
        _catShowAdd.Value = false;
    }

    async void ImportCatalogExcel()
    {
        try
        {
            var options = new FilePickerOptions { Title = "导入器件库 Excel", AllowMultiple = false };
            var xlsxType = new FilePickerFileType("Excel Workbook");
            xlsxType.Patterns.Add("*.xlsx");
            options.FileTypes.Add(xlsxType);
            var result = await Root.Platform.Files.PickFilesAsync(options);
            if (result.Status != PickerStatus.Ok || result.Value is null || result.Value.Count == 0) return;
            await using var stream = await result.Value[0].OpenReadAsync();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var (catalog, message) = CatalogIO.ParseXlsx(ms.ToArray());
            if (catalog is not null)
            {
                _store.MergeCatalog(catalog);
                _catFilter.Value = "";
                var merged = _store.State.Peek().Catalog;
                _catMsg.Value = $"{message}（当前库：相机 {merged.Cameras.Count} / 镜头 {merged.Lenses.Count} / 光源 {merged.Lights.Count}）";
            }
            else
            {
                _catMsg.Value = message;
            }
        }
        catch
        {
            _catMsg.Value = "解析 Excel 失败，请先点击「导出模板」按相同表头填写。";
        }
    }

    async void ExportCatalogTemplate()
    {
        try
        {
            var s = _store.State.Peek();
            var bytes = CatalogIO.BuildTemplateXlsx(s.Catalog);
            var path = await Exporters.SaveBytesAsync(Root.Platform, $"VisionSelection_硬件器件库_{DateTime.Now:yyyy-MM-dd}.xlsx", "xlsx",
                bytes, "导出器件库 Excel 模板");
            _catMsg.Value = path is null ? "已取消导出" : $"模板已导出：{path}";
        }
        catch (Exception ex)
        {
            _catMsg.Value = "导出失败：" + ex.Message;
        }
    }

    Node SmallInput(State<string> state, string placeholder, string width = "128px") => new Div
    {
        Style = $"width:{width}; flex-shrink:0; display:flex;",
        Children = new NodeList
        {
            new Input
            {
                Value = state.Value,
                Placeholder = placeholder,
                Size = ControlSize.Small,
                Class = "w-full",
                ValueChanged = v => state.Value = v,
            },
        },
    };

    Node BuildCatalogDialog(Ctx ctx)
    {
        var sk = ctx.Sk;
        var catalog = ctx.S.Catalog;
        var tab = _catTab.Value;
        var filter = _catFilter.Value.Trim();

        var header = DialogHeader(ctx, "视觉硬件器件库管理（支持自有料号与采购价导入）",
            $"当前库：工业相机 {catalog.Cameras.Count} 款 · 工业镜头 {catalog.Lenses.Count} 款 · 视觉光源 {catalog.Lights.Count} 款",
            () => _catalogOpen.Value = false);

        var tabs = new SegmentedControl
        {
            Value = tab,
            Size = ControlSize.Small,
            Options =
            [
                new SegmentedOption("cameras", $"工业相机 ({catalog.Cameras.Count})"),
                new SegmentedOption("lenses", $"工业镜头 ({catalog.Lenses.Count})"),
                new SegmentedOption("lights", $"视觉光源 ({catalog.Lights.Count})"),
            ],
            ValueChanged = v => { _catTab.Value = v; _catShowAdd.Value = false; },
        };

        var toolbar = new Div
        {
            Style = $"display:flex; flex-direction:row; align-items:center; gap:8px; flex-wrap:wrap; padding:12px 18px; border-bottom:1px solid {sk.Border}; flex-shrink:0;",
            Children = new NodeList
            {
                tabs,
                new Div
                {
                    Style = "width:200px; flex-shrink:0; display:flex;",
                    Children = new NodeList
                    {
                        new Input
                        {
                            Value = _catFilter.Value,
                            Placeholder = "筛选品牌或型号...",
                            Size = ControlSize.Small,
                            Class = "w-full",
                            ValueChanged = v => _catFilter.Value = v,
                        },
                    },
                },
                Ui.Spacer(),
                Ui.Btn(_catShowAdd.Value ? "收起新增" : "新增料号", _ => _catShowAdd.Value = !_catShowAdd.Value, _catShowAdd.Value ? ButtonVariant.Primary : ButtonVariant.Secondary, ControlSize.Small, ArcIcons.Plus),
                Ui.Btn("导入 Excel", _ => ImportCatalogExcel(), ButtonVariant.Secondary, ControlSize.Small, ArcIcons.Upload),
                Ui.Btn("导出模板", _ => ExportCatalogTemplate(), ButtonVariant.Secondary, ControlSize.Small, ArcIcons.Download),
                Ui.Btn("重置默认库", _ => _store.ResetCatalog(), ButtonVariant.Ghost, ControlSize.Small, ArcIcons.RotateCcw),
            },
        };

        var body = new NodeList();

        if (_catMsg.Value.Length > 0)
        {
            body.Add(new Div
            {
                Style = $"display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px; margin:10px 18px 0 18px; padding:8px 10px; background-color:{sk.AccentSubtle}; border:1px solid {sk.Accent}; border-radius:{Ui.N(sk.RadiusControl)}px;",
                Children = new NodeList
                {
                    new Text(_catMsg.Value) { Style = $"font-size:11.5px; color:{sk.Fg}; flex:1;" },
                    new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, OnClick = _ => _catMsg.Value = "", Children = new NodeList { new Icon { Document = ArcIcons.X, Size = "13px" } } },
                },
            });
        }

        // Add form
        if (_catShowAdd.Value)
        {
            var formFields = new NodeList { SmallInput(_catBrand, "品牌"), SmallInput(_catModel, "型号 (必填)") };
            if (tab == "cameras")
            {
                formFields.Add(SmallInput(_catA, "宽像素 X"));
                formFields.Add(SmallInput(_catB, "高像素 Y"));
                formFields.Add(SmallInput(_catC, "像元 µm"));
                formFields.Add(SmallInput(_catD, "参考价 ¥"));
            }
            else if (tab == "lenses")
            {
                var typeSelect = new Select
                {
                    Value = _catLensType.Value,
                    Size = ControlSize.Small,
                    Options =
                    [
                        new SelectOption("fa", "FA 定焦"),
                        new SelectOption("telecentric", "远心镜头"),
                        new SelectOption("macro", "微距镜头"),
                    ],
                    ValueChanged = v => _catLensType.Value = v,
                };
                formFields.Add(typeSelect);
                formFields.Add(SmallInput(_catA, _catLensType.Value == "telecentric" ? "倍率 (如0.5)" : "焦距 mm"));
                formFields.Add(SmallInput(_catB, "最大像圆 mm"));
                formFields.Add(SmallInput(_catC, "参考价 ¥"));
            }
            else
            {
                var lightSelect = new Select
                {
                    Value = _catLightType.Value,
                    Size = ControlSize.Small,
                    Options = Presets.LightTypeLabels.Select(kv => new SelectOption(Ui.EnumKey(kv.Key), kv.Value)).ToList(),
                    ValueChanged = v => _catLightType.Value = v,
                };
                formFields.Add(lightSelect);
                formFields.Add(SmallInput(_catA, "有效尺寸 mm"));
                formFields.Add(SmallInput(_catB, "功率 W"));
                formFields.Add(SmallInput(_catC, "参考价 ¥"));
            }
            formFields.Add(Ui.Btn("取消", _ => _catShowAdd.Value = false, ButtonVariant.Ghost, ControlSize.Small));
            formFields.Add(Ui.Btn("确认添加", _ => CreateCatalogItem(tab), ButtonVariant.Primary, ControlSize.Small));

            body.Add(new Div
            {
                Style = $"display:flex; flex-direction:column; gap:8px; margin:10px 18px 0 18px; padding:12px; background-color:{sk.Bg}; border:1px solid {sk.BorderSubtle}; border-radius:{Ui.N(sk.RadiusControl)}px;",
                Children = new NodeList
                {
                    new Text($"快速添加{(tab == "cameras" ? "工业相机" : tab == "lenses" ? "工业镜头" : "视觉光源")}") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                    new Div { Style = "display:flex; flex-direction:row; align-items:flex-end; gap:8px; flex-wrap:wrap;", Children = formFields },
                },
            });
        }

        // Table header + rows
        var headers = tab switch
        {
            "cameras" => new[] { "品牌", "型号", "规格概述", "参考价", "操作" },
            "lenses" => new[] { "品牌", "型号", "规格概述", "参考价", "操作" },
            _ => new[] { "品牌", "型号", "规格概述", "参考价", "操作" },
        };
        string cols = "170px 190px 1fr 90px 54px";

        var tableList = new NodeList
        {
            new Div
            {
                Style = $"display:grid; grid-template-columns:{cols}; gap:8px; padding:8px 18px; background-color:{sk.Subtle}; border-top:1px solid {sk.BorderSubtle}; border-bottom:1px solid {sk.BorderSubtle};",
                Children = new NodeList(headers.Select(h => (Node)new Text(h) { Style = $"font-size:11px; font-weight:600; color:{sk.Secondary};" }).ToArray()),
            },
        };

        var rowCount = 0;
        if (tab == "cameras")
        {
            foreach (var c in catalog.Cameras.Where(c => filter.Length == 0 || c.Brand.Contains(filter, StringComparison.OrdinalIgnoreCase) || c.Model.Contains(filter, StringComparison.OrdinalIgnoreCase)))
            {
                rowCount++;
                var cam = c;
                var spec = cam.SensorType == SensorKind.Line
                    ? $"{cam.ResolutionX}px 线阵 · {Format.Raw(cam.PixelSizeUm)}µm · {Format.Raw(cam.MaxLineRateKhz ?? 0)}kHz · {Presets.InterfaceLabel(cam.Interface)}"
                    : $"{cam.ResolutionX}×{cam.ResolutionY} · {Format.Raw(cam.PixelSizeUm)}µm · {cam.SensorFormatLabel} · {(cam.Shutter == ShutterType.Global ? "全局" : "卷帘")} · {Presets.InterfaceLabel(cam.Interface)}";
                tableList.Add(new Div
                {
                    Style = $"display:grid; grid-template-columns:{cols}; gap:8px; align-items:center; padding:8px 18px; border-bottom:1px solid {sk.BorderSubtle};",
                    Children = new NodeList
                    {
                        new Text(cam.Brand) { Style = $"font-size:11.5px; color:{sk.Secondary};" },
                        new Text(cam.Model) { Style = $"font-size:11.5px; font-weight:600; color:{sk.Fg}; font-family:Consolas, monospace;" },
                        new Text(spec) { Style = $"font-size:11px; color:{sk.Muted};" },
                        new Text($"¥{Format.Money(cam.PriceCny)}") { Style = $"font-size:11.5px; color:{sk.Fg}; font-family:Consolas, monospace;" },
                        new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, OnClick = _ => _store.DeleteCamera(cam.Id), Children = new NodeList { new Icon { Document = ArcIcons.Trash2, Size = "13px" } } },
                    },
                });
            }
        }
        else if (tab == "lenses")
        {
            foreach (var l in catalog.Lenses.Where(l => filter.Length == 0 || l.Brand.Contains(filter, StringComparison.OrdinalIgnoreCase) || l.Model.Contains(filter, StringComparison.OrdinalIgnoreCase)))
            {
                rowCount++;
                var lens = l;
                var spec = lens.LensType == LensType.Telecentric
                    ? $"{Format.Raw(lens.Magnification ?? 0)}x 双远心 · WD {Format.Raw(lens.FixedWorkingDistanceMm ?? 0)}mm · 像圆 {Format.Raw(lens.MaxImageCircleMm)}mm · {lens.Mount}口"
                    : $"f={Format.Raw(lens.FocalLengthMm)}mm · F{Format.Raw(lens.MinFNumber)}~{Format.Raw(lens.MaxFNumber)} · 像圆 {Format.Raw(lens.MaxImageCircleMm)}mm · {Format.Raw(lens.ResolutionClassMp)}MP级 · {lens.Mount}口";
                tableList.Add(new Div
                {
                    Style = $"display:grid; grid-template-columns:{cols}; gap:8px; align-items:center; padding:8px 18px; border-bottom:1px solid {sk.BorderSubtle};",
                    Children = new NodeList
                    {
                        new Text(lens.Brand) { Style = $"font-size:11.5px; color:{sk.Secondary};" },
                        new Text(lens.Model) { Style = $"font-size:11.5px; font-weight:600; color:{sk.Fg}; font-family:Consolas, monospace;" },
                        new Text(spec) { Style = $"font-size:11px; color:{sk.Muted};" },
                        new Text($"¥{Format.Money(lens.PriceCny)}") { Style = $"font-size:11.5px; color:{sk.Fg}; font-family:Consolas, monospace;" },
                        new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, OnClick = _ => _store.DeleteLens(lens.Id), Children = new NodeList { new Icon { Document = ArcIcons.Trash2, Size = "13px" } } },
                    },
                });
            }
        }
        else
        {
            foreach (var l in catalog.Lights.Where(l => filter.Length == 0 || l.Brand.Contains(filter, StringComparison.OrdinalIgnoreCase) || l.Model.Contains(filter, StringComparison.OrdinalIgnoreCase)))
            {
                rowCount++;
                var light = l;
                var spec = $"{Presets.LightTypeLabels[light.LightType]} · {Presets.LightColorLabels[light.Color]} · {Format.Raw(light.SizeMm)}mm · {Format.Raw(light.PowerW)}W · WD {Format.Raw(light.MinWorkingDistanceMm)}~{Format.Raw(light.MaxWorkingDistanceMm)}mm{(light.StrobeSupported ? " · 支持频闪" : "")}";
                tableList.Add(new Div
                {
                    Style = $"display:grid; grid-template-columns:{cols}; gap:8px; align-items:center; padding:8px 18px; border-bottom:1px solid {sk.BorderSubtle};",
                    Children = new NodeList
                    {
                        new Text(light.Brand) { Style = $"font-size:11.5px; color:{sk.Secondary};" },
                        new Text(light.Model) { Style = $"font-size:11.5px; font-weight:600; color:{sk.Fg}; font-family:Consolas, monospace;" },
                        new Text(spec) { Style = $"font-size:11px; color:{sk.Muted};" },
                        new Text($"¥{Format.Money(light.PriceCny)}") { Style = $"font-size:11.5px; color:{sk.Fg}; font-family:Consolas, monospace;" },
                        new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, OnClick = _ => _store.DeleteLight(light.Id), Children = new NodeList { new Icon { Document = ArcIcons.Trash2, Size = "13px" } } },
                    },
                });
            }
        }

        if (rowCount == 0)
        {
            tableList.Add(new Div
            {
                Style = "display:flex; align-items:center; justify-content:center; padding:36px;",
                Children = new NodeList { new Text(filter.Length > 0 ? "没有匹配的器件，试试修改筛选关键词。" : "暂无器件，点击「新增料号」或「导入 Excel」添加。") { Style = $"font-size:12px; color:{sk.Muted};" } },
            });
        }

        body.Add(new Div
        {
            Style = "flex:1; min-height:0; overflow-y:auto; display:flex; flex-direction:column; gap:0; margin-top:6px;",
            Children = tableList,
        });

        var panel = new Div
        {
            Style = "display:flex; flex-direction:column; height:100%; min-height:0;",
            Children = new NodeList { header, toolbar },
        };
        panel.Children.Add(new Div
        {
            Style = "flex:1; min-height:0; display:flex; flex-direction:column; overflow:hidden;",
            Children = body,
        });

        return Overlay(ctx, () => _catalogOpen.Value = false, panel, "width:1040px; height:660px; max-height:90%; max-width:96%;");
    }
}
