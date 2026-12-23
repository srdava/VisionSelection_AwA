namespace VisionSelection.App;

public sealed partial class WorkbenchPage
{
    Node BuildCompareView(Ctx ctx)
    {
        var sk = ctx.Sk;
        var req = ctx.Req;
        var calc = ctx.E.Calc;
        var lighting = ctx.E.LightingRec;
        var sol = ctx.E.ActiveSolution;
        var catalog = ctx.S.Catalog;
        var activeSol = sol;

        // Custom comparison pairs -> evaluated candidates
        var columns = new List<(string Key, string? PairId, CandidateEvaluation Ev)>();
        foreach (var s in ctx.E.Solutions)
        {
            columns.Add(($"{Ui.EnumKey(s.Tier)}-{s.Camera.Id}", null, s));
        }
        var customIdx = 0;
        foreach (var pair in _comparePairs.Value)
        {
            var cam = catalog.Cameras.FirstOrDefault(c => c.Id == pair.CameraId);
            var lens = catalog.Lenses.FirstOrDefault(l => l.Id == pair.LensId);
            if (cam is null || lens is null) continue;
            customIdx++;
            var ev = Matcher.EvaluateCandidate(req, calc, lighting, cam, lens, activeSol.Light,
                SolutionTier.Custom, $"自选对比 #{customIdx}", $"{cam.Brand.Split(' ')[0]} 自选", activeSol.SecondaryLight);
            columns.Add((pair.Id, pair.Id, ev));
        }

        var bestRes = columns.Min(c => c.Ev.Metrics.ActualPixelResMm);
        var bestPrice = columns.Min(c => c.Ev.TotalPriceCny);
        var bestScore = columns.Max(c => c.Ev.Score);
        var bestDof = columns.Max(c => c.Ev.Metrics.DofMm);
        var bestError = columns.Min(c => c.Ev.ErrorBudget.RssTotalErrorMm);

        var colCount = Math.Max(1, columns.Count);
        string GridStyle() => $"display:grid; grid-template-columns:148px repeat({colCount}, 196px); align-items:stretch;";

        Node CellDiv(string content, string style = "", string color = "", double size = 11.5, int weight = 400, string font = "Consolas, 'Cascadia Mono', monospace")
        {
            return new Div
            {
                Style = $"padding:9px 10px; border-left:1px solid {sk.BorderSubtle}; display:flex; flex-direction:column; gap:2px; justify-content:center; min-width:0; {style}",
                Children = new NodeList { new Text(content) { Style = $"font-size:{Ui.N(size)}px; color:{(color.Length > 0 ? color : sk.Fg)}; font-weight:{weight}; font-family:{font};" } },
            };
        }

        Node Row(string label, Func<(string Key, string? PairId, CandidateEvaluation Ev), Node> cellFactory)
        {
            var row = new Div
            {
                Style = GridStyle(),
                Children = new NodeList
                {
                    new Div
                    {
                        Style = $"padding:9px 10px; background-color:{sk.Bg}; display:flex; align-items:flex-start;",
                        Children = new NodeList { new Text(label) { Style = $"font-size:11.5px; font-weight:500; color:{sk.Secondary};" } },
                    },
                },
            };
            foreach (var col in columns) row.Children.Add(cellFactory(col));
            return row;
        }

        // Header row
        var header = new Div
        {
            Style = GridStyle() + $"background-color:{sk.Subtle};",
            Children = new NodeList
            {
                new Div
                {
                    Style = $"padding:10px; display:flex; align-items:center;",
                    Children = new NodeList { new Text("对比维度") { Style = $"font-size:11.5px; font-weight:600; color:{sk.Secondary};" } },
                },
            },
        };
        foreach (var col in columns)
        {
            var c = col;
            var isSelected = c.PairId is null && c.Ev.Tier == sol.Tier && c.Ev.Camera.Id == sol.Camera.Id;
            var headChildren = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:4px;",
                    Children = new NodeList
                    {
                        new Text(c.Ev.TierLabel) { Style = $"font-size:12px; font-weight:700; color:{(isSelected ? sk.Accent : sk.Fg)};" },
                        c.PairId is not null
                            ? new Button
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => _comparePairs.Value = _comparePairs.Value.Where(p => p.Id != c.PairId).ToList(),
                                Children = new NodeList { new Icon { Document = ArcIcons.Trash2, Size = "13px" } },
                            }
                            : (Node)new Text($"{Format.N(c.Ev.Score, 0)}分") { Style = $"font-size:10px; color:{sk.Muted}; font-family:Consolas, monospace;" },
                    },
                },
                new Text(c.Ev.Camera.Brand) { Style = $"font-size:10px; color:{sk.Muted};" },
            };
            header.Children.Add(new Div
            {
                Style = $"padding:8px 10px; border-left:1px solid {sk.BorderSubtle}; display:flex; flex-direction:column; gap:2px; background-color:{(isSelected ? sk.AccentSubtle : "transparent")};",
                Children = headChildren,
            });
        }

        // Matrix rows
        var matrix = new Div { Style = $"display:flex; flex-direction:column; background-color:{sk.Surface}; border-radius:{Ui.N(sk.RadiusPanel)}px; overflow:hidden;" };

        matrix.Children.Add(header);
        matrix.Children.Add(Row("相机型号与数量", c =>
        {
            var m = c.Ev;
            var node = new Div
            {
                Style = $"padding:9px 10px; border-left:1px solid {sk.BorderSubtle}; border-top:1px solid {sk.BorderSubtle}; display:flex; flex-direction:column; gap:2px;",
                Children = new NodeList
                {
                    new Text($"{m.Camera.Model} ×{m.CameraCount}") { Style = $"font-size:11.5px; font-weight:600; color:{sk.Fg}; font-family:Consolas, monospace;" },
                    new Text($"{m.Camera.ResolutionX}×{m.Camera.ResolutionY} · {Format.Raw(m.Camera.PixelSizeUm)}µm · {(m.Camera.Shutter == ShutterType.Global ? "全局" : "卷帘")}")
                    {
                        Style = $"font-size:10px; color:{sk.Muted};",
                    },
                },
            };
            return node;
        }));
        matrix.Children.Add(Row("镜头型号与像圆", c =>
        {
            var m = c.Ev;
            var lensDesc = m.Lens.LensType == LensType.Telecentric ? $"{Format.Raw(m.Lens.Magnification ?? 0)}x 双远心" : $"f={Format.Raw(m.Lens.FocalLengthMm)}mm";
            return new Div
            {
                Style = $"padding:9px 10px; border-left:1px solid {sk.BorderSubtle}; border-top:1px solid {sk.BorderSubtle}; display:flex; flex-direction:column; gap:2px;",
                Children = new NodeList
                {
                    new Text(m.Lens.Model) { Style = $"font-size:11.5px; font-weight:500; color:{sk.Fg}; font-family:Consolas, monospace;" },
                    new Text($"{lensDesc} · 像圆 {Format.Raw(m.Lens.MaxImageCircleMm)}mm") { Style = $"font-size:10px; color:{sk.Muted};" },
                },
            };
        }));
        matrix.Children.Add(Row("单像素精度 (越小越精)", c =>
        {
            var m = c.Ev.Metrics;
            var isBest = Math.Abs(m.ActualPixelResMm - bestRes) < 1e-6;
            var ok = m.ActualPixelResMm <= calc.RequiredPixelResMm * 1.02;
            var color = !ok ? "#e11d48" : isBest ? "#059669" : sk.Fg;
            return new Div
            {
                Style = $"padding:9px 10px; border-left:1px solid {sk.BorderSubtle}; border-top:1px solid {sk.BorderSubtle}; display:flex; flex-direction:row; align-items:center; gap:4px; flex-wrap:wrap;",
                Children = new NodeList
                {
                    new Text($"{Format.N(m.ActualPixelResMm, 4)} mm/px") { Style = $"font-size:11.5px; color:{color}; font-weight:{((isBest || !ok) ? 700 : 400)}; font-family:Consolas, monospace;" },
                    isBest ? new Text("★最优") { Style = "font-size:10px; color:#059669;" } : new Div(),
                },
            };
        }));
        matrix.Children.Add(Row("实际视野与靶面利用率", c =>
        {
            var m = c.Ev.Metrics;
            return new Div
            {
                Style = $"padding:9px 10px; border-left:1px solid {sk.BorderSubtle}; border-top:1px solid {sk.BorderSubtle}; display:flex; flex-direction:column; gap:2px;",
                Children = new NodeList
                {
                    new Text($"{Format.N(m.ActualFovXMm, 1)} × {Format.N(m.ActualFovYMm, 1)} mm") { Style = $"font-size:11.5px; color:{sk.Fg}; font-family:Consolas, monospace;" },
                    new Text($"利用率 {Format.N(m.FovUtilizationPct, 1)}%") { Style = $"font-size:10px; color:{(m.FovUtilizationPct < 45 ? "#d97706" : sk.Muted)};" },
                },
            };
        }));
        matrix.Children.Add(Row("工作距离 WD / 总高", c =>
        {
            var m = c.Ev.Metrics;
            var heightOver = req.MaxInstallHeightMm > 0 && m.TotalStackHeightMm > req.MaxInstallHeightMm * 1.02;
            return new Div
            {
                Style = $"padding:9px 10px; border-left:1px solid {sk.BorderSubtle}; border-top:1px solid {sk.BorderSubtle}; display:flex; align-items:center;",
                Children = new NodeList { new Text($"WD {Format.N(m.ActualWdMm, 0)}mm / 总高 {Format.N(m.TotalStackHeightMm, 0)}mm") { Style = $"font-size:11.5px; color:{(heightOver ? "#e11d48" : sk.Fg)}; font-family:Consolas, monospace;" } },
            };
        }));
        matrix.Children.Add(Row("核算景深 DoF", c =>
        {
            var m = c.Ev.Metrics;
            var isBest = Math.Abs(m.DofMm - bestDof) < 0.01;
            var ok = m.DofMm >= req.WorkpieceHeightDiffMm;
            var color = !ok ? "#d97706" : isBest ? "#059669" : sk.Fg;
            return new Div
            {
                Style = $"padding:9px 10px; border-left:1px solid {sk.BorderSubtle}; border-top:1px solid {sk.BorderSubtle}; display:flex; align-items:center;",
                Children = new NodeList { new Text($"{Format.N(m.DofMm, 2)} mm (艾里斑 {Format.N(m.AiryDiskUm, 2)}µm)") { Style = $"font-size:11.5px; color:{color}; font-family:Consolas, monospace;" } },
            };
        }));
        matrix.Children.Add(Row("相对进光指数 E_rel", c =>
        {
            var il = c.Ev.Illumination;
            var color = sk.StatusColor(il.Status);
            return new Div
            {
                Style = $"padding:9px 10px; border-left:1px solid {sk.BorderSubtle}; border-top:1px solid {sk.BorderSubtle}; display:flex; align-items:center;",
                Children = new NodeList { new Text($"{Format.N(il.RelativeExposureIndex, 1)} · {il.VerdictLabel.Split(' ')[0]}") { Style = $"font-size:11.5px; color:{color}; font-family:Consolas, monospace;" } },
            };
        }));
        matrix.Children.Add(Row("测量误差链 RSS", c =>
        {
            var eb = c.Ev.ErrorBudget;
            var isBest = Math.Abs(eb.RssTotalErrorMm - bestError) < 1e-6;
            var color = eb.Status == CheckStatus.Fail ? "#e11d48" : isBest ? "#059669" : sk.Fg;
            return new Div
            {
                Style = $"padding:9px 10px; border-left:1px solid {sk.BorderSubtle}; border-top:1px solid {sk.BorderSubtle}; display:flex; align-items:center;",
                Children = new NodeList { new Text($"±{Format.N(eb.RssTotalErrorMm, 4)} mm ({Format.N(eb.SafetyRatio, 2)}×)") { Style = $"font-size:11.5px; color:{color}; font-family:Consolas, monospace;" } },
            };
        }));
        matrix.Children.Add(Row("接口与带宽利用率", c =>
        {
            var m = c.Ev.Metrics;
            return new Div
            {
                Style = $"padding:9px 10px; border-left:1px solid {sk.BorderSubtle}; border-top:1px solid {sk.BorderSubtle}; display:flex; align-items:center;",
                Children = new NodeList { new Text($"{Presets.InterfaceLabel(c.Ev.Camera.Interface)} · {Format.N(m.BandwidthMBps, 1)}/{Format.Raw(m.InterfaceMaxMBps)} MB/s ({Format.N(m.BandwidthUtilizationPct, 1)}%)") { Style = $"font-size:11px; color:{sk.Fg}; font-family:Consolas, monospace;" } },
            };
        }));
        matrix.Children.Add(Row("工程校核状态", c =>
        {
            var e = c.Ev;
            Node content;
            if (e.FailCount > 0)
            {
                content = new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:4px;",
                    Children = new NodeList { Ui.IconNode(ArcIcons.CircleX, 13, "#e11d48"), new Text($"{e.FailCount}异常 / {e.WarnCount}预警") { Style = "font-size:11px; color:#e11d48; font-weight:600;" } },
                };
            }
            else if (e.WarnCount > 0)
            {
                content = new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:4px;",
                    Children = new NodeList { Ui.IconNode(ArcIcons.TriangleAlert, 13, "#d97706"), new Text($"{e.WarnCount}预警 · {e.PassCount}通过") { Style = "font-size:11px; color:#d97706; font-weight:600;" } },
                };
            }
            else
            {
                content = new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:4px;",
                    Children = new NodeList { Ui.IconNode(ArcIcons.CircleCheck, 13, "#059669"), new Text($"全项通过 ({e.PassCount})") { Style = "font-size:11px; color:#059669; font-weight:600;" } },
                };
            }
            return new Div
            {
                Style = $"padding:9px 10px; border-left:1px solid {sk.BorderSubtle}; border-top:1px solid {sk.BorderSubtle};",
                Children = new NodeList { content },
            };
        }));
        matrix.Children.Add(Row("综合评分 / 参考总价", c =>
        {
            var e = c.Ev;
            var isBestP = e.TotalPriceCny == bestPrice;
            var isBestS = e.Score == bestScore;
            return new Div
            {
                Style = $"padding:10px; border-left:1px solid {sk.BorderSubtle}; border-top:1px solid {sk.BorderSubtle}; display:flex; flex-direction:column; gap:3px;",
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:baseline; gap:4px;",
                        Children = new NodeList
                        {
                            new Text($"¥{Format.Money(e.TotalPriceCny)}") { Style = $"font-size:14px; font-weight:700; color:{(isBestP ? "#059669" : sk.Fg)}; font-family:Consolas, monospace;" },
                            isBestP ? new Text("最低成本") { Style = "font-size:10px; color:#059669;" } : new Div(),
                        },
                    },
                    new Text($"综合评分 {Format.N(e.Score, 0)}/100 {(isBestS ? "★最高分" : "")}") { Style = $"font-size:10px; color:{(isBestS ? sk.Accent : sk.Muted)};" },
                },
            };
        }));
        matrix.Children.Add(Row("快速选用", c =>
        {
            var col = c;
            return new Div
            {
                Style = $"padding:10px; border-left:1px solid {sk.BorderSubtle}; border-top:1px solid {sk.BorderSubtle};",
                Children = new NodeList
                {
                    new Button
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            if (col.PairId is not null)
                            {
                                _store.SetLockedHardware(new LockedHardware
                                {
                                    CameraId = col.Ev.Camera.Id,
                                    LensId = col.Ev.Lens.Id,
                                    LightId = col.Ev.Light.Id,
                                });
                            }
                            else
                            {
                                _store.SetSelectedTier(col.Ev.Tier);
                            }
                        },
                        Children = [new Text("设为当前工位方案")],
                    },
                },
            };
        }));

        var matrixWrap = new Div
        {
            Style = $"overflow-x:auto; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusPanel)}px; background-color:{sk.Surface};",
            Children = new NodeList { matrix },
        };

        // Add custom pair bar
        var camOptions = catalog.Cameras.Select(c => new SelectOption(c.Id, $"[{c.Brand.Split(' ')[0]}] {c.Model} ({c.ResolutionX}×{c.ResolutionY})")).ToList();
        var lensOptions = catalog.Lenses.Select(l => new SelectOption(l.Id, $"{l.Model} ({(l.LensType == LensType.Telecentric ? $"{Format.Raw(l.Magnification ?? 0)}x远心" : $"f={Format.Raw(l.FocalLengthMm)}mm")})")).ToList();

        var addBar = new Div
        {
            Style = $"display:flex; flex-direction:row; align-items:center; gap:10px; flex-wrap:wrap; padding:12px; background-color:{sk.Surface}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusPanel)}px;",
            Children = new NodeList
            {
                new Text("添加跨品牌横向 PK：") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                new Div
                {
                    Style = "width:250px; flex-shrink:0; display:flex;",
                    Children = new NodeList
                    {
                        new Select
                        {
                            Value = _compareCamId.Value,
                            Options = camOptions,
                            Size = ControlSize.Small,
                            Class = "w-full",
                            ValueChanged = v => _compareCamId.Value = v,
                        },
                    },
                },
                new Div
                {
                    Style = "width:230px; flex-shrink:0; display:flex;",
                    Children = new NodeList
                    {
                        new Select
                        {
                            Value = _compareLensId.Value,
                            Options = lensOptions,
                            Size = ControlSize.Small,
                            Class = "w-full",
                            ValueChanged = v => _compareLensId.Value = v,
                        },
                    },
                },
            },
        };
        var pairCount = _comparePairs.Value.Count;
        addBar.Children.Add(Ui.Btn($"加入对比 ({pairCount}/3)", _ =>
        {
            if (_comparePairs.Value.Count >= 3) return;
            var camId = _compareCamId.Value;
            var lensId = _compareLensId.Value;
            if (string.IsNullOrEmpty(camId) || string.IsNullOrEmpty(lensId)) return;
            _comparePairs.Value = [.. _comparePairs.Value, new ComparePair($"cmp-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}", camId, lensId)];
        }, ButtonVariant.Primary, ControlSize.Small, ArcIcons.Plus, pairCount >= 3));

        addBar.Children.Add(Ui.VSep(sk));
        addBar.Children.Add(new Text("快捷加品牌:") { Style = $"font-size:11px; color:{sk.Muted};" });
        foreach (var brandKeyword in new[] { "Basler", "映美精", "OPT", "海康" })
        {
            var kw = brandKeyword;
            addBar.Children.Add(Ui.Btn("+" + kw, _ =>
            {
                if (_comparePairs.Value.Count >= 3) return;
                var isLine = req.AcquisitionMode == AcquisitionMode.LineScan;
                var matchCam =
                    catalog.Cameras.FirstOrDefault(c => c.Brand.Contains(kw) && (isLine ? c.SensorType == SensorKind.Line : c.SensorType == SensorKind.Area) && c.ResolutionX >= calc.RequiredResX * 0.85)
                    ?? catalog.Cameras.FirstOrDefault(c => c.Brand.Contains(kw) && (isLine ? c.SensorType == SensorKind.Line : c.SensorType == SensorKind.Area));
                if (matchCam is null) return;
                _comparePairs.Value = [.. _comparePairs.Value, new ComparePair($"cmp-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}-{kw}", matchCam.Id, sol.Lens.Id)];
            }, ButtonVariant.Secondary, ControlSize.Small, disabled: pairCount >= 3));
        }

        return new Div
        {
            Style = "flex:1; min-height:0; overflow-y:auto; display:flex; flex-direction:column; gap:14px; padding:14px;",
            Children = new NodeList { addBar, matrixWrap },
        };
    }
}
