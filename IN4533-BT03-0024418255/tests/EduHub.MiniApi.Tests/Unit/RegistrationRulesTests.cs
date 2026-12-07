using EduHub.MiniApi.Rules;

namespace EduHub.MiniApi.Tests.Unit;

/// <summary>Unit tests for pure rules in RegistrationRules (no database, no HTTP).</summary>
public class RegistrationRulesTests
{
    [Fact]
    public void HasSeat_KhoaConCho_TraTrue()
    {
        // Arrange
        const int capacity = 30;
        const int active = 10;

        // Act
        var result = RegistrationRules.HasSeat(capacity, active);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void HasSeat_KhoaDaDay_TraFalse()
    {
        // Arrange
        const int capacity = 2;
        const int active = 2;

        // Act
        var result = RegistrationRules.HasSeat(capacity, active);

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData(30, 0, true)]
    [InlineData(30, 29, true)]
    [InlineData(30, 30, false)]
    [InlineData(2, 3, false)]
    public void HasSeat_CacBien_TraKetQuaDung(int capacity, int active, bool expected)
    {
        // Act
        var result = RegistrationRules.HasSeat(capacity, active);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("pending", "confirmed", true)]
    [InlineData("pending", "cancelled", true)]
    [InlineData("confirmed", "cancelled", true)]
    [InlineData("confirmed", "pending", false)]
    [InlineData("cancelled", "confirmed", false)]
    [InlineData("cancelled", "pending", false)]
    [InlineData("pending", "pending", false)]
    [InlineData("confirmed", "confirmed", false)]
    public void CanChangeStatus_ChuyenTrangThai_TraKetQuaDung(string from, string to, bool expected)
    {
        // Act
        var result = RegistrationRules.CanChangeStatus(from, to);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("confirmed", true)]
    [InlineData("cancelled", true)]
    [InlineData("pending", false)]
    [InlineData("CONFIRMED", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidTargetStatus_KiemTraTrangThaiDich_TraKetQuaDung(string? status, bool expected)
    {
        // Act
        var result = RegistrationRules.IsValidTargetStatus(status);

        // Assert
        Assert.Equal(expected, result);
    }
}
