#region Imports
using System;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
#endregion

internal sealed class BooksApi
{
    private const string Redirect = "http://127.0.0.1:43827/callback";
    private readonly string _api;
    private readonly string _project;
    private readonly string _key;
    private string _access;
    private string _refresh;
    private double _renewAt;
    private TcpListener _listener;
    private bool _cancelled;

#if UNITY_EDITOR
    internal Func<bool> IsLocalDebugEnabled { get; set; }
    private bool ShouldLog => IsLocalDebugEnabled?.Invoke() == true && BooksWebApiDebug.Enabled;
#endif

    internal JObject Result { get; private set; }
    internal string Error { get; private set; }
    internal long Status { get; private set; }
    internal bool Configured => ValidHost(_api) && ValidHost(_project) &&
        !string.IsNullOrEmpty(_key) && !_key.StartsWith("sb_secret_");
    internal bool Remembered => !string.IsNullOrEmpty(_refresh);

    internal BooksApi(JObject settings)
    {
        _api = ((string)settings["api"] ?? "").TrimEnd('/');
        _project = ((string)settings["supabase"] ?? "").TrimEnd('/');
        _key = (string)settings["publishableKey"];
        if (Configured) _refresh = WindowsSession.Read(_project);
    }

    private static bool ValidHost(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == "https" || (uri.IsLoopback && uri.Scheme == "http"));

    internal void Cancel()
    {
        _cancelled = true;
        _listener?.Stop();
        _listener = null;
    }

