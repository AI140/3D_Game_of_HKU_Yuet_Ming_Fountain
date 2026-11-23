# 3D_Game_of_HKU_Yuet_Ming_Fountain 开发与协作规范

本文档由本项目截至 **2026-11-23** 的有效对话、用户要求和当前工程状态整理而来。
后续修改本项目前，应先阅读本文档，并通过 Tuanjie 编辑器验证当前场景。

## 1. 项目位置与版本

- 项目根目录：`E:\Tuanjie\3D_Game_of_HKU_Yuet_Ming_Fountain`
- Git 远端：`https://github.com/AI140/3D_Game_of_HKU_Yuet_Ming_Fountain.git`
- 当前开发分支：`develop`
- 当前编辑器：Tuanjie `1.10.1`
- 对应编辑器版本：`2022.3.62t13`
- 当前场景：`Assets/Scenes/SampleScene.scene`

当前仓库的最新开发提交为：

`d785a3e Feat: add fountain and water shader.`

用户明确要求后续开发在 `develop` 分支进行。不要擅自切换到其他分支。

项目必须保存在 E 盘。用户明确要求克隆时不要放到 C 盘。

## 2. 工作方式

- 修改前先运行 `git status`，保留工作区中所有与本任务无关的已有修改。
- 本地保存修改不会自动上传到 Git。只有执行 `git add`、`git commit` 和
  `git push origin develop` 后，修改才会进入远端。
- 用户未明确要求时，不要自动提交或推送。
- 场景、Prefab、材质和网格修改应通过 Tuanjie Editor API 完成，不要直接手改
  `.scene`、`.prefab`、`.mat` 或 `.asset` 的 YAML。
- 临时 Editor 脚本、临时测量报告和预览图必须在验证后删除。
- 完成场景修改后必须保存场景，并确认编辑器没有进入 Safe Mode。

## 3. 当前场景内容

`Assets/Scenes/SampleScene.scene` 当前包含：

- `Main Camera`
- `Directional Light`
- `CartoonCatPlayer`
- `YellowBag`
- `PlayableArea_YueMingFountain`
- `Yuet_Ming_Fountain`
- `BeverageCarton`
- `GameManager`
- `Yueming_WaterEffects`

场景必须保持可直接打开，不能停留在 `Untitled` 或 Safe Mode。

不要对上述已有物体做与本任务无关的移动、缩放、材质或组件修改。

## 4. Git 与编译错误修复（不可随意回退）

### 4.1 MCP for Unity 缺失源码

项目使用的迁移包为 `com.coplaydev.unity-mcp` 10.3.0。

根目录的 `.gitignore` 曾使用过宽泛的 `[Bb]uild/` 规则，导致：

`Packages/com.coplaydev.unity-mcp/Editor/Tools/Build/`

中的源码没有被 Git 跟踪，进而产生 `CS0234` 编译错误。

当前已经完成：

- 从官方 MCP for Unity `v10.3.0` 恢复 Build 目录下的源码与 `.meta` 文件。
- 将 `.gitignore` 规则收紧为只忽略项目根目录的 `/Build/`。
- 确认 `BuildJob.cs`、`BuildRunner.cs`、`BuildSettingsHelper.cs`、
  `BuildTargetMapping.cs` 均存在。

不得把 `.gitignore` 恢复为全局忽略 `Build/` 的写法。

### 4.2 Tuanjie 包依赖

项目的本地依赖中曾引用不存在的：

`cn.tuanjie.ai.generators`

该本地包指向未包含在仓库中的 `.codely-cli` 目录。为保证项目可打开，已从
`Packages/manifest.json` 和 `Packages/packages-lock.json` 中移除该缺失依赖。

不要在没有实际安装该包的情况下重新加入此依赖。

### 4.3 编辑器版本

项目当前按 Tuanjie `1.10.1` 使用。此前用 Tuanjie `1.6.14` 打开时出现过版本
不匹配和 Safe Mode，不应把该旧版本状态当作项目目标状态。

## 5. Yueming 水效迁移

水效来源目录：

`E:\Tuanjie\Yueming_waterfall\Assets\Yueming\Water`

已按迁移说明完整复制到：

`Assets/Yueming/Water`

共迁移 71 个文件，包含：

- 水效 Prefab
- Shader
- 材质
- 程序化网格
- 编辑器构建器
- 60 FPS 运行组件
- 预览图
- 英文及中文 README

主要文件：

