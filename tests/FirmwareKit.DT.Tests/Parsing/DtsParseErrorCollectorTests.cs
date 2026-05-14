using ParseError = FirmwareKit.DT.Parsing.DtsParseError;
using ParseErrorCollector = FirmwareKit.DT.Parsing.DtsParseErrorCollector;
using ParseErrorSeverity = FirmwareKit.DT.Parsing.DtsParseErrorSeverity;
using ParseException = FirmwareKit.DT.Parsing.DtsParseException;
using ParseOptions = FirmwareKit.DT.Parsing.DtsParseOptions;

namespace FirmwareKit.DT.Tests.Parsing
{
    public class DtsParseErrorCollectorTests
    {
        [Fact]
        public void AddError_ShouldAddErrorEntry()
        {
            var collector = new ParseErrorCollector();
            collector.AddError(1, 1, "Test error");

            Assert.Single(collector.Errors);
            Assert.Equal("Test error", collector.Errors[0].Message);
            Assert.Equal(ParseErrorSeverity.Error, collector.Errors[0].Severity);
        }

        [Fact]
        public void AddWarning_ShouldAddWarningEntry()
        {
            var collector = new ParseErrorCollector();
            collector.AddWarning(5, 10, "Test warning");

            Assert.Single(collector.Errors);
            Assert.Equal("Test warning", collector.Errors[0].Message);
            Assert.Equal(ParseErrorSeverity.Warning, collector.Errors[0].Severity);
        }

        [Fact]
        public void AddInfo_ShouldAddInfoEntry()
        {
            var collector = new ParseErrorCollector();
            collector.AddInfo(3, 1, "Test info");

            Assert.Single(collector.Errors);
            Assert.Equal("Test info", collector.Errors[0].Message);
            Assert.Equal(ParseErrorSeverity.Info, collector.Errors[0].Severity);
        }

        [Fact]
        public void HasErrors_WithErrors_ShouldReturnTrue()
        {
            var collector = new ParseErrorCollector();
            collector.AddError(1, 1, "Error");

            Assert.True(collector.HasErrors);
        }

        [Fact]
        public void HasErrors_WithOnlyWarnings_ShouldReturnFalse()
        {
            var collector = new ParseErrorCollector();
            collector.AddWarning(1, 1, "Warning");

            Assert.False(collector.HasErrors);
        }

        [Fact]
        public void HasErrors_WhenEmpty_ShouldReturnFalse()
        {
            var collector = new ParseErrorCollector();
            Assert.False(collector.HasErrors);
        }

        [Fact]
        public void HasWarnings_WithWarnings_ShouldReturnTrue()
        {
            var collector = new ParseErrorCollector();
            collector.AddWarning(1, 1, "Warning");

            Assert.True(collector.HasWarnings);
        }

        [Fact]
        public void HasWarnings_WithOnlyErrors_ShouldReturnFalse()
        {
            var collector = new ParseErrorCollector();
            collector.AddError(1, 1, "Error");

            Assert.False(collector.HasWarnings);
        }

        [Fact]
        public void ErrorCount_ShouldReturnCorrectCount()
        {
            var collector = new ParseErrorCollector();
            collector.AddError(1, 1, "Error 1");
            collector.AddError(2, 1, "Error 2");
            collector.AddWarning(3, 1, "Warning");

            Assert.Equal(2, collector.ErrorCount);
        }

        [Fact]
        public void WarningCount_ShouldReturnCorrectCount()
        {
            var collector = new ParseErrorCollector();
            collector.AddWarning(1, 1, "Warning 1");
            collector.AddWarning(2, 1, "Warning 2");
            collector.AddError(3, 1, "Error");

            Assert.Equal(2, collector.WarningCount);
        }

