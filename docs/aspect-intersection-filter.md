# 性相交集筛选：实现与验证 / Implementation and validation

独立原生 MOD `Aspect Intersection Filter Native`，命名空间 `AspectIntersectionFilter`，版本 0.1.1。每项条件表示性相至少 1 点，全部取交集。不做回忆产出预测，不保存筛选条件或知识记录，不改原版存档。

## 安装结构

```text
mods/
  AspectIntersectionFilterNative/
    synopsis.json
    cover.png
    dll/
      AspectIntersectionFilterNative.dll
      0Harmony.dll
      Harmony.LICENSE
```

启用官方 GHIRBI 与本 MOD 后完全重启。游戏按 synopsis 名称去空格，寻找同名 DLL、全局类 `AspectIntersectionFilterNative` 及静态 `Initialise()`。安装脚本只复制文件，不改玩家 `mods.txt`；只有隔离测试脚本设置自己的测试配置。卸载前关闭游戏，删除本 MOD 文件夹并重启即可，无额外数据需要清理。

## 实际程序集依据

已核验 Windows x64、游戏 `2026.1.f.3`、Unity `2022.3.62f3` / Mono。

`SecretHistories.Main.dll` SHA-256：`1b93a4f72048ff2cbb72c7f67f6a0d2bde5c51e3e61bc203b724e90d109b9031`。

本机程序集反编译与运行结果是具体类、方法、字段的依据。当前会话 REA 工具不可用，使用本地 ILSpy CLI 读取已安装程序集；调查输出在被忽略的 `investigation/`，不分发游戏反编译代码。

| 已核验入口 | 用途 |
|---|---|
| `UnityEngine.UI.Button.OnPointerClick(PointerEventData)` | 原生性相 Artwork 的点击接收者是子 Button；Prefix 只处理其父链属于 ElementFrame 的非拖动中键。其他按钮、左/右键保留原版处理。 |
| `SecretHistories.UI.Aspects.ElementFrame.OnPointerClick(PointerEventData)` | 同时保留父级性相框直接接收点击的入口，支持图标外的框体区域。 |
| `AureateElementFrame.OnPointerEnter` / `OnPointerExit` | 筛选期间复用原生 notifier 与悬浮色，不启动单性相循环脉冲。初次点击用原版退出方法结束当前帧的循环。 |
| 全局 `CameraDragRect.Awake` | 给原生桌面空白接收对象附加自己的 IPointerClickHandler；首次筛选通过 Watchman 补挂已存在对象。 |
| 全局 `ClickCatcher.OnPointerClick` | 原版为空方法，Postfix 清除左键、未拖动的空白面板点击。 |
| `HornedAxe.GetSpheres()` | 使用游戏已登记球体目录，不每帧扫描场景对象。 |
| `HornedAxe.OnAnySphereChanged`、`OnTokensChangedForAnySphere`、`RegisterSphere`、`DeregisterSphere` | Postfix 将事件合并为下一帧的一次刷新。 |
| `Sphere.Shroud` / `Unshroud` | 原方法不保证发目录通知，补充刷新。 |
| `Token.Manifest` / `Remanifest` | 展示形态更换后重新绑定图片。 |
| `ElementStack.OnChanged` | 激活期间订阅候选载荷，包括当前不匹配者，跟随实际性相/数量变化。 |
| `Compendium.OnPostImportFinal`、`Concursum.SetNewCulture` | 内容和语言更新后刷新；保留 ID，失效性相则清除。 |
| `Watchman.ForgetEverything`、Unity `sceneUnloaded` | 清除筛选、订阅和自有标记，防止跨局残留。 |

候选为 World、Threshold、Output 类别。排除失效球体、Shrouded、ContentsHidden、非 ElementStack、失效/数量非正/Metafictional 载荷和 IsShrouded 物品；token 去重。每次刷新调整订阅集合，清除时全部取消订阅。

匹配读取 `ElementStack.GetAspectsDividedByQuantity(false)`：单件物品的当前性相，含原生变异/动态性相，不放大堆叠数量、不加入物品自身 ID。所有已选 ID 的 AspectValue 必须大于 0。点击条件只接受当前 Compendium 中 `IsAspect && !IsHidden` 的元素。实现不硬编码性相列表；`forge`、`tool` 只出现在测试中。

## UI 所有权与兼容性

原版 Card、Book、Physical 的高亮与悬浮/选中/槽位提示共用，AttentionPls 又会淡出；部分 Unhighlight 会重置其他状态。因此本 MOD 不用原生 Highlight/Unhighlight 维持筛选，也不清除其他功能的高亮。

读取已验证字段：`CardManifestation.artwork`、`BookManifestation.frontCoverImage/spineImage`、`PhysicalManifestation.artwork`。`ArtworkOutline` 在原图片下添加 `AspectBorder : MaskableGraphic`，绘制空心金色边框与透明外沿，使用 `UIStyle.GetGlowColor(Hint)`。不改原图片材质、颜色、尺寸；边框不拦截射线，跟随父对象和蒙版。书籍封面、书脊分别绑定；每张候选图片最多一个标记，移除时先停用再销毁。

边框表示图片矩形范围，不描摹家具透明美术的精确轮廓。独立 sprite + Outline 方案经截图确认不够明显，最终采用自有网格边框。原生三类以外的自定义 manifestation 可以计入命中数，但可能缺少边框，需适配其可见图片字段。

