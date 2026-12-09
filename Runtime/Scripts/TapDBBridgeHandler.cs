#if (UNITY_WEBGL || UNITY_MINIGAME || WEIXINMINIGAME) && !(UNITY_EDITOR && TAP_DEBUG_ENABLE)
#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using LitJson;
using UnityEngine;
using UnityEngine.Scripting;

namespace TapTapMiniGame
{
    /// <summary>
    /// TapDB JS Bridge 调用与回调分发器（对接运行时 tap.logEvent / tap.logPurchasedEvent）。
    /// </summary>
    [Preserve]
    internal sealed class TapDBBridgeHandler : MonoBehaviour
    {
        private const string HandlerObjectName = "TapDBBridgeHandler";
        private const int ErrorCodeUnavailable = 1001;

        private sealed class CallbackEntry
        {
            public Action<TapDBResult>? Success;
            public Action<TapDBResult>? Fail;
            public Action<TapDBResult>? Complete;
        }

        private static TapDBBridgeHandler? _instance;
        private readonly Dictionary<string, CallbackEntry> _callbacks = new Dictionary<string, CallbackEntry>();

        internal static TapDBBridgeHandler Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject(HandlerObjectName);
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<TapDBBridgeHandler>();
                }

                return _instance;
            }
        }

#if !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void Tap_LogEvent(string payloadJson, string callbackId);

        [DllImport("__Internal")]
        private static extern void Tap_LogPurchasedEvent(string payloadJson, string callbackId);
#endif

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
            _callbacks.Clear();
        }

        internal void LogEvent(LogEventOption? option)
        {
            if (option == null)
            {
                Debug.LogWarning("[TapDB] LogEventOption is null.");
                return;
            }

            var payload = new JsonData();
            payload.SetJsonType(JsonType.Object);
            payload["name"] = option.name ?? "";
            AppendProperties(payload, option.properties, option.propertiesJson);

            string callbackId = RegisterCallbacks(option.success, option.fail, option.complete);
            string payloadJson = payload.ToJson();

#if UNITY_EDITOR
            InvokeEditorUnavailable(callbackId, "logEvent");
#else
            Tap_LogEvent(payloadJson, callbackId);
#endif
        }

        internal void LogPurchasedEvent(LogPurchasedEventOption? option)
        {
            if (option == null)
            {
                Debug.LogWarning("[TapDB] LogPurchasedEventOption is null.");
                return;
            }

            var payload = new JsonData();
            payload.SetJsonType(JsonType.Object);
            payload["order_id"] = option.order_id ?? "";
            payload["product"] = option.product ?? "";
            if (!double.IsNaN(option.amount) && !double.IsInfinity(option.amount))
            {
                payload["amount"] = option.amount;
            }
            payload["currency_type"] = option.currency_type ?? "";
            payload["payment"] = option.payment ?? "";
            AppendProperties(payload, option.properties, option.propertiesJson);

            string callbackId = RegisterCallbacks(option.success, option.fail, option.complete);
            string payloadJson = payload.ToJson();

#if UNITY_EDITOR
            InvokeEditorUnavailable(callbackId, "logPurchasedEvent");
#else
            Tap_LogPurchasedEvent(payloadJson, callbackId);
#endif
        }

        /// <summary>
        /// 接收 JS 层通过 SendMessage("TapDBBridgeHandler", "HandleJSCallback", json) 回传的回调。
        /// </summary>
        [Preserve]
        public void HandleJSCallback(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            JsonData envelope;
            try
            {
                envelope = JsonMapper.ToObject(message);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[TapDB] Failed to parse JS callback envelope: {ex.Message}");
                return;
            }

            if (envelope == null || !envelope.IsObject)
            {
                return;
            }

            string callbackId = ReadString(envelope, "callbackId");
            string type = ReadString(envelope, "type");
            if (string.IsNullOrEmpty(callbackId) || !_callbacks.TryGetValue(callbackId, out var entry))
            {
                return;
            }

            TapDBResult result = ParseResult(envelope);

            if (type == "success")
            {
                SafeInvoke(entry.Success, result);
            }
            else if (type == "fail")
            {
                SafeInvoke(entry.Fail, result);
            }
            else if (type == "complete")
            {
                _callbacks.Remove(callbackId);
                SafeInvoke(entry.Complete, result);
            }
        }

        private string RegisterCallbacks(
            Action<TapDBResult>? success,
            Action<TapDBResult>? fail,
            Action<TapDBResult>? complete)
        {
            if (success == null && fail == null && complete == null)
            {
                return "";
            }

            string callbackId = Guid.NewGuid().ToString("N");
            _callbacks[callbackId] = new CallbackEntry
            {
                Success = success,
                Fail = fail,
                Complete = complete
            };
            return callbackId;
        }