        [Fact]
        public void GetSummary_WithErrors_ShouldReturnFormattedSummary()
        {
            var collector = new ParseErrorCollector();
            collector.AddError(1, 1, "Missing semicolon");
            collector.AddWarning(5, 10, "Deprecated syntax");

            var summary = collector.GetSummary();

            Assert.Contains("1 error(s)", summary);
            Assert.Contains("1 warning(s)", summary);
            Assert.Contains("Missing semicolon", summary);
            Assert.Contains("Deprecated syntax", summary);
        }

        [Fact]
        public void GetSummary_WhenEmpty_ShouldReturnNoErrorsMessage()
        {
            var collector = new ParseErrorCollector();
            var summary = collector.GetSummary();

            Assert.Equal("No errors found.", summary);
        }

        [Fact]
        public void Merge_ShouldCombineErrorsFromBothCollectors()
        {
            var collector1 = new ParseErrorCollector();
            collector1.AddError(1, 1, "Error from collector 1");

            var collector2 = new ParseErrorCollector();
            collector2.AddWarning(2, 1, "Warning from collector 2");

            var result = collector1.Merge(collector2);

            Assert.Equal(2, collector1.Errors.Count);
            Assert.Same(collector1, result);
        }

        [Fact]
        public void Merge_NullOther_ShouldThrowArgumentNullException()
        {
            var collector = new ParseErrorCollector();
            Assert.Throws<ArgumentNullException>(() => collector.Merge(null!));
        }

        [Fact]
        public void FromException_ShouldCreateCollectorWithError()
        {
            var ex = new InvalidOperationException("Something went wrong");
            var collector = ParseErrorCollector.FromException(ex);

            Assert.True(collector.HasErrors);
            Assert.Single(collector.Errors);
            Assert.Equal("Something went wrong", collector.Errors[0].Message);
            Assert.Equal(1, collector.Errors[0].Line);
            Assert.Equal(1, collector.Errors[0].Column);
        }

        [Fact]
        public void FromException_WithSourcePath_ShouldSetSourcePath()
        {
            var ex = new Exception("Test");
            var collector = ParseErrorCollector.FromException(ex, "test.dts");

            Assert.Equal("test.dts", collector.Errors[0].SourcePath);
        }

