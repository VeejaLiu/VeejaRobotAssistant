# 图标与署名

以角色或物件为主视觉，用醒目的轮廓区分各模组。金色边框和署名保持一致，背景、主色和动画随功能变化。

| 文件 | 尺寸 | 设计要求 |
| --- | --- | --- |
| `icon_workshop.png` | 512 × 512 | 方形主封面，完整金边、亮角、短标题和底部 V by Veeja 铭牌 |
| `icon.png` | 80 × 80 | 模组列表，保留完整构图，小尺寸优先辨认主体 |
| `icon_small.png` | 30 × 30 | 配置菜单，主体特写、金边、右下角 V，省去文字 |

## 像素素材处理规则

适用于游戏精灵、宣传插画、动画和 Wiki 背景。原始游戏截图保留真实界面。已有图集的帧尺寸、透明度要求和品牌模板尺寸优先。

1. **先确定逻辑网格。** 默认一个美术像素对应导出 PNG 的 2×2 个同色像素。例如机器人单帧在 40×36 网格绘制，导出为 80×72。动画所有帧共用网格原点和缩放倍率。
2. **简化原稿。** AI 生成图和其他高分辨率插画只用作底稿。先按目标宽高比裁切，再用 Box 采样缩小到逻辑尺寸。保留主体轮廓，合并碎纹理，清理孤立杂点。手绘像素稿可直接在逻辑网格上作画。
3. **控制色板。** 在逻辑尺寸下分出清晰的亮面、暗面和轮廓，关闭自动抖动。按素材类型选色，精灵沿用各自的色数与透明度限制。动图各帧保持色板稳定。
4. **整数倍放大。** 使用最近邻采样，禁止平滑插值和放大后锐化。静态图导出无损 PNG。Wiki 使用 `image-rendering: pixelated`，并在桌面和手机宽度检查裁切、主体和文字可读性。
5. **验收。** 对 2× 素材，从左上角逐块检查每个 2×2 区域的 RGBA 完全一致。用最近邻缩小到 50% 再放大到 200%，与成品逐像素比较，差异应为零。合成固定品牌边框前先检查像素画层。

### Wiki 首页背景示例

[山谷背景](../wiki/public/valley.png)采用 3:1 构图。原稿 2172×724，逻辑网格 384×128，最多 56 色，成品 768×256。以下 ImageMagick 命令用于已裁成 3:1 的原稿，其他素材按目标网格和色板调整参数。

```sh
magick source.png -filter Box -resize 384x128 -modulate 100,106 -unsharp 0x0.7+1+0.03 +dither -colors 56 -sample 200% valley.png
magick valley.png -sample 50% -sample 200% roundtrip.png
magick compare -metric AE valley.png roundtrip.png null:
```

## 封面参考

| 机器人 | NPC 幸福度显示 | 后台运行 | 自动钓鱼 |
| --- | --- | --- | --- |
| <img src="../ModSources/VeejaRobotAssistant/icon_workshop.png" width="180" alt="机器人"> | <img src="../ModSources/NPCHappinessDisplay/icon_workshop.png" width="180" alt="NPC 幸福度显示"> | <img src="../ModSources/KeepRunning/icon_workshop.png" width="180" alt="后台运行"> | <img src="../ModSources/AutoFishingByVeeja/icon_workshop.png" width="180" alt="自动钓鱼"> |
| ![机器人](../ModSources/VeejaRobotAssistant/icon_small.png) | ![NPC 幸福度显示](../ModSources/NPCHappinessDisplay/icon_small.png) | ![后台运行](../ModSources/KeepRunning/icon_small.png) | ![自动钓鱼](../ModSources/AutoFishingByVeeja/icon_small.png) |

## 新图标怎么做

1. 先画背景和主体。512 像素封面上，主体大致位于上方 320 像素内。避开四角装饰，主体轮廓要和背景拉开明暗差。
2. 主标题居中放在约 y=330–420 区域。使用有深色描边的浅色像素字，可用米白到金黄的渐变。多余的说明留给 README。署名只出现一次。
3. 最上层原尺寸叠加 [gold-frame.png](gold-frame.png)，保持金色边框、四角高光和底部居中铭牌。不要拉伸铭牌或另画签名。动图保持边框、标题与铭牌稳定，动作留给主体和环境。
4. 导出 80 像素版本。另取无文字主体做 30 像素版，最后原尺寸叠加 [mini-frame.png](mini-frame.png)。逐张按实际像素检查边框、清晰度和裁切。
5. 成品放在模组根目录，动图与预览放 `docs/workshop/`。新模组若有生成程序，请从本目录读取模板。提交可直接使用的 PNG，玩家构建模组无需运行绘图工具。

