#nullable enable
using UnityEngine.Scripting;

namespace TapTapMiniGame
{
    /// <summary>
    /// TapDB 数据上报回调结果。
    /// </summary>
    [Preserve]
    public class TapDBResult
    {
        /// <summary>
        /// 错误码：0 表示成功，1001 表示当前客户端/运行环境不支持或 bridge 不可用，1003 表示参数不合法。
        /// </summary>
        public int errno;

        /// <summary>
        /// 错误信息（例如 "tap.logEvent:ok"）。
        /// </summary>
        public string errMsg = "";
    }
}
