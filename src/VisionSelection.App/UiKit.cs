using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace VisionSelection.App;

/// <summary>当前 Arc 主题解析后的颜色/圆角快照，供内联样式与程序化 SVG 着色使用。</summary>
public sealed class Skin
{
    public ArcDesignTokens T { get; }
    public string Bg { get; }
    public string Surface { get; }
    public string Raised { get; }
    public string Subtle { get; }
    public string Fg { get; }
    public string Secondary { get; }
    public string Muted { get; }
    public string Border { get; }
    public string BorderSubtle { get; }
    public string Accent { get; }
    public string AccentSubtle { get; }
    public string AccentStrong { get; }
    public string AccentFg { get; }
    public string OnAccent { get; }
    public string Success { get; }
    public string Warning { get; }
    public string Danger { get; }
    public string SuccessSubtle { get; }
    public string WarningSubtle { get; }
    public string DangerSubtle { get; }
    public string Series1 { get; }
    public string Series2 { get; }
    public string Series3 { get; }
    public double RadiusControl { get; }
    public double RadiusPanel { get; }

    public Skin(ArcDesignTokens t)
    {
        T = t;
        Bg = Ui.Css(t.Background);
        Surface = Ui.Css(t.Surface);
        Raised = Ui.Css(t.SurfaceRaised);
        Subtle = Ui.Css(t.SurfaceMuted);
        Fg = Ui.Css(t.Foreground);
        Secondary = Ui.Css(t.TextSecondary);
        Muted = Ui.Css(t.TextMuted);
        Border = Ui.Css(t.Border);
        BorderSubtle = Ui.Css(t.BorderSubtle);
        Accent = Ui.Css(t.Accent);
        AccentSubtle = Ui.Css(t.AccentSubtle);
        AccentStrong = Ui.Css(t.AccentStrong);
        AccentFg = Ui.Css(t.AccentForeground);
        OnAccent = Ui.Css(t.ControlOn);
        Success = Ui.Css(t.Success);
        Warning = Ui.Css(t.Warning);
        Danger = Ui.Css(t.Danger);
        SuccessSubtle = Ui.Css(t.SuccessSubtle);
        WarningSubtle = Ui.Css(t.WarningSubtle);
        DangerSubtle = Ui.Css(t.DangerSubtle);
        Series1 = Ui.Css(t.Series1);
        Series2 = Ui.Css(t.Series2);
        Series3 = Ui.Css(t.Series3);
        RadiusControl = t.RadiusControl;
        RadiusPanel = t.RadiusPanel;
    }

    public string StatusColor(CheckStatus s) => s switch
    {
        CheckStatus.Pass => Success,
        CheckStatus.Warn => Warning,
        _ => Danger,
    };

    public string StatusSubtle(CheckStatus s) => s switch
    {
        CheckStatus.Pass => SuccessSubtle,
        CheckStatus.Warn => WarningSubtle,
        _ => DangerSubtle,
    };
}

public static class Ui
{
    public static string Hex(Color c)
    {
        static int B(float v) => Math.Clamp((int)Math.Round(v * 255f), 0, 255);
        return $"#{B(c.R):X2}{B(c.G):X2}{B(c.B):X2}";
    }

    public static string Css(Color c)
    {
        if (c.A >= 0.999f) return Hex(c);
        return Css(c, c.A);
    }

    public static string Css(Color c, double alpha)
    {
        static int B(float v) => Math.Clamp((int)Math.Round(v * 255f), 0, 255);
        return $"rgba({B(c.R)},{B(c.G)},{B(c.B)},{alpha.ToString("0.###", CultureInfo.InvariantCulture)})";
    }

    public static string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    // ------------------------------------------------------------------ layout primitives
    public static Div Div(string style, params Node[] children) => new()
    {
        Style = style,
        Children = new NodeList(children),
    };

    public static Div Div(params Node[] children) => new()
    {
        Children = new NodeList(children),
    };

    public static Div VStack(string style, params Node[] children) => new()
    {
        Style = "display:flex; flex-direction:column; " + style,
        Children = new NodeList(children),
    };

    public static Div HStack(string style, params Node[] children) => new()
    {
        Style = "display:flex; flex-direction:row; align-items:center; " + style,
        Children = new NodeList(children),
    };

