using AwAUI.Imaging;
using AwAUI.Platform;

namespace VisionSelection.App;

public sealed partial class WorkbenchPage
{
    // ------------------------------------------------------------------ pixel simulation helpers
    static readonly Color ColBgDark = Color.Parse("#1e293b");
    static readonly Color ColBgLight = Color.Parse("#f8fafc");
    static readonly Color ColInk = Color.Parse("#0f172a");
    static readonly Color ColScratch = Color.Parse("#e2e8f0");
    static readonly Color ColPit = Color.Parse("#f8fafc");
    static readonly Color ColRefDefect = Color.Parse("#94a3b8");
    static readonly Color ColPin = Color.Parse("#cbd5e1");
    static readonly Color ColGrid = Color.Parse("#38bdf8");
    static readonly Color ColDivider = Color.Parse("#0b63ce");

    static double BezierX(double t) => (1 - t) * (1 - t) * 0.22 + 2 * (1 - t) * t * 0.5 + t * t * 0.78;
    static double BezierY(double t) => (1 - t) * (1 - t) * 0.72 + 2 * (1 - t) * t * 0.48 + t * t * 0.30;

    static Color SampleTarget(string target, double u, double v, double feat, Bitmap? bmp)
    {
        if (bmp is not null)
        {
            // 原实现：正方形左视窗内对上传图做 center-crop 铺满
            double aspect = bmp.Width / (double)bmp.Height;
            double dw = 1.0, dh = 1.0 / aspect;
            if (dh < 1.0) { dh = 1.0; dw = aspect; }
            var cropW = bmp.Width / dw;
            var cropH = bmp.Height / dh;
            var sx = (int)Math.Clamp(bmp.Width / 2.0 + (u - 0.5) * cropW, 0, bmp.Width - 1);
            var sy = (int)Math.Clamp(bmp.Height / 2.0 + (v - 0.5) * cropH, 0, bmp.Height - 1);
            return bmp.GetPixel(sx, sy);
        }

        switch (target)
        {
            case "measurement_edge":
            {
                if (u >= 0.14 && u <= 0.46 && v >= 0.2 && v <= 0.8) return ColInk;
                if (u >= 0.46 + feat && u <= 0.82 + feat && v >= 0.2 && v <= 0.8) return ColInk;
                var dx = u - 0.65; var dy = v - 0.5;
                if (dx * dx + dy * dy <= feat * feat) return ColPit;
                return ColBgLight;
            }
            case "barcode_dm":
            {
                const int n = 10;
                var ox = (1 - n * feat) / 2;
                var oy = (1 - n * feat) / 2;
                var cu = (u - ox) / feat;
                var cv = (v - oy) / feat;
                if (cu < 0 || cu >= n || cv < 0 || cv >= n) return ColBgLight;
                var c = (int)Math.Floor(cu);
                var r = (int)Math.Floor(cv);
                var isFinder = c == 0 || r == n - 1 || (r == 0 && c % 2 == 0) || (c == n - 1 && r % 2 == 1);
                var isData = ((r * 7 + c * 13 + r * c) % 3) == 0;
                return isFinder || isData ? ColInk : ColBgLight;
            }
            case "pin_array":
            {
                for (var i = 0; i < 6; i++)
                {
                    var x = 0.16 + i * feat * 2.2;
                    if (u >= x && u <= x + feat && v >= 0.24 && v <= 0.76) return ColPin;
                }
                return ColInk;
            }
            default: // defect_scratch
            {
                var dx = u - 0.35; var dy = v - 0.35;
                if (dx * dx + dy * dy <= feat * feat / 4) return ColPit;
                dx = u - 0.68; dy = v - 0.68;
                if (dx * dx + dy * dy <= feat * feat) return ColRefDefect;
                for (var i = 0; i <= 28; i++)
                {
                    var t = i / 28.0;
                    var bx = BezierX(t); var by = BezierY(t);
                    dx = u - bx; dy = v - by;
                    if (dx * dx + dy * dy <= feat * feat / 4) return ColScratch;
                }
                return ColBgDark;
            }
        }
    }

