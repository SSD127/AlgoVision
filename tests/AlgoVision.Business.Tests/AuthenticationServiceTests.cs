using AlgoVision.Business.Services;
using AlgoVision.Core.Exceptions;
using Xunit;

namespace AlgoVision.Business.Tests;

public class AuthenticationServiceTests
{
    [Fact]
    public void HashPassword_UsesSaltedVersionedHashAndVerifiesPassword()
    {
        var password = "SecurePassword123!";
        var hash1 = AuthenticationService.HashPassword(password);
        var hash2 = AuthenticationService.HashPassword(password);

        Assert.NotEqual(hash1, hash2); // Independent salts prevent identical stored hashes.
        Assert.StartsWith("pbkdf2-sha256$", hash1);
        Assert.True(AlgoVision.Core.Security.PasswordHasher.Verify(password, hash1));
        Assert.False(AlgoVision.Core.Security.PasswordHasher.Verify("incorrect", hash1));
    }

    [Fact]
    public void HashPassword_DifferentPasswords_ProduceDifferentHashes()
    {
        var hash1 = AuthenticationService.HashPassword("Pass1");
        var hash2 = AuthenticationService.HashPassword("Pass2");

        Assert.NotEqual(hash1, hash2);
    }
}
