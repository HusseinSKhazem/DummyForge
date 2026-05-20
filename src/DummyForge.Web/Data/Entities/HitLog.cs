namespace DummyForge.Web.Data.Entities;

public class HitLog
{
    public long Id { get; set; }
    public Guid? CollectionId { get; set; }
    public Guid? EndpointId { get; set; }
    public string Method { get; set; } = "";
    public string Path { get; set; } = "";
    public int StatusCode { get; set; }
    public string RequestHeaders { get; set; } = "{}";
    public string? RequestBody { get; set; }
    public string? RemoteIp { get; set; }
    public string? UserAgent { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public int DurationMs { get; set; }
}