    static Color ToMono(Color c)
    {
        var g = (byte)Math.Clamp((int)Math.Round(0.299 * (c.R * 255) + 0.587 * (c.G * 255) + 0.114 * (c.B * 255)), 0, 255);
        return Color.FromRgb(g, g, g);
    }

    void DrawPixelSimulation(DrawingContext dc, Rect box, Requirement req, CandidateEvaluation sol, string target, double viewSpanMm, bool showGrid)
    {
        var left = box.Left;
        var top = box.Top;
        var W = box.Width;
        var H = box.Height;
        var halfW = W / 2;
        var D = Math.Min(halfW, H);

        var actualResMm = sol.Metrics.ActualPixelResMm;
        var minFeatureMm = req.MinFeatureMm;
        var featNorm = minFeatureMm / Math.Max(1e-6, viewSpanMm);
        var featPxHi = Math.Max(2f, (float)(minFeatureMm * (D / Math.Max(1e-6, viewSpanMm))));
        var bmp = _pixelBitmap;

        // ---- left: ideal high-res target ----
        if (bmp is not null)
        {
            double aspect = bmp.Width / (double)bmp.Height;
            double dw = D, dh = D / aspect;
            if (dh < D) { dh = D; dw = D * aspect; }
            var cropW = bmp.Width * (D / dw);
            var cropH = bmp.Height * (D / dh);
            var sx = Math.Max(0, (bmp.Width - cropW) / 2);
            var sy = Math.Max(0, (bmp.Height - cropH) / 2);
            dc.DrawImage(bmp, new Rect((float)sx, (float)sy, (float)cropW, (float)cropH), new Rect(left, top, (float)D, (float)D), ImageSampling.Linear, 1f);
        }
        else
        {
            void R(double u0, double v0, double u1, double v1, Color col) =>
                dc.FillRect(new Rect((float)(left + u0 * D), (float)(top + v0 * D), (float)((u1 - u0) * D), (float)((v1 - v0) * D)), col);
            void Circ(double cu, double cv, double r, Color col) =>
                dc.FillCircle(new Point((float)(left + cu * D), (float)(top + cv * D)), (float)(r * D), col);

            if (target == "measurement_edge")
            {
                R(0, 0, 1, 1, ColBgLight);
                R(0.14, 0.2, 0.46, 0.8, ColInk);
                R(0.46 + featNorm, 0.2, 0.82 + featNorm, 0.8, ColInk);
                Circ(0.65, 0.5, featNorm, ColPit);
            }
            else if (target == "barcode_dm")
            {
                R(0, 0, 1, 1, ColBgLight);
                const int n = 10;
                var ox = (1 - n * featNorm) / 2;
                var oy = (1 - n * featNorm) / 2;
                for (var r = 0; r < n; r++)
                {
                    for (var c = 0; c < n; c++)
                    {
                        var isFinder = c == 0 || r == n - 1 || (r == 0 && c % 2 == 0) || (c == n - 1 && r % 2 == 1);
                        var isData = ((r * 7 + c * 13 + r * c) % 3) == 0;
                        if (isFinder || isData) R(ox + c * featNorm, oy + r * featNorm, ox + (c + 1) * featNorm, oy + (r + 1) * featNorm, ColInk);
                    }
                }
            }
            else if (target == "pin_array")
            {
                R(0, 0, 1, 1, ColInk);
                for (var i = 0; i < 6; i++)
                {
                    var u0 = 0.16 + i * featNorm * 2.2;
                    R(u0, 0.24, u0 + featNorm, 0.76, ColPin);
                }
            }
            else
            {
                R(0, 0, 1, 1, ColBgDark);
                // subtle machined texture
                var texture = Color.FromRgba(148, 163, 184, 20);
                for (var y = 0; y < D; y += 4)
                {
                    dc.DrawLine(new Point((float)(left + 0), (float)(top + y)), new Point((float)(left + D), (float)(top + y)), texture, new Stroke(1f));
                }
                // fine diagonal scratch
                var pts = new Point[29];
                for (var i = 0; i <= 28; i++)
                {
                    var t = i / 28.0;
                    pts[i] = new Point((float)(left + BezierX(t) * D), (float)(top + BezierY(t) * D));
                }
                dc.DrawPolyline(pts, new Paint(ColScratch), new Stroke((float)featPxHi, StrokeCap.Round, StrokeJoin.Round));
                Circ(0.35, 0.35, featNorm / 2, ColPit);
                Circ(0.68, 0.68, featNorm, ColRefDefect);
            }
        }

        // ---- right: sensor pixel-sampled simulation ----
        var simCols = Math.Max(6, Math.Min(180, (int)Math.Round(viewSpanMm / Math.Max(1e-5, actualResMm))));
        var simRows = Math.Max(4, (int)Math.Round(simCols * H / halfW));
        var cellW = halfW / simCols;
        var cellH = H / simRows;
        var isMono = sol.Camera.ColorType == ColorType.Mono;

        for (var r = 0; r < simRows; r++)
        {
            var v = (r + 0.5) / simRows;
            for (var c = 0; c < simCols; c++)
            {
                var u = (c + 0.5) / simCols;
                var col = SampleTarget(target, u, v, featNorm, bmp);
                if (isMono) col = ToMono(col);
                dc.FillRect(new Rect((float)(left + halfW + c * cellW), (float)(top + r * cellH), (float)(cellW + 0.6), (float)(cellH + 0.6)), col);
            }
        }

        // pixel grid overlay
        if (showGrid && simCols <= 85)
        {
            var grid = Color.FromRgba(56, 189, 248, 90);
            var stroke = new Stroke(0.75f);
            for (var c = 0; c <= simCols; c++)
            {
                var x = (float)(left + halfW + c * cellW);
                dc.DrawLine(new Point(x, (float)top), new Point(x, (float)(top + H)), grid, stroke);
            }
            for (var r = 0; r <= simRows; r++)
            {
                var y = (float)(top + r * cellH);
                dc.DrawLine(new Point((float)(left + halfW), y), new Point((float)(left + W), y), grid, stroke);
            }
        }

        // center divider
        dc.DrawLine(new Point((float)(left + halfW), (float)top), new Point((float)(left + halfW), (float)(top + H)), ColDivider, new Stroke(2f));

        // scale bar
        var barMm = Format.Round(viewSpanMm / 4, 2);
        var barPx = (barMm / Math.Max(1e-6, viewSpanMm)) * halfW;
        dc.DrawLine(new Point((float)(left + 18), (float)(top + H - 15)), new Point((float)(left + 18 + barPx), (float)(top + H - 15)), ColGrid, new Stroke(2f));
    }

