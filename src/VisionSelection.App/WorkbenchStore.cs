using AwAUI.UI;
using VisionSelection.Core;

namespace VisionSelection.App;

public sealed record PersistedState
{
    public int CatalogVersion { get; init; } = WorkbenchStore.CatalogVersion;
    public IReadOnlyList<VisionProject> Projects { get; init; } = [];
    public string ActiveProjectId { get; init; } = "";
    public string ActiveStationId { get; init; } = "";
    public HardwareCatalog Catalog { get; init; } = new();
    public bool DarkMode { get; init; }
}

/// <summary>由当前状态派生的全部核算结果（对应原 React useWorkbenchStore 的 useMemo 链）。</summary>
public sealed record Evaluation(
    VisionProject Project,
    VisionStation Station,
    OpticalCalculation Calc,
    LightingRecommendation LightingRec,
    IReadOnlyList<CandidateEvaluation> Solutions,
    CandidateEvaluation ActiveSolution,
    ProjectSummaryReport Report);

/// <summary>
/// 工作台状态的跨宿主持久化抽象：桌面端写 %APPDATA%/VisionSelectionAwA/workbench.json，
/// 浏览器（WebAssembly）端由宿主注入 localStorage 实现。
/// </summary>
public interface IWorkbenchPersistence
{
    string? Load();
    void Save(string json);
}

/// <summary>桌面端默认实现：%APPDATA%/VisionSelectionAwA/workbench.json。</summary>
public sealed class FileWorkbenchPersistence : IWorkbenchPersistence
{
    readonly string _savePath;

    public FileWorkbenchPersistence()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "VisionSelectionAwA");
        _savePath = Path.Combine(dir, "workbench.json");
    }

    public string? Load()
    {
        try
        {
            return File.Exists(_savePath) ? File.ReadAllText(_savePath) : null;
        }
        catch
        {
            return null;
        }
    }

    public void Save(string json)
    {
        try
        {
            var dir = Path.GetDirectoryName(_savePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(_savePath, json);
        }
        catch
        {
            // 忽略写入失败（与原 localStorage try/catch 行为一致）
        }
    }
}

/// <summary>
/// 工作台状态仓库：单一不可变状态 + 事件动作，镜像原 apps/web/src/store/useWorkbenchStore.ts 的全部业务动作。
/// 持久化通过 <see cref="Persistence"/> 注入（默认桌面文件，对应原 localStorage "vision-selection-workbench-v1"）。
/// </summary>
public sealed class WorkbenchStore
{
    public const int CatalogVersion = 2;
    public const string StorageKey = "vision-selection-workbench-v1";

    /// <summary>宿主可替换的持久化后端；未替换时使用桌面文件实现。</summary>
    public static IWorkbenchPersistence Persistence { get; set; } = new FileWorkbenchPersistence();

    public readonly State<PersistedState> State;

    PersistedState? _cachedState;
    Evaluation? _cachedEval;

    public WorkbenchStore()
    {
        State = new State<PersistedState>(LoadState());
    }

    // ------------------------------------------------------------------ persistence
    static string NowIso() => DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
    static string Uid(string prefix) => $"{prefix}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds():x}-{Guid.NewGuid():N}"[..(prefix.Length + 1 + 8 + 1 + 6)];

    static PersistedState CreateInitialState()
    {
        var ts = NowIso();
        var st1 = new VisionStation
        {
            Id = "st-init-1",
            Code = "ST01",
            Name = "铝壳表面划痕检测",
            Requirement = Presets.ScenarioPresets[0].Requirement,
            LockedHardware = new LockedHardware(),
            SelectedTier = SolutionTier.Recommended,
            Notes = "重点抑制铝壳表面镜面高光，优先打样确认蓝光低角度暗场效果。",
            UpdatedAt = ts,
        };
        var st2 = new VisionStation
        {
            Id = "st-init-2",
            Code = "ST02",
            Name = "连接器端子精密测量",
            Requirement = Presets.ScenarioPresets[1].Requirement,
            LockedHardware = new LockedHardware(),
            SelectedTier = SolutionTier.Recommended,
            Notes = "要求消除高低差透视误差，底部预留平行背光安装位。",
            UpdatedAt = ts,
        };
        var defaultProject = new VisionProject
        {
            Id = "proj-init-1",
            Name = "新能源PACK线视觉评估项目",
            Customer = "内部评估 / 示例客户",
            Owner = "FAE 工程师",
            Stations = [st1, st2],
            CreatedAt = ts,
            UpdatedAt = ts,
        };

        return new PersistedState
        {
            CatalogVersion = CatalogVersion,
            Projects = [defaultProject],
            ActiveProjectId = defaultProject.Id,
            ActiveStationId = st1.Id,
            Catalog = CatalogData.CloneCatalog(CatalogData.DefaultCatalog),
            DarkMode = false,
        };
    }