- Prefab：`Assets/Yueming/Water/Yueming_WaterEffects.prefab`
- Shader：`Assets/Yueming/Water/Shaders/YuemingPortableWater.shader`
- 构建器：`Assets/Yueming/Water/Editor/YuemingWaterEffectBuilder.cs`
- 运行组件：`Assets/Yueming/Water/Runtime/YuemingWaterFrameRate.cs`
- 中文说明：`Assets/Yueming/Water/README_CN.txt`

水效使用内置渲染管线，不依赖外部贴图、第三方插件或后处理。

## 6. 水效层级硬约束

当前只允许使用以下 5 个透明水效渲染层：

1. `01_UpperPool_Water`
2. `02_LowerPool_Water`
3. `03_Upper_Overflow_Crest`
4. `04_UpperToLower_Waterfall`
5. `05_LowerPool_Impact_Foam`

除非用户明确要求并完成性能评估，不得重新增加中央瀑布重复层或覆盖整池的独立
涟漪层。

水幕必须连续覆盖完整的 180° 半弧形水池，不得因石块遮挡产生左右无水区或尾部
缺口。

## 7. 水效根节点与空间关系

`Yueming_WaterEffects` 根节点位于世界坐标：

`(0, 0, 2)`

旋转与 `Yuet_Ming_Fountain` 一致，约为绕 Y 轴 `180°`。

缩放为：

`(1, 1, 1)`

不要将水体根节点无条件改回 `(0,0,0)` 或无旋转状态。该根节点的变换用于把水效
预制体中的局部几何映射到当前喷泉模型和新增石块的实际朝向。

Shader 的 `_ImpactCenter` 使用世界坐标。当前有效水材质的落水中心为：

`(0, 0, 2.355)`

如果移动或旋转水体根节点，必须重新计算并同步 `_ImpactCenter`，否则涟漪会
偏离瀑布落点。

## 8. 当前水体几何基准

以下坐标为 Prefab 局部坐标，并经过上述根节点变换映射到场景。

- 上层水面高度：`y = 2.795`
- 上层水面中心：`z = -0.355`
- 上层水面半径：约 `2.73`
- 下层水面高度：`y = 0.445`
- 下层水面中心：`z = 1.858`
- 下层水面 X 半径：约 `7.36`
- 下层水面 Z 半径：约 `2.18`
- 瀑布覆盖角：约 `-0.51π` 至 `0.51π`
- 瀑布顶部：`y ≈ 2.812`
- 瀑布底部：`y ≈ 0.460`
- 瀑布底部半径：约 `3.22`

### 8.1 溢流口收紧要求

用户明确指出旧版水效在池沿外突出过多。当前已将：

- 溢流口外半径：从约 `3.07` 收到 `2.84`
- 瀑布顶部半径：从约 `3.045` 收到 `2.84`
- 溢流环内半径：保持 `2.62`
- 瀑布底部半径：保持 `3.22`

水面应从上层池沿内侧连续溢出，再沿弧形池壁向下流，不应形成明显外伸的横向
水檐。

如重新运行 `Tools/Yueming/Water/Build Portable Water Effects`，必须确认构建器
仍使用 `UpperSpillRadius = 2.84`，不能恢复到旧的 `3.045/3.07`。

除非用户明确要求，否则不要改变 180° 覆盖范围。

## 9. 石块与水体的关系

当前 `Yuet_Ming_Fountain` 已包含新增石块。水体应围绕石块存在，但不得：

- 被石块遮断成明显无水区
- 穿出下层弧形池壁
- 从石块外侧漂浮
- 让上层溢流水体明显突出于石砌池沿

已核对下层水面中心与喷泉池底中心基本一致：

- 下层水面世界中心 `z ≈ 0.142`
- `WB_PondBottom` 世界中心 `z ≈ 0.14193`

下层水面尺寸约为 `14.72 × 4.36`，池底约为 `14.872 × 4.443`，水体按池壁
内缩约 1%–2%。

## 10. 当前颜色与视觉要求

### 10.1 下层水池池底

池底材质：

`Assets/Environments/YuetMingFountain/Materials/WB_Color_WB_PondBottom.mat`

该材质仅用于 `WB_PondBottom`。

当前颜色为低饱和浅蓝灰：

`RGB(0.64, 0.74, 0.79)`，约等于 `#A3BDC9`。

历史颜色：

