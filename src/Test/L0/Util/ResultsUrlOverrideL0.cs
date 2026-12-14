using System;
using GitHub.Runner.Common.Util;
using Xunit;

namespace GitHub.Runner.Common.Tests.Util
{
    public sealed class ResultsUrlOverrideL0
    {
        private const string JobResultsUrl = "https://results-receiver.actions.githubusercontent.com/";

        [Theory]
        [Trait("Level", "L0")]
        [Trait("Category", "Common")]
        [InlineData(null)]
        [InlineData("")]
        public void Resolve_ReturnsJobUrl_WhenOverrideUnsetOrEmpty(string overrideValue)
        {
            Assert.Equal(JobResultsUrl, ResultsUrlOverride.Resolve(overrideValue, JobResultsUrl));
        }

        [Theory]
        [Trait("Level", "L0")]
        [Trait("Category", "Common")]
        [InlineData(null)]
        [InlineData("")]
        public void Resolve_PassesThroughMissingJobUrl_WhenOverrideUnset(string jobResultsUrl)
        {
            // Upstream only exports ACTIONS_RESULTS_URL when the job carries one; keep that.
            Assert.Equal(jobResultsUrl, ResultsUrlOverride.Resolve(null, jobResultsUrl));
        }

        [Theory]
        [Trait("Level", "L0")]
        [Trait("Category", "Common")]
        [InlineData("http://cache.internal:3000")]
        [InlineData("https://cache.example.com")]
        [InlineData("https://cache.example.com/")]
        [InlineData("https://cache.example.com/some/path/")]
        [InlineData("HTTPS://Cache.Example.com:8443/x")]
        public void Resolve_ReturnsOverrideVerbatim_WhenValid(string overrideValue)
        {
            Assert.Equal(overrideValue, ResultsUrlOverride.Resolve(overrideValue, JobResultsUrl));
        }

        [Fact]
        [Trait("Level", "L0")]
        [Trait("Category", "Common")]
        public void Resolve_ReturnsOverride_WhenJobHasNoResultsUrl()
        {
            Assert.Equal("https://cache.example.com/", ResultsUrlOverride.Resolve("https://cache.example.com/", null));
        }

        [Theory]
        [Trait("Level", "L0")]
        [Trait("Category", "Common")]
        [InlineData(" ")]
        [InlineData("cache.example.com")]
        [InlineData("/relative/path")]
        [InlineData("ftp://cache.example.com/")]
        [InlineData("file:///etc/passwd")]
        [InlineData("https://")]
        [InlineData("not a url")]
        [InlineData(" https://cache.example.com/")]
        [InlineData("https://cache.example.com/ ")]
        public void Resolve_Throws_WhenOverrideInvalid(string overrideValue)
        {
            var ex = Assert.Throws<ArgumentException>(() => ResultsUrlOverride.Resolve(overrideValue, JobResultsUrl));
            Assert.Contains(ResultsUrlOverride.EnvironmentVariable, ex.Message);
        }

        [Fact]
        [Trait("Level", "L0")]
        [Trait("Category", "Common")]
        public void Resolve_DoesNotEchoInvalidValue()
        {
            // The value may carry credentials in userinfo; the job log is visible to anyone with read access.
            var ex = Assert.Throws<ArgumentException>(() => ResultsUrlOverride.Resolve("ftp://user:hunter2@cache/", JobResultsUrl));
            Assert.DoesNotContain("hunter2", ex.Message);
        }
    }
}
