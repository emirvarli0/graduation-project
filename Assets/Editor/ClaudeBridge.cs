// ClaudeBridge.cs
//
// Drop this file into your Unity project at: Assets/Editor/ClaudeBridge.cs
//
// Runs a small local HTTP server inside the Unity Editor that lets an
// external process (the unity-mcp Node/MCP server) drive the Editor:
// create/modify GameObjects, spawn prefabs, configure the camera and
// environment, write script files, execute ad-hoc C# and read back the
// scene hierarchy / console logs.
//
// All Unity API calls are dispatched on the main thread via
// EditorApplication.update; the HTTP listener itself runs on background
// threads so it never blocks the Editor.
//
// Requires: Unity Editor (any recent version). No external packages needed.

using System;
using System.CodeDom.Compiler;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using Microsoft.CSharp;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClaudeMCP.Editor
{
    [InitializeOnLoad]
    public static class ClaudeBridge
    {
        // ---- Configuration --------------------------------------------------
        private const string BridgePrefix = "http://127.0.0.1:58888/";
        private const string DashboardEventUrl = "http://127.0.0.1:3000/api/event";
        private const int RequestTimeoutMs = 30000;
        private const int MaxLogEntries = 500;
        private const int MaxStartRetries = 8;
        private const int StartRetryDelayMs = 400;

        // ---- State ------------------------------------------------------------
        private static HttpListener _listener;
        private static Thread _acceptThread;
        private static readonly ConcurrentQueue<PendingCommand> _queue = new ConcurrentQueue<PendingCommand>();
        private static readonly List<LogEntry> _logBuffer = new List<LogEntry>();
        private static readonly object _logLock = new object();
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        private static volatile bool _running;
        private static int _startRetryCount;
        private static DateTime? _retryStartAt;

        private class PendingCommand
        {
            public string Tool;
            public Dictionary<string, object> Params;
            public string ResultJson;
            public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
        }

        private class LogEntry
        {
            public string Message;
            public string StackTrace;
            public string Type;
            public string Time;
        }

        static ClaudeBridge()
        {
            // Import workers load editor assemblies too; only the actual editor may own this bridge.
            if (AssetDatabase.IsAssetImportWorkerProcess()) return;
            EditorApplication.update += ProcessQueue;
            Application.logMessageReceivedThreaded += OnLogMessage;
            AssemblyReloadEvents.beforeAssemblyReload += StopServer;
            EditorApplication.quitting += StopServer;
            StartServer();
        }

        // ---- Server lifecycle ---------------------------------------------

        private static void StartServer()
        {
            if (_running) return;
            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add(BridgePrefix);
                _listener.Start();
                _running = true;
                _startRetryCount = 0;
                _acceptThread = new Thread(AcceptLoop) { IsBackground = true, Name = "ClaudeBridgeAccept" };
                _acceptThread.Start();
                // Deliberately just a plain Debug.Log (not a dedicated dashboard event): this line
                // rides the same OnLogMessage -> PushDashboardEvent path already used for every other
                // console line, which has proven reliable from inside this static constructor. A
                // separate fire-and-forget POST placed directly here was observed to be silently
                // dropped while Unity is still finishing ProcessInitializeOnLoadAttributes for the
                // domain reload, so the dashboard instead recognizes *this exact message* as a new
                // bridge session and clears stale history itself (see dashboard/server.js).
                Debug.Log($"[ClaudeBridge] Listening on {BridgePrefix}");
            }
            catch (Exception ex)
            {
                _running = false;
                try { _listener?.Close(); } catch { /* ignore */ }
                _listener = null;

                bool portBusy = ex.Message.Contains("in use", StringComparison.OrdinalIgnoreCase)
                                 || ex.Message.Contains("already", StringComparison.OrdinalIgnoreCase)
                                 || ex.Message.Contains("access", StringComparison.OrdinalIgnoreCase);

                if (portBusy && _startRetryCount < MaxStartRetries)
                {
                    _startRetryCount++;
                    Debug.LogWarning(
                        $"[ClaudeBridge] Port busy starting on {BridgePrefix} ({ex.Message}). " +
                        $"Resetting and retrying ({_startRetryCount}/{MaxStartRetries})...");
                    // A prior domain reload may not have fully released the socket yet (background
                    // threads survive Unity's "domain reload" even though our static fields reset).
                    // Force a clean local reset, then retry shortly instead of giving up forever.
                    StopServer();
                    // Non-blocking: ProcessQueue (already driven by EditorApplication.update) picks
                    // this up and retries once the delay elapses, instead of blocking the main thread.
                    _retryStartAt = DateTime.UtcNow.AddMilliseconds(StartRetryDelayMs);
                }
                else
                {
                    Debug.LogError(
                        $"[ClaudeBridge] Failed to start HTTP listener on {BridgePrefix} after {_startRetryCount} " +
                        $"retries: {ex.Message}. Another process may be holding the port — check with " +
                        $"'lsof -i :58888' (macOS/Linux) and close it, or change BridgePrefix in ClaudeBridge.cs.");
                }
            }
        }

        private static void StopServer()
        {
            // Intentionally NOT gated on `_running` — this must be safe to call defensively (e.g. as
            // cleanup before a retry) even when we don't believe we're running, since the whole point
            // is to release resources this domain generation might still be holding.
            _running = false;

            try { _listener?.Stop(); } catch { /* ignore */ }
            try { _listener?.Close(); } catch { /* ignore */ }
            _listener = null;

            var thread = _acceptThread;
            _acceptThread = null;
            if (thread != null && thread.IsAlive)
            {
                thread.Join(300);
                if (thread.IsAlive)
                {
                    try
                    {
#pragma warning disable SYSLIB0006, SYSLIB0037
                        thread.Abort();
#pragma warning restore SYSLIB0006, SYSLIB0037
                    }
                    catch (PlatformNotSupportedException)
                    {
                        // Some runtimes (e.g. CoreCLR-based Editor hosts) don't support Thread.Abort.
                        // The thread is a background thread, so it can't keep the process alive; it
                        // will exit on its own once its blocking GetContext() call unblocks or errors.
                    }
                    catch { /* ignore */ }
                }
            }
        }

        private static void AcceptLoop()
        {
            while (_running && _listener != null && _listener.IsListening)
            {
                HttpListenerContext ctx;
                try
                {
                    ctx = _listener.GetContext();
                }
                catch (Exception)
                {
                    break; // listener stopped/disposed
                }
                var context = ctx;
                ThreadPool.QueueUserWorkItem(_ => HandleRequest(context));
            }
        }

        private static void HandleRequest(HttpListenerContext ctx)
        {
            try
            {
                ctx.Response.Headers.Add("Access-Control-Allow-Origin", "*");
                ctx.Response.ContentType = "application/json";

                if (ctx.Request.HttpMethod == "GET")
                {
                    // Health check: GET / or GET /health both answer immediately, directly on this
                    // worker thread (no queueing to the main thread), so the dashboard's periodic
                    // ping stays fast and reliable even while Unity's main thread is momentarily busy.
                    var path = ctx.Request.Url?.AbsolutePath ?? "/";
                    if (path == "/" || path.Equals("/health", StringComparison.OrdinalIgnoreCase))
                    {
                        int count;
                        lock (_logLock) { count = _logBuffer.Count; }
                        WriteJson(ctx, 200, new Dictionary<string, object>
                        {
                            { "status", "connected" },
                            { "service", "ClaudeBridge" },
                            { "logCount", count },
                        });
                        return;
                    }

                    WriteJson(ctx, 404, new Dictionary<string, object> { { "success", false }, { "error", $"Unknown path: {path}" } });
                    return;
                }

                if (ctx.Request.HttpMethod != "POST")
                {
                    WriteJson(ctx, 405, new Dictionary<string, object> { { "success", false }, { "error", "Only GET/POST supported" } });
                    return;
                }

                string body;
                using (var reader = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding ?? Encoding.UTF8))
                {
                    body = reader.ReadToEnd();
                }

                Dictionary<string, object> payload;
                try
                {
                    payload = Json.Deserialize(body) as Dictionary<string, object> ?? new Dictionary<string, object>();
                }
                catch (Exception ex)
                {
                    WriteJson(ctx, 400, new Dictionary<string, object> { { "success", false }, { "error", "Invalid JSON body: " + ex.Message } });
                    return;
                }

                string tool = GetString(payload, "tool", null);
                if (string.IsNullOrEmpty(tool))
                {
                    WriteJson(ctx, 400, new Dictionary<string, object> { { "success", false }, { "error", "Missing 'tool' field" } });
                    return;
                }
                var cmdParams = GetDict(payload, "params") ?? new Dictionary<string, object>();

                var cmd = new PendingCommand { Tool = tool, Params = cmdParams };
                _queue.Enqueue(cmd);

                if (!cmd.Done.Wait(RequestTimeoutMs))
                {
                    WriteJson(ctx, 504, new Dictionary<string, object>
                    {
                        { "success", false },
                        { "error", $"Timed out waiting {RequestTimeoutMs}ms for Unity main thread. Is the Editor busy/blocked (e.g. compiling, modal dialog)?" },
                    });
                    return;
                }

                WriteRaw(ctx, 200, cmd.ResultJson);
            }
            catch (Exception ex)
            {
                try
                {
                    WriteJson(ctx, 500, new Dictionary<string, object> { { "success", false }, { "error", ex.Message } });
                }
                catch { /* connection likely gone */ }
            }
        }

        private static void WriteJson(HttpListenerContext ctx, int statusCode, Dictionary<string, object> obj)
        {
            WriteRaw(ctx, statusCode, Json.Serialize(obj));
        }

        private static void WriteRaw(HttpListenerContext ctx, int statusCode, string json)
        {
            var bytes = Encoding.UTF8.GetBytes(json ?? "null");
            ctx.Response.StatusCode = statusCode;
            ctx.Response.ContentLength64 = bytes.Length;
            ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            ctx.Response.OutputStream.Close();
        }

        // ---- Main-thread command execution ---------------------------------

        private static void ProcessQueue()
        {
            if (_retryStartAt.HasValue && DateTime.UtcNow >= _retryStartAt.Value)
            {
                _retryStartAt = null;
                StartServer();
            }

            while (_queue.TryDequeue(out var cmd))
            {
                try
                {
                    var result = ExecuteCommand(cmd.Tool, cmd.Params);
                    cmd.ResultJson = Json.Serialize(result);
                }
                catch (Exception ex)
                {
                    cmd.ResultJson = Json.Serialize(new Dictionary<string, object>
                    {
                        { "success", false },
                        { "error", ex.Message },
                    });
                }
                finally
                {
                    cmd.Done.Set();
                }
            }
        }

        private static Dictionary<string, object> ExecuteCommand(string tool, Dictionary<string, object> p)
        {
            switch (tool)
            {
                case "run_csharp_code": return RunCSharpCode(p);
                case "create_script_file": return CreateScriptFile(p);
                case "manage_gameobject": return ManageGameObject(p);
                case "spawn_asset": return SpawnAsset(p);
                case "set_camera": return SetCamera(p);
                case "set_environment": return SetEnvironment(p);
                case "get_scene_hierarchy": return GetSceneHierarchy(p);
                case "get_editor_logs": return GetEditorLogs(p);
                default:
                    throw new Exception($"Unknown tool: {tool}");
            }
        }

        // ---- Tool: run_csharp_code -----------------------------------------

        private static Dictionary<string, object> RunCSharpCode(Dictionary<string, object> p)
        {
            string code = GetString(p, "code", null);
            if (string.IsNullOrEmpty(code)) throw new Exception("'code' parameter is required");

            bool rawSource = code.Contains("class ") && (code.Contains("using ") || code.Contains("namespace "));
            string typeName = "ClaudeDynamic_" + Guid.NewGuid().ToString("N");
            string source;
            if (rawSource)
            {
                source = code;
            }
            else
            {
                source = "using System;\n" +
                          "using System.Collections;\n" +
                          "using System.Collections.Generic;\n" +
                          "using System.Linq;\n" +
                          "using UnityEngine;\n" +
                          "using UnityEditor;\n" +
                          $"public static class {typeName}\n{{\n" +
                          "    public static object Run()\n    {\n" +
                          code + "\n" +
                          "        return null;\n" +
                          "    }\n}\n";
            }

            using (var provider = new CSharpCodeProvider())
            {
                var cparams = new CompilerParameters { GenerateInMemory = true, GenerateExecutable = false };
                var refs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (asm.IsDynamic) continue;
                    try
                    {
                        if (!string.IsNullOrEmpty(asm.Location)) refs.Add(asm.Location);
                    }
                    catch { /* some assemblies throw on .Location */ }
                }
                foreach (var r in refs) cparams.ReferencedAssemblies.Add(r);

                var results = provider.CompileAssemblyFromSource(cparams, source);
                if (results.Errors.HasErrors)
                {
                    var errors = results.Errors.Cast<CompilerError>()
                        .Where(e => !e.IsWarning)
                        .Select(e => $"Line {e.Line}: {e.ErrorText}");
                    throw new Exception("Compile error:\n" + string.Join("\n", errors));
                }

                var asmCompiled = results.CompiledAssembly;
                object invokeResult = null;
                bool invoked = false;

                if (!rawSource)
                {
                    var type = asmCompiled.GetType(typeName);
                    var method = type.GetMethod("Run", BindingFlags.Public | BindingFlags.Static);
                    invokeResult = method.Invoke(null, null);
                    invoked = true;
                }
                else
                {
                    foreach (var type in asmCompiled.GetTypes())
                    {
                        var method = type.GetMethod("Run", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                        if (method != null)
                        {
                            invokeResult = method.Invoke(null, null);
                            invoked = true;
                            break;
                        }
                    }
                }

                return Ok(new Dictionary<string, object>
                {
                    { "result", invokeResult?.ToString() },
                    { "invoked", invoked },
                }, invoked ? "C# code executed." : "Code compiled successfully (no public static Run() found to invoke).");
            }
        }

        // ---- Tool: create_script_file --------------------------------------

        private static Dictionary<string, object> CreateScriptFile(Dictionary<string, object> p)
        {
            string path = GetString(p, "path", null);
            string content = GetString(p, "content", null);
            if (string.IsNullOrEmpty(path)) throw new Exception("'path' parameter is required");
            if (string.IsNullOrEmpty(content)) throw new Exception("'content' parameter is required");
            if (!path.StartsWith("Assets/")) throw new Exception("'path' must start with 'Assets/'");
            if (!path.EndsWith(".cs")) throw new Exception("'path' must end with '.cs'");

            // Path-traversal guard: "Assets/" is just a string prefix check above, so a path like
            // "Assets/../../../../etc/whatever.cs" would still pass it. Resolve to an absolute path
            // and require it to land inside this project's actual Assets folder before writing anything.
            string assetsRoot = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
            string fullPath = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath), path));
            if (!fullPath.StartsWith(assetsRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception($"'path' must resolve inside the project's Assets folder, got: {fullPath}");
            }

            var dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(fullPath, content, new UTF8Encoding(true));
            AssetDatabase.ImportAsset(path);
            AssetDatabase.Refresh();

            return Ok(new Dictionary<string, object> { { "path", path } }, "Script written; Unity will compile it shortly.");
        }

        // ---- Tool: manage_gameobject ----------------------------------------

        private static Dictionary<string, object> ManageGameObject(Dictionary<string, object> p)
        {
            string action = GetString(p, "action", null);
            if (string.IsNullOrEmpty(action)) throw new Exception("'action' parameter is required");
            string name = GetString(p, "name", null);

            switch (action)
            {
                case "create":
                {
                    string primitiveType = GetString(p, "primitiveType", "Empty");
                    GameObject go;
                    if (string.IsNullOrEmpty(primitiveType) || primitiveType.Equals("Empty", StringComparison.OrdinalIgnoreCase))
                    {
                        go = new GameObject(string.IsNullOrEmpty(name) ? "GameObject" : name);
                    }
                    else
                    {
                        if (!Enum.TryParse<PrimitiveType>(primitiveType, true, out var prim))
                            throw new Exception($"Unknown primitiveType '{primitiveType}'. Use Cube, Sphere, Capsule, Cylinder, Plane, Quad or Empty.");
                        go = GameObject.CreatePrimitive(prim);
                        if (!string.IsNullOrEmpty(name)) go.name = name;
                    }
                    Undo.RegisterCreatedObjectUndo(go, "Claude Create GameObject");
                    ApplyTransform(go.transform, p);
                    ApplyParent(go.transform, p);
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                    return Ok(new Dictionary<string, object> { { "name", go.name } }, $"Created GameObject '{go.name}'.");
                }
                case "delete":
                {
                    var go = FindRequired(name);
                    Undo.DestroyObjectImmediate(go);
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                    return Ok(null, $"Deleted GameObject '{name}'.");
                }
                case "add_component":
                {
                    var go = FindRequired(name);
                    string componentType = GetString(p, "componentType", null);
                    if (string.IsNullOrEmpty(componentType)) throw new Exception("'componentType' parameter is required");
                    var type = ResolveComponentType(componentType);
                    Undo.AddComponent(go, type);
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                    return Ok(null, $"Added component '{type.Name}' to '{name}'.");
                }
                case "set_material":
                {
                    var go = FindRequired(name);
                    var renderer = go.GetComponent<Renderer>();
                    if (renderer == null) throw new Exception($"'{name}' has no Renderer component");
                    string materialPath = GetString(p, "materialPath", null);
                    if (string.IsNullOrEmpty(materialPath)) throw new Exception("'materialPath' parameter is required");
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (mat == null) throw new Exception($"Material not found at '{materialPath}'");
                    renderer.sharedMaterial = mat;
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                    return Ok(null, $"Assigned material '{materialPath}' to '{name}'.");
                }
                case "set_color":
                {
                    var go = FindRequired(name);
                    var renderer = go.GetComponent<Renderer>();
                    if (renderer == null) throw new Exception($"'{name}' has no Renderer component");
                    var color = ParseColor(p.ContainsKey("color") ? p["color"] : p);
                    // Explicitly instantiate a per-object material copy instead of using
                    // renderer.material (which logs a "leaking materials" error when called
                    // in edit mode) so we don't mutate the shared asset either.
                    var instance = new Material(renderer.sharedMaterial) { color = color };
                    renderer.sharedMaterial = instance;
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                    return Ok(null, $"Set color on '{name}'.");
                }
                case "set_transform":
                {
                    var go = FindRequired(name);
                    ApplyTransform(go.transform, p);
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                    return Ok(null, $"Updated transform of '{name}'.");
                }
                default:
                    throw new Exception($"Unknown action '{action}'. Use create, delete, add_component, set_material, set_color or set_transform.");
            }
        }

        // ---- Tool: spawn_asset ------------------------------------------------

        private static Dictionary<string, object> SpawnAsset(Dictionary<string, object> p)
        {
            string assetPath = GetString(p, "assetPath", null);
            if (string.IsNullOrEmpty(assetPath)) throw new Exception("'assetPath' parameter is required");
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
            if (asset == null) throw new Exception($"Asset not found at '{assetPath}'");
            if (!(asset is GameObject prefab)) throw new Exception($"Asset at '{assetPath}' is a {asset.GetType().Name}, not a GameObject/prefab");

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(go, "Claude Spawn Asset");
            string name = GetString(p, "name", null);
            if (!string.IsNullOrEmpty(name)) go.name = name;
            ApplyTransform(go.transform, p);
            ApplyParent(go.transform, p);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return Ok(new Dictionary<string, object> { { "name", go.name } }, $"Spawned '{assetPath}' as '{go.name}'.");
        }

        // ---- Tool: set_camera --------------------------------------------------

        private static Dictionary<string, object> SetCamera(Dictionary<string, object> p)
        {
            string target = GetString(p, "target", "Main");
            Camera cam;
            if (string.IsNullOrEmpty(target) || target.Equals("Main", StringComparison.OrdinalIgnoreCase))
            {
                cam = Camera.main;
                if (cam == null)
                {
                    var go = FindGameObjectByName("Main Camera");
                    cam = go != null ? go.GetComponent<Camera>() : null;
                }
                if (cam == null) throw new Exception("No Main Camera found in the active scene");
            }
            else
            {
                var go = FindRequired(target);
                cam = go.GetComponent<Camera>();
                if (cam == null) throw new Exception($"'{target}' has no Camera component");
            }

            Undo.RecordObject(cam.transform, "Claude Set Camera");
            ApplyTransform(cam.transform, p);

            if (p.ContainsKey("lookAt"))
            {
                var lookAtPos = ParseVector3(p["lookAt"]);
                cam.transform.LookAt(lookAtPos);
            }

            if (p.ContainsKey("fov"))
            {
                if (cam.orthographic) throw new Exception("Camera is orthographic; fieldOfView does not apply");
                cam.fieldOfView = (float)GetDouble(p, "fov", cam.fieldOfView);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return Ok(new Dictionary<string, object> { { "camera", cam.gameObject.name } }, "Camera updated.");
        }

        // ---- Tool: set_environment ---------------------------------------------

        private static Dictionary<string, object> SetEnvironment(Dictionary<string, object> p)
        {
            var applied = new List<string>();

            if (p.ContainsKey("skyboxMaterialPath"))
            {
                string path = GetString(p, "skyboxMaterialPath", null);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) throw new Exception($"Skybox material not found at '{path}'");
                RenderSettings.skybox = mat;
                applied.Add("skybox");
            }

            if (p.ContainsKey("ambientColor"))
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = ParseColor(p["ambientColor"]);
                applied.Add("ambientColor");
            }

            if (p.ContainsKey("ambientIntensity"))
            {
                RenderSettings.ambientIntensity = (float)GetDouble(p, "ambientIntensity", 1.0);
                applied.Add("ambientIntensity");
            }

            if (p.ContainsKey("directionalLight"))
            {
                var dl = GetDict(p, "directionalLight");
                Light light = FindObjectsOfType<Light>(true).FirstOrDefault(l => l.type == LightType.Directional);
                if (light == null)
                {
                    var go = new GameObject("Directional Light");
                    light = go.AddComponent<Light>();
                    light.type = LightType.Directional;
                    Undo.RegisterCreatedObjectUndo(go, "Claude Create Directional Light");
                }
                if (dl.ContainsKey("intensity")) light.intensity = (float)GetDouble(dl, "intensity", light.intensity);
                if (dl.ContainsKey("color")) light.color = ParseColor(dl["color"]);
                if (dl.ContainsKey("rotation")) ApplyTransform(light.transform, new Dictionary<string, object> { { "rotation", dl["rotation"] } });
                applied.Add("directionalLight");
            }

            if (p.ContainsKey("fog"))
            {
                var fog = GetDict(p, "fog");
                if (fog.ContainsKey("enabled")) RenderSettings.fog = GetBool(fog, "enabled", RenderSettings.fog);
                if (fog.ContainsKey("color")) RenderSettings.fogColor = ParseColor(fog["color"]);
                if (fog.ContainsKey("density")) RenderSettings.fogDensity = (float)GetDouble(fog, "density", RenderSettings.fogDensity);
                if (fog.ContainsKey("mode"))
                {
                    var modeStr = GetString(fog, "mode", "ExponentialSquared");
                    if (Enum.TryParse<FogMode>(modeStr, true, out var fogMode)) RenderSettings.fogMode = fogMode;
                }
                if (fog.ContainsKey("startDistance")) RenderSettings.fogStartDistance = (float)GetDouble(fog, "startDistance", RenderSettings.fogStartDistance);
                if (fog.ContainsKey("endDistance")) RenderSettings.fogEndDistance = (float)GetDouble(fog, "endDistance", RenderSettings.fogEndDistance);
                applied.Add("fog");
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return Ok(new Dictionary<string, object> { { "applied", applied } }, "Environment updated: " + string.Join(", ", applied));
        }

        private static T[] FindObjectsOfType<T>(bool includeInactive) where T : UnityEngine.Object
        {
#if UNITY_2020_1_OR_NEWER
            return UnityEngine.Object.FindObjectsOfType<T>(includeInactive);
#else
            return UnityEngine.Object.FindObjectsOfType<T>();
#endif
        }

        // ---- Tool: get_scene_hierarchy -----------------------------------------

        private static Dictionary<string, object> GetSceneHierarchy(Dictionary<string, object> p)
        {
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects().Select(BuildNode).Cast<object>().ToList();
            return Ok(new Dictionary<string, object>
            {
                { "scene", scene.name },
                { "objects", roots },
            }, $"Scene hierarchy for '{scene.name}'.");
        }

        private static Dictionary<string, object> BuildNode(GameObject go)
        {
            var t = go.transform;
            var children = new List<object>();
            for (int i = 0; i < t.childCount; i++) children.Add(BuildNode(t.GetChild(i).gameObject));

            return new Dictionary<string, object>
            {
                { "name", go.name },
                { "active", go.activeSelf },
                { "tag", go.tag },
                { "layer", LayerMask.LayerToName(go.layer) },
                { "position", new Dictionary<string, object> { { "x", t.position.x }, { "y", t.position.y }, { "z", t.position.z } } },
                { "components", go.GetComponents<Component>().Select(c => c == null ? "Missing" : c.GetType().Name).Cast<object>().ToList() },
                { "children", children },
            };
        }

        // ---- Tool: get_editor_logs ----------------------------------------------

        private static Dictionary<string, object> GetEditorLogs(Dictionary<string, object> p)
        {
            int count = (int)GetDouble(p, "count", 50);
            string level = GetString(p, "level", null); // Error, Warning, Log, Exception, Assert or null/"All"

            List<LogEntry> snapshot;
            lock (_logLock) { snapshot = new List<LogEntry>(_logBuffer); }

            IEnumerable<LogEntry> filtered = snapshot;
            if (!string.IsNullOrEmpty(level) && !level.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(e => e.Type.Equals(level, StringComparison.OrdinalIgnoreCase));
            }
            var entries = filtered.Skip(Math.Max(0, filtered.Count() - count)).Select(e => (object)new Dictionary<string, object>
            {
                { "message", e.Message },
                { "stackTrace", e.StackTrace },
                { "type", e.Type },
                { "time", e.Time },
            }).ToList();

            int errorCount = snapshot.Count(e => e.Type == "Error" || e.Type == "Exception");
            int warningCount = snapshot.Count(e => e.Type == "Warning");

            return Ok(new Dictionary<string, object>
            {
                { "logs", entries },
                { "totalBuffered", snapshot.Count },
                { "errorCount", errorCount },
                { "warningCount", warningCount },
            }, $"Returned {entries.Count} log entries.");
        }

        private static void OnLogMessage(string logString, string stackTrace, LogType type)
        {
            var entry = new LogEntry
            {
                Message = logString,
                StackTrace = stackTrace,
                Type = type.ToString(),
                Time = DateTime.UtcNow.ToString("o"),
            };
            lock (_logLock)
            {
                _logBuffer.Add(entry);
                if (_logBuffer.Count > MaxLogEntries) _logBuffer.RemoveAt(0);
            }
            PushDashboardEvent(new Dictionary<string, object>
            {
                { "type", "log" },
                { "level", entry.Type },
                { "message", entry.Message },
                { "stackTrace", entry.StackTrace },
                { "time", entry.Time },
            });
        }

        private static void PushDashboardEvent(Dictionary<string, object> evt)
        {
            try
            {
                var json = Json.Serialize(evt);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                _http.PostAsync(DashboardEventUrl, content)
                    .ContinueWith(t => { var _ = t.Exception; }, System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            }
            catch { /* dashboard not running; ignore */ }
        }

        // ---- Helpers --------------------------------------------------------

        private static Dictionary<string, object> Ok(Dictionary<string, object> data, string message)
        {
            return new Dictionary<string, object>
            {
                { "success", true },
                { "message", message },
                { "data", data },
            };
        }

        private static GameObject FindRequired(string name)
        {
            if (string.IsNullOrEmpty(name)) throw new Exception("'name' parameter is required");
            var go = FindGameObjectByName(name);
            if (go == null) throw new Exception($"GameObject '{name}' not found in the active scene");
            return go;
        }

        private static GameObject FindGameObjectByName(string name)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (name.Contains("/"))
            {
                var parts = name.Split('/');
                var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == parts[0]);
                if (root == null) return null;
                Transform cur = root.transform;
                for (int i = 1; i < parts.Length && cur != null; i++) cur = cur.Find(parts[i]);
                return cur != null ? cur.gameObject : null;
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                var found = FindRecursive(root.transform, name);
                if (found != null) return found;
            }
            return null;
        }

        private static GameObject FindRecursive(Transform t, string name)
        {
            if (t.name == name) return t.gameObject;
            for (int i = 0; i < t.childCount; i++)
            {
                var found = FindRecursive(t.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static Type ResolveComponentType(string typeName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t;
                try { t = asm.GetTypes().FirstOrDefault(x => x.Name == typeName && typeof(Component).IsAssignableFrom(x)); }
                catch { continue; }
                if (t != null) return t;
            }
            throw new Exception($"Component type '{typeName}' not found (must derive from UnityEngine.Component)");
        }

        private static void ApplyTransform(Transform t, Dictionary<string, object> p)
        {
            if (p.ContainsKey("position")) t.position = ParseVector3(p["position"]);
            if (p.ContainsKey("rotation"))
            {
                var euler = ParseVector3(p["rotation"]);
                t.rotation = Quaternion.Euler(euler);
            }
            if (p.ContainsKey("scale")) t.localScale = ParseVector3(p["scale"]);
        }

        private static void ApplyParent(Transform t, Dictionary<string, object> p)
        {
            string parentName = GetString(p, "parent", null);
            if (string.IsNullOrEmpty(parentName)) return;
            var parent = FindGameObjectByName(parentName);
            if (parent == null) throw new Exception($"Parent GameObject '{parentName}' not found");
            t.SetParent(parent.transform, true);
        }

        private static Vector3 ParseVector3(object val)
        {
            if (val is Dictionary<string, object> d)
            {
                return new Vector3(
                    (float)GetDouble(d, "x", 0),
                    (float)GetDouble(d, "y", 0),
                    (float)GetDouble(d, "z", 0));
            }
            if (val is List<object> list && list.Count >= 3)
            {
                return new Vector3(Convert.ToSingle(list[0]), Convert.ToSingle(list[1]), Convert.ToSingle(list[2]));
            }
            throw new Exception("Expected {x,y,z} object or [x,y,z] array");
        }

        private static Color ParseColor(object val)
        {
            if (val is Dictionary<string, object> d)
            {
                float r = (float)GetDouble(d, "r", 1);
                float g = (float)GetDouble(d, "g", 1);
                float b = (float)GetDouble(d, "b", 1);
                float a = (float)GetDouble(d, "a", 1);
                if (r > 1f || g > 1f || b > 1f) { r /= 255f; g /= 255f; b /= 255f; if (a > 1f) a /= 255f; }
                return new Color(r, g, b, a);
            }
            throw new Exception("Expected color object {r,g,b,a}");
        }

        private static string GetString(Dictionary<string, object> d, string key, string def)
        {
            if (d != null && d.TryGetValue(key, out var v) && v != null) return v.ToString();
            return def;
        }

        private static double GetDouble(Dictionary<string, object> d, string key, double def)
        {
            if (d != null && d.TryGetValue(key, out var v) && v != null) return Convert.ToDouble(v, CultureInfo.InvariantCulture);
            return def;
        }

        private static bool GetBool(Dictionary<string, object> d, string key, bool def)
        {
            if (d != null && d.TryGetValue(key, out var v) && v != null) return Convert.ToBoolean(v);
            return def;
        }

        private static Dictionary<string, object> GetDict(Dictionary<string, object> d, string key)
        {
            if (d != null && d.TryGetValue(key, out var v)) return v as Dictionary<string, object>;
            return null;
        }
    }

    // ---- Minimal JSON parser/serializer (MiniJSON-style, public-domain approach) ----
    // Avoids requiring the Newtonsoft.Json package to be installed in the target project.
    internal static class Json
    {
        public static object Deserialize(string json)
        {
            if (json == null) return null;
            int index = 0;
            return ParseValue(json, ref index);
        }

        private static object ParseValue(string s, ref int i)
        {
            SkipWhitespace(s, ref i);
            if (i >= s.Length) return null;
            switch (s[i])
            {
                case '{': return ParseObject(s, ref i);
                case '[': return ParseArray(s, ref i);
                case '"': return ParseString(s, ref i);
                case 't': i += 4; return true;
                case 'f': i += 5; return false;
                case 'n': i += 4; return null;
                default: return ParseNumber(s, ref i);
            }
        }

        private static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            var dict = new Dictionary<string, object>();
            i++; // {
            SkipWhitespace(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return dict; }
            while (i < s.Length)
            {
                SkipWhitespace(s, ref i);
                string key = ParseString(s, ref i);
                SkipWhitespace(s, ref i);
                i++; // :
                var value = ParseValue(s, ref i);
                dict[key] = value;
                SkipWhitespace(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == '}') { i++; break; }
                break;
            }
            return dict;
        }

        private static List<object> ParseArray(string s, ref int i)
        {
            var list = new List<object>();
            i++; // [
            SkipWhitespace(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return list; }
            while (i < s.Length)
            {
                var value = ParseValue(s, ref i);
                list.Add(value);
                SkipWhitespace(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == ']') { i++; break; }
                break;
            }
            return list;
        }

        private static string ParseString(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++; // opening quote
            while (i < s.Length && s[i] != '"')
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    i++;
                    char esc = s[i];
                    switch (esc)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'u':
                            var hex = s.Substring(i + 1, 4);
                            sb.Append((char)Convert.ToInt32(hex, 16));
                            i += 4;
                            break;
                        default: sb.Append(esc); break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
                i++;
            }
            i++; // closing quote
            return sb.ToString();
        }

        private static object ParseNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '-' || s[i] == '+' || s[i] == '.' || s[i] == 'e' || s[i] == 'E')) i++;
            var numStr = s.Substring(start, i - start);
            return double.Parse(numStr, CultureInfo.InvariantCulture);
        }

        private static void SkipWhitespace(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        public static string Serialize(object obj)
        {
            var sb = new StringBuilder();
            WriteValue(sb, obj);
            return sb.ToString();
        }

        private static void WriteValue(StringBuilder sb, object obj)
        {
            switch (obj)
            {
                case null:
                    sb.Append("null");
                    break;
                case bool b:
                    sb.Append(b ? "true" : "false");
                    break;
                case string s:
                    WriteString(sb, s);
                    break;
                case IDictionary<string, object> dict:
                    sb.Append('{');
                    bool firstD = true;
                    foreach (var kv in dict)
                    {
                        if (!firstD) sb.Append(',');
                        firstD = false;
                        WriteString(sb, kv.Key);
                        sb.Append(':');
                        WriteValue(sb, kv.Value);
                    }
                    sb.Append('}');
                    break;
                case System.Collections.IEnumerable list when !(obj is string):
                    sb.Append('[');
                    bool firstL = true;
                    foreach (var item in list)
                    {
                        if (!firstL) sb.Append(',');
                        firstL = false;
                        WriteValue(sb, item);
                    }
                    sb.Append(']');
                    break;
                case float f:
                    sb.Append(f.ToString("R", CultureInfo.InvariantCulture));
                    break;
                case double d:
                    sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
                    break;
                default:
                    if (obj is IConvertible)
                        sb.Append(Convert.ToString(obj, CultureInfo.InvariantCulture));
                    else
                        WriteString(sb, obj.ToString());
                    break;
            }
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
