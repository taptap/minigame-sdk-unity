using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LitJson;
using TapTapMiniGame;
using Xunit;

namespace TapTapMiniGame.PureCSharp.Tests
{
    public class TapTapConvertPostProcessLogicTests : IDisposable
    {
        private readonly string _tempDir;

        public TapTapConvertPostProcessLogicTests()
        {
            _tempDir = Path.Combine(
                Path.GetTempPath(),
                "taptap-minigame-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, true);
            }
        }

        [Fact]
        public void ResolveWasmSplitSupport_ReturnsFalse_WhenRequestedFalseEvenIfSymbolExists()
        {
            string symbolPath = Path.Combine(_tempDir, TapTapConvertPostProcessLogic.WasmSymbolsFileName);
            File.WriteAllText(symbolPath, "symbols");

            Assert.False(TapTapConvertPostProcessLogic.ResolveWasmSplitSupport(false, symbolPath));
        }

        [Fact]
        public void ResolveWasmSplitSupport_ReturnsFalse_WhenSymbolPathIsNullOrEmpty()
        {
            Assert.False(TapTapConvertPostProcessLogic.ResolveWasmSplitSupport(true, null));
            Assert.False(TapTapConvertPostProcessLogic.ResolveWasmSplitSupport(true, string.Empty));
        }

        [Fact]
        public void ResolveWasmSplitSupport_ReturnsFalse_WhenSymbolFileMissing()
        {
            string symbolPath = Path.Combine(_tempDir, TapTapConvertPostProcessLogic.WasmSymbolsFileName);

            Assert.False(TapTapConvertPostProcessLogic.ResolveWasmSplitSupport(true, symbolPath));
        }

        [Fact]
        public void ResolveWasmSplitSupport_ReturnsFalse_WhenSymbolFileIsEmpty()
        {
            string symbolPath = Path.Combine(_tempDir, TapTapConvertPostProcessLogic.WasmSymbolsFileName);
            File.WriteAllBytes(symbolPath, Array.Empty<byte>());

            Assert.False(TapTapConvertPostProcessLogic.ResolveWasmSplitSupport(true, symbolPath));
        }

        [Fact]
        public void ResolveWasmSplitSupport_ReturnsFalse_WhenSymbolPathIsDirectory()
        {
            string symbolPath = Path.Combine(_tempDir, TapTapConvertPostProcessLogic.WasmSymbolsFileName);
            Directory.CreateDirectory(symbolPath);

            Assert.False(TapTapConvertPostProcessLogic.ResolveWasmSplitSupport(true, symbolPath));
        }

        [Fact]
        public void ResolveWasmSplitSupport_ReturnsTrue_WhenRequestedAndNonEmptySymbolFileExists()
        {
            string symbolPath = Path.Combine(_tempDir, TapTapConvertPostProcessLogic.WasmSymbolsFileName);
            File.WriteAllText(symbolPath, "wasm-symbols-payload");

            Assert.True(TapTapConvertPostProcessLogic.ResolveWasmSplitSupport(true, symbolPath));
        }

        [Fact]
        public void Run_WritesTrueForWasmSplitZipAndFalseForDefaultZip_WhenSymbolFileExists()
        {
            string gameJsonPath = WriteInitialGameJson();
            File.WriteAllText(
                Path.Combine(_tempDir, TapTapConvertPostProcessLogic.WasmSymbolsFileName),
                "wasm-symbols-payload");

            var snapshots = new List<ZipSnapshot>();
            var warnings = new List<string>();

            TapTapConvertPostProcessLogic.Run(
                _tempDir,
                "2.0.22",
                true,
                (zipName, ignoreFile) => snapshots.Add(CaptureSnapshot(zipName, ignoreFile, gameJsonPath)),
                warning => warnings.Add(warning));

            Assert.Empty(warnings);
            Assert.Equal(2, snapshots.Count);

            Assert.Equal("game_wasm_split.zip", snapshots[0].ZipFileName);
            Assert.Equal(string.Empty, snapshots[0].IgnoreFile);
            Assert.True((bool)snapshots[0].GameJson["isWasmSplitSupport"]);
            Assert.Equal("2.0.22", (string)snapshots[0].GameJson["convertToolVersion"]);
            Assert.Equal("portrait", (string)snapshots[0].GameJson["deviceOrientation"]);

            Assert.Equal("game.zip", snapshots[1].ZipFileName);
            Assert.Equal(TapTapConvertPostProcessLogic.WasmSymbolsFileName, snapshots[1].IgnoreFile);
            Assert.False((bool)snapshots[1].GameJson["isWasmSplitSupport"]);
            Assert.Equal("2.0.22", (string)snapshots[1].GameJson["convertToolVersion"]);
        }

