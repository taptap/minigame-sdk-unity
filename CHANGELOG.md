---
uid: changelog
---
# Changelog
All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/en/1.0.0/)
and this project adheres to [Semantic Versioning](http://semver.org/spec/v2.0.0.html).

## [Unreleased]
### Added
1. 新增 Layer 1 自动化自测与 CI 检查（`.github/workflows/ci-checks.yml`）：校验 UPM 包与 `.meta`/GUID/JSON 完整性，并在 `Tests~/PureCSharp/` 下对 `TapTapConvertPostProcessLogic` 执行 `netstandard2.0`（C# 7.3）兼容编译与 xUnit 回归测试（覆盖 `isWasmSplitSupport` 符号文件场景及双压缩包 `game.json` 输出）；补充 `Tests~/README.md` 三层回归指南

### Fixed
1. 修复取消调试编译选项未生成 `webgl.wasm.symbols.unityweb` 时，`TapTapConvertCore.PostProcess` 仍向 `game.json` 写入 `isWasmSplitSupport: true` 导致上传解析失败的问题（符号文件缺失或为空时自动回落为 `false` 并输出告警）

## [2.0.22] - 2026-12-09
### Added
1. 新增 TapDB 数据上报接口 `Tap.LogEvent` 与 `Tap.LogPurchasedEvent`（对接运行时 `tap.logEvent` / `tap.logPurchasedEvent`，需客户端小游戏基础库版本 `>= 2.16.32`）

### Changed
1. `Tap.ReportEvent` / `WX.ReportEvent` 在 TapTap 小游戏运行时（存在 `tap.logEvent` / `tj.logEvent`）自动转发至 TapDB 自定义事件上报；从微信迁移的小游戏如保留原有 `ReportEvent` 调用也会一并上报至 TapDB（未在 TapDB 后台登记的事件不展示但会产生上报请求）

## [2.0.21] - 2026-09-23
### Fixed
1. 修复 release 环境下开启 wasm 分包的游戏启动报 `TypeError: undefined is not an object (evaluating 'e.downloadWasm')`，同步更新 UnityPlugin 运行时产物（bundle hash 22a58d65）
2. 修复取消调试编译选项构建时 `preprocessSymbols failed`（找不到 `build.js.symbols`）导致构建中断，更新转换器 minihost-plugin.editor.dll

### Added
1. TJExtDef 新增 `TUANJIE_EMSCRIPTEN_3_1_39` 宏透传，支持团结引擎 tj 1.11 起 minigame/webgl/playableads 平台的 emscripten 版本升级

## [2.0.20] - 2026-08-03
### Changed
1. 更新 UnityPlugin 引擎运行时编译产物

## [2.0.19] - 2026-06-01
### Added
1. 支持新版支付接口

## [2.0.18] - 2025-04-21
### Changed
1. 修复UnityEditor.Build.Profile适用的unity版本

## [2.0.17] - 2025-01-09
### Changed
1. 多人联机API名称规范化，对齐移动端命名规范

## [2.0.16] - 2025-12-11
### Fixed
1. 调试工具更新，支持最新版多人联机

## [2.0.15] - 2025.9.24
### Added
1. 新增多人联机模块

## [2.0.14] - 2025.9.24
### Fixed
1. 修复成就注册事件报错bug

## [2.0.13] - 2025.9.23
### Fixed
1. dev tools 配置文件选择时支持导出目录为空

## [2.0.12] - 2025.9.23
### Fixed
1. dev tools支持同时显示BuildProfile和MiniGameConfig

## [2.0.11] - 2025.9.5
### Fixed
1. dev tools优化获取本机IP方式，并增加手动输入IP选项

## [2.0.10] - 2025.9.2
### Fixed
1. dev tools去掉离线模式参数

## [2.0.9] - 2025.9.1

### Added
1. 调试客户端支持：排行榜，成就，云存档等功能
2. BuildProfile支持点击查看tap文档

### Fixed
1. 修复音频构建bug
2. 修复构建时CheckTapFSReady报错
3. 修复CreateUserInfoButton缺少参数问题
4. 修复Tap.Getsetting返回内容为空

## [2.0.8] - 2025.8.18

### Added
1. 新增云存档功模块

### Fixed
1. 更新convert版本
2. 修复排行榜API报错


## [2.0.7] - 2025.7.10

### Added
1. 新增Unity调试工具

### Fixed
1. 修复分享接口的报错

## [2.0.6] - 2025.6.5

### Fixed
1. 修复编辑器下和addressable接口冲突问题

### Added
1. 新增创建桌面快捷图标接口

## [2.0.5] - 2025.5.30

### Added
1. 新增成就接口
2. 新增桌面文件夹接口

### Fixed
1. 修复部分接口回调错误

## [2.0.4] - 2025.5.20

### Fixed
1. 修复分包遇到的报错
2. 修复Brotli压缩时的崩溃问题

## [2.0.3] - 2025.5.9

### Fixed
1. 修复TCP/UDP回调的报错
2. 更新 js 中的 TapSDKManagerHandler
3. 重命名js到c#的回调函数名

### Changed
1. 更新启动页logo

### Removed
1. 移除 WebGLTemplates，使用默认 templates

## [2.0.2] - 2025.4.29

### Fixed
1. 修复已知bug

### Changed
1. 更新替换规则

## [2.0.1] - 2025.4.25

### Changed
1. 更新命名空间为TapTapMiniGame，函数前缀为Tap.
2. 适配 Tuanjie 引擎 1.5.0
3. 更新面板

## [2.0.0] - 2025.3.25

### Changed
1. 更新为对 minihost 的依赖
