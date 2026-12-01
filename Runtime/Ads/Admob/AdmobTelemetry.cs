#if BICUTIL_ADMOB
using System;
using System.Collections.Generic;
using System.Threading;
using GoogleMobileAds.Api;

namespace BicUtil.Ads
{
    public sealed class AdmobAdDiagnostic
    {
        public string Format, Stage, AdUnitId, LoadRequestId, AdInstanceId, ShowAttemptId, ErrorDomain;
        public int ErrorCode = -1;
    }

    public sealed class AdmobRevenue
    {
        public string RevenueEventId, AdInstanceId, LoadRequestId, ShowAttemptId;
        public string AdUnitId, Format, ResponseId, AdSource, Currency;
        public long ValueMicros, PaidAtUnixMilliseconds, ShowAtUnixMilliseconds;
        public int Precision;
        public IReadOnlyDictionary<string, object> Context;
    }

    // A single real impression, retained by its SDK callback even after a scene
    // change or the slot has started loading another ad. No Unity API is used here.
    internal sealed class AdmobImpression
    {
        internal readonly string AdInstanceId = Guid.NewGuid().ToString("N");
        internal readonly string LoadRequestId, AdUnitId, Format;
        private readonly string eventId = Guid.NewGuid().ToString("N");
        private readonly Func<Dictionary<string, object>> capture;
        private readonly object gate = new object();
        private Dictionary<string, object> context;
        private string showAttemptId;
        private long showAt;
        private int paid;

        internal AdmobImpression(string unit, string format, string request, Func<Dictionary<string, object>> capture)
        { AdUnitId = unit; Format = format; LoadRequestId = request; this.capture = capture; }

        internal string ShowAttemptId { get { lock (gate) return showAttemptId; } }

        internal void BindShowContext()
        {
            lock (gate)
            {
                if (context != null) return;
                var source = capture?.Invoke();
                context = source == null ? new Dictionary<string, object>() : new Dictionary<string, object>(source);
                showAttemptId = context.TryGetValue("show_attempt_id", out var id) ? id?.ToString() : null;
                if (string.IsNullOrEmpty(showAttemptId)) showAttemptId = Guid.NewGuid().ToString("N");
                showAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }
        }

        internal void Paid(AdValue value, string responseId, string source, Action<AdmobRevenue> receive)
        {
            if (value == null || Interlocked.Exchange(ref paid, 1) != 0) return;
            BindShowContext();
            // Invoke directly in the SDK paid callback. Consumers must be thread
            // safe and must not read Unity scene state here or delay until foreground.
            receive?.Invoke(new AdmobRevenue {
                RevenueEventId = eventId, AdInstanceId = AdInstanceId, LoadRequestId = LoadRequestId,
                ShowAttemptId = showAttemptId, AdUnitId = AdUnitId, Format = Format,
                ResponseId = responseId ?? "", AdSource = source ?? "", Currency = value.CurrencyCode ?? "",
                ValueMicros = value.Value, Precision = (int)value.Precision,
                PaidAtUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ShowAtUnixMilliseconds = showAt, Context = context
            });
        }
    }
}
#endif
