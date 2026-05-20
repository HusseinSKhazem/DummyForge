using DummyForge.Web.Data.Entities;

namespace DummyForge.Web.Services;

public record EndpointMatch(MockEndpoint MockEndpoint, IReadOnlyDictionary<string, string> RouteValues);

public interface IMockResolver
{
    EndpointMatch? Resolve(IReadOnlyList<MockEndpoint> candidates, string method, string requestPath);
    IReadOnlyDictionary<string, string>? Match(string patternPath, string requestPath);
}

public class MockResolver : IMockResolver
{
    public IReadOnlyDictionary<string, string>? Match(string patternPath, string requestPath)
    {
        var pat = Split(patternPath);
        var req = Split(requestPath);
        if (pat.Length != req.Length) return null;

        var captured = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < pat.Length; i++)
        {
            var p = pat[i];
            var r = req[i];
            if (p.Length > 1 && p[0] == ':')
            {
                if (r.Length == 0) return null;
                captured[p[1..]] = r;
            }
            else if (!string.Equals(p, r, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
        }
        return captured;
    }

    public EndpointMatch? Resolve(IReadOnlyList<MockEndpoint> candidates, string method, string requestPath)
    {
        EndpointMatch? best = null;
        var bestParamCount = int.MaxValue;
        var normMethod = HttpVerbs.Normalize(method);

        foreach (var e in candidates)
        {
            if (!string.Equals(e.Method, normMethod, StringComparison.OrdinalIgnoreCase)) continue;
            var captured = Match(e.Path, requestPath);
            if (captured is null) continue;
            if (captured.Count < bestParamCount)
            {
                best = new EndpointMatch(e, captured);
                bestParamCount = captured.Count;
            }
        }
        return best;
    }

    private static string[] Split(string path)
    {
        if (string.IsNullOrEmpty(path) || path == "/") return [];
        return path.Trim('/').Split('/', StringSplitOptions.None);
    }
}
