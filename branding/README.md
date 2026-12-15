# 图标与署名

以角色或物件为主视觉，用醒目的轮廓区分各模组。金色边框和署名保持一致，背景、主色和动画随功能变化。

| 文件 | 尺寸 | 设计要求 |
| --- | --- | --- |
| `icon_workshop.png` | 512 × 512 | 方形主封面，完整金边、亮角、短标题和底部 V by Veeja 铭牌 |
| `icon.png` | 80 × 80 | 模组列表，保留完整构图，小尺寸优先辨认主体 |
| `icon_small.png` | 30 × 30 | 配置菜单，主体特写、金边、右下角 V，省去文字 |

## 封面参考

| 机器人 | NPC 幸福度 | 后台运行 | 自动钓鱼 |
| --- | --- | --- | --- |
| <img src="../ModSources/VeejaRobotAssistant/icon_workshop.png" width="180" alt="机器人"> | <img src="../ModSources/TownAssistant/icon_workshop.png" width="180" alt="NPC 幸福度"> | <img src="../ModSources/KeepRunning/icon_workshop.png" width="180" alt="后台运行"> | <img src="../ModSources/AutoAngling/icon_workshop.png" width="180" alt="自动钓鱼"> |
| ![机器人](../ModSources/VeejaRobotAssistant/icon_small.png) | ![NPC 幸福度](../ModSources/TownAssistant/icon_small.png) | ![后台运行](../ModSources/KeepRunning/icon_small.png) | ![自动钓鱼](../ModSources/AutoAngling/icon_small.png) |

## 新图标怎么做

1. 先画背景和主体。512 像素封面上，主体大致位于上方 320 像素内。避开四角装饰，主体轮廓要和背景拉开明暗差。
2. 主标题居中放在约 y=330–420 区域。使用有深色描边的浅色像素字，可用米白到金黄的渐变。多余的说明留给 README。署名只出现一次。
3. 最上层原尺寸叠加 [gold-frame.png](gold-frame.png)，保持金色边框、四角高光和底部居中铭牌。不要拉伸铭牌或另画签名。动图保持边框、标题与铭牌稳定，动作留给主体和环境。
4. 导出 80 像素版本。另取无文字主体做 30 像素版，最后原尺寸叠加 [mini-frame.png](mini-frame.png)。逐张按实际像素检查边框、清晰度和裁切。
5. 成品放在模组根目录，动图与预览放 `docs/workshop/`。新模组若有生成程序，请从本目录读取模板。提交可直接使用的 PNG，玩家构建模组无需运行绘图工具。

## 重建与检查

Auto Fishing 和 Keep Running 的绘图脚本使用 Node.js 和 pnpm。在仓库根目录运行以下命令，将目录名替换为相应的内部 ID。

```powershell
pnpm --dir ModSources/AutoAngling/tools install --frozen-lockfile --ignore-scripts
pnpm --dir ModSources/AutoAngling/tools render
pwsh -File scripts/check.ps1
```

在 Windows 上使用 `pwsh -File ModSources/VeejaRobotAssistant/tools/sync_mod_icon.ps1 -Check` 对比机器人小图标与模板。NPC 幸福度的现有成品可直接使用。尺寸检查通过后，仍需手动检查构图和署名。
