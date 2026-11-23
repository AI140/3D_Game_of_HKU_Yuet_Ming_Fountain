Yueming 水池与瀑布效果
========================

内容
- 上层半弧形水池水面
- 从上层前沿弧形溢流口落到下层水池的 180° 瀑布
- 溢流口与落水处的稀疏泡沫层
- 由下层水面材质计算出的向外放射涟漪
- 独立的 Prefab、网格、材质、Shader 和 60 FPS 限制组件

推荐迁移方式
1. 在 Unity/Tuanjie 中选择 Assets > Import Package > Custom Package。
2. 导入项目根目录的 Yueming_WaterEffects.unitypackage。
3. 将 Assets/Yueming/Water/Yueming_WaterEffects.prefab 拖入场景。
4. 保持 Prefab 根节点位置 (0,0,0)，或与 yueming_v1 模型使用相同的位置、旋转和缩放。
5. 如模型被整体移动，只需移动 Yueming_WaterEffects 根节点。

兼容性
- 使用内置渲染管线的 ShaderLab。
- 不依赖后处理、第三方插件或外部贴图。
- 水体动画由 Shader 时间参数驱动，预制体中的 YuemingWaterFrameRate
  将演示运行目标设为 60 FPS，并关闭垂直同步。
- 当前只使用 5 个透明水效渲染层，避免重复覆盖整池的透明绘制。

可调参数
- M_UpperPool_Water：上层水色、透明度、波纹速度。
- M_LowerPool_Water：下层水色与受瀑布影响的波纹。
- M_Waterfall_Main：水流稀疏度、流速、条纹透明度和上下泡沫。
- M_Impact_Foam：落水泡沫和扩散涟漪强度。
