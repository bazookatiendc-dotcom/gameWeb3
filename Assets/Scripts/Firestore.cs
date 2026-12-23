using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Mọi request tới Firestore REST đi qua đây: tạo/đọc JSON bằng Newtonsoft (tự escape ký tự đặc biệt),
/// thử lại khi mạng lỗi và luôn báo kết quả về cho nơi gọi.
/// </summary>
public static class Firestore
{
    private const string Root = "https://firestore.googleapis.com/v1/projects/gamelord1-49c71/databases/(default)/documents/";

    public static string Url(string path, params string[] updateMask)
    {
        var url = new StringBuilder(Root).Append(path);
        for (int i = 0; i < updateMask.Length; i++)
            url.Append(i == 0 ? '?' : '&').Append("updateMask.fieldPaths=").Append(UnityWebRequest.EscapeURL(updateMask[i]));
        return url.ToString();
    }

    /// <summary>Tên field có ký tự đặc biệt phải bọc trong `...` khi dùng trong updateMask.</summary>
    public static string FieldPath(string parent, string key)
    {
        bool simple = key.Length > 0 && !char.IsDigit(key[0]);
        foreach (char c in key)
            simple &= c == '_' || (c < 128 && char.IsLetterOrDigit(c));
        return parent + "." + (simple ? key : "`" + key.Replace("\\", "\\\\").Replace("`", "\\`") + "`");
    }

    // ====================== TẠO GIÁ TRỊ ======================
    public static JObject Str(string v) => new JObject { ["stringValue"] = v ?? "" };
    public static JObject Int(int v) => new JObject { ["integerValue"] = v.ToString(CultureInfo.InvariantCulture) };
    public static JObject Num(float v) => new JObject { ["doubleValue"] = Math.Round(v, 2) };
    public static JObject Bool(bool v) => new JObject { ["booleanValue"] = v };
    public static JObject Map(JObject fields) => new JObject { ["mapValue"] = new JObject { ["fields"] = fields } };

    public static JObject StrArray(IEnumerable<string> values)
    {
        var array = new JArray();
        foreach (var v in values) array.Add(Str(v));
        return new JObject { ["arrayValue"] = new JObject { ["values"] = array } };
    }

    public static JObject Pos(Vector3 p) =>
        Str(string.Format(CultureInfo.InvariantCulture, "{0:F2},{1:F2},{2:F2}", p.x, p.y, p.z));

    // ====================== ĐỌC GIÁ TRỊ ======================
    public static JObject MapFields(JToken fields, string name) => fields?[name]?["mapValue"]?["fields"] as JObject;

    public static string GetStr(JToken fields, string name)
    {
        JToken v = fields?[name];
        JToken raw = v?["stringValue"] ?? v?["integerValue"] ?? v?["doubleValue"];
        return raw == null ? "" : Convert.ToString(((JValue)raw).Value, CultureInfo.InvariantCulture);
    }

    public static float GetNum(JToken fields, string name, float fallback = 0f) => ParseFloat(GetStr(fields, name), fallback);

    public static bool GetBool(JToken fields, string name) => (bool?)fields?[name]?["booleanValue"] ?? false;

    public static List<string> GetStrArray(JToken fields, string name)
    {
        var list = new List<string>();
        if (fields?[name]?["arrayValue"]?["values"] is JArray values)
            foreach (var v in values)
                if ((string)v["stringValue"] is string s) list.Add(s);
        return list;
    }

    public static bool TryGetPos(JToken fields, string name, out Vector3 pos)
    {
        pos = Vector3.zero;
        string[] p = GetStr(fields, name).Split(',');
        if (p.Length != 3) return false;
        pos = new Vector3(ParseFloat(p[0]), ParseFloat(p[1]), ParseFloat(p[2]));
        return true;
    }

    public static float ParseFloat(string s, float fallback = 0f) =>
        float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;

    public static string DocId(JToken doc)
    {
        string name = (string)doc["name"] ?? "";
        return name.Substring(name.LastIndexOf('/') + 1);
    }

    public static JObject Parse(string json)
    {
        using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
        return JObject.Load(reader);
    }

    // ====================== GỬI REQUEST ======================
    public delegate void Result(bool ok, long status, JObject body);

    /// <summary>
    /// attempts > 1 chỉ dùng cho request gửi lại được an toàn (GET, PATCH, DELETE), không dùng cho POST.
    /// </summary>
    public static IEnumerator Send(string method, string url, JObject fields, Result done, int attempts = 3)
    {
        for (int attempt = 1; ; attempt++)
        {
            using var request = new UnityWebRequest(url, method) { downloadHandler = new DownloadHandlerBuffer(), timeout = 20 };
            if (fields != null)
            {
                string json = new JObject { ["fields"] = fields }.ToString(Formatting.None);
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.SetRequestHeader("Content-Type", "application/json");
            }

            yield return request.SendWebRequest();

            bool ok = request.result == UnityWebRequest.Result.Success;
            bool worthRetry = request.result == UnityWebRequest.Result.ConnectionError || request.responseCode >= 500 || request.responseCode == 429;
            if (!ok && worthRetry && attempt < attempts)
            {
                yield return new WaitForSecondsRealtime(attempt);
                continue;
            }

            JObject body = null;
            if (ok && !string.IsNullOrEmpty(request.downloadHandler.text))
            {
                try { body = Parse(request.downloadHandler.text); }
                catch (JsonException e) { ok = false; Debug.LogError($"[Firestore] JSON không hợp lệ: {e.Message}"); }
            }
            else if (!ok && request.responseCode != 404)
            {
                Debug.LogError($"[Firestore] {method} lỗi {request.responseCode}: {request.error}");
            }

            done?.Invoke(ok, request.responseCode, body);
            yield break;
        }
    }

    /// <summary>Lấy toàn bộ document trong collection. Firestore trả theo trang nên phải đọc hết nextPageToken.</summary>
    public static IEnumerator List(string path, Action<bool, List<JObject>> done)
    {
        var docs = new List<JObject>();
        string pageToken = null;
        do
        {
            bool success = false;
            string url = Url(path) + "?pageSize=300" + (pageToken == null ? "" : "&pageToken=" + UnityWebRequest.EscapeURL(pageToken));
            yield return Send("GET", url, null, (ok, status, body) =>
            {
                success = ok;
                pageToken = (string)body?["nextPageToken"];
                if (body?["documents"] is JArray page)
                    foreach (var doc in page) docs.Add((JObject)doc);
            });

            if (!success)
            {
                done(false, docs);
                yield break;
            }
        } while (!string.IsNullOrEmpty(pageToken));

        done(true, docs);
    }
}