- 最初为高亮浅蓝 `RGB(0.701, 0.865, 0.931)`
- 用户随后要求改为浅米色，曾使用 `RGB(0.90, 0.84, 0.72)`
- 最终用户要求改为更淡、亮度略低的浅蓝，当前值为
  `RGB(0.64, 0.74, 0.79)`

除非再次明确要求，不要把池底恢复成米色或最初高亮青蓝色。

### 10.2 水体颜色

用户要求水体蓝色稍微加深，以使其更明显。

当前只调整了 5 个活动水效材质的 `_DeepColor` 和 `_ShallowColor`，未改变：

- 透明度
- 瀑布流速
- 水面波纹速度与强度
- 几何位置和尺寸

水体应保持较暗、透明、低饱和的浅青蓝灰色，不能变成高饱和亮蓝或乳白色。

## 11. 视觉效果硬要求

### 上层与下层水面

- 水体透明，可看到池壁和池底。
- 不使用明显规则斜纹、网格状高光或大面积周期波峰。
- `_Specular` 和 `_WaveStrength` 保持较低。

### 瀑布

- 水幕稀疏透明，池壁可透出。
- 以连续、细窄、近似竖直的水丝为主。
- 不使用硬阈值生成块状水纹。
- 泡沫应克制，不能形成整面白色水幕。
- 溢出位置应贴合上层水池弧形边沿。

### 下层涟漪

- 涟漪应从瀑布落点向池外扩散。
- 涟漪应细、低亮度并略有不规则断开。
- 涟漪参数使用 `_ImpactCenter`、`_ImpactRadius`、`_RippleSpacing`、
  `_RippleSpeed`、`_RippleStrength`、`_RippleFade` 控制。

## 12. 性能要求

`YuemingWaterFrameRate` 在运行时设置：

- `Application.targetFrameRate = 60`
- `QualitySettings.vSyncCount = 0`

不得无故增加透明 overdraw、重复网格或额外的全屏透明层。

## 13. 验证流程

修改水效或相关材质后，至少完成以下检查：

1. 确认当前场景为 `SampleScene`，而不是 `Untitled`。
2. 确认编辑器没有进入 Safe Mode。
3. 检查 Console 和 `Editor.log` 中没有新的 `error CS` 或 Shader 编译错误。
4. 确认 `Yueming_WaterEffects` 仍存在。
5. 确认 5 个水效子节点全部存在。
6. 确认所有 MeshRenderer 都有有效材质和 Shader。
7. 从背面和斜上方检查水体是否贴合弧形池壁。
8. 检查石块周围没有无水缺口，水体没有穿出池壁。
9. 检查水体根节点和 `_ImpactCenter` 没有错位。
10. 保存场景。

需要生成预览时，应使用临时相机或 Scene View 截图；不要修改现有 `Main Camera`。

## 14. 对话中已完成的环境与配置处理

- 项目已从 GitHub 克隆到 E 盘。
- 项目已切换到并保持在 `develop` 分支。
- Git 修改不会自动同步；需手动提交和推送。
- 用户安装了 Tuanjie `1.10.1`。
- 曾尝试把 1.10.1 编辑器界面自动化改为中文，但没有可靠生效。不要把编辑器界面
  假设为中文；当前编辑器可能仍显示英文。
- 项目曾因缺失 MCP Build 源码进入 Safe Mode，该问题已经修复。
- 项目已打开 `SampleScene`，不再停留在默认 Untitled 场景。
- Yueming 水效已完整迁入并放入场景。
- 用户手动校正过水体朝向；最终根节点与喷泉朝向一致。
- 下层池底已按用户多次要求调整颜色，最终采用低饱和浅蓝灰。
- 水体蓝色已按用户要求稍微加深。
- 上层溢流和瀑布顶部已收紧到池沿附近，不再明显向外突出。
- 当前场景已保存。

## 15. 不得随意执行的操作

- 不要删除或重命名已有场景、Prefab、材质、网格和脚本。
- 不要覆盖用户的未提交修改。
- 不要将完整 `Build/` 目录重新加入 `.gitignore`。
- 不要把缺失的 `cn.tuanjie.ai.generators` 依赖重新加入。
- 不要改变水体根节点的位置、旋转或缩放，除非同时完成喷泉匹配和落水中心校验。
- 不要改变 180° 水幕覆盖范围，除非用户明确要求。
- 不要修改 `Main Camera` 或全局渲染设置来“修复”预览问题。
- 不要在不检查石块位置的情况下移动水面。
- 不要将下层池底恢复为米色或高亮青蓝色。
