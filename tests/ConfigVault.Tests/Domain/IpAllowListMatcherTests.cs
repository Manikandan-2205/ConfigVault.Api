using ConfigVault.Domain.Security;
using Xunit;

namespace ConfigVault.Tests.Domain;

public sealed class IpAllowListMatcherTests
{
    [Fact]
    public void IsAllowed_SupportsExactCidrAndMappedIpv6()
    {
        Assert.True(IpAllowListMatcher.IsAllowed(null, "10.0.0.5"));
        Assert.True(IpAllowListMatcher.IsAllowed("127.0.0.1, ::1, 10.10.0.0/16", "10.10.42.9"));
        Assert.True(IpAllowListMatcher.IsAllowed("10.10.0.0/16", "::ffff:10.10.1.2"));
        Assert.False(IpAllowListMatcher.IsAllowed("10.10.0.0/16", "192.168.1.5"));
        Assert.False(IpAllowListMatcher.IsAllowed("10.10.0.0/16", null));
        Assert.True(IpAllowListMatcher.AreEntriesValid("127.0.0.1, ::1, 10.0.0.0/8"));
        Assert.False(IpAllowListMatcher.AreEntriesValid("not-an-ip"));
    }
}
