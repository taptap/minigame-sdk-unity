# TapTap Minigame Unity SDK 测试与回归指南

本目录以 `Tests~/` 命名，Unity Package Manager（UPM）在导入包时会自动忽略 `~` 后缀目录，因此不会向接入方游戏工程引入额外编译文件、`.meta` 或 NuGet 依赖。

## 分层测试回归矩阵

### Layer 1：PR 级自动化门禁（免 Unity，GitHub Actions 自动运行）

由 [`.github/workflows/ci-checks.yml`](../.github/workflows/ci-checks.yml) 与 [`.github/workflows/verify-bundle.yml`](../.github/workflows/verify-bundle.yml) 覆盖：

1. **UPM 包与 `.meta` 完整性校验**
   ```bash
   node .github/scripts/verify-package-integrity.mjs
   node --test Tests~/scripts/verify-package-integrity.test.mjs
   ```
   检查所有非忽略文件/目录成对 `.meta`、无悬空 `.meta`、32 位十六进制 GUID 合法且全仓唯一、`package.json` 与所有 `.asmdef` JSON 合法、`CHANGELOG.md` 包含当前 `package.json` 版本记录。

2. **UnityPlugin JS Bundle 结构守卫**
   ```bash
   node verify-unityplugin-bundle.mjs
   ```
   校验 `Runtime/minigame-default/cachedPlugin/UnityPlugin/index.js` 的 V8 语法编译、关键空指针防御、`GAME_START` 上报顺序及预期 SHA256。

3. **纯 C# 逻辑单元测试（`netstandard2.0` / C# 7.3 兼容校验 + xUnit）**
   ```bash
   dotnet test Tests~/PureCSharp/Tests/TapTapMiniGame.PureCSharp.Tests.csproj --configuration Release --verbosity normal
   ```
   - `TapTapMiniGame.PureLogic.csproj` 以 `netstandard2.0` + `LangVersion 7.3` 直接链接生产源码（如 `Editor/Scripts/TapTapConvertPostProcessLogic.cs`），并在无 Unity 环境下使用标准 NuGet `LitJson`（与 Unity 侧 `Runtime/Plugins/LitJson.dll` API 对齐、但不含 `UnityEngine` 类型绑定），同步验证 **Unity 2019.4 / 团结引擎语法兼容性** 与 **真实业务分支**。
   - 后续新增可脱离 Unity API 的导出/序列化/校验逻辑时，优先抽入纯 C# 辅助类并在 `Tests~/PureCSharp/` 补充回归测试。

### Layer 2：Unity / 团结引擎编译与导出回归（发版前必做）

在安装了目标版本 Unity（2019.4+ / 2022.3+）与团结引擎的本地或自建构建机上，使用固定最小 Demo 工程以 UPM 指向待测分支执行：

1. **全量编译检查**：确认 `TapTapMiniGame`（Editor）、`taptap.runtime`（Runtime）、`TapMiniGameTools.Debug` 三个 `.asmdef` 均 0 编译错误。
2. **导出矩阵回归**（覆盖 `TapTapBuildWindow`、`TapTapBuildWindowHelper`、`TapTapSubplatformInterface`）：
   - **IL2CPP + 开启调试符号**：`webgl.wasm.symbols.unityweb` 非空存在；`game_wasm_split.zip/game.json` 中 `isWasmSplitSupport: true`、`convertToolVersion` 等于 `package.json.version`；`game.zip/game.json` 中 `isWasmSplitSupport: false` 且压缩包不含符号文件。
   - **IL2CPP + 关闭调试符号**：导出不中断，Console 输出缺符号降级 warning；`game_wasm_split.zip` 与 `game.zip` 中 `isWasmSplitSupport` 均为 `false`。
   - **非 WASM 分包导出**：无多余 warning，两个包体 `isWasmSplitSupport` 均为 `false`。

### Layer 3：服务端上传解析 + 真机 / 云测 Smoke（发版前验收）

1. 将 Layer 2 产出的包体上传至 RND 开发者中心，验证 `parse_artifact` 解析通过；可用手工删除符号文件但保留 `isWasmSplitSupport: true` 的负向包验证服务端返回明确缺符号明文提示。
2. 在 Android / iOS 真机或云测环境启动导出包，验证首屏进入、无 `UnityPlugin/index.js` 启动异常，以及核心 `Tap` API（登录、支付、分享、广告、TapDB、本地调试工具 `TapMiniGameTools.Debug`）链路正常。
