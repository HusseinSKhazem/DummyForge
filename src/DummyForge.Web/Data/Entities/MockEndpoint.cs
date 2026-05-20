namespace DummyForge.Web.Data.Entities;

public class MockEndpoint
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CollectionId { get; set; }
    public string Method { get; set; } = "GET";
    public string Path { get; set; } = "/";
    public int StatusCode { get; set; } = 200;
    public string ResponseBody { get; set; } = "{}";
    public string ResponseHeaders { get; set; } = "{\"Content-Type\":\"application/json\"}";
    public int LatencyMs { get; set; }
    public bool UseAiResponse { get; set; }
    public string? AiHint { get; set; }
    public string ScenarioMode { get; set; } = "none"; // none | roundrobin | random
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Collection? Collection { get; set; }
    public ICollection<EndpointScenario> Scenarios { get; set; } = [];
}
