# 数据模型与文件交换

所有内部长度为 m、面积为 m²、角度为度（明确约定：从局部 +X 逆时针）；北向为相对局部坐标向量。原始 CAD 坐标/单位与局部坐标转换可逆。

## 核心对象

| 对象 | 关键字段 |
|---|---|
| Project | schemaVersion, projectId, site, inputs, ruleSnapshotId, solverSettings, schemes, selectedSchemeId |
| Site | sourceFile, unit, origin, northVector, boundaryVertices, edges, area |
| Edge | id, startVertexId, endVertexId, adjacentType, roadClass, setbackReference, setbackM, offset/referenceGeometry, provenance |
| Inputs | regulationZone, targetFar, farLimit, maxCoverage, heightLimitM, spacingPolicy, assumptions |
| Prototype | id, family, widthRange, depthRange, floorHeight, allowedFloors, defaultsVersion |
| Building | id, prototypeId, footprint, x, y, rotation, floors, floorHeight, height |
| Scheme | id, generationId, seed, family, buildings, metrics, ruleResults, score |
| RuleResult | ruleId, version, status, actual, required, unit, affectedObjectIds, reason, source |

未知输入以 null 表示，不得静默用 0 替代。所有默认值记录来源（规则/用户/经验/假设）。项目快照与导出结果一致。

## 导入

P0 DXF：先实现单个闭合 LWPOLYLINE，后续评估 POLYLINE、块及弧段。用户选择目标轮廓可处理多个实体；不自动拼接散线。读取 INSUNITS，缺失/无单位时要求确认；保留 WCS。对不支持的实体、曲线、倾斜平面及时报错。无地理定位，无原地绘制。

## 输出

| 格式 | 目标 | 具体要求 |
|---|---|---|
| DXF | P0 二维 | 闭合楼栋轮廓、地块、控制线，分别入 SITE / SETBACK / BUILDING 图层 |
| SKP | P0 目标 | 独立楼栋组/组件，真实三维封闭体量，长度单位明确 |
| 3DM | P0 目标 | 每栋可编辑封闭 Brep 或明确标注的实体等效模型，图层分类 |
| DWG | P1 | 依赖合规 SDK，先确保 DXF 可用于 CAD |
| CSV/JSON | 辅助 | 指标、方案 ID、规则版本、假设及未核验项 |

SketchUp C SDK 参考 https://extensions.sketchup.com/developers/sketchup_c_api/sketchup/index.html ；Rhino rhino3dm https://github.com/mcneel/rhino3dm 。先核验 SDK 权限、许可、平台和真实文件读写。不得用 OBJ 改扩展名冒充 SKP/3DM。

## 项目保存

建议 JSON 工程文件（扩展名暂定 .lottest），保存本地原始数据与快照，不依赖源 DXF 仍在原路径；版本迁移、原子写入、错误恢复。导出支持局部坐标或原始坐标，默认选择须明确。记录方案、来源、单位与规则快照版本。
