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

## 补充实现

新增 BlockProfiles.cs：按 I/VII、II/VI、III/IV/V 三组与普通/低多层高密度两表进行概念上限预筛。表格数据交叉核对扫描原版文本及转写（https://www.huaxiajianyan.com/ueditor/php/upload/file/20250731/1753950899139510.pdf 和 https://calc.xycost.com/Engineering/html/%E5%9B%BD%E5%AE%B6%E6%A0%87%E5%87%86GB55%E7%B3%BB%E5%88%97%E5%B7%A5%E7%A8%8B%E5%BB%BA%E8%AE%BE%E5%BC%BA%E5%88%B6%E6%80%A7%E8%A7%84%E8%8C%83%E6%B8%85%E5%8D%95/%E8%A7%84%E8%8C%8333/GB55038-2025/031.htm）；北京对照件的 OCR 存在误差，不能仅依据其 OCR。普通布局按建筑面积/基底面积的平均层数向上归入类别，高密度按最大层数保守筛选；不是正式规则解释。下限、绿地、人口指标与实际地块适用性待审，不宣称完整合规。新增目标滑块节流重算、二维楼栋拖动后校核。此前 CI 核心测试已通过（a74f91f），本轮修改需重新测试。


首次 Windows CI 因 Rhino3dm AllLayers.Add 返回 void 编译失败，已改用 AddLayer。新增真实 3DM 写入/读回、实体/楼高检查及独立 ezdxf 解析测试。等待新提交的 CI 验证。


CI 28ba8dc（https://github.com/KiYouJyo/Lot_Test/actions/runs/47470136066）：Linux 核心测试通过；Windows 核心测试通过；3DM 真实文件读回、单位、楼栋数、封闭挤出体及高度通过。随后 WinUI C# 编译发现 Grid.SetRow/SetColumn 要求 FrameworkElement（不是 UIElement），本轮已修正；尚需重新构建确认。补充 1440×900 初始窗口、折叠高级条件、三列方案对比、排序和 rectangle.dxf 示例。


复查中修复了高级条件 Expander 重复挂载导致的潜在导入异常、撤销/重做对当前快照的一致性问题、工程法规版本和非法楼栋数据校验；增加梯形及非法建筑测试。此轮代码仍需 CI 验证。


2026-12-05：复核北京市规自委公开对照件第5、6页原始图像，IV区大寒日均为3h；I/II/III/VII区按人口2/3h，V/VI冬至1h。增加代表纬度或用户输入纬度的内部体量日照估算（南向立面每栋3个0.9m高抽样点、10分钟中点采样、局部平面射线与体量相交），可选筛选，不等同真实窗台日照合规；不需要地理定位。街坊表数值核对，但不自动假定实际计容、绿地或街坊适用性。


新增本地嵌入式 WebGL 三维场景（WinUI WebView2，独立网格、深度缓冲、透视相机、轨道旋转、滚轮缩放和右键平移，不联网）；不支持 WebGL 时回退原轴测图。当前尚未验证 Windows WebView2 运行及 GPU 场景交互；新增工程读回日照重算。


增加真实 COLLADA 1.4.1 三维交换导出（SketchUp 可导入），明确区分原生 SKP；SDK 官网目前不提供公共下载：https://extensions.sketchup.com/sketchup-sdk 。增加 Windows 桌面启动及实际二维/三维渲染 smoke test，不把编译成功等同于交互验收。等待 CI。


增加日照筛选搜索预算（最多96组不同候选特征，而非先只筛前8组）、拖动即时几何预览、重新导入时清空旧项目条件、GB 55031-2022 3.1/3.2 概念面积及高度口径的未核验说明，并将规则明细折叠避免堆叠小字。GB 55031 公开条文：https://gf.cabr-fire.com/m/article-41794.htm 。


CI a25885d：编译及 DXF/3DM/DAE 测试成功；桌面程序退出 0xC000027B，未生成 smoke report，因此该次发布未通过。新增启动阶段 trace、应用异常日志与 Windows 事件日志；WebView2 延迟至窗口 Loaded 初始化，避免启动时构造 WebView 控件。尚需重新运行验证。


WinUI 启动 0xC000027B 诊断：参考 Microsoft WindowsAppSDK #6673 已解决的同类发布配置问题，启用 EnableMsixTooling 与 .NET SelfContained，并在发布后验证资源索引存在；是否解决本项目启动问题以 CI 实测为准。https://github.com/microsoft/WindowsAppSDK/issues/6673


SKP 增加可选原生读回测试：通过 SUModelCreateFromFileWithStatus 重新打开文件，核验根组数、每栋6面及高度。设置 LOTTEST_REQUIRE_SKP=1 后缺 SDK 或读回失败均使验收失败。官方接口 https://extensions.sketchup.com/developers/sketchup_c_api/sketchup/struct_s_u_model_ref.html 。当前未获得运行库，原生 SKP 仍不标记已验证。


CI 736add9 的 trace 确认失败源为 MainWindow.InitializeComponent 的 XamlParseException（App 资源初始化成功），非求解或 WebGL。主窗口原本所有控件均由 C# 构建，现移除冗余 MainWindow.xaml，直接将 Root Grid 赋予 Window.Content，继续以启动 smoke 验证。


CI 0afc012 实际产物为 LotTest.App.pri、Microsoft.UI.pri、Microsoft.UI.Xaml.Controls.pri 等，检查不应仅接受 resources.pri 名称；修正检查，保留真实启动测试为最终判据。

