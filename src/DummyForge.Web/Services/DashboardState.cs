using DummyForge.Web.Data.Entities;

namespace DummyForge.Web.Services;

public class DashboardState
{
    public List<Collection> Collections { get; private set; } = new();
    public Collection? ActiveCollection { get; private set; }
    public List<MockEndpoint> Endpoints { get; private set; } = new();
    public MockEndpoint? ActiveEndpoint { get; private set; }
    public bool IsDirty { get; set; }
    public string BaseUrl { get; set; } = "";

    public event Action? Changed;

    public void SetCollections(IEnumerable<Collection> items)
    {
        Collections = items.ToList();
        Changed?.Invoke();
    }

    public void SetActiveCollection(Collection? c, IEnumerable<MockEndpoint>? endpoints = null)
    {
        ActiveCollection = c;
        Endpoints = endpoints?.ToList() ?? new();
        ActiveEndpoint = null;
        IsDirty = false;
        Changed?.Invoke();
    }

    public void SetEndpoints(IEnumerable<MockEndpoint> endpoints)
    {
        Endpoints = endpoints.ToList();
        if (ActiveEndpoint != null)
            ActiveEndpoint = Endpoints.FirstOrDefault(e => e.Id == ActiveEndpoint.Id);
        Changed?.Invoke();
    }

    public void SetActiveEndpoint(MockEndpoint? e)
    {
        ActiveEndpoint = e;
        IsDirty = false;
        Changed?.Invoke();
    }

    public void MarkDirty(bool dirty)
    {
        if (IsDirty == dirty) return;
        IsDirty = dirty;
        Changed?.Invoke();
    }

    public void Notify() => Changed?.Invoke();
}
