using System;

namespace NetworkAnalyzer.Models;

public class UrlHistoryItem
{
    public DateTime Timestamp { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public bool IsReachable { get; set; }
    public string AddressType { get; set; } = string.Empty;
    public long PingTime { get; set; }

    public override string ToString()
    {
        string status = IsReachable ? $"✅ {PingTime}ms" : "❌";
        return $"[{Timestamp:HH:mm:ss}] {Url} — {status} ({AddressType})";
    }
}