namespace FirmwareKit.DT.Tests.Validation;

public class NodeNameValidatorTests
{
    [Fact]
    public void IsValid_ValidNames_ShouldReturnTrue()
    {
        Assert.True(NodeNameValidator.IsValid("memory"));
        Assert.True(NodeNameValidator.IsValid("serial@10000"));
        Assert.True(NodeNameValidator.IsValid("gpio-controller"));
        Assert.True(NodeNameValidator.IsValid("uart0"));
        Assert.True(NodeNameValidator.IsValid("soc"));
        Assert.True(NodeNameValidator.IsValid("clock-controller@1000"));
        Assert.True(NodeNameValidator.IsValid("usb@ff500000"));
        Assert.True(NodeNameValidator.IsValid("i2c"));
        Assert.True(NodeNameValidator.IsValid("spi_0"));
        Assert.True(NodeNameValidator.IsValid("node.name"));
        Assert.True(NodeNameValidator.IsValid("node+extra"));
        Assert.True(NodeNameValidator.IsValid("a"));
    }

    [Fact]
    public void IsValid_InvalidNames_ShouldReturnFalse()
    {
        Assert.False(NodeNameValidator.IsValid(""));
        Assert.False(NodeNameValidator.IsValid("@10000"));
        Assert.False(NodeNameValidator.IsValid("node@"));
        Assert.False(NodeNameValidator.IsValid("node/slash"));
        Assert.False(NodeNameValidator.IsValid("node space"));
        Assert.False(NodeNameValidator.IsValid("node:colon"));
    }

    [Fact]
    public void Validate_ValidNameWithUnitAddress_ShouldReturnValid()
    {
        var result = NodeNameValidator.Validate("serial@10000");
        Assert.True(result.IsValid);
        Assert.Equal("serial", result.NodeName);
        Assert.Equal("10000", result.UnitAddress);
        Assert.Equal("serial@10000", result.FullName);
    }

    [Fact]
    public void Validate_ValidNameWithoutUnitAddress_ShouldReturnValid()
    {
        var result = NodeNameValidator.Validate("memory");
        Assert.True(result.IsValid);
        Assert.Equal("memory", result.NodeName);
        Assert.Null(result.UnitAddress);
    }

    [Fact]
    public void Validate_EmptyName_ShouldReturnInvalid()
    {
        var result = NodeNameValidator.Validate("");
        Assert.False(result.IsValid);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public void Validate_NameStartingWithDigit_ShouldReturnValid()
    {
        var result = NodeNameValidator.Validate("0serial");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_NameStartingWithDigitAndUnitAddress_ShouldReturnValid()
    {
        var result = NodeNameValidator.Validate("2nd-device@1000");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_EmptyNameBeforeAt_ShouldReturnInvalid()
    {
        var result = NodeNameValidator.Validate("@10000");
        Assert.False(result.IsValid);
        Assert.Contains("before '@'", result.ErrorMessage);
    }

    [Fact]
    public void Validate_EmptyUnitAddress_ShouldReturnInvalid()
    {
        var result = NodeNameValidator.Validate("serial@");
        Assert.False(result.IsValid);
        Assert.Contains("after '@'", result.ErrorMessage);
    }

    [Fact]
    public void Validate_NameTooLong_ShouldReturnInvalid()
    {
        var longName = new string('a', 32);
        var result = NodeNameValidator.Validate(longName);
        Assert.False(result.IsValid);
        Assert.Contains("31", result.ErrorMessage);
    }

    [Fact]
    public void Validate_NameAtMaxLength_ShouldReturnValid()
    {
        var name31 = new string('a', 31);
        var result = NodeNameValidator.Validate(name31);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_NameWithSlash_ShouldReturnInvalid()
    {
        var result = NodeNameValidator.Validate("node/sub");
        Assert.False(result.IsValid);
        Assert.Contains("invalid character", result.ErrorMessage);
    }

    [Fact]
    public void Validate_NameWithNonAsciiChar_ShouldReturnInvalid()
    {
        var result = NodeNameValidator.Validate("n\u00F6de");
        Assert.False(result.IsValid);
        Assert.Contains("non-ASCII", result.ErrorMessage);
    }

    [Fact]
    public void Validate_UnitAddressWithInvalidChar_ShouldReturnInvalid()
    {
        var result = NodeNameValidator.Validate("node@xyz");
        Assert.False(result.IsValid);
        Assert.Contains("Unit address", result.ErrorMessage);
    }

    [Fact]
    public void Validate_UnitAddressWithHexDigits_ShouldReturnValid()
    {
        var result = NodeNameValidator.Validate("node@ff500000");
        Assert.True(result.IsValid);
        Assert.Equal("ff500000", result.UnitAddress);
    }

    [Fact]
    public void ValidateOrThrow_ValidName_ShouldNotThrow()
    {
        NodeNameValidator.ValidateOrThrow("serial@10000");
    }

    [Fact]
    public void ValidateOrThrow_InvalidName_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => NodeNameValidator.ValidateOrThrow("@10000"));
    }

    [Fact]
    public void Validate_NullName_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => NodeNameValidator.Validate(null!));
    }

    [Fact]
    public void IsValid_NullName_ShouldReturnFalse()
    {
        Assert.False(NodeNameValidator.IsValid(null!));
    }
}
