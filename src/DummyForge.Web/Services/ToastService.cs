namespace DummyForge.Web.Services;

public enum ToastKind { Info, Ok, Err }

public record Toast(Guid Id, ToastKind Kind, string Message);

public class ToastService
{
    private readonly object _lock = new();
    public List<Toast> Items { get; } = new();
    public event Action? Changed;

    public void Show(string message, ToastKind kind = ToastKind.Info, int durationMs = 3500)
    {
        var t = new Toast(Guid.NewGuid(), kind, message);
        lock (_lock) Items.Add(t);
        Changed?.Invoke();
        _ = Task.Delay(durationMs).ContinueWith(_ => Dismiss(t.Id));
    }

    public void Ok(string m) => Show(m, ToastKind.Ok);
    public void Err(string m) => Show(m, ToastKind.Err, 5000);

    public void Dismiss(Guid id)
    {
        lock (_lock) Items.RemoveAll(t => t.Id == id);
        Changed?.Invoke();
    }
}
