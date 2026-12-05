# 实现进度与限制

本轮提交建立 .NET 8 Core、WinUI 3 App、Export、Smoke 测试及构建脚本。环境没有 Windows 或 .NET SDK，因此未在本轮本地编译/运行。请以 CI 与实际 Windows 测试作为验收证据。

- M0：项目、SDK 版本与构建脚本已建立；Windows 运行和原生 SDK 测试未完成。
- M1：凸多边形、分边退线、ASCII DXF LWPOLYLINE、面积/指标和工程文件已编码；尚待真实 CAD 验证。
- M2：GB 55038-2025 第 4.1.2(1) 层高、3.2.6 城镇道路已读取来源；后者仅对确认道路红线保守推 5m，并非按建筑高度及立面精确分类。3.1.1 街坊控制表、3.1.2 日照、其他标准未完成；不能声称全国规范全覆盖。用户输入上限仅为项目约束或假设。
- M3：规则网格、朝向、错列/点板组合、整数层数分配及多方案排序已编码；复杂优化、真实性能与多样性还需测试。
- M4：原生 WinUI 3 工作台、分边编辑、方案列表与比较、二维/轴测三维绘图、缩放、旋转、取消、工程条件撤销重做已编码。尚无直接拖动楼栋、持续实时重算、GPU 三维相机、完整 MVVM；未进行实机视觉验收。
- M5：DXF、Rhino3dm 挤出实体、SketchUp C API 原生适配器、工程读写已编码。SKP 需要用户合法取得 x64 官方 SDK DLL 及其依赖，放在应用目录或系统 DLL 搜索路径；未分发 SDK。DXF/SKP/3DM 未经目标软件读回验证。无已发布的可执行包。

规则来源：https://www.mohurd.gov.cn/gongkai/zc/wjk/art/2025/art_66adac27fa2144bb86f98fe4c297efd6.html ；北京规自委公开对照文本：https://ghzrzyw.beijing.gov.cn/biaozhunguanli/bzzl/202506/P020250609570099619169.pdf （第 5–7 页，含 3.1.1、3.1.2、3.2.6、4.1.2）；官方标准原文及完整适用关系仍需复核。

技术资料：Windows App SDK https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/unpackage-winui-app ；Rhino3dm https://www.nuget.org/packages/rhino3dm/8.17.0 ；SketchUp SDK https://extensions.sketchup.com/developers/sketchup_c_api/sketchup/index.html 。

Windows 11 + VS2022/更高版本（.NET 8 SDK、Windows SDK、WinUI 工作负载）下运行 powershell -ExecutionPolicy Bypass -File scripts/build.ps1；不要将未通过的阶段标为完成。