## 重建与检查

Auto Fishing 和 Keep Running 的绘图脚本使用 Node.js 22+ 和 pnpm 10。在仓库根目录运行以下命令，将目录名替换为相应的内部 ID。

```sh
pnpm --dir ModSources/AutoFishingByVeeja/tools install --frozen-lockfile --ignore-scripts
pnpm --dir ModSources/AutoFishingByVeeja/tools render
dotnet run --project scripts -- check
```

机器人设置图标可在仓库根目录运行 `python3 ModSources/VeejaRobotAssistant/tools/sync_mod_icon.py --check` 检查。Windows 可用 `py -3`。原版图标和两份输入按发布时的校验值核对。更新素材后需安装 Pillow 10 或更新版本，去掉 `--check` 可重新生成，再用 `--check` 逐像素检查。不同缩放算法可能产生轻微差异。NPC 幸福度显示的现有成品可直接使用。尺寸检查通过后，仍需手动检查构图和署名。

## 工坊素材与轮播顺序

各模组的 `docs/workshop/` 存放宣传图和实机截图。以下为截图审核顺序，发布时按[工坊检查清单](../VERSIONING.md#工坊素材与链接核对)核对。动图展示效果，实机截图用于验证界面。

**AutoFishingByVeeja**

[自动抛竿与浮漂](../ModSources/AutoFishingByVeeja/docs/workshop/gallery/cast.png) → [打开背包时保持垂钓](../ModSources/AutoFishingByVeeja/docs/workshop/gallery/inventory.png) → [咬钩后自动收线](../ModSources/AutoFishingByVeeja/docs/workshop/gallery/reel.png) → [自动虫网 · 捕捉特效](../ModSources/AutoFishingByVeeja/docs/workshop/gallery/net.png) → [捕获提示](../ModSources/AutoFishingByVeeja/docs/workshop/gallery/net-message.png) → [极速模式和鱼饵优先级](../ModSources/AutoFishingByVeeja/docs/workshop/gallery/bait.png) → [渔获通知和聊天分享](../ModSources/AutoFishingByVeeja/docs/workshop/gallery/messages.png) → [虫网筛选与排除名单](../ModSources/AutoFishingByVeeja/docs/workshop/gallery/filter.png)

**KeepRunning**

[后台运行 · 游戏内时钟起点](../ModSources/KeepRunning/docs/workshop/gallery/background.png) → [同一场景 · 后台时间继续推进](../ModSources/KeepRunning/docs/workshop/gallery/elapsed.png) → [切换窗口时继续运行](../ModSources/KeepRunning/docs/workshop/gallery/switch-on.png) → [切换窗口时恢复暂停](../ModSources/KeepRunning/docs/workshop/gallery/switch-off.png)

**NPCHappinessDisplay**

[护士相距 24 格 · 买入价 84%](../ModSources/NPCHappinessDisplay/docs/workshop/gallery/discount.png) → [护士移到 25 格 · 买入价 89%](../ModSources/NPCHappinessDisplay/docs/workshop/gallery/distance.png) → [住房拥挤 · 涨价原因](../ModSources/NPCHappinessDisplay/docs/workshop/gallery/crowding.png)

**VeejaRobotAssistant**

[Crafting recipes](../ModSources/VeejaRobotAssistant/docs/workshop/recipes-en.png) → [Garden Sentinel · Harvesting](../ModSources/VeejaRobotAssistant/docs/workshop/gallery/garden.png) → [Woodland Sentinel · Logging](../ModSources/VeejaRobotAssistant/docs/workshop/gallery/forest.png) → [Fishing Sentinel · Casting](../ModSources/VeejaRobotAssistant/docs/workshop/gallery/angler.png) → [Mining Sentinel · Digging](../ModSources/VeejaRobotAssistant/docs/workshop/gallery/mining.png) → [Combat Sentinel · On guard](../ModSources/VeejaRobotAssistant/docs/workshop/gallery/guard.png)

**重建素材**：上方命令生成图标与动图。钓鱼工具还生成虫网贴图。机器人在模组目录运行 `python3 tools/render_workshop.py`（Pillow 10.1+）生成五种职业的演示动图。
