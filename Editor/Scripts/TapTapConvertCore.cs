using System.IO;
using minihost.editor;
using UnityEditor;
using UnityEngine;

namespace TapTapMiniGame
{
    public class TapTapConvertCore
    {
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
            var packageInfo = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TapTapConvertCore).Assembly);
            TapTapConvertPostProcessLogic.Run(
                miniGameDir,
                packageInfo != null ? packageInfo.version : string.Empty,
                isSupportWasmSplit,
                ZipGame,
                message => Debug.LogWarning(message));
        }

        internal static bool ResolveWasmSplitSupport(bool requestedWasmSplitSupport, string symbolPath)
        {
            return TapTapConvertPostProcessLogic.ResolveWasmSplitSupport(requestedWasmSplitSupport, symbolPath);
        }

        static void ZipGame(string fileName, string ignoreFile = "")
        {
            var zipped = Path.Combine(config.ProjectConf.DST, fileName);
            UnityUtil.ZipGame(zipped, Path.Combine(config.ProjectConf.DST, TJConvertCore.miniGameDir), ignoreFile);
        }
    }
}