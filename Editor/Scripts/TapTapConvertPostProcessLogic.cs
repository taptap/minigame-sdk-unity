using System;
using System.IO;
using System.Text;
using LitJson;
using JsonWriter = LitJson.JsonWriter;

namespace TapTapMiniGame
{
    internal static class TapTapConvertPostProcessLogic
    {
        internal const string WasmSymbolsFileName = "webgl.wasm.symbols.unityweb";
        internal const string GameJsonFileName = "game.json";
        internal const string WasmSplitZipFileName = "game_wasm_split.zip";
        internal const string DefaultZipFileName = "game.zip";

        internal static void Run(
            string miniGameDir,
            string convertToolVersion,
            bool requestedWasmSplitSupport,
            Action<string, string> zipGame,
            Action<string> logWarning)
        {
            if (string.IsNullOrEmpty(miniGameDir))
            {
                throw new ArgumentException("miniGameDir must not be null or empty.", nameof(miniGameDir));
            }
            if (zipGame == null)
            {
                throw new ArgumentNullException(nameof(zipGame));
            }

            var filePath = Path.Combine(miniGameDir, GameJsonFileName);
            var symbolPath = Path.Combine(miniGameDir, WasmSymbolsFileName);

            string content = File.ReadAllText(filePath, Encoding.UTF8);
            JsonData gameJson = JsonMapper.ToObject(content);

            gameJson["convertToolVersion"] = convertToolVersion ?? string.Empty;

            bool actualWasmSplitSupport = ResolveWasmSplitSupport(requestedWasmSplitSupport, symbolPath);
            if (requestedWasmSplitSupport && !actualWasmSplitSupport && logWarning != null)
            {
                logWarning(
                    $"[TapTapMiniGame] 未找到有效符号文件 {symbolPath}，已将 isWasmSplitSupport 置为 false。" +
                    "如需使用 WASM 代码分包，请确认开启调试符号输出后重新导出。");
            }

            gameJson["isWasmSplitSupport"] = actualWasmSplitSupport;
            WriteJsonToFile(filePath, gameJson);
            zipGame(WasmSplitZipFileName, string.Empty);

            // ignore webgl.wasm.symbols.unityweb and update isWasmSplitSupport
            gameJson["isWasmSplitSupport"] = false;
            WriteJsonToFile(filePath, gameJson);
            zipGame(DefaultZipFileName, WasmSymbolsFileName);
        }

        internal static bool ResolveWasmSplitSupport(bool requestedWasmSplitSupport, string symbolPath)
        {
            if (!requestedWasmSplitSupport || string.IsNullOrEmpty(symbolPath))
            {
                return false;
            }

            if (!File.Exists(symbolPath))
            {
                return false;
            }

            return new FileInfo(symbolPath).Length > 0;
        }

        internal static void WriteJsonToFile(string filePath, JsonData gameJson)
        {
            JsonWriter writer = new JsonWriter();
            writer.IndentValue = 2;
            writer.PrettyPrint = true;
            gameJson.ToJson(writer);
            File.WriteAllText(filePath, writer.TextWriter.ToString());
        }
    }
}
