namespace FirmwareKit.DT.Tests.Validation;

public class PropertyNameValidatorTests
{
    [Fact]
    public void IsValid_ValidNames_ShouldReturnTrue()
    {
        Assert.True(PropertyNameValidator.IsValid("compatible"));
        Assert.True(PropertyNameValidator.IsValid("reg"));
        Assert.True(PropertyNameValidator.IsValid("#address-cells"));
        Assert.True(PropertyNameValidator.IsValid("clock-names"));
        Assert.True(PropertyNameValidator.IsValid("device_type"));
        Assert.True(PropertyNameValidator.IsValid("linux,phandle"));
        Assert.True(PropertyNameValidator.IsValid("gpio-controller"));
        Assert.True(PropertyNameValidator.IsValid("my.property"));
        Assert.True(PropertyNameValidator.IsValid("prop+extra"));
        Assert.True(PropertyNameValidator.IsValid("prop?optional"));
    }

    [Fact]
    public void IsValid_InvalidNames_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsValid(""));
        Assert.False(PropertyNameValidator.IsValid("prop/slash"));
        Assert.False(PropertyNameValidator.IsValid("prop\\backslash"));
        Assert.False(PropertyNameValidator.IsValid("prop space"));
        Assert.False(PropertyNameValidator.IsValid("prop\ttab"));
        Assert.False(PropertyNameValidator.IsValid("prop:colon"));
        Assert.False(PropertyNameValidator.IsValid("prop;semi"));
        Assert.False(PropertyNameValidator.IsValid("prop@at"));
        Assert.False(PropertyNameValidator.IsValid("prop!bang"));
        Assert.False(PropertyNameValidator.IsValid("prop*star"));
        Assert.False(PropertyNameValidator.IsValid("prop|pipe"));
    }

    [Fact]
    public void IsValid_NullName_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsValid(null!));
    }

    [Fact]
    public void Validate_ValidName_ShouldReturnValidResult()
    {
        var result = PropertyNameValidator.Validate("compatible");
        Assert.True(result.IsValid);
        Assert.Equal("compatible", result.Name);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void Validate_EmptyName_ShouldReturnInvalidResult()
    {
        var result = PropertyNameValidator.Validate("");
        Assert.False(result.IsValid);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public void Validate_NameWithInvalidChar_ShouldReturnInvalidResult()
    {
        var result = PropertyNameValidator.Validate("prop/name");
        Assert.False(result.IsValid);
        Assert.Contains("invalid character", result.ErrorMessage);
        Assert.Contains("/", result.ErrorMessage);
    }

    [Fact]
    public void Validate_NameWithNonPrintableChar_ShouldReturnInvalidResult()
    {
        var result = PropertyNameValidator.Validate("prop\x01name");
        Assert.False(result.IsValid);
        Assert.Contains("non-printable", result.ErrorMessage);
    }

    [Fact]
    public void Validate_NameWithNonAsciiChar_ShouldReturnInvalidResult()
    {
        var result = PropertyNameValidator.Validate("prop\u00E9name");
        Assert.False(result.IsValid);
        Assert.Contains("non-ASCII", result.ErrorMessage);
    }

    [Fact]
    public void Validate_NullName_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => PropertyNameValidator.Validate(null!));
    }

    [Fact]
    public void ValidateOrThrow_ValidName_ShouldNotThrow()
    {
        PropertyNameValidator.ValidateOrThrow("compatible");
        PropertyNameValidator.ValidateOrThrow("#address-cells");
        PropertyNameValidator.ValidateOrThrow("clock-names");
    }

    [Fact]
    public void ValidateOrThrow_InvalidName_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => PropertyNameValidator.ValidateOrThrow("prop/name"));
        Assert.Throws<ArgumentException>(() => PropertyNameValidator.ValidateOrThrow(""));
    }

    [Fact]
    public void IsStandardProperty_StandardNames_ShouldReturnTrue()
    {
        Assert.True(PropertyNameValidator.IsStandardProperty("compatible"));
        Assert.True(PropertyNameValidator.IsStandardProperty("reg"));
        Assert.True(PropertyNameValidator.IsStandardProperty("#address-cells"));
        Assert.True(PropertyNameValidator.IsStandardProperty("phandle"));
        Assert.True(PropertyNameValidator.IsStandardProperty("interrupts"));
        Assert.True(PropertyNameValidator.IsStandardProperty("clocks"));
        Assert.True(PropertyNameValidator.IsStandardProperty("gpios"));
        Assert.True(PropertyNameValidator.IsStandardProperty("dmas"));
    }

    [Fact]
    public void IsStandardProperty_NonStandardNames_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsStandardProperty("my-custom-prop"));
        Assert.False(PropertyNameValidator.IsStandardProperty("vendor,specific"));
        Assert.False(PropertyNameValidator.IsStandardProperty(null!));
    }

    [Fact]
    public void StandardPropertyNames_ShouldContainWellKnownNames()
    {
        Assert.Contains("compatible", PropertyNameValidator.StandardPropertyNames);
        Assert.Contains("reg", PropertyNameValidator.StandardPropertyNames);
        Assert.Contains("phandle", PropertyNameValidator.StandardPropertyNames);
        Assert.Contains("#address-cells", PropertyNameValidator.StandardPropertyNames);
        Assert.Contains("#size-cells", PropertyNameValidator.StandardPropertyNames);
        Assert.Contains("interrupts", PropertyNameValidator.StandardPropertyNames);
        Assert.Contains("clocks", PropertyNameValidator.StandardPropertyNames);
        Assert.Contains("dmas", PropertyNameValidator.StandardPropertyNames);
    }

    [Fact]
    public void PropertyNameValidationResult_ToString_Valid_ShouldShowValid()
    {
        var result = PropertyNameValidator.Validate("compatible");
        var str = result.ToString();
        Assert.Contains("Valid", str);
        Assert.Contains("compatible", str);
    }

    [Fact]
    public void PropertyNameValidationResult_ToString_Invalid_ShouldShowError()
    {
        var result = PropertyNameValidator.Validate("bad/name");
        var str = result.ToString();
        Assert.Contains("Invalid", str);
        Assert.Contains("bad/name", str);
    }
}