    public static Text T(string text, string style) => new(text) { Style = style };

    public static Text Lab(string text, Skin sk, double size = 11, string? color = null, int weight = 400, string extra = "") =>
        new(text)
        {
            Style = $"font-size:{N(size)}px; color:{color ?? sk.Secondary}; font-weight:{weight}; {extra}",
        };

    public static Div Spacer() => new() { Style = "flex:1; min-width:0;" };

    public static Div HairLine(Skin sk) => new() { Style = $"height:1px; background-color:{sk.Border}; width:100%; flex-shrink:0;" };

    public static Div VSep(Skin sk) => new() { Style = $"width:1px; align-self:stretch; background-color:{sk.Border}; flex-shrink:0;" };

    public static Node IconNode(SvgDocument doc, double size, string color) => new Icon
    {
        Document = doc,
        Size = $"{N(size)}px",
    };

    // ------------------------------------------------------------------ common composed widgets
    public static Div Card(Skin sk, Node[] children, string extra = "") => new()
    {
        Style = $"display:flex; flex-direction:column; gap:10px; padding:14px; background-color:{sk.Surface}; border:1px solid {sk.Border}; border-radius:{N(sk.RadiusPanel)}px; {extra}",
        Children = new NodeList(children),
    };

    public static Text SectionTitle(string text, Skin sk) => new(text)
    {
        Style = $"font-size:11px; font-weight:600; letter-spacing:0.06em; color:{sk.Muted};",
    };

    public static Button Btn(
        string label,
        Action<PointerEvent> onClick,
        ButtonVariant variant = ButtonVariant.Secondary,
        ControlSize size = ControlSize.Small,
        SvgDocument? icon = null,
        bool disabled = false,
        string? extraClass = null)
    {
        NodeList children = new();
        if (icon is not null)
        {
            children.Add(new Icon { Document = icon, Size = "14px" });
        }
        if (label.Length > 0) children.Add(new Text(label));
        return new Button
        {
            Variant = variant,
            Size = size,
            Disabled = disabled,
            OnClick = onClick,
            Class = extraClass,
            Children = children,
        };
    }

    public static Node StatusTag(CheckStatus status, Skin sk, string? text = null)
    {
        var label = text ?? status switch
        {
            CheckStatus.Pass => "通过",
            CheckStatus.Warn => "预警",
            _ => "异常",
        };
        var icon = status switch
        {
            CheckStatus.Pass => ArcIcons.CircleCheck,
            CheckStatus.Warn => ArcIcons.TriangleAlert,
            _ => ArcIcons.CircleX,
        };
        return Badge(icon, label, status == CheckStatus.Pass ? BadgeVariant.Success : status == CheckStatus.Warn ? BadgeVariant.Warning : BadgeVariant.Danger);
    }

    public static Badge Badge(SvgDocument? icon, string text, BadgeVariant variant = BadgeVariant.Default)
    {
        NodeList children = new();
        if (icon is not null) children.Add(new Icon { Document = icon, Size = "11px" });
        children.Add(new Text(text));
        return new Badge { Variant = variant, Children = children };
    }

    public static Div Chip(Skin sk, string label, string value, string? valueColor = null) => new()
    {
        Style = $"display:flex; flex-direction:column; gap:2px; padding:8px 10px; background-color:{sk.Subtle}; border:1px solid {sk.BorderSubtle}; border-radius:{N(sk.RadiusControl)}px; min-width:0;",
        Children = new NodeList
        {
            new Text(label) { Style = $"font-size:10px; color:{sk.Muted};" },
            new Text(value) { Style = $"font-size:12px; font-weight:600; color:{valueColor ?? sk.Fg}; font-family:Consolas, 'Cascadia Mono', monospace;" },
        },
    };

    public static Node Field(string label, Skin sk, Node control) => new Div
    {
        Style = "display:flex; flex-direction:column; gap:4px; min-width:0;",
        Children = new NodeList
        {
            new Text(label) { Style = $"font-size:11px; color:{sk.Secondary};" },
            control,
        },
    };