#if UNITY_EDITOR
        // Unity Editor 未开启 TAP_DEBUG_ENABLE 时同步回调不可用结果（真机运行层经 JS Bridge 异步回调）。
        private void InvokeEditorUnavailable(string callbackId, string methodName)
        {
            Debug.LogWarning($"[TapDB] tap.{methodName} is unavailable in Unity Editor.");
            if (string.IsNullOrEmpty(callbackId) || !_callbacks.TryGetValue(callbackId, out var entry))
            {
                return;
            }

            _callbacks.Remove(callbackId);
            var result = new TapDBResult
            {
                errno = ErrorCodeUnavailable,
                errMsg = $"tap.{methodName}:fail native bridge unavailable"
            };
            SafeInvoke(entry.Fail, result);
            SafeInvoke(entry.Complete, result);
        }
#endif

        private static void AppendProperties(
            JsonData payload,
            Dictionary<string, object>? properties,
            string? propertiesJson)
        {
            if (properties != null)
            {
                var propsData = new JsonData();
                propsData.SetJsonType(JsonType.Object);
                foreach (var kv in properties)
                {
                    if (string.IsNullOrEmpty(kv.Key) || kv.Value == null)
                    {
                        continue;
                    }

                    if (TryConvertPropertyValue(kv.Value, out var converted) && converted != null)
                    {
                        propsData[kv.Key] = converted;
                    }
                }
                payload["properties"] = propsData;
            }
            else if (!string.IsNullOrEmpty(propertiesJson))
            {
                payload["propertiesJson"] = propertiesJson;
            }
        }

        private static bool TryConvertPropertyValue(object value, out JsonData? result)
        {
            switch (value)
            {
                case string s:
                    result = new JsonData(s);
                    return true;
                case bool b:
                    result = new JsonData(b);
                    return true;
                case int i:
                    result = new JsonData(i);
                    return true;
                case long l:
                    result = new JsonData(l);
                    return true;
                case short sh:
                    result = new JsonData((int)sh);
                    return true;
                case byte by:
                    result = new JsonData((int)by);
                    return true;
                case sbyte sb:
                    result = new JsonData((int)sb);
                    return true;
                case ushort ush:
                    result = new JsonData((int)ush);
                    return true;
                case uint ui:
                    result = new JsonData((long)ui);
                    return true;
                case ulong ul:
                    if (ul <= long.MaxValue)
                    {
                        result = new JsonData((long)ul);
                    }
                    else
                    {
                        result = new JsonData((double)ul);
                    }
                    return true;
                case float f:
                    if (float.IsNaN(f) || float.IsInfinity(f))
                    {
                        result = null;
                        return false;
                    }
                    result = new JsonData((double)f);
                    return true;
                case double d:
                    if (double.IsNaN(d) || double.IsInfinity(d))
                    {
                        result = null;
                        return false;
                    }
                    result = new JsonData(d);
                    return true;
                case decimal dec:
                    result = new JsonData((double)dec);
                    return true;
                case DateTime dt:
                    result = new JsonData(new DateTimeOffset(dt).ToUnixTimeMilliseconds());
                    return true;
                case DateTimeOffset dto:
                    result = new JsonData(dto.ToUnixTimeMilliseconds());
                    return true;
                default:
                    result = null;
                    return false;
            }
        }

        private static TapDBResult ParseResult(JsonData envelope)
        {
            var result = new TapDBResult
            {
                errno = ErrorCodeUnavailable,
                errMsg = ""
            };

            IDictionary dict = envelope;
            if (!dict.Contains("res") || envelope["res"] == null)
            {
                return result;
            }

            JsonData? resData = envelope["res"];
            if (resData.IsString)
            {
                string raw = (string)resData;
                if (string.IsNullOrEmpty(raw))
                {
                    return result;
                }

                try
                {
                    resData = JsonMapper.ToObject(raw);
                }
                catch
                {
                    result.errMsg = raw;
                    return result;
                }
            }

            if (resData != null && resData.IsObject)
            {
                result.errno = ReadInt(resData, "errno", ErrorCodeUnavailable);
                result.errMsg = ReadString(resData, "errMsg");
            }

            return result;
        }

        private static string ReadString(JsonData obj, string key)
        {
            IDictionary dict = obj;
            if (!dict.Contains(key) || obj[key] == null)
            {
                return "";
            }
            return obj[key].ToString() ?? "";
        }

        private static int ReadInt(JsonData obj, string key, int fallback)
        {
            IDictionary dict = obj;
            if (!dict.Contains(key) || obj[key] == null)
            {
                return fallback;
            }

            JsonData val = obj[key];
            if (val.IsInt)
            {
                return (int)val;
            }
            if (val.IsLong)
            {
                return (int)(long)val;
            }
            if (val.IsDouble)
            {
                return (int)(double)val;
            }
            return int.TryParse(val.ToString(), out int parsed) ? parsed : fallback;
        }

        private static void SafeInvoke(Action<TapDBResult>? callback, TapDBResult result)
        {
            if (callback == null)
            {
                return;
            }

            try
            {
                callback(result);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }
    }
}
#endif
