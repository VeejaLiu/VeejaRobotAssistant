# Veeja Mods Wiki 编写与治理规范

本规范用于保证中英文 Wiki 的模组独立性、数据一致性与移动端体验。术语对照见 [wiki-glossary.md](wiki-glossary.md)。

## 1. 模组独立隔离架构

- **每个模组完全自包含**：总入口页（`index.md` / `en/index.md`）仅提供全部模组的选择卡片。进入任意模组（`robots/`、`fishing/`、`angler/`、`town/`、`running/`）后，左上角图标与标题、左侧边栏、上下篇翻页与正文内链全部严格限定在该模组内部；查看其他模组须通过顶栏「切换模组」显式切换。
- **禁止全站混排指南**：不设跨模组合并的 `install.md`、`faq.md` 或 `updates.md`。所有模组统一在各自目录内维护「使用指南（`index.md`）」「安装指南（`install.md`）」「常见问题（`faq.md`）」「更新日志（`updates.md`）」四个标准页面；机器人助手另含五种机器人及配方、联机子页。
- **全站搜索标明所属模组**：本地搜索索引为每条结果注入所属模组名徽标作为首级面包屑，方便跨模组检索时一眼区分归属。

## 2. 页面模板

模板规定章节顺序，**不要求硬填无内容的章节**；无内容时直接省略，或改用更准确的标题。所有 `h2`/`h3` 标题必须带显式 ASCII 锚点 `{#id}`，且中英文完全一致。

### 模组使用指南（`<mod>/index.md`）
1. H1 模组名 + 一句话简介（注明运行端：仅客户端 / 需服务端同步）
2. `<ReleaseBadge mod="<slug>" />`
3. 配方或核心物品卡片（如有，`.recipe-card` + 48px 图标）
4. 快速上手 / 核心操作（编号步骤）
5. 对比表、价目表或模组配置表（由 `<!-- specs:... -->` 生成）
6. 本模组子页入口与指向 `ModSources/<内部ID>` 的页脚

### 机器人子页（`robots/<slug>.md`）
1. H1 实体名（SEO 长标题放 frontmatter `title`/`description`）+ 一句话简介
2. `.recipe-card` 配方卡片
3. （可选）推荐养成路线（如战斗哨兵）
4. `## 部署 {#deploy}`
5. `## 日常使用 {#daily-use}`
6. `## 设置选项 {#settings}` 或 `## 状态与诊断 {#status}`（无设置则省略）
7. `## 升级 {#upgrades}`（含 `<!-- specs:*-upgrades -->` 或 `combat-chassis` / `combat-chip-effects`）
8. `## 维修与停机 {#repair}` 或 `## 暂停与恢复 {#pause}`
9. `## 常见问题 {#troubleshooting}`
10. `## 联机 {#multiplayer}`
11. `## 相关页面 {#related}`（仅限本模组内页面）
12. 统一页脚

### 安装指南（`<mod>/install.md`）
- `<ReleaseBadge mod="<slug>" />`
- 创意工坊订阅、运行端与联机要求、（如有）旧包迁移、本地 `.tmod` 与源码构建、支持语言

### 常见问题（`<mod>/faq.md`）
- 每个 `## 问题标题 {#id}` 对应一段完整纯文本解答（自动生成并校验 `FAQPage` JSON-LD）

### 更新日志（`<mod>/updates.md`）
- `<ReleaseBadge mod="<slug>" />`
- 按版本倒序记录功能更新与旧存档迁移说明

## 3. 写作与数据单一来源

- **段落与列表**：一段最多 3 句，操作用动词开头的编号步骤，规则与例外用无序列表，关键数字加粗（如 `**75**`、`**250**`、`**60 秒**`）。
- **单一数据源**：物品配方、升级表、战斗机体与芯片参数、模组配置默认值、模组目录与工坊发布状态统一维护在 `wiki/.vitepress/catalog.mjs`，通过 `cd wiki && npm run sync` 同步到 `<!-- specs:KEY -->...<!-- /specs -->`，禁止手改生成区间。
- **图像与移动端**：实机截图优先；`alt` 描述画面内容；窄屏表格支持横向滚动，五种机器人对比表在 `< 640px` 下自动切换为卡片布局。

## 4. 改动验收清单

1. 运行 `cd wiki && npm run sync && npm run build`，确认全部测试通过且所有双语页面、内链隔离、侧边栏隔离与 `FAQPage` 结构校验无误。
2. 确认本地搜索结果首项显示所属模组徽标，且 `wiki/.vitepress/dist/llms-full.txt` 与 `llms.txt` 按模组正确索引。
3. 确认旧链接跳转页（`robots.html`、`install.html`、`updates.html`、`faq.html` 等）使用相对路径。
4. 涉及布局或导航改动时，在 **390px 手机** 与 **1440px 桌面** 宽度下复核受影响页面。