    PersistedState LoadState()
    {
        try
        {
            var raw = Persistence.Load();
            if (string.IsNullOrEmpty(raw)) return CreateInitialState();
            var parsed = JsonDefaults.Deserialize<PersistedState>(raw);
            if (parsed is null || parsed.Projects.Count == 0) return CreateInitialState();

            var fallback = CreateInitialState();
            var activeProject = parsed.Projects.FirstOrDefault(p => p.Id == parsed.ActiveProjectId) ?? parsed.Projects[0];
            if (activeProject.Stations.Count == 0) return CreateInitialState();
            var activeStation = activeProject.Stations.FirstOrDefault(s => s.Id == parsed.ActiveStationId) ?? activeProject.Stations[0];
            var catalogOk = parsed.CatalogVersion == CatalogVersion
                && parsed.Catalog is not null
                && parsed.Catalog.Cameras.Count > 0
                && parsed.Catalog.Lenses.Count > 0
                && parsed.Catalog.Lights.Count > 0;

            return new PersistedState
            {
                CatalogVersion = CatalogVersion,
                Projects = parsed.Projects,
                ActiveProjectId = activeProject.Id,
                ActiveStationId = activeStation.Id,
                Catalog = catalogOk ? parsed.Catalog! : fallback.Catalog,
                DarkMode = parsed.DarkMode,
            };
        }
        catch
        {
            return CreateInitialState();
        }
    }

    public void SaveSnapshot(PersistedState state)
    {
        try
        {
            Persistence.Save(JsonDefaults.Serialize(state));
        }
        catch
        {
            // 忽略写入失败（与原 localStorage try/catch 行为一致）
        }
    }

    // ------------------------------------------------------------------ derivation
    public Evaluation Evaluate(PersistedState s)
    {
        if (ReferenceEquals(_cachedState, s) && _cachedEval is not null) return _cachedEval;

        var project = s.Projects.FirstOrDefault(p => p.Id == s.ActiveProjectId) ?? s.Projects[0];
        var station = project.Stations.FirstOrDefault(st => st.Id == s.ActiveStationId) ?? project.Stations[0];
        var calc = Optics.CalculateOpticalRequirements(station.Requirement);
        var lightingRec = Lighting.RecommendLighting(station.Requirement, calc);
        var solutions = Matcher.GenerateSolutions(station.Requirement, calc, lightingRec, s.Catalog, station.LockedHardware);
        var activeSolution =
            solutions.FirstOrDefault(x => x.Tier == station.SelectedTier)
            ?? solutions.FirstOrDefault(x => x.Tier == SolutionTier.Recommended)
            ?? solutions[0];
        var report = Report.BuildProjectReport(project, s.Catalog);

        var eval = new Evaluation(project, station, calc, lightingRec, solutions, activeSolution, report);
        _cachedState = s;
        _cachedEval = eval;
        return eval;
    }

    // ------------------------------------------------------------------ mutations
    void Update(Func<PersistedState, PersistedState> updater) => State.Value = updater(State.Value);

    static PersistedState MapActiveProject(PersistedState prev, VisionProject project) =>
        prev with
        {
            Projects = prev.Projects.Select(p => p.Id == project.Id ? project : p).ToList(),
        };

    void MutateActiveStation(Func<VisionStation, VisionStation> updater)
    {
        Update(prev =>
        {
            var project = prev.Projects.FirstOrDefault(p => p.Id == prev.ActiveProjectId) ?? prev.Projects[0];
            var updatedProject = project with
            {
                UpdatedAt = NowIso(),
                Stations = project.Stations
                    .Select(st => st.Id == prev.ActiveStationId ? updater(st) with { UpdatedAt = NowIso() } : st)
                    .ToList(),
            };
            return MapActiveProject(prev, updatedProject);
        });
    }

    public void UpdateRequirement(Func<Requirement, Requirement> updater) =>
        MutateActiveStation(st => st with { Requirement = updater(st.Requirement) });

    public void ApplyPreset(string presetId)
    {
        var preset = Presets.ScenarioPresets.FirstOrDefault(p => p.Id == presetId);
        if (preset is null) return;
        MutateActiveStation(st => st with
        {
            Requirement = preset.Requirement,
            LockedHardware = new LockedHardware(),
            SelectedTier = SolutionTier.Recommended,
        });
    }

