using JobMarket.DAL.Data;

namespace JobMarket.Tests;

public class UserServiceTests
{
    [Fact]
    public async Task Register_NewEmail_Succeeds()
    {
        var t = new TestEnv();
        var r = await t.Users.RegisterAsync("An", "an@test.vn", "secret1");
        Assert.True(r.Success);
        Assert.NotNull(r.User);
        Assert.Equal("Candidate", r.User!.Role);
    }

    [Fact]
    public async Task Register_StoresHashedPassword_NotPlain()
    {
        var t = new TestEnv();
        var r = await t.Users.RegisterAsync("An", "an@test.vn", "secret1");
        Assert.NotEqual("secret1", r.User!.PasswordHash);
        Assert.StartsWith("$pbkdf2$", r.User.PasswordHash);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Fails()
    {
        var t = new TestEnv();
        await t.Users.RegisterAsync("An", "an@test.vn", "secret1");
        var r = await t.Users.RegisterAsync("An2", "an@test.vn", "other");
        Assert.False(r.Success);
        Assert.Null(r.User);
    }

    [Fact]
    public async Task Register_WithEmployerRole_KeepsRole()
    {
        var t = new TestEnv();
        var r = await t.Users.RegisterAsync("HR", "hr@test.vn", "pw1234", "Employer");
        Assert.Equal("Employer", r.User!.Role);
    }

    [Fact]
    public async Task Login_CorrectPassword_Succeeds()
    {
        var t = new TestEnv();
        await t.Users.RegisterAsync("An", "an@test.vn", "secret1");
        var r = await t.Users.LoginAsync("an@test.vn", "secret1");
        Assert.True(r.Success);
        Assert.Equal("An", r.User!.FullName);
    }

    [Fact]
    public async Task Login_WrongPassword_Fails()
    {
        var t = new TestEnv();
        await t.Users.RegisterAsync("An", "an@test.vn", "secret1");
        var r = await t.Users.LoginAsync("an@test.vn", "wrong");
        Assert.False(r.Success);
        Assert.Null(r.User);
    }

    [Fact]
    public async Task Login_UnknownEmail_Fails()
    {
        var t = new TestEnv();
        var r = await t.Users.LoginAsync("nobody@test.vn", "x");
        Assert.False(r.Success);
    }

    [Fact]
    public void Hash_SamePasswordTwice_DiffersBySalt()
    {
        Assert.NotEqual(BCryptHelper.HashPassword("abc"), BCryptHelper.HashPassword("abc"));
    }

    [Fact]
    public void Verify_CorrectAndWrong()
    {
        var h = BCryptHelper.HashPassword("abc123");
        Assert.True(BCryptHelper.VerifyPassword("abc123", h));
        Assert.False(BCryptHelper.VerifyPassword("abc124", h));
    }

    [Theory]
    [InlineData("")]
    [InlineData("$pbkdf2$bad")]
    public void Verify_MalformedHash_ReturnsFalse(string hash)
    {
        Assert.False(BCryptHelper.VerifyPassword("abc", hash));
    }

    [Fact]
    public async Task GetById_ReturnsUser()
    {
        var t = new TestEnv();
        var r = await t.Users.RegisterAsync("An", "an@test.vn", "pw");
        var u = await t.Users.GetByIdAsync(r.User!.UserID);
        Assert.Equal("an@test.vn", u!.Email);
    }

    [Fact]
    public async Task UpgradeToPremium_SetsFlagExpiryAndNotification()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("P", "p@test.vn");
        Assert.True(await t.Users.UpgradeToPremiumAsync(u.UserID, 30));
        var fresh = await t.Users.GetByIdAsync(u.UserID);
        Assert.True(fresh!.HasActivePremium);
        Assert.Equal(1, await t.Notifs.GetUnreadCountAsync(u.UserID));
    }

