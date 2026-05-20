namespace DummyForge.Web.Data.Entities;

public class EndpointScenario
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EndpointId { get; set; }
    public int Order { get; set; }
    public string? Label { get; set; }
    public int StatusCode { get; set; } = 200;
    public string? ResponseBody { get; set; }

    public MockEndpoint? Endpoint { get; set; }
}
