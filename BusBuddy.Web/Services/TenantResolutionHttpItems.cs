namespace BusBuddy.Web.Services;

/// <summary>Per-request tenant resolution outcome for <c>/t/{slug}</c> routes.</summary>
public enum TenantResolutionStatus
{
  /// <summary>Not a tenant route or resolution not attempted.</summary>
  NotApplicable = 0,

  /// <summary>Tenant slug resolved to an active row.</summary>
  Resolved,

  /// <summary>No matching tenant (or inactive).</summary>
  Unavailable,

  /// <summary>Database schema not ready (e.g. migrations not applied).</summary>
  DatabaseNotReady,
}

public static class TenantResolutionHttpItems
{
  public const string StatusKey = "TenantResolutionStatus";
  public const string SlugKey = "TenantSlug";
}