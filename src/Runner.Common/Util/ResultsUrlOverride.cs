using System;

namespace GitHub.Runner.Common.Util
{
    // Fork-only: lets a self-hosted runner point actions (e.g. actions/cache) at a self-run results/cache service.
    public static class ResultsUrlOverride
    {
        public const string EnvironmentVariable = "ACTIONS_RUNNER_RESULTS_URL_OVERRIDE";

        // Returns the URL actions should receive as ACTIONS_RESULTS_URL.
        // Throws rather than falling back on an unusable override: falling back would silently send cache traffic to GitHub.
        public static string Resolve(string overrideValue, string jobResultsUrl)
        {
            if (string.IsNullOrEmpty(overrideValue))
            {
                return jobResultsUrl;
            }

            // Uri.TryCreate tolerates surrounding whitespace, but the value is handed to actions verbatim.
            if (overrideValue.Trim() != overrideValue ||
                !Uri.TryCreate(overrideValue, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
                string.IsNullOrEmpty(uri.Host))
            {
                // The value is not echoed because it may embed credentials and the job log is widely readable.
                throw new ArgumentException($"{EnvironmentVariable} is set but is not an absolute http or https URL. Fix or unset it on the runner.");
            }

            return overrideValue;
        }
    }
}
