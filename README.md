# Lot_Test · 住宅强排

面向中国常规住宅地块的前期建筑形态自动生成工具。以 TestFit 的自动化与实时可视化为参考，在给定用地及形态约束下快速生成多套可比较、可导出的建筑体量方案。

**项目状态：M0–M5 初步代码已入库，尚未完成 Windows 构建与完整法规/格式验收。**

[实际实现进度、已知限制与构建说明](docs/IMPLEMENTATION.md)

Windows 下运行 `powershell -ExecutionPolicy Bypass -File scripts/build.ps1`；核心测试可独立运行 `dotnet run --project tests/LotTest.Smoke`。

## 产品流程

导入 DXF 闭合地块 → 选择法规分区 → 设置边界属性与必要规划条件 → 自动生成多方案 → 二维/三维比较 → 导出 CAD、SketchUp、Rhino。

首版仅支持中国、平坦规整新建住宅地块；不做 GIS 定位、场地绘制、消防、停车、内部道路、公共配套、户型深化及正式法规审查。

## 项目文档

- [产品需求](docs/PRODUCT.md)
- [技术架构](docs/ARCHITECTURE.md)
- [几何与强排算法](docs/SOLVER.md)
- [法规与规则治理](docs/REGULATIONS.md)
- [界面与交互](docs/UI.md)
- [数据模型与文件交换](docs/DATA.md)
- [测试与验收](docs/TESTING.md)
- [开发路线](docs/ROADMAP.md)
- [开发代理约定](AGENTS.md)

法规只在适用条件、条文有效性和计算逻辑核验后启用；初步体量不等同于正式合规设计。界面示例数据并非实际法规数值。

## 快速试用（待 Windows 构建通过）

1. 从 [Actions](https://github.com/KiYouJyo/Lot_Test/actions) 获取成功构建的 Windows x64 artifact，或运行本地构建脚本。
2. 打开 `LotTest.App.exe`，导入 `examples/rectangle.dxf`（200×100 m 合成示例）。
3. 指定气候区、确认项目条件及边界退线；默认值为概念假设，不是法定项目指标。
4. 生成方案、切换二维/三维、比较、导出。SKP 需要授权的官方 SDK 运行库。


## 预览版三维与文件交换

- 三维视图使用本地 WebGL 网格和轨道相机，需 WebView2 Runtime；不可用时显示轴测回退。
- 日照为基于概念体量、南向立面抽样及分区代表纬度的估算，不代表正式日照审查。
- DXF 和 3DM 为原生设计文件；DAE 为 SketchUp 支持的真实三维交换格式（不是 SKP）。原生 SKP 需要官方授权 SDK，可用 `LOTTEST_REQUIRE_SKP=1` 强制执行原生写入/读回验收。SDK 官网：https://extensions.sketchup.com/sketchup-sdk 。
- CI 发布必须经过核心、文件交换和桌面启动测试；当前运行结果以 Actions 为准。
