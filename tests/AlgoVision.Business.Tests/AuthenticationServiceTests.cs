using AlgoVision.Business.Services;
using AlgoVision.Core.Exceptions;
using Xunit;

namespace AlgoVision.Business.Tests;

public class AuthenticationServiceTests
{
    [Fact]
    public void HashPassword_ProducesConsistentSha256HexString()
    {
        var password = "SecurePassword123!";
        var hash1 = AuthenticationService.HashPassword(password);
        var hash2 = AuthenticationService.HashPassword(password);

        Assert.Equal(hash1, hash2);
        Assert.Equal(64, hash1.Length); // 256 bits = 64 hex chars
    }

    [Fact]
    public void HashPassword_DifferentPasswords_ProduceDifferentHashes()
    {
        var hash1 = AuthenticationService.HashPassword("Pass1");
        var hash2 = AuthenticationService.HashPassword("Pass2");

        Assert.NotEqual(hash1, hash2);
    }
}