    public static Node NumField(
        string label,
        double value,
        Action<double> onChanged,
        Skin sk,
        double? min = null,
        double? max = null,
        double step = 1,
        string? format = null,
        bool disabled = false)
    {
        return Field(label, sk, new NumberField
        {
            Value = value,
            Min = min,
            Max = max,
            Step = step,
            Format = format,
            Disabled = disabled,
            Size = ControlSize.Small,
            ValueChanged = onChanged,
        });
    }

    public static Node SelectField<T>(
        string label,
        T value,
        IReadOnlyDictionary<T, string> labels,
        Action<T> onChanged,
        Skin sk,
        bool enabled = true) where T : struct, Enum
    {
        var options = labels.Select(kv => new SelectOption(EnumKey(kv.Key), kv.Value)).ToList();
        return Field(label, sk, new Select
        {
            Value = EnumKey(value),
            Options = options,
            Size = ControlSize.Small,
            Disabled = !enabled,
            ValueChanged = key =>
            {
                if (TryParseEnum<T>(key, out var parsed)) onChanged(parsed);
            },
        });
    }

    public static Node CheckRow(string label, bool value, Action<bool> onChanged, Skin sk, string? hint = null)
    {
        NodeList list = new();
        if (hint is null)
        {
            list.Add(new Text(label) { Style = $"font-size:11.5px; color:{sk.Secondary};" });
        }
        else
        {
            list.Add(new Div
            {
                Style = "display:flex; flex-direction:column; gap:1px; min-width:0;",
                Children = new NodeList
                {
                    new Text(label) { Style = $"font-size:11.5px; color:{sk.Secondary};" },
                    new Text(hint) { Style = $"font-size:10px; color:{sk.Muted};" },
                },
            });
        }
        return new Div
        {
            Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
            Children = new NodeList
            {
                list.Count == 1 ? list[0] : new Div { Style = "display:flex; flex-direction:column;", Children = list },
                new Checkbox
                {
                    Checked = value,
                    CheckedChanged = onChanged,
                },
            },
        };
    }

    // ------------------------------------------------------------------ enum JSON key helpers
    public static string EnumKey<T>(T value) where T : struct, Enum =>
        JsonSerializer.Serialize(value, (JsonTypeInfo<T>)JsonDefaults.Options.GetTypeInfo(typeof(T))).Trim('"');

    public static bool TryParseEnum<T>(string key, out T value) where T : struct, Enum
    {
        try
        {
            value = JsonSerializer.Deserialize("\"" + key + "\"", (JsonTypeInfo<T>)JsonDefaults.Options.GetTypeInfo(typeof(T)));
            return true;
        }
        catch
        {
            value = default;
            return false;
        }
    }

    // ------------------------------------------------------------------ SVG + overlay labels
    public static Div SvgFrame(string svg, double width, double height, IEnumerable<Node>? labels = null, string extra = "")
    {
        var doc = SvgDocument.Parse(svg, SvgParseOptions.Default);
        var children = new NodeList
        {
            new Svg { Document = doc, Style = $"width:{N(width)}px; height:{N(height)}px; display:block;" },
        };
        if (labels is not null)
        {
            foreach (var l in labels) children.Add(l);
        }
        return new Div
        {
            Style = $"position:relative; width:{N(width)}px; height:{N(height)}px; flex-shrink:0; {extra}",
            Children = children,
        };
    }

    /// <summary>在 SVG 画布上叠加原生文本标签（相对画布左上角像素坐标；align: left/center/right）。</summary>
    public static Node Lbl(double x, double y, string text, string color, double size = 10, string align = "center", int weight = 400, bool verticalCenter = true)
    {
        var tx = align switch { "left" => "0%", "right" => "-100%", _ => "-50%" };
        var ty = verticalCenter ? "-50%" : "0%";
        return new Div
        {
            Style = $"position:absolute; left:{x.ToString("0.##", CultureInfo.InvariantCulture)}px; top:{y.ToString("0.##", CultureInfo.InvariantCulture)}px; transform:translate({tx},{ty}); font-size:{N(size)}px; color:{color}; font-weight:{weight}; white-space:nowrap; pointer-events:none; line-height:1.2;",
            Children = new NodeList { new Text(text) },
        };
    }

    public static string Esc(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
}
