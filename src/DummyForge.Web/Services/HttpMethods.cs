namespace DummyForge.Web.Services;

public static class HttpVerbs
{
    public const string Get = "GET";
    public const string Post = "POST";
    public const string Put = "PUT";
    public const string Delete = "DELETE";
    public const string Patch = "PATCH";

    public static readonly string[] All = [Get, Post, Put, Delete, Patch];

    public static bool IsValid(string method) =>
        method != null && All.Contains(method, StringComparer.OrdinalIgnoreCase);

    public static string Normalize(string method) => method.ToUpperInvariant();
}
