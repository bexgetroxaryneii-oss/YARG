using System;
using System.Collections;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using YARG.Core.Logging;
using YARG.Menu.Persistent;
using YARG.Settings;

namespace YARG
{
    /// <summary>
    /// YARG iOS port: "Wi-Fi Remote". A small web server on port 8080, turned on in
    /// Settings, so a computer on the same Wi-Fi can open the app's folder in a browser:
    /// browse, upload (songs), download and delete files, follow the log live and take a
    /// screenshot. It only serves the app's own Documents folder and is off by default.
    /// </summary>
    public sealed class IosRemote : MonoBehaviour
    {
        public const int PORT = 8080;
        private const int LOG_TAIL_BYTES = 64 * 1024;
        private const int SCREENSHOT_TIMEOUT_MS = 5000;

        private static IosRemote _instance;

        private readonly ConcurrentQueue<Action> _mainThread = new();
        private TcpListener _listener;
        private Thread _acceptThread;
        private string _root;
        private float _nextCheck;

#if (UNITY_IOS && !UNITY_EDITOR) || YARG_MOBILE_UI
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("[Wi-Fi Remote]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<IosRemote>();
        }
#endif

        private void Awake()
        {
            _root = Path.GetFullPath(Application.persistentDataPath);

            // For matching the editor's iPhone simulator profile to the real phone.
            YargLogger.LogInfo($"Screen: {SystemInfo.deviceModel} {Screen.width}x{Screen.height} " +
                $"dpi {Screen.dpi} orientation {Screen.orientation} safeArea {Screen.safeArea} " +
                $"cutouts [{string.Join(", ", Screen.cutouts)}]");
        }

        private void Update()
        {
            while (_mainThread.TryDequeue(out var action))
            {
                action();
            }

            if (Time.unscaledTime < _nextCheck)
            {
                return;
            }
            _nextCheck = Time.unscaledTime + 1f;

            bool wanted = SettingsManager.SettingContainer.IsInitialized && SettingsManager.Settings.WifiRemote.Value;
#if UNITY_EDITOR
            // Editor preview: always on, so the simulated game can be screenshotted at
            // http://localhost:8080/screenshot while testing the touch layout.
            wanted = true;
#endif
            if (wanted && _listener == null)
            {
                StartServer();
            }
            else if (!wanted && _listener != null)
            {
                StopServer();
            }
        }

        private void OnDestroy()
        {
            StopServer();
        }

        private void StartServer()
        {
            try
            {
                // The editor preview only needs this computer; the phone listens on its Wi-Fi.
                _listener = new TcpListener(Application.isEditor ? IPAddress.Loopback : IPAddress.Any, PORT);
                _listener.Start();
                _acceptThread = new Thread(AcceptLoop) { IsBackground = true, Name = "Wi-Fi Remote" };
                _acceptThread.Start();

                string url = $"http://{LocalAddress()}:{PORT}";
                YargLogger.LogInfo($"Wi-Fi Remote on: {url}");
                ToastManager.ToastInformation($"Wi-Fi Remote on: {url}");
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Failed to start the Wi-Fi Remote");
                ToastManager.ToastError("Wi-Fi Remote failed to start");
                _listener = null;
            }
        }

        private void StopServer()
        {
            if (_listener == null)
            {
                return;
            }

            try
            {
                _listener.Stop();
            }
            catch (Exception)
            {
                // Already stopped.
            }
            _listener = null;
            YargLogger.LogInfo("Wi-Fi Remote off");
        }

        /// <summary>This device's Wi-Fi address (no packets are sent).</summary>
        private static string LocalAddress()
        {
            try
            {
                using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.Connect("8.8.8.8", 53);
                return ((IPEndPoint) socket.LocalEndPoint).Address.ToString();
            }
            catch (Exception)
            {
                return "<this iPhone's IP>";
            }
        }

        private void AcceptLoop()
        {
            var listener = _listener;
            while (listener != null)
            {
                TcpClient client;
                try
                {
                    client = listener.AcceptTcpClient();
                }
                catch (Exception)
                {
                    return; // Stopped.
                }

                ThreadPool.QueueUserWorkItem(_ => Handle(client));
            }
        }

        // ---- HTTP ----

        private sealed class Request
        {
            public string Method;
            public string Path;
            public string Query = "";
            public long ContentLength = -1;
            public string Host = "";
            public Stream Body;
        }