    public void SetLockedHardware(LockedHardware locked) =>
        MutateActiveStation(st => st with { LockedHardware = locked });

    public void ClearLockedHardware() =>
        MutateActiveStation(st => st with { LockedHardware = new LockedHardware(), SelectedTier = SolutionTier.Recommended });

    public void SetSelectedTier(SolutionTier tier) =>
        MutateActiveStation(st => st with { SelectedTier = tier });

    public void UpdateStationMeta(string stationId, string? name = null, string? notes = null)
    {
        Update(prev =>
        {
            var project = prev.Projects.FirstOrDefault(p => p.Id == prev.ActiveProjectId) ?? prev.Projects[0];
            var updatedProject = project with
            {
                UpdatedAt = NowIso(),
                Stations = project.Stations
                    .Select(s => s.Id == stationId
                        ? s with
                        {
                            Name = name ?? s.Name,
                            Notes = notes ?? s.Notes,
                            UpdatedAt = NowIso(),
                        }
                        : s)
                    .ToList(),
            };
            return MapActiveProject(prev, updatedProject);
        });
    }

    public void SelectStation(string stationId) => Update(prev => prev with { ActiveStationId = stationId });

    public void AddStation(string? presetId = null)
    {
        var preset = Presets.ScenarioPresets.FirstOrDefault(p => p.Id == presetId) ?? Presets.ScenarioPresets[0];
        Update(prev =>
        {
            var proj = prev.Projects.FirstOrDefault(p => p.Id == prev.ActiveProjectId) ?? prev.Projects[0];
            var nextNum = proj.Stations.Count + 1;
            var newSt = new VisionStation
            {
                Id = Uid("st"),
                Code = $"ST{nextNum:00}",
                Name = presetId is not null ? preset.Name : $"新建视觉工位 {nextNum}",
                Requirement = preset.Requirement,
                LockedHardware = new LockedHardware(),
                SelectedTier = SolutionTier.Recommended,
                Notes = "",
                UpdatedAt = NowIso(),
            };
            var updatedProj = proj with { Stations = [.. proj.Stations, newSt], UpdatedAt = NowIso() };
            return MapActiveProject(prev with { ActiveStationId = newSt.Id }, updatedProj);
        });
    }

    public void DuplicateStation(string stationId)
    {
        Update(prev =>
        {
            var proj = prev.Projects.FirstOrDefault(p => p.Id == prev.ActiveProjectId) ?? prev.Projects[0];
            var src = proj.Stations.FirstOrDefault(s => s.Id == stationId);
            if (src is null) return prev;
            var nextNum = proj.Stations.Count + 1;
            var copy = src with
            {
                Id = Uid("st"),
                Code = $"ST{nextNum:00}",
                Name = $"{src.Name} (副本)",
                Requirement = src.Requirement,
                LockedHardware = src.LockedHardware,
                UpdatedAt = NowIso(),
            };
            var updatedProj = proj with { Stations = [.. proj.Stations, copy], UpdatedAt = NowIso() };
            return MapActiveProject(prev with { ActiveStationId = copy.Id }, updatedProj);
        });
    }

    public void DeleteStation(string stationId)
    {
        Update(prev =>
        {
            var proj = prev.Projects.FirstOrDefault(p => p.Id == prev.ActiveProjectId) ?? prev.Projects[0];
            if (proj.Stations.Count <= 1) return prev;
            var remaining = proj.Stations.Where(s => s.Id != stationId).ToList();
            var nextActiveId = prev.ActiveStationId == stationId ? remaining[0].Id : prev.ActiveStationId;
            var updatedProj = proj with { Stations = remaining, UpdatedAt = NowIso() };
            return MapActiveProject(prev with { ActiveStationId = nextActiveId }, updatedProj);
        });
    }

    public void AddProject(string name, string customer, string owner)
    {
        var ts = NowIso();
        var firstStation = new VisionStation
        {
            Id = Uid("st"),
            Code = "ST01",
            Name = "主检测工位",
            Requirement = Presets.ScenarioPresets[0].Requirement,
            LockedHardware = new LockedHardware(),
            SelectedTier = SolutionTier.Recommended,
            Notes = "",
            UpdatedAt = ts,
        };
        var newProj = new VisionProject
        {
            Id = Uid("proj"),
            Name = string.IsNullOrWhiteSpace(name) ? "新建视觉选型项目" : name.Trim(),
            Customer = string.IsNullOrWhiteSpace(customer) ? "待填写客户" : customer.Trim(),
            Owner = string.IsNullOrWhiteSpace(owner) ? "FAE" : owner.Trim(),
            Stations = [firstStation],
            CreatedAt = ts,
            UpdatedAt = ts,
        };
        Update(prev => prev with
        {
            Projects = [newProj, .. prev.Projects],
            ActiveProjectId = newProj.Id,
            ActiveStationId = firstStation.Id,
        });
    }

