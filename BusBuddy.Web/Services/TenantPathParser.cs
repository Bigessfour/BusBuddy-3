namespace BusBuddy.Web.Services;

/// <summary>Parses tenant slug from <c>/t/{slug}/</c> URLs.</summary>
public static class TenantPathParser
{
    public static bool TryGetSlugFromPath(ReadOnlySpan<char> path, out string slug)
    {
        slug = string.Empty;
        if (path.Length < 4
            || !path.StartsWith("/t/", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        path = path["/t/".Length..];
        var end = path.IndexOf('/');
        var slugSpan = end < 0 ? path : path[..end];
        if (slugSpan.IsEmpty)
        {
            return false;
        }

        slug = slugSpan.ToString();
        return true;
    }

    public static bool TryGetSlugFromUri(string? uri, out string slug)
    {
        slug = string.Empty;
        if (string.IsNullOrWhiteSpace(uri))
        {
            return false;
        }

        if (uri.StartsWith("/", StringComparison.Ordinal))
        {
            return TryGetSlugFromPath(uri.AsSpan(), out slug);
        }

        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        return TryGetSlugFromPath(parsed.AbsolutePath.AsSpan(), out slug);
    }
}