        private void Handle(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 30000;
                    client.SendTimeout = 30000;
                    var stream = client.GetStream();
                    var request = ReadRequest(stream);
                    if (request != null)
                    {
                        Route(request, stream);
                    }
                }
                catch (Exception e)
                {
                    YargLogger.LogWarning($"Wi-Fi Remote request failed: {e.Message}");
                }
            }
        }

        private static Request ReadRequest(NetworkStream stream)
        {
            // Headers, byte by byte up to the blank line (the body follows unread).
            var header = new StringBuilder();
            while (true)
            {
                int b = stream.ReadByte();
                if (b < 0 || header.Length > 16384)
                {
                    return null;
                }
                header.Append((char) b);
                int n = header.Length;
                if (n >= 4 && header[n - 4] == '\r' && header[n - 3] == '\n' && header[n - 2] == '\r' && header[n - 1] == '\n')
                {
                    break;
                }
            }

            var lines = header.ToString().Split(new[] { "\r\n" }, StringSplitOptions.None);
            var parts = lines[0].Split(' ');
            if (parts.Length < 2)
            {
                return null;
            }

            var request = new Request { Method = parts[0].ToUpperInvariant(), Body = stream };
            string target = parts[1];
            int q = target.IndexOf('?');
            if (q >= 0)
            {
                request.Query = target[(q + 1)..];
                target = target[..q];
            }
            request.Path = Uri.UnescapeDataString(target);

            foreach (var line in lines.Skip(1))
            {
                int colon = line.IndexOf(':');
                if (colon <= 0)
                {
                    continue;
                }
                string name = line[..colon].Trim();
                string value = line[(colon + 1)..].Trim();
                if (name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
                {
                    if (!long.TryParse(value, out request.ContentLength))
                    {
                        request.ContentLength = -1;
                    }
                }
                else if (name.Equals("Host", StringComparison.OrdinalIgnoreCase))
                {
                    request.Host = value;
                }
            }

            return request;
        }

        /// <summary>
        /// Only requests addressed to an IP (or localhost) are answered: a web page from some
        /// other site that points its own name at this phone (DNS rebinding) is refused.
        /// </summary>
        private static bool HostAllowed(string host)
        {
            if (string.IsNullOrEmpty(host))
            {
                return false;
            }
            if (host.StartsWith("["))
            {
                int end = host.IndexOf(']');
                return end > 0 && IPAddress.TryParse(host[1..end], out _);
            }
            int colon = host.LastIndexOf(':');
            string name = colon >= 0 ? host[..colon] : host;
            return name.Equals("localhost", StringComparison.OrdinalIgnoreCase) || IPAddress.TryParse(name, out _);
        }

        /// <summary>The largest upload accepted (a big .sng or video).</summary>
        private const long MAX_UPLOAD = 4L * 1024 * 1024 * 1024;

        private void Route(Request request, NetworkStream stream)
        {
            if (!HostAllowed(request.Host))
            {
                SendText(stream, 403, "Open the Wi-Fi Remote by its IP address");
                return;
            }
            if (request.Path == "/" && request.Method == "GET")
            {
                Send(stream, 200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(PAGE));
            }
            else if (request.Path == "/api/list" && request.Method == "GET")
            {
                SendList(stream, QueryValue(request.Query, "path"));
            }
            else if (request.Path == "/log" && request.Method == "GET")
            {
                Send(stream, 200, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(LogTail()));
            }
            else if (request.Path == "/screenshot" && request.Method == "GET")
            {
                var jpg = CaptureScreenshot();
                if (jpg == null)
                {
                    SendText(stream, 503, "Screenshot timed out");
                }
                else
                {
                    Send(stream, 200, "image/jpeg", jpg);
                }
            }
            else if (request.Path.StartsWith("/files/"))
            {
                HandleFile(request, stream, request.Path["/files/".Length..]);
            }
            else
            {
                SendText(stream, 404, "Not found");
            }
        }

        private void HandleFile(Request request, NetworkStream stream, string relative)
        {
            string path = Resolve(relative);
            if (path == null)
            {
                SendText(stream, 403, "Outside the app folder");
                return;
            }

            switch (request.Method)
            {
                case "GET":
                    if (!File.Exists(path))
                    {
                        SendText(stream, 404, "No such file");
                        return;
                    }
                    using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        WriteHeader(stream, 200, "application/octet-stream", file.Length,
                            $"Content-Disposition: attachment; filename=\"{Path.GetFileName(path)}\"\r\n");
                        file.CopyTo(stream);
                    }
                    return;

                case "PUT":
                    if (request.ContentLength < 0)
                    {
                        SendText(stream, 411, "Content-Length required");
                        return;
                    }
                    if (request.ContentLength > MAX_UPLOAD)
                    {
                        SendText(stream, 413, "File too large");
                        return;
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    // Written beside the target first, so a dropped upload leaves no half file.
                    string part = path + ".part";
                    try
                    {
                        using (var file = new FileStream(part, FileMode.Create, FileAccess.Write))
                        {
                            CopyExactly(request.Body, file, request.ContentLength);
                        }
                        if (File.Exists(path))
                        {
                            File.Delete(path);
                        }
                        File.Move(part, path);
                    }
                    catch
                    {
                        try { File.Delete(part); } catch (Exception) { /* Best effort. */ }
                        throw;
                    }
                    SendText(stream, 200, "Saved");
                    return;

                case "DELETE":
                    if (path == _root)
                    {
                        SendText(stream, 403, "Refusing to delete the app folder");
                    }
                    else if (Directory.Exists(path))
                    {
                        Directory.Delete(path, true);
                        SendText(stream, 200, "Deleted");
                    }
                    else if (File.Exists(path))
                    {
                        File.Delete(path);
                        SendText(stream, 200, "Deleted");
                    }
                    else
                    {
                        SendText(stream, 404, "No such file");
                    }
                    return;

                case "MKCOL":
                    Directory.CreateDirectory(path);
                    SendText(stream, 200, "Created");
                    return;

                default:
                    SendText(stream, 405, "Method not allowed");
                    return;
            }
        }

        /// <summary>The full path for a path relative to the app folder, or null if it escapes it.</summary>
        private string Resolve(string relative)
        {
            string full = Path.GetFullPath(Path.Combine(_root, relative.TrimStart('/')));
            return full == _root || full.StartsWith(_root + Path.DirectorySeparatorChar) ? full : null;
        }

        private void SendList(NetworkStream stream, string relative)
        {
            string path = Resolve(relative ?? "");
            if (path == null || !Directory.Exists(path))
            {
                SendText(stream, 404, "No such folder");
                return;
            }

            var json = new StringBuilder("[");
            bool first = true;
            foreach (var dir in Directory.GetDirectories(path).OrderBy(d => d))
            {
                json.Append(first ? "" : ",").Append("{\"name\":").Append(Json(Path.GetFileName(dir)))
                    .Append(",\"dir\":true,\"size\":0}");
                first = false;
            }
            foreach (var file in Directory.GetFiles(path).OrderBy(f => f))
            {
                json.Append(first ? "" : ",").Append("{\"name\":").Append(Json(Path.GetFileName(file)))
                    .Append(",\"dir\":false,\"size\":").Append(new FileInfo(file).Length).Append('}');
                first = false;
            }
            json.Append(']');
            Send(stream, 200, "application/json", Encoding.UTF8.GetBytes(json.ToString()));
        }

        private string LogTail()
        {
            try
            {
                var newest = Directory.GetFiles(_root, "*.log", SearchOption.TopDirectoryOnly)
                    .Concat(Directory.Exists(Path.Combine(_root, "logs"))
                        ? Directory.GetFiles(Path.Combine(_root, "logs"), "*.log", SearchOption.TopDirectoryOnly)
                        : Array.Empty<string>())
                    .Select(f => new FileInfo(f))
                    .OrderByDescending(f => f.LastWriteTimeUtc)
                    .FirstOrDefault();
                if (newest == null)
                {
                    return "No log yet.";
                }

                using var file = new FileStream(newest.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                long start = Math.Max(0, file.Length - LOG_TAIL_BYTES);
                file.Seek(start, SeekOrigin.Begin);
                using var reader = new StreamReader(file);
                return $"== {newest.Name} (last {file.Length - start} bytes) ==\n" + reader.ReadToEnd();
            }
            catch (Exception e)
            {
                return "Could not read the log: " + e.Message;
            }
        }

        private byte[] CaptureScreenshot()
        {
            byte[] result = null;
            // Not disposed: after a timeout the capture may still finish and signal it.
            var done = new ManualResetEventSlim(false);
            _mainThread.Enqueue(() => StartCoroutine(Capture(bytes =>
            {
                result = bytes;
                done.Set();
            })));
            done.Wait(SCREENSHOT_TIMEOUT_MS);
            return result;
        }

        private static IEnumerator Capture(Action<byte[]> callback)
        {
            yield return new WaitForEndOfFrame();
            byte[] bytes = null;
            try
            {
                var texture = ScreenCapture.CaptureScreenshotAsTexture();
                bytes = texture.EncodeToJPG(80);
                Destroy(texture);
            }
            catch (Exception e)
            {
                YargLogger.LogWarning($"Wi-Fi Remote screenshot failed: {e.Message}");
            }
            callback(bytes);
        }

        private static void CopyExactly(Stream from, Stream to, long length)
        {
            var buffer = new byte[81920];
            while (length > 0)
            {
                int read = from.Read(buffer, 0, (int) Math.Min(buffer.Length, length));
                if (read <= 0)
                {
                    throw new IOException("Upload ended early");
                }
                to.Write(buffer, 0, read);
                length -= read;
            }
        }

        private static string QueryValue(string query, string key)
        {
            foreach (var pair in query.Split('&'))
            {
                int eq = pair.IndexOf('=');
                if (eq > 0 && pair[..eq] == key)
                {
                    return Uri.UnescapeDataString(pair[(eq + 1)..].Replace('+', ' '));
                }
            }
            return null;
        }

        private static string Json(string value)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append($"\\u{(int) c:x4}");
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            return sb.Append('"').ToString();
        }

        private static void SendText(Stream stream, int status, string text)
        {
            Send(stream, status, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(text));
        }

        private static void Send(Stream stream, int status, string contentType, byte[] body)
        {
            WriteHeader(stream, status, contentType, body.Length, "");
            stream.Write(body, 0, body.Length);
        }

        private static void WriteHeader(Stream stream, int status, string contentType, long length, string extra)
        {
            string header = $"HTTP/1.1 {status} {(status < 300 ? "OK" : "Error")}\r\n" +
                $"Content-Type: {contentType}\r\nContent-Length: {length}\r\n" +
                "Cache-Control: no-store\r\nConnection: close\r\n" + extra + "\r\n";
            var bytes = Encoding.ASCII.GetBytes(header);
            stream.Write(bytes, 0, bytes.Length);
        }

        private const string PAGE = @"<!doctype html>
<html><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>
<title>YARG Mobile - Wi-Fi Remote</title>
<style>
body{font-family:system-ui,sans-serif;background:#0b1422;color:#e8eef7;margin:0;padding:20px}
h1{font-size:20px;margin:0 0 12px} a{color:#5fd3ff}
.bar{display:flex;gap:8px;flex-wrap:wrap;margin:10px 0}
button,label.btn{background:#163150;color:#e8eef7;border:1px solid #2e5a86;border-radius:8px;padding:8px 12px;cursor:pointer;font-size:14px}
table{width:100%;border-collapse:collapse} td{padding:6px 8px;border-bottom:1px solid #1c2c42}
tr:hover{background:#12233a} .size{color:#8aa0b8;text-align:right;white-space:nowrap}
#drop{border:2px dashed #2e5a86;border-radius:10px;padding:14px;text-align:center;color:#8aa0b8;margin:10px 0}
#drop.over{background:#12233a} #status{color:#8fe39a;min-height:20px}
pre{background:#050a12;padding:10px;border-radius:8px;max-height:60vh;overflow:auto;white-space:pre-wrap;font-size:12px}
img{max-width:100%;border-radius:8px}
</style></head><body>
<h1>YARG Mobile - Wi-Fi Remote</h1>
<div class='bar'>
<button onclick='show(""files"")'>Files</button><button onclick='show(""log"")'>Live log</button><button onclick='show(""shot"")'>Screenshot</button>
</div>
<div id='files'>
<div id='path'></div>
<div class='bar'>
<label class='btn'>Upload files<input type='file' multiple hidden onchange='upload(this.files)'></label>
<label class='btn'>Upload a folder<input type='file' webkitdirectory hidden onchange='upload(this.files)'></label>
<button onclick='mkdir()'>New folder</button>
</div>
<div id='drop'>Drop song files or folders here</div>
<div id='status'></div>
<table id='list'></table>
</div>
<div id='log' hidden><div class='bar'><label><input type='checkbox' id='follow' checked> Follow</label></div><pre id='logtext'></pre></div>
<div id='shot' hidden><div class='bar'><button onclick='shot()'>Take screenshot</button></div><img id='shotimg'></div>
<script>
let cwd='';let logTimer=null;
const enc=p=>p.split('/').map(encodeURIComponent).join('/');
function show(id){for(const s of ['files','log','shot'])document.getElementById(s).hidden=s!==id;
 clearInterval(logTimer);if(id==='log'){loadLog();logTimer=setInterval(loadLog,2000);}if(id==='shot')shot();}
async function list(p){cwd=p;const r=await fetch('/api/list?path='+encodeURIComponent(p));const items=await r.json();
 const crumbs=['<a href=""#"" onclick=""list(\'\');return false"">YARG Mobile</a>'];let acc='';
 for(const part of p.split('/').filter(x=>x)){acc+=(acc?'/':'')+part;const a=acc;crumbs.push('<a href=""#"" onclick=""list(\''+a.replace(/'/g,""\\'"")+'\');return false"">'+part+'</a>');}
 document.getElementById('path').innerHTML=crumbs.join(' / ');
 const t=document.getElementById('list');t.innerHTML='';
 for(const it of items){const full=(p?p+'/':'')+it.name;const tr=document.createElement('tr');
  const name=document.createElement('td');const a=document.createElement('a');a.textContent=(it.dir?'\u{1F4C1} ':'')+it.name;a.href=it.dir?'#':'/files/'+enc(full);
  if(it.dir)a.onclick=e=>{e.preventDefault();list(full);};name.appendChild(a);
  const size=document.createElement('td');size.className='size';size.textContent=it.dir?'':fmt(it.size);
  const del=document.createElement('td');const b=document.createElement('button');b.textContent='Delete';
  b.onclick=async()=>{if(confirm('Delete '+it.name+'?')){await fetch('/files/'+enc(full),{method:'DELETE'});list(cwd);}};del.appendChild(b);
  tr.append(name,size,del);t.appendChild(tr);}}
function fmt(n){return n>1e9?(n/1e9).toFixed(1)+' GB':n>1e6?(n/1e6).toFixed(1)+' MB':n>1e3?(n/1e3).toFixed(0)+' KB':n+' B';}
async function put(rel,file){await fetch('/files/'+enc((cwd?cwd+'/':'')+rel),{method:'PUT',body:file});}
async function upload(files){const st=document.getElementById('status');let i=0;
 for(const f of files){i++;st.textContent='Uploading '+i+'/'+files.length+': '+(f.webkitRelativePath||f.name);await put(f.webkitRelativePath||f.name,f);}
 st.textContent='Uploaded '+files.length+' file(s). In YARG: Settings > Song Manager > Scan Songs.';list(cwd);}
async function mkdir(){const n=prompt('Folder name');if(n){await fetch('/files/'+enc((cwd?cwd+'/':'')+n),{method:'MKCOL'});list(cwd);}}
async function loadLog(){const r=await fetch('/log');const pre=document.getElementById('logtext');pre.textContent=await r.text();
 if(document.getElementById('follow').checked)pre.scrollTop=pre.scrollHeight;}
function shot(){document.getElementById('shotimg').src='/screenshot?'+Date.now();}
const drop=document.getElementById('drop');
drop.ondragover=e=>{e.preventDefault();drop.classList.add('over');};drop.ondragleave=()=>drop.classList.remove('over');
drop.ondrop=async e=>{e.preventDefault();drop.classList.remove('over');const files=[];
 async function walk(entry,prefix){if(entry.isFile){const f=await new Promise(r=>entry.file(r));files.push([prefix+f.name,f]);}
  else{const reader=entry.createReader();let batch;do{batch=await new Promise(r=>reader.readEntries(r));for(const c of batch)await walk(c,prefix+entry.name+'/');}while(batch.length);}}
 for(const item of e.dataTransfer.items){const en=item.webkitGetAsEntry();if(en)await walk(en,'');}
 const st=document.getElementById('status');let i=0;for(const [rel,f] of files){i++;st.textContent='Uploading '+i+'/'+files.length+': '+rel;await put(rel,f);}
 st.textContent='Uploaded '+files.length+' file(s). In YARG: Settings > Song Manager > Scan Songs.';list(cwd);};
list('Songs').catch(()=>list(''));
</script></body></html>";
    }
}
