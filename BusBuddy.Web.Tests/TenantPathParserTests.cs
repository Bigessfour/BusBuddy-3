using BusBuddy.Web.Services;
using FluentAssertions;
using NUnit.Framework;

namespace BusBuddy.Web.Tests;

public sealed class TenantPathParserTests
{
    [TestCase("/t/lamar-re2/students", "lamar-re2")]
    [TestCase("/t/demo-district/map", "demo-district")]
    [TestCase("https://host.example/t/lamar-re2/dashboard", "lamar-re2")]
    public void TryGetSlugFromUri_parses_tenant_prefix(string input, string expected)
    {
        TenantPathParser.TryGetSlugFromUri(input, out var slug).Should().BeTrue();
        slug.Should().Be(expected);
    }

    [TestCase("/account/signin")]
    [TestCase("/_blazor")]
    public void TryGetSlugFromUri_rejects_non_tenant_paths(string input)
    {
        TenantPathParser.TryGetSlugFromUri(input, out _).Should().BeFalse();
    }
}