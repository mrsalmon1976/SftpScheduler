using NUnit.Framework;
using SftpScheduler.BLL.Utility;

namespace SftpScheduler.BLL.Tests.Utility
{
    [TestFixture]
    public class IgnoreFileMaskUtilsTests
    {
        #region Parse

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase(" , ; ")]
        public void Parse_BlankValue_ReturnsEmpty(string? value)
        {
            Assert.That(IgnoreFileMaskUtils.Parse(value), Is.Empty);
        }

        [TestCase("*.filepart *.tmp")]
        [TestCase("*.filepart,*.tmp")]
        [TestCase("*.filepart;*.tmp")]
        [TestCase("  *.filepart ,; *.tmp ;")]
        [TestCase("*.filepart\t*.tmp")]
        [TestCase("*.filepart *.tmp *.TMP")]
        public void Parse_SupportedSeparators_SplitsCorrectly(string value)
        {
            var result = IgnoreFileMaskUtils.Parse(value);
            Assert.That(result, Is.EqualTo(new[] { "*.filepart", "*.tmp" }));
        }

        [Test]
        public void Parse_DefaultValue_ReturnsFilepartAndTmp()
        {
            var result = IgnoreFileMaskUtils.Parse(IgnoreFileMaskUtils.DefaultIgnoreFileMasks);
            Assert.That(result, Is.EqualTo(new[] { "*.filepart", "*.tmp" }));
        }

        #endregion

        #region GetInvalidMasks

        [TestCase(null)]
        [TestCase("")]
        [TestCase("*.filepart *.tmp")]
        [TestCase("file?.txt;~$*;*")]
        public void GetInvalidMasks_ValidValue_ReturnsEmpty(string? value)
        {
            Assert.That(IgnoreFileMaskUtils.GetInvalidMasks(value), Is.Empty);
        }

        [TestCase("*.tmp a/b", "a/b")]
        [TestCase("a\\b,*.tmp", "a\\b")]
        [TestCase("c:*.tmp", "c:*.tmp")]
        [TestCase("a<b", "a<b")]
        [TestCase("a>b", "a>b")]
        [TestCase("a|b", "a|b")]
        [TestCase("a\"b", "a\"b")]
        [TestCase("a\u0001b", "a\u0001b")]
        public void GetInvalidMasks_InvalidValue_ReturnsInvalidMasksOnly(string value, string expectedInvalid)
        {
            Assert.That(IgnoreFileMaskUtils.GetInvalidMasks(value), Is.EqualTo(new[] { expectedInvalid }));
        }

        #endregion

        #region IsMatch / FindMatchingMask

        [TestCase("data.csv.filepart", "*.filepart", true)]
        [TestCase("DATA.CSV.FILEPART", "*.filepart", true)]
        [TestCase("data.csv", "*.filepart", false)]
        [TestCase("data.filepart.csv", "*.filepart", false)]
        [TestCase("file1.txt", "file?.txt", true)]
        [TestCase("file10.txt", "file?.txt", false)]
        [TestCase("anything", "*", true)]
        [TestCase("exact.txt", "exact.txt", true)]
        [TestCase("exactXtxt", "exact.txt", false)]
        [TestCase("a+b(1).txt", "a+b(1).*", true)]
        [TestCase("~$report.docx", "~$*", true)]
        public void IsMatch_ReturnsExpected(string fileName, string mask, bool expected)
        {
            Assert.That(IgnoreFileMaskUtils.IsMatch(fileName, mask), Is.EqualTo(expected));
        }

        [Test]
        public void FindMatchingMask_Match_ReturnsMask()
        {
            string? result = IgnoreFileMaskUtils.FindMatchingMask("upload.tmp", new[] { "*.filepart", "*.tmp" });
            Assert.That(result, Is.EqualTo("*.tmp"));
        }

        [Test]
        public void FindMatchingMask_NoMatch_ReturnsNull()
        {
            string? result = IgnoreFileMaskUtils.FindMatchingMask("upload.csv", new[] { "*.filepart", "*.tmp" });
            Assert.That(result, Is.Null);
        }

        [Test]
        public void FindMatchingMask_NoMasks_ReturnsNull()
        {
            string? result = IgnoreFileMaskUtils.FindMatchingMask("upload.tmp", new string[0]);
            Assert.That(result, Is.Null);
        }

        #endregion
    }
}
