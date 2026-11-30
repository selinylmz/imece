using Imece.Domain.Common;
using Imece.Domain.Users;

namespace Imece.Domain.Tests;

public class PhoneNumberTests
{
    [Theory]
    [InlineData("5321234567", "5321234567")]
    [InlineData("0532 123 45 67", "5321234567")]
    [InlineData("+90 (532) 123-4567", "5321234567")]
    [InlineData("905321234567", "5321234567")]
    [InlineData("02121234567", null)]   // sabit hat
    [InlineData("532123456", null)]     // eksik hane
    [InlineData("", null)]
    public void Normalizes_all_common_turkish_mobile_formats(string input, string? expected) =>
        Assert.Equal(expected, PhoneNumber.Normalize(input));

    [Fact]
    public void Masks_number_for_logs() => Assert.Equal("532 *** ** 67", PhoneNumber.Mask("5321234567"));
}

public class PhoneVerificationTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static string Hash(Guid id, string code) => $"{id}:{code}";

    private static PhoneVerification Issue(string code = "123456") =>
        PhoneVerification.Issue("5321234567", VerificationPurpose.Registration, code, Hash, Now, TimeSpan.FromMinutes(3));

    [Fact]
    public void Wrong_code_counts_attempts_and_locks()
    {
        var v = Issue();
        for (var i = 0; i < 3; i++)
            Assert.Throws<DomainException>(() => v.Verify(Hash(v.Id, "000000"), Now, maxAttempts: 3));

        var ex = Assert.Throws<DomainException>(() => v.Verify(Hash(v.Id, "123456"), Now, maxAttempts: 3));
        Assert.Equal("verification.locked", ex.Code);
    }

    [Fact]
    public void Expired_code_is_rejected()
    {
        var v = Issue();
        var ex = Assert.Throws<DomainException>(() => v.Verify(Hash(v.Id, "123456"), Now.AddMinutes(4), 5));
        Assert.Equal("verification.expired", ex.Code);
    }

    [Fact]
    public void Verified_code_can_be_consumed_once_for_same_phone_and_purpose()
    {
        var v = Issue();
        v.Verify(Hash(v.Id, "123456"), Now, 5);

        Assert.Throws<DomainException>(() => v.Consume("5329999999", VerificationPurpose.Registration, Now));
        Assert.Throws<DomainException>(() => v.Consume("5321234567", VerificationPurpose.PasswordReset, Now));

        v.Consume("5321234567", VerificationPurpose.Registration, Now.AddMinutes(1));
        var ex = Assert.Throws<DomainException>(() => v.Consume("5321234567", VerificationPurpose.Registration, Now));
        Assert.Equal("verification.used", ex.Code);
    }

    [Fact]
    public void Cannot_consume_without_verifying()
    {
        var ex = Assert.Throws<DomainException>(() => Issue().Consume("5321234567", VerificationPurpose.Registration, Now));
        Assert.Equal("verification.not_verified", ex.Code);
    }
}

public class LoginLockoutTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Five_failures_lock_account_for_fifteen_minutes()
    {
        var user = User.RegisterFirm("5321234567", "Ad", "Firma", "1234567890", null);

        for (var i = 0; i < 4; i++) user.RecordFailedLogin(Now, 5, TimeSpan.FromMinutes(15));
        Assert.False(user.IsLockedOut(Now));

        user.RecordFailedLogin(Now, 5, TimeSpan.FromMinutes(15));
        Assert.True(user.IsLockedOut(Now.AddMinutes(14)));
        Assert.False(user.IsLockedOut(Now.AddMinutes(16)));
    }

    [Fact]
    public void Password_change_clears_lockout()
    {
        var user = User.RegisterFirm("5321234567", "Ad", "Firma", "1234567890", null);
        for (var i = 0; i < 5; i++) user.RecordFailedLogin(Now, 5, TimeSpan.FromMinutes(15));

        user.ChangePassword("yeni-hash", Now);

        Assert.False(user.IsLockedOut(Now));
        Assert.Equal(Now, user.PasswordChangedAt);
    }

    [Fact]
    public void Revoked_refresh_token_is_not_active()
    {
        var t = RefreshToken.Issue(Guid.NewGuid(), "hash", Guid.NewGuid(), Now, TimeSpan.FromDays(14), "1.2.3.4");
        Assert.True(t.IsActive(Now));

        t.Revoke(Now, "logout");
        Assert.False(t.IsActive(Now));
        Assert.False(RefreshToken.Issue(Guid.NewGuid(), "h", Guid.NewGuid(), Now, TimeSpan.FromDays(1), null)
            .IsActive(Now.AddDays(2)));
    }
}
