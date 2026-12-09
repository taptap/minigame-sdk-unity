#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine.Scripting;

namespace TapTapMiniGame
{
    /// <summary>
    /// TapDB 付费/充值事件上报参数（对应运行时 tap.logPurchasedEvent）。
    /// </summary>
    [Preserve]
    public class LogPurchasedEventOption
    {
        /// <summary>
        /// 订单 ID（必填）。
        /// </summary>
        public string order_id = "";

        /// <summary>
        /// 商品名称（必填）。
        /// </summary>
        public string product = "";

        /// <summary>
        /// 支付金额（必填，有限正数且不超过 100000000000，单位与 TapDB 付费事件口径一致，通常为分）。
        /// </summary>
        public double amount;

        /// <summary>
        /// 货币类型（必填，例如 "CNY"）。
        /// </summary>
        public string currency_type = "";

        /// <summary>
        /// 支付方式（必填，例如 "TapTap"、"wechat"、"alipay"）。
        /// </summary>
        public string payment = "";

        /// <summary>
        /// 自定义事件属性（可选，支持扁平 string / 数值 / bool / DateTime 值；若同时设置 propertiesJson，以 properties 为准）。
        /// </summary>
        public Dictionary<string, object>? properties;

        /// <summary>
        /// 自定义事件属性 JSON 对象字符串（可选，例如 "{\"channel\":\"store\"}"）。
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
