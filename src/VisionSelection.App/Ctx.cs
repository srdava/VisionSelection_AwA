using AwAUI.Controls.Primitives;

namespace VisionSelection.App;

/// <summary>页面构建上下文：一次 Build 内共享的状态快照 + 主题皮肤。</summary>
public sealed class Ctx
{
    public required WorkbenchStore Store { get; init; }
    public required PersistedState S { get; init; }
    public required Evaluation E { get; init; }
    public required Skin Sk { get; init; }

    public Requirement Req => E.Station.Requirement;
    public VisionStation Station => E.Station;
    public VisionProject Project => E.Project;
    public VisionProject FullProject => S.Projects.FirstOrDefault(p => p.Id == S.ActiveProjectId) ?? S.Projects[0];
    public ProjectSummaryReport Report => E.Report;

    public void UpdateReq(Func<Requirement, Requirement> updater) => Store.UpdateRequirement(updater);
}