    [Fact]
    public async Task UpgradeToPremium_UnknownUser_ReturnsFalse()
    {
        var t = new TestEnv();
        Assert.False(await t.Users.UpgradeToPremiumAsync(99999));
    }

    [Fact]
    public async Task ProcessPremiumExpirations_RevokesExpiredUsers()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("P", "p@test.vn");
        u.IsPremium = true;
        u.PremiumExpirationDate = DateTime.Now.AddDays(-1);
        await t.Db.SaveChangesAsync();
        await t.Users.ProcessPremiumExpirationsAsync();
        Assert.False((await t.Users.GetByIdAsync(u.UserID))!.IsPremium);
    }

    [Fact]
    public async Task CheckAndFix_PremiumWithoutExpiry_IsRevoked()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("P", "p@test.vn");
        u.IsPremium = true;
        await t.Db.SaveChangesAsync();
        await t.Users.CheckAndFixUserPremiumStatusAsync(u.UserID);
        Assert.False((await t.Users.GetByIdAsync(u.UserID))!.IsPremium);
    }

    [Fact]
    public async Task ResetToken_FullFlow_ChangesPasswordAndConsumesToken()
    {
        var t = new TestEnv();
        await t.Users.RegisterAsync("An", "an@test.vn", "old");
        var gen = await t.Users.GeneratePasswordResetTokenAsync("an@test.vn");
        Assert.True(gen.Success);
        Assert.Equal(64, gen.Token!.Length);

        var reset = await t.Users.ResetPasswordAsync(gen.Token, "newpass");
        Assert.True(reset.Success);
        Assert.True((await t.Users.LoginAsync("an@test.vn", "newpass")).Success);
        Assert.False((await t.Users.LoginAsync("an@test.vn", "old")).Success);
        // token dùng 1 lần
        Assert.False((await t.Users.ValidateResetTokenAsync(gen.Token)).IsValid);
    }

    [Fact]
    public async Task ResetToken_Expired_IsInvalid()
    {
        var t = new TestEnv();
        var r = await t.Users.RegisterAsync("An", "an@test.vn", "old");
        var gen = await t.Users.GeneratePasswordResetTokenAsync("an@test.vn");
        r.User!.ResetPasswordExpiry = DateTime.Now.AddMinutes(-1);
        await t.Db.SaveChangesAsync();
        Assert.False((await t.Users.ValidateResetTokenAsync(gen.Token!)).IsValid);
    }

    [Fact]
    public async Task ResetToken_UnknownEmail_DoesNotRevealExistence()
    {
        var t = new TestEnv();
        var gen = await t.Users.GeneratePasswordResetTokenAsync("ghost@test.vn");
        Assert.False(gen.Success);
        Assert.Null(gen.Token);
    }

    [Fact]
    public async Task ResetToken_LockedUser_Refused()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("L", "l@test.vn");
        u.IsLocked = true;
        await t.Db.SaveChangesAsync();
        Assert.False((await t.Users.GeneratePasswordResetTokenAsync("l@test.vn")).Success);
    }

    [Fact]
    public async Task Login_LockedAccount_IsRefused()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("L", "lock@test.vn");
        u.IsLocked = true;
        await t.Db.SaveChangesAsync();
        var r = await t.Users.LoginAsync("lock@test.vn", "pw");
        Assert.False(r.Success);
        Assert.Null(r.User);
    }

    [Fact]
    public async Task Login_LockedAccount_WrongPassword_DoesNotLeakLockState()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("L", "lock@test.vn");
        u.IsLocked = true;
        await t.Db.SaveChangesAsync();
        var r = await t.Users.LoginAsync("lock@test.vn", "wrong");
        Assert.Equal("Mật khẩu không đúng", r.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("deadbeef")]
    public async Task ValidateResetToken_BadInput_Invalid(string token)
    {
        var t = new TestEnv();
        Assert.False((await t.Users.ValidateResetTokenAsync(token)).IsValid);
    }
}
