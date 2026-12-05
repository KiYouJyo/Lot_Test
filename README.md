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
