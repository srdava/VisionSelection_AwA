using AwAUI.Imaging;

namespace VisionSelection.App;

public sealed record ComparePair(string Id, string CameraId, string LensId);

public sealed partial class WorkbenchPage : Component
{
    readonly WorkbenchStore _store = new();

    // 布局 / 模式
    readonly State<string> _centerTab = new("optical");
    readonly State<bool> _app3D = new(false);
    readonly State<bool> _catalogOpen = new(false);
    readonly State<bool> _projectsOpen = new(false);
    readonly State<bool> _exportOpen = new(false);
    readonly State<bool> _presetOpen = new(false);

    // 2D 光路视图
    readonly State<string> _geoMode = new("side");
    readonly State<bool> _showLightRays = new(true);

    // 需求面板单位切换
    readonly State<string> _featureUnit = new("mm");
    readonly State<string> _speedUnit = new("mm_s");

    // 横向 PK 自选对比
    readonly State<string> _compareCamId;
    readonly State<string> _compareLensId;
    readonly State<IReadOnlyList<ComparePair>> _comparePairs = new([]);

    // 硬件反推
    readonly State<ReverseCalcInput> _reverseInput;

    // 像素仿真
    readonly State<string> _pixelTarget;
    readonly State<bool> _pixelHasUpload = new(false);
    readonly State<bool> _pixelShowGrid = new(true);
    readonly State<double?> _pixelSpanCustom = new((double?)null);
    readonly State<double> _pixelSpanBase = new(0);
    Bitmap? _pixelBitmap;
    byte[]? _pixelBitmapKey;

    // 器件库弹窗
    readonly State<string> _catTab = new("cameras");
    readonly State<string> _catFilter = new("");
    readonly State<bool> _catShowAdd = new(false);
    readonly State<string> _catMsg = new("");
    readonly State<string> _catBrand = new("");
    readonly State<string> _catModel = new("");
    readonly State<string> _catA = new("");
    readonly State<string> _catB = new("");
    readonly State<string> _catC = new("");
    readonly State<string> _catD = new("");
    readonly State<string> _catLensType = new("fa");
    readonly State<string> _catLightType = new("ring_high");

    // 多工位项目弹窗
    readonly State<bool> _projCreating = new(false);
    readonly State<string> _projName = new("");
    readonly State<string> _projCustomer = new("");
    readonly State<string> _projOwner = new("");

    // 导出弹窗
    readonly State<string> _exportBusy = new("");
    readonly State<bool> _showChecklist = new(false);

    // 3D 工作台
    readonly State<Requirement3D> _req3D;
    readonly State<SolutionTier> _tier3D = new(SolutionTier.Recommended);
    readonly State<string> _lockedSensor3D = new("");
    readonly State<string> _subTab3D = new("checks");

    public WorkbenchPage()
    {
        var s = _store.State.Peek();
        var cat = s.Catalog;
        _compareCamId = new(cat.Cameras.FirstOrDefault(c => c.Brand.Contains("Basler"))?.Id ?? cat.Cameras[0].Id);
        _compareLensId = new(cat.Lenses.FirstOrDefault(l => l.LensType == LensType.Fa)?.Id ?? cat.Lenses[0].Id);

        var eval = _store.Evaluate(s);
        var sol = eval.ActiveSolution;
        var wd = Math.Round(sol.Metrics.ActualWdMm);
        _reverseInput = new(new ReverseCalcInput
        {
            CameraId = sol.Camera.Id,
            LensId = sol.Lens.Id,
            WorkingDistanceMm = wd > 0 ? wd : 250,
            FNumber = 5.6,
            ExposureUs = 500,
            LineSpeedMmPerSec = 0,
            MaxMotionBlurPx = 0.5,
            PixelsPerDefect = 3,
            UsePolarizer = false,
            UseBandpassFilter = true,
            StrobeEnabled = false,
            WavelengthNm = 630,
        });

        _pixelTarget = new(eval.Station.Requirement.Application switch
        {
            ApplicationType.Measurement => "measurement_edge",
            ApplicationType.Barcode => "barcode_dm",
            _ => "defect_scratch",
        });
        _req3D = new(CatalogData.Presets3D[0].Requirement);
    }

    protected override string? GlobalStyleSheet => """
        .blueprint-grid {
            background-image: radial-gradient(var(--grid-dot, #dce3ec) 1px, transparent 1px);
            background-size: 16px 16px;
        }
        .mono {
            font-family: Consolas, "Cascadia Mono", "Microsoft YaHei", monospace;
        }
        .vs-root {
            position: absolute;
            left: 0;
            top: 0;
            right: 0;
            bottom: 0;
            min-width: 0;
            min-height: 0;
            overflow: hidden;
            display: flex;
            flex-direction: column;
        }
        .vs-main {
            flex: 1;
            width: 100%;
            min-width: 0;
            min-height: 0;
            overflow: hidden;
            display: flex;
            flex-direction: row;
        }
        .vs-left {
            width: 316px;
            flex: 0 0 316px;
            min-width: 0;
            min-height: 0;
            overflow-y: auto;
            display: flex;
            flex-direction: column;
        }
        .vs-center {
            width: calc(100% - 692px);
            flex: 0 0 auto;
            min-width: 0;
            min-height: 0;
            overflow: hidden;
            display: flex;
            flex-direction: column;
        }
        .vs-right {
            width: 376px;
            flex: 0 0 376px;
            min-width: 0;
            min-height: 0;
            overflow-y: auto;
            display: flex;
            flex-direction: column;
        }
        """;

    protected override Node Build()
    {
        var state = _store.State.Value;
        var eval = _store.Evaluate(state);
        var sk = new Skin(ArcTheme.Tokens);
        var ctx = new Ctx { Store = _store, S = state, E = eval, Sk = sk };

        // 主题与持久化副作用（仅在状态变化后执行）
        UseEffect(() =>
        {
            ArcTheme.Apply(t => t.Dark(state.DarkMode));
            return null;
        }, state.DarkMode);
        UseEffect(() =>
        {
            _store.SaveSnapshot(state);
            return null;
        }, state);

        var app3D = _app3D.Value;

        Node main;
        if (app3D)
        {
            main = BuildVision3D(ctx);
        }
        else
        {
            main = new Div
            {
                Class = "vs-main",
                Children = new NodeList
                {
                    BuildRequirementPanel(ctx),
                    BuildCenterWorkspace(ctx),
                    BuildSolutionPanel(ctx),
                },
            };
        }

        var rootChildren = new NodeList
        {
            BuildTopBar(ctx, app3D),
            main,
        };

        if (!app3D)
        {
            if (_catalogOpen.Value) rootChildren.Add(BuildCatalogDialog(ctx));
            if (_projectsOpen.Value) rootChildren.Add(BuildProjectsDialog(ctx));
            if (_exportOpen.Value) rootChildren.Add(BuildExportDialog(ctx));
        }

        return new Div
        {
            Class = "vs-root",
            Style = $"background-color:{sk.Bg}; color:{sk.Fg}; font-size:12px;",
            Children = rootChildren,
        };
    }

    protected override void OnUnmount()
    {
        _pixelBitmap?.Dispose();
        _pixelBitmap = null;
    }
}