    public void SelectProject(string projectId)
    {
        Update(prev =>
        {
            var proj = prev.Projects.FirstOrDefault(p => p.Id == projectId);
            if (proj is null || proj.Stations.Count == 0) return prev;
            return prev with { ActiveProjectId = proj.Id, ActiveStationId = proj.Stations[0].Id };
        });
    }

    public void UpdateProjectMeta(string? name = null, string? customer = null, string? owner = null)
    {
        Update(prev => prev with
        {
            Projects = prev.Projects
                .Select(p => p.Id == prev.ActiveProjectId
                    ? p with
                    {
                        Name = name ?? p.Name,
                        Customer = customer ?? p.Customer,
                        Owner = owner ?? p.Owner,
                        UpdatedAt = NowIso(),
                    }
                    : p)
                .ToList(),
        });
    }

    public void DeleteProject(string projectId)
    {
        Update(prev =>
        {
            if (prev.Projects.Count <= 1) return prev;
            var remaining = prev.Projects.Where(p => p.Id != projectId).ToList();
            var nextProj = prev.ActiveProjectId == projectId
                ? remaining[0]
                : remaining.FirstOrDefault(p => p.Id == prev.ActiveProjectId) ?? remaining[0];
            return prev with
            {
                Projects = remaining,
                ActiveProjectId = nextProj.Id,
                ActiveStationId = nextProj.Stations.Count > 0 ? nextProj.Stations[0].Id : "",
            };
        });
    }

    // ------------------------------------------------------------------ catalog CRUD
    public void UpsertCamera(CameraSpec cam) => UpdateCatalog(c => c.Cameras.Any(x => x.Id == cam.Id)
        ? c with { Cameras = c.Cameras.Select(x => x.Id == cam.Id ? cam : x).ToList() }
        : c with { Cameras = [cam, .. c.Cameras] });

    public void DeleteCamera(string id) => UpdateCatalog(c => c with { Cameras = c.Cameras.Where(x => x.Id != id).ToList() });

    public void UpsertLens(LensSpec lens) => UpdateCatalog(c => c.Lenses.Any(x => x.Id == lens.Id)
        ? c with { Lenses = c.Lenses.Select(x => x.Id == lens.Id ? lens : x).ToList() }
        : c with { Lenses = [lens, .. c.Lenses] });

    public void DeleteLens(string id) => UpdateCatalog(c => c with { Lenses = c.Lenses.Where(x => x.Id != id).ToList() });

    public void UpsertLight(LightSpec light) => UpdateCatalog(c => c.Lights.Any(x => x.Id == light.Id)
        ? c with { Lights = c.Lights.Select(x => x.Id == light.Id ? light : x).ToList() }
        : c with { Lights = [light, .. c.Lights] });

    public void DeleteLight(string id) => UpdateCatalog(c => c with { Lights = c.Lights.Where(x => x.Id != id).ToList() });

    void UpdateCatalog(Func<HardwareCatalog, HardwareCatalog> updater) =>
        Update(prev => prev with { Catalog = updater(prev.Catalog) });

    static IReadOnlyList<T> MergeById<T>(IReadOnlyList<T> baseList, IReadOnlyList<T>? extra, Func<T, string> key)
    {
        if (extra is null || extra.Count == 0) return baseList;
        var map = new Dictionary<string, T>();
        var order = new List<string>();
        foreach (var item in baseList)
        {
            var k = key(item);
            if (!map.ContainsKey(k)) order.Add(k);
            map[k] = item;
        }
        foreach (var item in extra)
        {
            var k = key(item);
            if (!map.ContainsKey(k)) order.Add(k);
            map[k] = item;
        }
        return order.Select(k => map[k]).ToList();
    }

    public void MergeCatalog(HardwareCatalog incoming) => UpdateCatalog(c => new HardwareCatalog
    {
        Cameras = MergeById(c.Cameras, incoming.Cameras, x => x.Id),
        Lenses = MergeById(c.Lenses, incoming.Lenses, x => x.Id),
        Lights = MergeById(c.Lights, incoming.Lights, x => x.Id),
    });

    public void ResetCatalog() => UpdateCatalog(_ => CatalogData.CloneCatalog(CatalogData.DefaultCatalog));

    public void ToggleDarkMode() => Update(prev => prev with { DarkMode = !prev.DarkMode });
}
