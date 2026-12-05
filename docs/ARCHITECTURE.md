# 技术架构

状态：建议技术基线，待 Windows 实机验证。首版优先单一 .NET/C# 进程，不引入 Python 服务或云依赖；若性能证据表明必要，再通过 ADR 增设独立求解进程。

## 模块划分

```mermaid
flowchart TD
  UI[WinUI 3 / MVVM] --> APP[Application: commands / jobs]
  APP --> CORE[Domain: site / scheme / metrics]
  APP --> SOLVER[Solver: generate / optimize]
  SOLVER --> RULES[Rules: resolve / validate]
  SOLVER --> GEO[Geometry: setbacks / intersections]
  RULES --> CORE
  GEO --> CORE
  APP --> IO[Import / export / project storage]
  IO --> CORE
  UI --> VIEW[2D / 3D viewport]
  VIEW --> CORE
```

| 建议项目 | 职责 |
|---|---|
| LotTest.App | WinUI 3、MVVM、窗口与页面、视图 |
| LotTest.Domain | 不可变项目、地块、楼栋、约束和指标数据模型 |
| LotTest.Geometry | 多边形、局部坐标、偏移、相交、距离 |
| LotTest.Rules | 规则快照、匹配、校核与来源追踪 |
| LotTest.Solver | 生成候选、搜索、去重、排名、取消 |
| LotTest.IO | DXF、项目持久化、SKP/3DM 导出适配器 |
| LotTest.Tests | 独立领域及几何测试、验收夹具 |

依赖方向：Domain 不依赖外部 UI；Geometry/Rules/Solver/IO 只依赖必要下层；App 负责组合。视图显示不可变 SchemeSnapshot，严禁维护第二套楼栋几何。

## 技术候选（非锁定版本）

Windows App SDK / WinUI 3，C#，MVVM（CommunityToolkit.Mvvm 候选）；二维渲染评估 Win2D 或 SkiaSharp；三维评估可与 WinUI 3 兼容的 DirectX/Helix 方案；二维几何评估 NetTopologySuite 或 Clipper2。DXF 评估 netDxf/ACadSharp；Rhino 评估 rhino3dm/openNURBS；SketchUp 评估官方 C SDK（平台、分发许可及版本）。依赖版本通过可构建 spike 确定并固定，不能将候选库视为已安装。

## 运行机制

- UI 线程仅处理交互和渲染；求解在后台任务中执行，CancellationToken 可取消，节流参数变化，使用 generationId 防止旧结果覆盖新结果。
- 搜索过程分批发布完整候选快照；失败和取消保留上一个有效方案。
- 项目文件记录 schemaVersion、原始单位/坐标、北向、规则快照、用户覆盖、求解种子与方案。
- 统一 SI 单位；大地坐标输入只做局部原点平移，不需要经纬度。显示舍入不得改变计算。
- 计算精度与性能采用明确公差；几何无效、NaN、溢出和资源限制均返回结构化错误。

## 技术决策记录

ADR-001（暂定）：纯 C# 核心优先；原因是简化部署、跨模块调试与实时交互。ADR-002（暂定）：规则以独立版本化 JSON + C# evaluator 表达，不执行任意脚本。ADR-003：Figma 静态设计稿不等于实现。所有暂定决策在 spike 后更新。
