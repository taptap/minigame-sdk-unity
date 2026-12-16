using System.IO;
using System.Text;
using LitJson;
using JsonWriter = LitJson.JsonWriter;
using minihost.editor;
using UnityEditor;
using UnityEngine;

namespace TapTapMiniGame
{
    public class TapTapConvertCore
    {
        private const string WasmSymbolsFileName = "webgl.wasm.symbols.unityweb";
        private static TJEditorScriptObject config;
        private static bool isSupportWasmSplit = false;

        public static void DoExport(TJEditorScriptObject config, bool isSupportWasmSplit)
        {
            TapTapUtil.Init();
            
            if (string.IsNullOrEmpty(config.ProjectConf.bgImageSrc))
            {
                config.ProjectConf.bgImageSrc = TapTapUtil.tapTapBgImageSrc;
            }
            
            config.ProjectConf.isCoverviewCustomized = config.ProjectConf.bgImageSrc != TapTapUtil.tapTapBgImageSrc;

            TapTapConvertCore.config = config;
            TapTapConvertCore.isSupportWasmSplit = isSupportWasmSplit;
            var selection = Selection.objects;
            TJConvertCore.RegisterPostProcessHandler(PostProcess);
            TJConvertCore.DoExport(config);
            TJConvertCore.UnregisterPostProcessHandler(PostProcess);
            Selection.objects = selection;
        }

        public static void PostProcess()
        {
            var miniGameDir = Path.Combine(config.ProjectConf.DST, TJConvertCore.miniGameDir);
            var filePath = Path.Combine(miniGameDir, "game.json");
            var symbolPath = Path.Combine(miniGameDir, WasmSymbolsFileName);

            string content = File.ReadAllText(filePath, Encoding.UTF8);
            JsonData gameJson = JsonMapper.ToObject(content);

            var packageInfo = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TapTapConvertCore).Assembly);
            gameJson["convertToolVersion"] = packageInfo.version;

            bool actualWasmSplitSupport = ResolveWasmSplitSupport(isSupportWasmSplit, symbolPath);
            if (isSupportWasmSplit && !actualWasmSplitSupport)
            {
                Debug.LogWarning(
                    $"[TapTapMiniGame] 未找到有效符号文件 {symbolPath}，已将 isWasmSplitSupport 置为 false。" +
                    "如需使用 WASM 代码分包，请确认开启调试符号输出后重新导出。");
            }

            gameJson["isWasmSplitSupport"] = actualWasmSplitSupport;
            WriteJsonToFile(filePath, gameJson);
            ZipGame("game_wasm_split.zip");

            // ignore webgl.wasm.symbols.unityweb and udpate isWasmSplitSupport
            gameJson["isWasmSplitSupport"] = false;
            WriteJsonToFile(filePath, gameJson);
            ZipGame("game.zip", WasmSymbolsFileName);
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

        private static void WriteJsonToFile(string filePath, JsonData gameJson)
        {
            JsonWriter writer = new JsonWriter();
            writer.IndentValue = 2;
            writer.PrettyPrint = true;
            gameJson.ToJson(writer);
            File.WriteAllText(filePath, writer.TextWriter.ToString());
        }

        static void ZipGame(string fileName, string ignoreFile = "")
        {
            var zipped = Path.Combine(config.ProjectConf.DST, fileName);
            UnityUtil.ZipGame(zipped, Path.Combine(config.ProjectConf.DST, TJConvertCore.miniGameDir), ignoreFile);
        }
    }
}