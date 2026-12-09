#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine.Scripting;

namespace TapTapMiniGame
{
    /// <summary>
    /// TapDB 自定义事件上报参数（对应运行时 tap.logEvent）。
    /// </summary>
    [Preserve]
    public class LogEventOption
    {
        /// <summary>
        /// 自定义事件名（必填，去除首尾空白后长度 1~256）。
        /// </summary>
        public string name = "";

        /// <summary>
        /// 自定义事件属性（可选，支持扁平 string / 数值 / bool / DateTime 值；若同时设置 propertiesJson，以 properties 为准）。
        /// </summary>
        public Dictionary<string, object>? properties;

        /// <summary>
        /// 自定义事件属性 JSON 对象字符串（可选，例如 "{\"level\":3}"）。
        /// </summary>
        public string? propertiesJson;

        /// <summary>
        /// 接口调用成功的回调函数。
        /// </summary>
        public Action<TapDBResult>? success;

        /// <summary>
        /// 接口调用失败的回调函数。
        /// </summary>
        public Action<TapDBResult>? fail;

        /// <summary>
        /// 接口调用结束的回调函数，成功或失败都会调用。
        /// </summary>
        public Action<TapDBResult>? complete;
    }
}
