#if DEBUG
using System.Diagnostics;

namespace CalvarinaServer.Services
{
    public static class DebugLog
    {
        private static readonly object _lock = new();
        private static int _callDepth = 0;

        public static void Enter(string method, string? extra = null)
        {
            lock (_lock)
            {
                var indent = new string(' ', _callDepth * 2);
                Debug.WriteLine($"[ENTER] {indent}{method}{(extra != null ? $" | {extra}" : "")}");
                _callDepth++;
            }
        }

        public static void Exit(string method, string? extra = null)
        {
            lock (_lock)
            {
                _callDepth = Math.Max(0, _callDepth - 1);
                var indent = new string(' ', _callDepth * 2);
                Debug.WriteLine($"[EXIT]  {indent}{method}{(extra != null ? $" | {extra}" : "")}");
            }
        }

        public static void Info(string method, string message)
        {
            lock (_lock)
            {
                var indent = new string(' ', _callDepth * 2);
                Debug.WriteLine($"[INFO]  {indent}{method} | {message}");
            }
        }

        public static void Warn(string method, string message)
        {
            lock (_lock)
            {
                var indent = new string(' ', _callDepth * 2);
                Debug.WriteLine($"[WARN]  {indent}{method} | {message}");
            }
        }

        public static void Error(string method, string message, Exception? ex = null)
        {
            lock (_lock)
            {
                var indent = new string(' ', _callDepth * 2);
                Debug.WriteLine($"[ERROR] {indent}{method} | {message}{(ex != null ? $" | EX: {ex.Message}" : "")}");
            }
        }

        public static void Data(string method, string key, object? value)
        {
            lock (_lock)
            {
                var indent = new string(' ', _callDepth * 2);
                Debug.WriteLine($"[DATA]  {indent}{method} | {key} = {value ?? "null"}");
            }
        }

        public static IDisposable Scope(string method, string? extra = null)
        {
            Enter(method, extra);
            return new ScopeGuard(method, extra);
        }

        private sealed class ScopeGuard : IDisposable
        {
            private readonly string _method;
            private readonly string? _extra;
            public ScopeGuard(string method, string? extra) { _method = method; _extra = extra; }
            public void Dispose() => Exit(_method, _extra);
        }
    }
}
#else
namespace CalvarinaServer.Services
{
    public static class DebugLog
    {
        public static void Enter(string method, string? extra = null) { }
        public static void Exit(string method, string? extra = null) { }
        public static void Info(string method, string message) { }
        public static void Warn(string method, string message) { }
        public static void Error(string method, string message, Exception? ex = null) { }
        public static void Data(string method, string key, object? value) { }
        public static IDisposable Scope(string method, string? extra = null) => EmptyScope.Instance;

        private sealed class EmptyScope : IDisposable
        {
            public static readonly EmptyScope Instance = new();
            public void Dispose() { }
        }
    }
}
#endif