        [Fact]
        public void FromException_NullException_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ParseErrorCollector.FromException(null!));
        }

        [Fact]
        public void Clear_ShouldRemoveAllEntries()
        {
            var collector = new ParseErrorCollector();
            collector.AddError(1, 1, "Error");
            collector.AddWarning(2, 1, "Warning");

            collector.Clear();

            Assert.Empty(collector.Errors);
            Assert.False(collector.HasErrors);
            Assert.False(collector.HasWarnings);
        }

        [Fact]
        public void DtsParseError_Construction_ShouldSetProperties()
        {
            var error = new ParseError(10, 5, "Test message", ParseErrorSeverity.Warning, "test.dts", "context");

            Assert.Equal(10, error.Line);
            Assert.Equal(5, error.Column);
            Assert.Equal("Test message", error.Message);
            Assert.Equal(ParseErrorSeverity.Warning, error.Severity);
            Assert.Equal("test.dts", error.SourcePath);
            Assert.Equal("context", error.Context);
        }

        [Fact]
        public void DtsParseError_ToString_ShouldFormatCorrectly()
        {
            var error = new ParseError(10, 5, "Missing semicolon", ParseErrorSeverity.Error, "test.dts");

            var str = error.ToString();

            Assert.Contains("test.dts", str);
            Assert.Contains("10", str);
            Assert.Contains("5", str);
            Assert.Contains("error", str);
            Assert.Contains("Missing semicolon", str);
        }

        [Fact]
        public void DtsParseError_ToString_WithoutSourcePath_ShouldNotIncludePath()
        {
            var error = new ParseError(1, 1, "Error message", ParseErrorSeverity.Error);

            var str = error.ToString();

            Assert.DoesNotContain(":", str.Substring(0, str.IndexOf('1')));
        }

        [Fact]
        public void DtsParseError_ToString_WarningSeverity_ShouldShowWarning()
        {
            var error = new ParseError(1, 1, "Warn", ParseErrorSeverity.Warning);
            var str = error.ToString();
            Assert.Contains("warning", str);
        }

        [Fact]
        public void DtsParseError_ToString_InfoSeverity_ShouldShowInfo()
        {
            var error = new ParseError(1, 1, "Info", ParseErrorSeverity.Info);
            var str = error.ToString();
            Assert.Contains("info", str);
        }

        [Fact]
        public void DtsParseError_ToString_WithContext_ShouldIncludeContext()
        {
            var error = new ParseError(1, 1, "Error", ParseErrorSeverity.Error, null, "some context");
            var str = error.ToString();
            Assert.Contains("some context", str);
        }

        [Fact]
        public void DtsParseError_InvalidLine_ShouldThrowArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ParseError(0, 1, "Error"));
        }

        [Fact]
        public void DtsParseError_InvalidColumn_ShouldThrowArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ParseError(1, 0, "Error"));
        }

        [Fact]
        public void DtsParseError_NullMessage_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ParseError(1, 1, null!));
        }

        [Fact]
        public void DtsParseException_WithErrors_ShouldSetProperties()
        {
            var errors = new[]
            {
                new ParseError(1, 1, "Error 1"),
                new ParseError(2, 1, "Error 2")
            };

            var exception = new ParseException(errors);

            Assert.Equal(2, exception.ParseErrors.Count);
            Assert.Contains("2 error(s)", exception.Message);
        }

        [Fact]
        public void DtsParseException_WithMessageAndErrors_ShouldSetProperties()
        {
            var errors = new[] { new ParseError(1, 1, "Error") };
            var exception = new ParseException("Custom message", errors);

            Assert.Contains("Custom message", exception.Message);
            Assert.Single(exception.ParseErrors);
        }

        [Fact]
        public void DtsParseException_EmptyErrors_ShouldThrowArgumentException()
        {
            Assert.Throws<ArgumentException>(() => new ParseException(Array.Empty<ParseError>()));
        }

        [Fact]
        public void DtsParseException_NullErrors_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ParseException((IEnumerable<ParseError>)null!));
        }

        [Fact]
        public void DtsParseException_NullMessage_ShouldThrowArgumentNullException()
        {
            var errors = new[] { new ParseError(1, 1, "Error") };
            Assert.Throws<ArgumentNullException>(() => new ParseException(null!, errors));
        }

        [Fact]
        public void DtsParseOptions_Defaults_ShouldHaveExpectedValues()
        {
            var options = new ParseOptions();

            Assert.True(options.ContinueOnError);
            Assert.Equal(100, options.MaxErrorCount);
            Assert.True(options.RecoverFromErrors);
            Assert.True(options.CollectAllErrors);
            Assert.False(options.IncludeSourceContext);
            Assert.False(options.ValidateDuringParse);
        }

        [Fact]
        public void DtsParseOptions_MaxErrorCount_LessThanOne_ShouldThrowArgumentOutOfRangeException()
        {
            var options = new ParseOptions();
            Assert.Throws<ArgumentOutOfRangeException>(() => options.MaxErrorCount = 0);
        }

        [Fact]
        public void AddError_WithSourcePath_ShouldSetSourcePath()
        {
            var collector = new ParseErrorCollector();
            collector.AddError(1, 1, "Error", ParseErrorSeverity.Error, "file.dts");

            Assert.Equal("file.dts", collector.Errors[0].SourcePath);
        }

        [Fact]
        public void AddError_WithContext_ShouldSetContext()
        {
            var collector = new ParseErrorCollector();
            collector.AddError(1, 1, "Error", ParseErrorSeverity.Error, null, "line context");

            Assert.Equal("line context", collector.Errors[0].Context);
        }

        [Fact]
        public void GetSummary_WithInfoMessages_ShouldIncludeInfoCount()
        {
            var collector = new ParseErrorCollector();
            collector.AddInfo(1, 1, "Info message");

            var summary = collector.GetSummary();

            Assert.Contains("1 info message(s)", summary);
        }
    }
}