        [Fact]
        public void Run_FallsBackToFalseWithWarningForBothZips_WhenSymbolFileMissing()
        {
            string gameJsonPath = WriteInitialGameJson();
            var snapshots = new List<ZipSnapshot>();
            var warnings = new List<string>();

            TapTapConvertPostProcessLogic.Run(
                _tempDir,
                "2.0.22",
                true,
                (zipName, ignoreFile) => snapshots.Add(CaptureSnapshot(zipName, ignoreFile, gameJsonPath)),
                warning => warnings.Add(warning));

            Assert.Single(warnings);
            Assert.Contains("webgl.wasm.symbols.unityweb", warnings[0]);
            Assert.Equal(2, snapshots.Count);

            Assert.Equal("game_wasm_split.zip", snapshots[0].ZipFileName);
            Assert.False((bool)snapshots[0].GameJson["isWasmSplitSupport"]);
            Assert.Equal("2.0.22", (string)snapshots[0].GameJson["convertToolVersion"]);

            Assert.Equal("game.zip", snapshots[1].ZipFileName);
            Assert.Equal(TapTapConvertPostProcessLogic.WasmSymbolsFileName, snapshots[1].IgnoreFile);
            Assert.False((bool)snapshots[1].GameJson["isWasmSplitSupport"]);
        }

        [Fact]
        public void Run_FallsBackToFalseWithWarning_WhenSymbolFileIsEmpty()
        {
            string gameJsonPath = WriteInitialGameJson();
            File.WriteAllBytes(
                Path.Combine(_tempDir, TapTapConvertPostProcessLogic.WasmSymbolsFileName),
                Array.Empty<byte>());

            var snapshots = new List<ZipSnapshot>();
            var warnings = new List<string>();

            TapTapConvertPostProcessLogic.Run(
                _tempDir,
                "2.0.22",
                true,
                (zipName, ignoreFile) => snapshots.Add(CaptureSnapshot(zipName, ignoreFile, gameJsonPath)),
                warning => warnings.Add(warning));

            Assert.Single(warnings);
            Assert.Equal(2, snapshots.Count);
            Assert.False((bool)snapshots[0].GameJson["isWasmSplitSupport"]);
            Assert.False((bool)snapshots[1].GameJson["isWasmSplitSupport"]);
        }

        [Fact]
        public void Run_DoesNotEmitWarning_WhenWasmSplitNotRequested()
        {
            string gameJsonPath = WriteInitialGameJson();
            var snapshots = new List<ZipSnapshot>();
            var warnings = new List<string>();

            TapTapConvertPostProcessLogic.Run(
                _tempDir,
                "2.0.22",
                false,
                (zipName, ignoreFile) => snapshots.Add(CaptureSnapshot(zipName, ignoreFile, gameJsonPath)),
                warning => warnings.Add(warning));

            Assert.Empty(warnings);
            Assert.Equal(2, snapshots.Count);
            Assert.False((bool)snapshots[0].GameJson["isWasmSplitSupport"]);
            Assert.False((bool)snapshots[1].GameJson["isWasmSplitSupport"]);
        }

        private string WriteInitialGameJson()
        {
            string path = Path.Combine(_tempDir, TapTapConvertPostProcessLogic.GameJsonFileName);
            File.WriteAllText(path, "{\"deviceOrientation\":\"portrait\"}", Encoding.UTF8);
            return path;
        }

        private static ZipSnapshot CaptureSnapshot(string zipFileName, string ignoreFile, string gameJsonPath)
        {
            string content = File.ReadAllText(gameJsonPath, Encoding.UTF8);
            return new ZipSnapshot(zipFileName, ignoreFile, JsonMapper.ToObject(content));
        }

        private sealed class ZipSnapshot
        {
            public string ZipFileName { get; }
            public string IgnoreFile { get; }
            public JsonData GameJson { get; }

            public ZipSnapshot(string zipFileName, string ignoreFile, JsonData gameJson)
            {
                ZipFileName = zipFileName;
                IgnoreFile = ignoreFile;
                GameJson = gameJson;
            }
        }
    }
}