    async void PickPixelImage()
    {
        try
        {
            var options = new FilePickerOptions { Title = "选择工件实拍图", AllowMultiple = false };
            var imageType = new FilePickerFileType("Images");
            imageType.Patterns.Add("*.png");
            imageType.Patterns.Add("*.jpg");
            imageType.Patterns.Add("*.jpeg");
            imageType.Patterns.Add("*.bmp");
            imageType.Patterns.Add("*.webp");
            options.FileTypes.Add(imageType);

            var result = await Root.Platform.Files.PickFilesAsync(options);
            if (result.Status != PickerStatus.Ok || result.Value is null || result.Value.Count == 0) return;
            await using var stream = await result.Value[0].OpenReadAsync();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var bmp = ImageDecoder.Decode(ms.ToArray());
            _pixelBitmap?.Dispose();
            _pixelBitmap = bmp;
            _pixelHasUpload.Value = true;
        }
        catch
        {
            // 解码失败/取消时保持原状
        }
    }

    Node BuildPixelView(Ctx ctx)
    {
        var sk = ctx.Sk;
        var req = ctx.Req;
        var sol = ctx.E.ActiveSolution;
        var actualResMm = sol.Metrics.ActualPixelResMm;
        var minFeatureMm = req.MinFeatureMm;
        var hasUpload = _pixelHasUpload.Value;
        var target = _pixelTarget.Value;

        var defaultSpan = Math.Max(0.4, Format.Round(minFeatureMm * 14, 2));
        var viewSpanMm = _pixelSpanCustom.Value is double custom && Math.Abs(_pixelSpanBase.Value - minFeatureMm) < 1e-12
            ? custom
            : defaultSpan;
        var coveredPx = Format.Round(minFeatureMm / Math.Max(1e-5, actualResMm), 2);
        var sensorColsInView = Math.Max(6, Math.Min(180, (int)Math.Round(viewSpanMm / Math.Max(1e-5, actualResMm))));

        (string Id, string Label)[] targets =
        [
            ("defect_scratch", "表面划痕/微坑"),
            ("measurement_edge", "背光边缘/间隙"),
            ("barcode_dm", "二维码模块"),
            ("pin_array", "密集端子阵列"),
        ];

        var toolbarLeft = new Div { Style = "display:flex; flex-direction:row; align-items:center; gap:6px; flex-wrap:wrap;" };
        foreach (var (id, label) in targets)
        {
            var tid = id;
            var active = !hasUpload && target == tid;
            toolbarLeft.Children.Add(new Button
            {
                Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ =>
                {
                    if (_pixelBitmap is not null) { _pixelBitmap.Dispose(); _pixelBitmap = null; }
                    _pixelHasUpload.Value = false;
                    _pixelTarget.Value = tid;
                },
                Children = [new Text(label)],
            });
        }

        var toolbarRight = new Div
        {
            Style = "display:flex; flex-direction:row; align-items:center; gap:6px;",
            Children = new NodeList
            {
                new Button
                {
                    Variant = _pixelShowGrid.Value ? ButtonVariant.Primary : ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _pixelShowGrid.Value = !_pixelShowGrid.Value,
                    Children = new NodeList { new Icon { Document = ArcIcons.LayoutGrid, Size = "14px" }, new Text("像素网格") },
                },
                Ui.Btn("上传工件实拍图", _ => PickPixelImage(), ButtonVariant.Secondary, ControlSize.Small, ArcIcons.Image),
            },
        };
        if (hasUpload)
        {
            toolbarRight.Children.Add(Ui.Btn("还原靶标", _ =>
            {
                if (_pixelBitmap is not null) { _pixelBitmap.Dispose(); _pixelBitmap = null; }
                _pixelHasUpload.Value = false;
            }, ButtonVariant.Secondary, ControlSize.Small, ArcIcons.RotateCcw));
        }

        var toolbar = new Div
        {
            Style = $"display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px; padding:8px 14px; background-color:{sk.Surface}; border-bottom:1px solid {sk.Border}; flex-shrink:0; flex-wrap:wrap;",
            Children = new NodeList { toolbarLeft, toolbarRight },
        };

        // Drawing surface
        var snapshotTarget = target;
        var snapshotSpan = viewSpanMm;
        var snapshotGrid = _pixelShowGrid.Value;
        var surface = new DrawingSurface
        {
            Style = "width:680px; height:340px; flex-shrink:0;",
            Draw = pctx => DrawPixelSimulation(pctx.DrawingContext, pctx.ContentBox, req, sol, snapshotTarget, snapshotSpan, snapshotGrid),
        };

        // overlay labels
        var badges = new NodeList
        {
            new Div
            {
                Style = "position:absolute; left:10px; top:10px; padding:3px 7px; border-radius:4px; background-color:rgba(15,23,42,0.82); pointer-events:none;",
                Children = new NodeList
                {
                    new Text(hasUpload ? "原始上传工件图" : $"物理理想特征 ({Format.Raw(minFeatureMm)} mm)") { Style = "font-size:11px; font-weight:600; color:#f8fafc;" },
                },
            },
            new Div
            {
                Style = "position:absolute; left:350px; top:10px; padding:3px 7px; border-radius:4px; background-color:rgba(15,23,42,0.82); pointer-events:none;",
                Children = new NodeList
                {
                    new Text($"相机像素采样 ({Format.N(actualResMm, 4)} mm/px · {(sol.Camera.ColorType == ColorType.Mono ? "黑白" : "彩色")})") { Style = "font-size:11px; font-weight:600; color:#f8fafc;" },
                },
            },
            new Div
            {
                Style = "position:absolute; left:10px; bottom:8px; padding:3px 7px; border-radius:4px; background-color:rgba(15,23,42,0.75); pointer-events:none;",
                Children = new NodeList
                {
                    new Text($"{Format.N(Format.Round(viewSpanMm / 4, 2), 2)} mm") { Style = "font-size:10px; color:#e2e8f0; font-family:Consolas, monospace;" },
                },
            },
        };

        var canvasWrap = new Div
        {
            Style = "position:relative; width:680px; height:340px; border:1px solid " + sk.Border + $"; border-radius:{Ui.N(sk.RadiusControl)}px; overflow:hidden; flex-shrink:0;",
            Children = new NodeList { surface },
        };
        foreach (var b in badges) canvasWrap.Children.Add(b);

        var canvasArea = new Div
        {
            Style = $"flex:1; min-height:0; overflow:auto; display:flex; align-items:center; justify-content:center; padding:16px; background-color:{sk.Bg};",
            Children = new NodeList { canvasWrap },
        };

        // Footer controls
        var spanMin = Math.Max(0.2, Format.Round(minFeatureMm * 4, 2));
        var spanMax = Math.Max(4, Format.Round(minFeatureMm * 40, 1));
        var spanStep = Math.Max(0.05, Format.Round(minFeatureMm * 0.5, 2));
        var coveredColor = coveredPx >= req.PixelsPerFeature ? "#059669" : coveredPx >= 2 ? "#d97706" : "#e11d48";

        var footer = new Div
        {
            Style = $"display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:16px; padding:10px 14px; background-color:{sk.Surface}; border-top:1px solid {sk.Border}; flex-shrink:0;",
            Children = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:10px; flex:1;",
                    Children = new NodeList
                    {
                        Ui.Lab("局部视窗物理宽度", sk, 11, sk.Secondary, 400, "white-space:nowrap;"),
                        new Slider
                        {
                            Value = viewSpanMm,
                            Min = spanMin,
                            Max = spanMax,
                            Step = spanStep,
                            Class = "flex-1",
                            ValueChanged = v =>
                            {
                                _pixelSpanBase.Value = req.MinFeatureMm;
                                _pixelSpanCustom.Value = v;
                            },
                        },
                        new Text($"{Format.N(viewSpanMm, 2)} mm") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg}; width:70px; text-align:right; font-family:Consolas, monospace;" },
                    },
                },
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:4px; flex-shrink:0;",
                    Children = new NodeList
                    {
                        Ui.Lab("最小特征覆盖：", sk, 11, sk.Fg),
                        new Text($"{Format.N(coveredPx, 2)} px") { Style = $"font-size:12px; font-weight:700; color:{coveredColor}; font-family:Consolas, monospace;" },
                        Ui.Lab($"(目标 ≥ {Format.Raw(req.PixelsPerFeature)} px · 局部采样 {sensorColsInView} 列像素)", sk, 11, sk.Muted),
                    },
                },
            },
        };

        return new Div
        {
            Style = "flex:1; min-height:0; display:flex; flex-direction:column; overflow:hidden;",
            Children = new NodeList { toolbar, canvasArea, footer },
        };
    }
}
