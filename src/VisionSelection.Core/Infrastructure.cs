using static VisionSelection.Core.Format;

namespace VisionSelection.Core;

/// <summary>Whole-Line Supporting Hardware, Acquisition Port, 24V Power &amp; IPC Compute Planner.</summary>
public static class Infrastructure
{
    static readonly double[] StandardPsuW = [120, 240, 320, 480, 600, 1000, 1500];

    sealed record CardSpec(int PortsPerCard, string Name, double UnitPriceCny, string Spec);

    public static LineInfrastructurePlan PlanLineInfrastructure(IReadOnlyList<StationEvaluationBundle> stations)
    {
        var interfaceCounts = new List<(CameraInterface Interface, int Count)>();
        void AddInterface(CameraInterface key, int count)
        {
            var idx = interfaceCounts.FindIndex(x => x.Interface == key);
            if (idx >= 0) interfaceCounts[idx] = (key, interfaceCounts[idx].Count + count);
            else interfaceCounts.Add((key, count));
        }

        var totalCameraCount = 0;
        var totalBandwidthMBps = 0.0;
        var totalMegapixelsPerSec = 0.0;
        var deepLearningStationCount = 0;

        var cameraPowerW = 0.0;
        var lightAndControllerPowerW = 0.0;

        foreach (var st in stations)
        {
            var cam = st.Solution.Camera;
            var count = st.Solution.CameraCount;
            totalCameraCount += count;
            totalBandwidthMBps += st.Solution.Metrics.BandwidthMBps * count;

            var frameMp = cam.SensorType == SensorKind.Line
                ? (cam.ResolutionX * (st.Solution.Metrics.EffectiveLineRateKhz ?? 10) * 1000) / 1_000_000
                : ((cam.ResolutionX * (double)cam.ResolutionY) / 1_000_000) * st.Calc.RequiredFps;
            totalMegapixelsPerSec += frameMp * count;

            if (st.Requirement.UseDeepLearning == true)
            {
                deepLearningStationCount += 1;
            }

            AddInterface(cam.Interface, count);

            // Power estimation per camera & lighting
            var perCamW =
                cam.Interface == CameraInterface.TenGigE || cam.Interface == CameraInterface.CoaXPress || cam.SensorType == SensorKind.Line
                    ? 10
                    : cam.Interface == CameraInterface.FiveGigE
                        ? 6.5
                        : 4.5;
            cameraPowerW += perCamW * count;

            var primaryLightW =
                st.Lighting.Mode == LightingMode.Manual && st.Lighting.CustomPowerW is not null
                    ? st.Lighting.CustomPowerW.Value
                    : st.Solution.Light.PowerW;
            var secondaryLightW = st.Solution.SecondaryLight is not null ? st.Solution.SecondaryLight.PowerW : 0;
            const double controllerOverheadW = 12;
            lightAndControllerPowerW += primaryLightW + secondaryLightW + controllerOverheadW;
        }

        // Acquisition card / independent port planning
        var interfaceSummary = new List<InterfaceSummaryItem>();
        var infraBom = new List<BomLineItem>();

        var cardSpecs = new Dictionary<CameraInterface, CardSpec>
        {
            [CameraInterface.GigE] = new(4, "Intel 方案 4 口独立千兆 PoE 图像采集网卡 (PCIe)", 1350,
                "每口独占 1Gbps 带宽 + PoE 供电，杜绝多相机交换机共口丢帧"),
            [CameraInterface.FiveGigE] = new(2, "双口 5GigE/10GigE 工业图像采集网卡 (PCIe x8)", 2100,
                "支持巨帧与硬件校验，保障高速 5GigE 稳定传输"),
            [CameraInterface.TenGigE] = new(2, "双口万兆 10GigE 工业采集网卡 (PCIe x8)", 2400,
                "双口 10GbE 独立通道，支持线阵与 25MP/65MP 大面阵"),
            [CameraInterface.USB3] = new(4, "4 口独立主控芯片 USB3.0 工业采集扩展卡 (PCIe)", 980,
                "4 颗独立 Renesas/Fresco 主控，每口独占 5Gbps 带宽防掉线"),
            [CameraInterface.CoaXPress] = new(2, "CoaXPress CXP-12 4通道高速图像采集卡", 6800,
                "PCIe Gen3 x8，板载 2GB 缓存，支持编码器触发分频"),
            [CameraInterface.CameraLink] = new(1, "CameraLink Full/Deca 工业图像采集卡", 4800,
                "PCIe x4，支持 PoCL 供电与高速线阵采集"),
        };

        foreach (var (iface, count) in interfaceCounts)
        {
            var cfg = cardSpecs[iface];
            var cardCount = (int)Math.Ceiling(count / (double)cfg.PortsPerCard);
            var estCost = cardCount * cfg.UnitPriceCny;
            interfaceSummary.Add(new InterfaceSummaryItem
            {
                InterfaceType = iface,
                CameraCount = count,
                RecommendedCards = cfg.Name,
                CardCount = cardCount,
                EstimatedCostCny = estCost,
            });
            infraBom.Add(new BomLineItem
            {
                Category = "整线采集卡",
                Brand = "工业标准",
                Model = cfg.Name,
                SpecSummary = $"{cfg.Spec}（覆盖 {count} 台 {Presets.InterfaceLabel(iface)} 相机）",
                Quantity = cardCount,
                UnitPriceCny = cfg.UnitPriceCny,
                SubtotalCny = estCost,
            });
        }

        // 24V DC Power Supply sizing (1.5x safety margin)
        var totalLoadW = Round(cameraPowerW + lightAndControllerPowerW, 1);
        var requiredPsuW = totalLoadW * 1.5;
        var recommendedPsuW = StandardPsuW.FirstOrDefault(w => w >= requiredPsuW);
        if (recommendedPsuW == 0) recommendedPsuW = Math.Ceiling(requiredPsuW / 240) * 240;
        var psuPriceCny =
            recommendedPsuW <= 120 ? 220
            : recommendedPsuW <= 240 ? 360
            : recommendedPsuW <= 480 ? 580
            : recommendedPsuW <= 600 ? 820
            : 1280;
        var recommendedPsuSpec = $"明纬 (MeanWell) 24V {N(recommendedPsuW, 0)}W 导轨开关电源 (含 1.5x 安全裕量)";

        infraBom.Add(new BomLineItem
        {
            Category = "整线电源",
            Brand = "明纬 (MeanWell)",
            Model = $"NDR/SDR-{N(recommendedPsuW, 0)}-24",
            SpecSummary = $"24V DC {N(recommendedPsuW, 0)}W（负载估算 {N(totalLoadW, 1)}W × 1.5 安全系数）",
            Quantity = 1,
            UnitPriceCny = psuPriceCny,
            SubtotalCny = psuPriceCny,
        });

        // IPC Compute Tier Planning
        IpcRecommendation ipcRecommendation;
        var rationale = new List<string>
        {
            $"整线共 {stations.Count} 个工位 / {totalCameraCount} 台相机，峰值数据吞吐约 {N(totalBandwidthMBps, 0)} MB/s ({N(totalMegapixelsPerSec, 1)} MP/s)",
        };

        if (deepLearningStationCount >= 2 || totalBandwidthMBps > 1200 || totalCameraCount >= 7)
        {
            rationale.Add(
                deepLearningStationCount >= 2
                    ? $"含 {deepLearningStationCount} 个深度学习工位，需大显存 GPU 并行推理避免节拍排队"
                    : "高并发大带宽多目采集，需多 PCIe 插槽与高主频多核 CPU");
            ipcRecommendation = new IpcRecommendation
            {
                TierLabel = "旗舰 AI 多目视觉主机",
                CpuSpec = "Intel Core i9-14900 / Xeon W (24核)",
                RamSpec = "64GB DDR5 ECC/工业级内存",
                GpuSpec = "NVIDIA RTX 4080 Super 16GB / RTX A4000 (TensorRT FP16 推理)",
                StorageSpec = "2TB 工业 NVMe SSD (系统+存图双盘分离)",
                EstimatedCostCny = 26800,
                Rationale = rationale,
            };
        }
        else if (deepLearningStationCount == 1)
        {
            rationale.Add("含 1 个深度学习缺陷分割/分类工位，配置 16GB 显存独显确保 20~50ms 级推理节拍");
            ipcRecommendation = new IpcRecommendation
            {
                TierLabel = "AI 深度学习视觉工控机",
                CpuSpec = "Intel Core i7-13700 / 14700",
                RamSpec = "32GB DDR4/DDR5 双通道",
                GpuSpec = "NVIDIA RTX 4060 Ti 16GB (工业加固显卡支架)",
                StorageSpec = "1TB 工业级 NVMe SSD",
                EstimatedCostCny = 15800,
                Rationale = rationale,
            };
        }
        else if (totalCameraCount >= 3 || totalBandwidthMBps > 220)
        {
            rationale.Add("多工位传统视觉算法并行处理（Halcon/VisionMaster/OpenCV），建议 3U/4U 扩展槽工控机");
            ipcRecommendation = new IpcRecommendation
            {
                TierLabel = "标准多目视觉工控机",
                CpuSpec = "Intel Core i7-13700 (16核)",
                RamSpec = "32GB DDR4 工业级内存",
                GpuSpec = "集成核显（预留 PCIe x16 槽位，可按需加装独显）",
                StorageSpec = "1TB 工业 NVMe SSD",
                EstimatedCostCny = 9200,
                Rationale = rationale,
            };
        }
        else
        {
            rationale.Add("轻量级 1~2 相机传统视觉工位，无风扇紧凑型工控机即可稳定满速运行");
            ipcRecommendation = new IpcRecommendation
            {
                TierLabel = "紧凑型无风扇视觉工控机",
                CpuSpec = "Intel Core i5-12500 / 13500",
                RamSpec = "16GB DDR4 工业级内存",
                GpuSpec = "集成核显 (传统几何/斑点/读码算法足够)",
                StorageSpec = "512GB 工业 NVMe SSD",
                EstimatedCostCny = 5600,
                Rationale = rationale,
            };
        }

        infraBom.Add(new BomLineItem
        {
            Category = "视觉工控机",
            Brand = "研华 / 桦汉 / 工业级",
            Model = ipcRecommendation.TierLabel,
            SpecSummary = $"{ipcRecommendation.CpuSpec} · {ipcRecommendation.RamSpec} · {ipcRecommendation.GpuSpec}",
            Quantity = 1,
            UnitPriceCny = ipcRecommendation.EstimatedCostCny,
            SubtotalCny = ipcRecommendation.EstimatedCostCny,
        });

        var infraTotalCny = infraBom.Sum(i => i.SubtotalCny);

        return new LineInfrastructurePlan
        {
            StationCount = stations.Count,
            TotalCameraCount = totalCameraCount,
            TotalBandwidthMBps = Round(totalBandwidthMBps, 1),
            TotalMegapixelsPerSec = Round(totalMegapixelsPerSec, 1),
            DeepLearningStationCount = deepLearningStationCount,
            InterfaceSummary = interfaceSummary,
            PowerBudget = new PowerBudget
            {
                CameraPowerW = Round(cameraPowerW, 1),
                LightAndControllerPowerW = Round(lightAndControllerPowerW, 1),
                TotalLoadW = totalLoadW,
                RecommendedPsuW = recommendedPsuW,
                RecommendedPsuSpec = recommendedPsuSpec,
                EstimatedCostCny = psuPriceCny,
            },
            IpcRecommendation = ipcRecommendation,
            InfraBom = infraBom,
            InfraTotalCny = infraTotalCny,
        };
    }
}
