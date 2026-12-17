#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace New_Scripts.Dev.Clip
{
    public readonly struct ObsRequestResult
    {
        public readonly bool Ok;
        public readonly int Code;
        public readonly string Comment;
        public readonly string ResponseJson;

        public ObsRequestResult(bool ok, int code, string comment, string responseJson)
        {
            Ok = ok; Code = code; Comment = comment; ResponseJson = responseJson;
        }

        /// <summary>Hazır kütüphane yerine küçük istemci olduğu için responseData'dan bayrak elle okunur.</summary>
        public bool TryGetBool(string field, out bool value)
        {
            value = false;
            if (string.IsNullOrEmpty(ResponseJson)) return false;
            var m = Regex.Match(ResponseJson, "\"" + Regex.Escape(field) + "\"\\s*:\\s*(true|false)");
            if (!m.Success) return false;
            value = m.Groups[1].Value == "true";
            return true;
        }
    }

    /// <summary>
    /// obs-websocket v5 için küçük istemci. Hazır kütüphane (obs-websocket-dotnet) yerine yazıldı: proje
    /// Newtonsoft'a bağlı değil ve yalnızca üç istek (SaveReplayBuffer, ToggleRecord, GetVersion) gerekiyor.
    /// Akış: op 0 Hello, op 1 Identify (gerekirse <see cref="ObsAuth"/>), op 2 Identified; op 6 Request, op 7 RequestResponse.
    /// </summary>
    public sealed class ObsWebSocketClient : IDisposable
    {
        [Serializable] private class Status { public bool result; public int code; public string comment; }
        [Serializable] private class Auth { public string challenge; public string salt; }
        [Serializable] private class HelloD { public Auth authentication; }
        [Serializable] private class HelloMsg { public int op; public HelloD d; }
        [Serializable] private class RespD { public string requestId; public Status requestStatus; }
        [Serializable] private class RespMsg { public int op; public RespD d; }

        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private readonly Dictionary<string, UniTaskCompletionSource<ObsRequestResult>> _pending =
            new Dictionary<string, UniTaskCompletionSource<ObsRequestResult>>();
        private UniTaskCompletionSource<bool> _identified;

        public bool IsConnected => _ws != null && _ws.State == WebSocketState.Open && _identified != null
                                   && _identified.Task.Status == UniTaskStatus.Succeeded;

        public async UniTask<bool> ConnectAsync(string url, string password, CancellationToken ct)
        {
            Close();
            _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            _ws = new ClientWebSocket();
            _identified = new UniTaskCompletionSource<bool>();
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(3));
                await _ws.ConnectAsync(new Uri(url), timeout.Token);

                string hello = await ReceiveTextAsync(timeout.Token);
                var helloMsg = JsonUtility.FromJson<HelloMsg>(hello);
                if (helloMsg == null || helloMsg.op != 0) return Fail();

                string identify = "{\"op\":1,\"d\":{\"rpcVersion\":1";
                var auth = helloMsg.d?.authentication;
                if (auth != null && !string.IsNullOrEmpty(auth.challenge))
                {
                    if (string.IsNullOrEmpty(password)) return Fail();
                    identify += ",\"authentication\":\"" + ObsAuth.Compute(password, auth.salt, auth.challenge) + "\"";
                }
                identify += "}}";
                await SendTextAsync(identify, timeout.Token);

                string identified = await ReceiveTextAsync(timeout.Token);
                var idMsg = JsonUtility.FromJson<HelloMsg>(identified);
                if (idMsg == null || idMsg.op != 2) return Fail();

                _identified.TrySetResult(true);
                ReceiveLoopAsync(_ws, _cts.Token).Forget();
                return true;
            }
            catch (Exception)
            {
                // Ayrıntı (şifre dahil) loglanmaz; çağıran tek bir yönlendirici uyarı yazar.
                return Fail();
            }
        }

        private bool Fail()
        {
            Close();
            return false;
        }

        public async UniTask<ObsRequestResult> SendAsync(string requestType, string dataJson = null)
        {
            if (!IsConnected) return new ObsRequestResult(false, -1, "OBS'e bağlı değil.", null);
            string id = Guid.NewGuid().ToString("N");
            var tcs = new UniTaskCompletionSource<ObsRequestResult>();
            _pending[id] = tcs;
            try
            {
                string msg = "{\"op\":6,\"d\":{\"requestType\":\"" + requestType + "\",\"requestId\":\"" + id + "\""
                             + (dataJson != null ? ",\"requestData\":" + dataJson : "") + "}}";
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(3));
                await SendTextAsync(msg, timeout.Token);
                return await tcs.Task.AttachExternalCancellation(timeout.Token);
            }
            catch (Exception e)
            {
                return new ObsRequestResult(false, -1, e is OperationCanceledException ? "OBS yanıt vermedi." : e.Message, null);
            }
            finally
            {
                _pending.Remove(id);
            }
        }

        private async UniTaskVoid ReceiveLoopAsync(ClientWebSocket ws, CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested && ws.State == WebSocketState.Open)
                {
                    string text = await ReceiveTextAsync(ct, ws);
                    if (text == null) break;
                    var msg = JsonUtility.FromJson<RespMsg>(text);
                    if (msg == null || msg.op != 7 || msg.d == null || string.IsNullOrEmpty(msg.d.requestId)) continue;
                    if (_pending.TryGetValue(msg.d.requestId, out var tcs))
                    {
                        var st = msg.d.requestStatus ?? new Status();
                        tcs.TrySetResult(new ObsRequestResult(st.result, st.code, st.comment, text));
                    }
                }
            }
            catch (Exception) { /* bağlantı kapandı */ }
            finally
            {
                // Bekleyen istekler asılı kalmasın.
                foreach (var tcs in _pending.Values) tcs.TrySetResult(new ObsRequestResult(false, -1, "Bağlantı koptu.", null));
            }
        }

        private async Task SendTextAsync(string text, CancellationToken ct)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            await _ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
        }

        private async Task<string> ReceiveTextAsync(CancellationToken ct, ClientWebSocket ws = null)
        {
            ws ??= _ws;
            var buffer = new byte[8192];
            using var ms = new MemoryStream();
            WebSocketReceiveResult r;
            do
            {
                r = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                if (r.MessageType == WebSocketMessageType.Close) return null;
                ms.Write(buffer, 0, r.Count);
            } while (!r.EndOfMessage);
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        public void Close()
        {
            try { _cts?.Cancel(); } catch { }
            _cts?.Dispose();
            _cts = null;
            try { _ws?.Dispose(); } catch { }
            _ws = null;
        }

        public void Dispose() => Close();
    }
}
#endif