    private static string Encode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    internal IEnumerator Login(string provider)
    {
        Error = null;
        if (!Configured)
        {
            Error = "Set the API and Supabase details in BooksCloud.json.";
            yield break;
        }
        if (provider != null)
        {
            _cancelled = false;
            byte[] random = new byte[48];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(random);
            string verifier = Encode(random);
            string challenge;
            using (var sha = SHA256.Create()) challenge = Encode(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
            try
            {
                _listener = new TcpListener(IPAddress.Loopback, 43827);
                _listener.Start();
            }
            catch (SocketException)
            {
                Error = "Login port 43827 is busy. Close the other game window.";
                yield break;
            }
            string code = null;
            bool background = Application.runInBackground;
            try
            {
                Application.runInBackground = true;
#if UNITY_EDITOR
                if (ShouldLog)
                    BooksWebApiDebug.LogAuthorization(_project, provider, Redirect);
#endif
                Application.OpenURL(_project + "/auth/v1/authorize?provider=" + provider +
                    "&redirect_to=" + Uri.EscapeDataString(Redirect) +
                    "&code_challenge=" + challenge + "&code_challenge_method=s256" +
                    (provider == "google" ? "&prompt=select_account" : ""));
                double end = Time.realtimeSinceStartupAsDouble + 150;
                while (!_cancelled && Time.realtimeSinceStartupAsDouble < end && code == null)
                {
                    if (!_listener.Pending()) { yield return null; continue; }
                    using var socket = _listener.AcceptTcpClient();
                    double until = Time.realtimeSinceStartupAsDouble + 2;
                    while (!_cancelled && socket.Available == 0 && Time.realtimeSinceStartupAsDouble < until)
                        yield return null;
                    if (_cancelled || socket.Available == 0) continue;
                    code = ReadCallback(socket);
                }
            }
            finally
            {
                Cancel();
                Application.runInBackground = background;
            }
            if (string.IsNullOrEmpty(code))
            {
                Error = "Sign-in cancelled or expired.";
                yield break;
            }
            yield return Exchange("pkce", new JObject { ["auth_code"] = code, ["code_verifier"] = verifier });
        }
        else yield return Refresh();

        if (Error == null) yield return Request("/login", new JObject());
    }

    private static string ReadCallback(TcpClient client)
    {
        try
        {
            using var stream = client.GetStream();
            var buffer = new byte[8192];
            int length = stream.Read(buffer, 0, buffer.Length);
            var parts = Encoding.ASCII.GetString(buffer, 0, length).Split(' ');
            if (parts.Length < 3 || parts[0] != "GET" || !parts[1].StartsWith("/callback?")) return null;
            string code = "";
            foreach (string pair in parts[1].Substring(10).Split('&'))
                if (pair.StartsWith("code=")) code = Uri.UnescapeDataString(pair.Substring(5));
            var reply = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nCache-Control: no-store\r\nConnection: close\r\n\r\nBooks Hate You - Return to the game. You can close this tab.");
            stream.Write(reply, 0, reply.Length);
            return code;
        }
        catch (System.IO.IOException) { return null; }
    }

    private IEnumerator Refresh() => Exchange("refresh_token", new JObject { ["refresh_token"] = _refresh });

    private IEnumerator Exchange(string grant, JObject body)
    {
        yield return Send(_project + "/auth/v1/token?grant_type=" + grant, body, true);
        if (Error != null)
        {
            if (Status == 400 || Status == 401) Forget();
            yield break;
        }
        _access = (string)Result["access_token"];
        _refresh = (string)Result["refresh_token"];
        _renewAt = Time.realtimeSinceStartupAsDouble + ((int?)Result["expires_in"] ?? 3600) - 60;
        if (string.IsNullOrEmpty(_access) || !Remembered || !WindowsSession.Store(_project, _refresh))
            Error = "Windows could not remember this login.";
    }

    private void Forget()
    {
        _access = _refresh = null;
        if (!WindowsSession.Store(_project, null)) Error = "Could not clear saved login on this PC.";
    }

    internal IEnumerator Logout()
    {
        if (!string.IsNullOrEmpty(_access))
            yield return Send(_project + "/auth/v1/logout?scope=local", new JObject(), true);
        Error = null;
        Forget();
    }

    internal IEnumerator Request(string path, JObject body = null)
    {
        if (Time.realtimeSinceStartupAsDouble >= _renewAt)
        {
            yield return Refresh();
            if (Error != null) yield break;
        }
        yield return Send(_api + path, body, false);
        if (Status != 401) yield break;
        yield return Refresh();
        if (Error == null) yield return Send(_api + path, body, false);
    }

    private IEnumerator Send(string url, JObject body, bool auth)
    {
        Error = null;
        Result = null;
        using var req = new UnityWebRequest(url, body == null ? "GET" : "POST");
        req.downloadHandler = new DownloadHandlerBuffer();
        req.timeout = 12;
        req.redirectLimit = 0;
        if (body != null)
        {
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body.ToString(Formatting.None)));
            req.SetRequestHeader("Content-Type", "application/json");
        }
        if (auth) req.SetRequestHeader("apikey", _key);
        if (!string.IsNullOrEmpty(_access) && (!auth || url.Contains("/logout")))
            req.SetRequestHeader("Authorization", "Bearer " + _access);
#if UNITY_EDITOR
        bool log = ShouldLog;
        double startedAt = Time.realtimeSinceStartupAsDouble;
        if (log) BooksWebApiDebug.LogRequest(req, body, auth);
#endif
        yield return req.SendWebRequest();
#if UNITY_EDITOR
        if (log) BooksWebApiDebug.LogResponse(req, auth, Time.realtimeSinceStartupAsDouble - startedAt);
#endif
        Status = req.responseCode;
        if (req.result != UnityWebRequest.Result.Success)
        {
            Error = Status switch
            {
                409 => "Cloud save changed. Load the latest save.",
                400 or 401 or 403 => "Please sign in again.",
                422 => "The server rejected this save.",
                _ => "Connection failed. Check your network and retry."
            };
            yield break;
        }
        try { Result = Status == 204 ? new JObject() : JObject.Parse(req.downloadHandler.text); }
        catch (JsonException) { Error = "Unexpected server response."; }
    }
}