不创建条件栏、计数器、额外 Canvas 或其他面板。高亮是唯一新增视觉效果，原生性相名称与详情仍由游戏本地化。语言切换后按原性相 ID 保持筛选。

筛选期间保留原生性相详情、停止图标的单性相循环脉冲。筛选前已触发的短时脉冲自然淡出；其他槽位或 MOD 的提示仍可并存。点击空白仅清理本 MOD 的边框与条件。原生 PassthroughClick 可能转发交互控件点击，因此空白清除会检查实际射线目标，排除性相、物品和 Selectable。

Book Memory Hints 0.3.0 与 Memory Source Highlights 0.1.1 已在隔离配置中共同加载，通过本筛选集成检查。它们不属于本安装包。本 MOD 的中键对象是性相图标，来源高亮 MOD 的中键对象是教诲卡牌；书籍提示追加的回忆元素若不是 IsAspect，不作为条件。

## 构建、验证与诊断

```powershell
.\tools\bootstrap.ps1
.\tools\build-aspect-intersection-filter.ps1
.\tools\test-aspect-intersection-filter.ps1
# 仅在隔离 profile 已安装另两个 MOD 时使用
.\tools\test-aspect-intersection-filter.ps1 -WithOtherMods
```

解决方案 `AspectIntersectionFilter.sln` 包含 net472 生产项目、net8 离线筛选测试和仅开发使用的原生探针。`-GameDir` 可指定本地游戏路径；正式安装脚本还支持 `-ModsDir`。构建不自动安装，ZIP 中只有本 MOD、Harmony、许可证和说明，没有游戏 DLL、测试探针或其他 MOD。

隔离副本 `.tools/runtime-game` 的公司/产品名以等字节长度替换，仅作用于副本，配置位于 `LocalLow/BMH Test Studio/BMH Test Copy`。测试使用真实安装的官方 GHIRBI manifest，不伪造授权；只从副本移除已知 Doorstop 文件。探针加载原生 UI 场景，使用受限 token/sphere 目录替身，并仅在测试程序集阻止错误页面卸载场景。不部署到运行中的玩家游戏，不加载或写入原玩家存档。

验证记录（2026-11-29）：

- **83 项离线检查**：空条件、交集真值表、缺失/零/负值、增减、大小写、自定义 ID、无输入变更。
- **33 项隔离原生检查**：真实原生 DLL 加载、无 BepInEx、原生图片子 Button 的 Unity 事件分发、无新增面板、转发点击保护、无关按钮保留、原生性相中键、单/双条件、书籍/实体图片、遮蔽物品、变异进入/离开、新增/移除 token、中英切换、背景/面板取消、右键/拖动保留、末项移除、实际性相/数量和原材质不变、卸载清理。
- 中英文离屏渲染人工检查确认金色边框可见，且没有新增条件栏。截图是原生资源和预制体的测试场景，不是用户真实存档截图。
- 与另两个原生 MOD 共同加载执行上述集成检查；未宣称覆盖它们的全部功能。

尚需真实游玩确认：完整鼠标事件路由、不同分辨率/缩放、所有家具布局、自定义 UI、真实保存/读档流程、超大物品集和任意第三方组合。筛选不写存档是源码属性，测试不替代完整读档验证。

隔离副本诊断文件：`aspect-filter-result.txt`、`unity-aspect-filter.log`、`aspect-filter-preview-en.png`、`aspect-filter-preview-zh.png`。玩家日志在自己的 Unity Player.log。游戏启动前设置 `BOH_ASPECT_FILTER_DEBUG=1`，搜索 `[Aspect Intersection Filter]` 查看条件与计数。错误按消息去重，刷新失败清除自有标记，不阻止原版输入逻辑。

## English

This independent native mod toggles aspect presence criteria with middle-click and combines them with AND. Left-click empty camera/panel backgrounds to clear. It reads actual per-item aspects, excludes hidden/shrouded contents, and never modifies gameplay or saves.

Catalogue/payload events debounce refresh to the next frame. Own non-raycast border meshes attach to verified Card/Book/Physical artwork fields. Native artwork materials and native highlight states remain untouched. There is no additional bar, counter, panel or Canvas. Native artwork clicks route through a child Button, which is now handled in addition to parent-frame clicks. Forwarded interactive clicks cannot clear the filter. Culture changes preserve aspect IDs; clear/unload removes owned graphics and subscriptions.

Run the independent build/probe scripts above. The probe uses a private game copy/profile, current native resources and bounded catalogue doubles. 83 logic and 33 native checks passed alongside the other two mods. The regression checks use Unity hierarchy dispatch from the actual artwork child rather than directly calling the parent frame method. Full physical mouse play, all furniture layouts, real loading flows and arbitrary third-party combinations remain to be tested. Custom manifestations outside the three supported native families may count as matches without receiving a visible border.


## 0.1.0 失效原因与回归覆盖 / 0.1.0 regression

原生 AureateElementFrame 的 Artwork 位于带 Button 的 AspectIcon 子对象下。Unity GetEventHandler 从射线命中对象寻找最近的点击处理器，最终调用子 Button，父 ElementFrame.OnPointerClick 不会收到该点击。0.1.0 探针直接调用父方法，漏掉了这一层。0.1.1 补上仅限性相图标的子 Button Hook，探针从真实 Artwork 经 ExecuteEvents.ExecuteHierarchy 分发；父级入口仍保留。输入模块的原生 MiddleClick 动作本身有绑定且已启用，无需改输入配置。
