using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Okey.Game.Updating
{
    public readonly struct HttpResponse
    {
        public long StatusCode { get; }
        public string Body { get; }
        public string Error { get; }
        public bool IsSuccess => StatusCode >= 200 && StatusCode < 300 && string.IsNullOrEmpty(Error);

        public HttpResponse(long statusCode, string body, string error = null)
        {
            StatusCode = statusCode;
            Body = body ?? string.Empty;
            Error = error ?? string.Empty;
        }
    }

    public interface IHttpTransport
    {
        void Get(string url, IReadOnlyDictionary<string, string> headers, Action<HttpResponse> onCompleted);
        void DownloadFile(string url, IReadOnlyDictionary<string, string> headers, string destinationPath,
            Action<float, long, long> onProgress, Action<HttpResponse> onCompleted);
    }

    public sealed class UnityWebRequestTransport : IHttpTransport
    {
        readonly MonoBehaviour runner;

        public UnityWebRequestTransport(MonoBehaviour runner)
        {
            this.runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        public void Get(string url, IReadOnlyDictionary<string, string> headers, Action<HttpResponse> onCompleted)
        {
            runner.StartCoroutine(GetRoutine(url, headers, onCompleted));
        }

        public void DownloadFile(string url, IReadOnlyDictionary<string, string> headers, string destinationPath,
            Action<float, long, long> onProgress, Action<HttpResponse> onCompleted)
        {
            runner.StartCoroutine(DownloadRoutine(url, headers, destinationPath, onProgress, onCompleted));
        }

        static IEnumerator GetRoutine(string url, IReadOnlyDictionary<string, string> headers, Action<HttpResponse> onCompleted)
        {
            using var req = UnityWebRequest.Get(url);
            req.timeout = 20;
            ApplyHeaders(req, headers);
            yield return req.SendWebRequest();

            bool ok = req.result == UnityWebRequest.Result.Success;
            string body = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
            string error = ok ? null : req.error;
            onCompleted?.Invoke(new HttpResponse(req.responseCode, body, error));
        }

        static IEnumerator DownloadRoutine(string url, IReadOnlyDictionary<string, string> headers, string destinationPath,
            Action<float, long, long> onProgress, Action<HttpResponse> onCompleted)
        {
            string dir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            using var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET);
            req.downloadHandler = new DownloadHandlerFile(destinationPath) { removeFileOnAbort = true };
            req.timeout = 600;
            ApplyHeaders(req, headers);

            var op = req.SendWebRequest();
            while (!op.isDone)
            {
                long total = 0;
                if (long.TryParse(req.GetResponseHeader("Content-Length"), out long cl) && cl > 0) total = cl;
                onProgress?.Invoke(req.downloadProgress, (long)req.downloadedBytes, total);
                yield return null;
            }

            bool ok = req.result == UnityWebRequest.Result.Success;
            if (ok) onProgress?.Invoke(1f, (long)req.downloadedBytes, (long)req.downloadedBytes);
            onCompleted?.Invoke(new HttpResponse(req.responseCode, destinationPath, ok ? null : req.error));
        }

        static void ApplyHeaders(UnityWebRequest req, IReadOnlyDictionary<string, string> headers)
        {
            if (headers == null) return;
            foreach (var kv in headers)
            {
                if (!string.IsNullOrWhiteSpace(kv.Key) && !string.IsNullOrWhiteSpace(kv.Value))
                    req.SetRequestHeader(kv.Key, kv.Value);
            }
        }
    }
}
