#if UNITY_EDITOR
using System;
using Kogetsu.Library.Debugging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

internal sealed class BooksWebApiDebug : EditorWindow
{
    private const string SettingsPath = "Assets/Resources/KogetsuDebugSettings.asset";
    private const string Prefix = "<color=#FF4040>[WebApi]</color>";

    internal static bool Enabled => DebugLog.IsEnabled(DebugCategory.WebApi);

    [MenuItem("Tools/Books Hate You/Web API Debug")]
    private static void Open() => GetWindow<BooksWebApiDebug>("Web API Debug");

    public void CreateGUI()
    {
        rootVisualElement.Clear();
        var settings = AssetDatabase.LoadAssetAtPath<DebugSettingsSO>(SettingsPath);
        if (settings)
        {
            var serializedSettings = new SerializedObject(settings);
            rootVisualElement.Add(new PropertyField(serializedSettings.FindProperty("_enableDebug"), "Enable Kogetsu Debug"));
            rootVisualElement.Add(new PropertyField(serializedSettings.FindProperty("_webApi"), "Enable Web API logs"));
            rootVisualElement.Bind(serializedSettings);
        }
        rootVisualElement.Add(new Button(() => EditorApplication.ExecuteMenuItem("Window/General/Console"))
        {
            text = "Open Console"
        });
    }

    internal static void LogAuthorization(string project, string provider, string callback)
    {
        Debug.Log($"{Prefix} Browser request | Start sign-in | Supabase Auth\n" +
            $"Destination: GET {project}/auth/v1/authorize\nProvider: {provider} | Callback: {callback}");
    }

    internal static void LogRequest(UnityWebRequest request, JObject body, bool auth)
    {
        string payload = body == null ? "(none)" : auth ? "(authentication data hidden)" : Format(body);
        Debug.Log($"{Prefix} Request | {Describe(request, auth)}\nSent JSON: {payload}");
    }

    internal static void LogResponse(UnityWebRequest request, bool auth, double seconds)
    {
        string payload = FormatResponse(request.downloadHandler.text, auth);
        string message = $"{Prefix} Response | {Describe(request, auth)}\n" +
            $"HTTP: {request.responseCode} | {request.result} | {seconds * 1000:F0} ms\nReceived JSON: {payload}";
        if (request.result == UnityWebRequest.Result.Success) Debug.Log(message);
        else Debug.LogWarning(message);
    }

    private static string Describe(UnityWebRequest request, bool auth)
    {
        var uri = new Uri(request.url);
        string action = uri.AbsolutePath switch
        {
            "/auth/v1/token" => uri.Query == "?grant_type=pkce" ? "Exchange login code" : "Refresh session",
            "/auth/v1/logout" => "Sign out",
            "/login" => "Load player profile and current save",
            "/new-game" => "Start a new run",
            "/save" => request.method == "GET" ? "Load current save" : "Write current save",
            "/event" => "Record run event",
            "/leaderboard" or "/leaderboard/current" => "Load leaderboard",
            _ => "Send API request"
        };
        return $"{action} | {(auth ? "Supabase Auth" : "Books Hate You API")}\n" +
            $"Destination: {request.method} {uri.AbsoluteUri}";
    }

    private static string FormatResponse(string response, bool auth)
    {
        if (string.IsNullOrEmpty(response)) return "(empty)";
        if (auth) return "(authentication data hidden)";
        try { return Format(JToken.Parse(response)); }
        catch (JsonException) { return $"(non-JSON response, {response.Length} characters)"; }
    }

    private static string Format(JToken value)
    {
        JToken copy = value.DeepClone();
        Redact(copy);
        return copy.ToString(Formatting.Indented);
    }

    private static void Redact(JToken value)
    {
        if (value is JObject obj)
        {
            foreach (JProperty property in obj.Properties())
            {
                string name = property.Name.ToLowerInvariant();
                if (name.Contains("token") || name.Contains("email") || name.Contains("password") ||
                    name.Contains("secret") || name.Contains("key") || name.Contains("user_name") ||
                    name is "authorization" or "auth_code" or "code_verifier")
                    property.Value = "[hidden]";
                else
                    Redact(property.Value);
            }
        }
        else if (value is JArray array)
        {
            foreach (JToken item in array) Redact(item);
        }
    }
}
#endif
