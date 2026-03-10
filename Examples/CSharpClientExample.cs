// =============================================================================
// Jira Wrapper API – C# Client Example (.NET 4.8 / .NET Standard / .NET 6+)
//
// This file shows how to call the three wrapper endpoints from any C# project.
// Simply copy the JiraWrapperClient class into your project, adjust the base
// URL and API key, and call the methods shown in the RunExamplesAsync() method.
// =============================================================================

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace JiraWrapperApiExample
{
    // =========================================================================
    // Response models – mirror the shapes returned by the Wrapper API.
    // =========================================================================

    public class JiraIssue
    {
        public string Id { get; set; }
        public string Key { get; set; }
        public string Self { get; set; }
        public string Summary { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public string IssueType { get; set; }
        public string Priority { get; set; }
        public string ProjectName { get; set; }
        public string ProjectKey { get; set; }
        public string Reporter { get; set; }
        public string Assignee { get; set; }
        public List<string> Labels { get; set; }
        public DateTime? Created { get; set; }
        public DateTime? Updated { get; set; }
        public DateTime? DueDate { get; set; }
    }

    public class JiraSearchResponse
    {
        public int Total { get; set; }
        public int StartAt { get; set; }
        public int MaxResults { get; set; }
        public List<JiraIssue> Issues { get; set; }
    }

    // =========================================================================
    // Thin HTTP client for the Jira Wrapper API
    // =========================================================================

    public class JiraWrapperClient : IDisposable
    {
        private readonly HttpClient _http;
        private bool _disposed;

        /// <param name="baseUrl">Base URL of the Jira Wrapper API, e.g. https://localhost:44300</param>
        /// <param name="apiKey">API key configured in the wrapper's Web.config (ApiKey setting)</param>
        public JiraWrapperClient(string baseUrl, string apiKey)
        {
            _http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };
            _http.DefaultRequestHeaders.Accept
                .Add(new MediaTypeWithQualityHeaderValue("application/json"));
            _http.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
        }

        // ------------------------------------------------------------------
        // 1. Get a single issue by key
        // ------------------------------------------------------------------

        /// <summary>Fetches a single Jira issue by its key (e.g., PROJ-42).</summary>
        public async Task<JiraIssue> GetIssueAsync(string issueKey)
        {
            var response = await _http.GetAsync($"api/jira/issues/{issueKey}");
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<JiraIssue>(json);
        }

        // ------------------------------------------------------------------
        // 2. Search issues with a JQL query
        // ------------------------------------------------------------------

        /// <summary>
        /// Searches Jira issues using a JQL query string.
        /// </summary>
        /// <param name="jql">JQL query, e.g. project = MYPROJ AND status = Open</param>
        /// <param name="maxResults">Number of results per page (1–100)</param>
        /// <param name="startAt">Zero-based pagination offset</param>
        /// <param name="fields">Optional comma-separated field names to include</param>
        public async Task<JiraSearchResponse> SearchIssuesAsync(
            string jql,
            int maxResults = 50,
            int startAt = 0,
            string fields = null)
        {
            var url = $"api/jira/issues/search" +
                      $"?jql={Uri.EscapeDataString(jql)}" +
                      $"&maxResults={maxResults}" +
                      $"&startAt={startAt}";

            if (!string.IsNullOrWhiteSpace(fields))
                url += $"&fields={Uri.EscapeDataString(fields)}";

            var response = await _http.GetAsync(url);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<JiraSearchResponse>(json);
        }

        // ------------------------------------------------------------------
        // 3. Get all issues for a project
        // ------------------------------------------------------------------

        /// <summary>
        /// Retrieves issues for a Jira project with optional additional JQL.
        /// </summary>
        /// <param name="projectKey">Project key, e.g. MYPROJ</param>
        /// <param name="additionalJql">Extra JQL to AND with the project filter</param>
        /// <param name="maxResults">Number of results per page (1–100)</param>
        /// <param name="startAt">Zero-based pagination offset</param>
        public async Task<JiraSearchResponse> GetProjectIssuesAsync(
            string projectKey,
            string additionalJql = null,
            int maxResults = 50,
            int startAt = 0)
        {
            var url = $"api/jira/projects/{projectKey}/issues" +
                      $"?maxResults={maxResults}&startAt={startAt}";

            if (!string.IsNullOrWhiteSpace(additionalJql))
                url += $"&additionalJql={Uri.EscapeDataString(additionalJql)}";

            var response = await _http.GetAsync(url);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<JiraSearchResponse>(json);
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _http?.Dispose();
                _disposed = true;
            }
        }
    }

    // =========================================================================
    // Example usage – entry point
    // =========================================================================

    class Program
    {
        // *** Replace these with your actual values before running ***
        private const string WrapperApiBaseUrl = "https://localhost:44300";
        private const string WrapperApiKey     = "your-wrapper-api-secret-key";
        private const string ProjectKey        = "MYPROJ";

        static async Task Main(string[] args)
        {
            using (var client = new JiraWrapperClient(WrapperApiBaseUrl, WrapperApiKey))
            {
                await RunExamplesAsync(client);
            }
        }

        static async Task RunExamplesAsync(JiraWrapperClient client)
        {
            Console.WriteLine("=== Jira Wrapper API – C# Client Examples ===\n");

            // ------------------------------------------------------------------
            // Example 1: Fetch a single issue
            // ------------------------------------------------------------------
            Console.WriteLine("--- Example 1: Get single issue MYPROJ-1 ---");
            try
            {
                var issue = await client.GetIssueAsync($"{ProjectKey}-1");
                Console.WriteLine($"  Key     : {issue.Key}");
                Console.WriteLine($"  Summary : {issue.Summary}");
                Console.WriteLine($"  Status  : {issue.Status}");
                Console.WriteLine($"  Assignee: {issue.Assignee ?? "(unassigned)"}");
                Console.WriteLine($"  Priority: {issue.Priority}");
                Console.WriteLine($"  Created : {issue.Created:yyyy-MM-dd}");
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"  [ERROR] {ex.Message}");
            }

            Console.WriteLine();

            // ------------------------------------------------------------------
            // Example 2: Search issues with JQL
            // ------------------------------------------------------------------
            Console.WriteLine("--- Example 2: Search In-Progress bugs ---");
            try
            {
                var jql = $"project = {ProjectKey} AND issuetype = Bug AND status = \"In Progress\" ORDER BY priority ASC";
                var searchResult = await client.SearchIssuesAsync(jql, maxResults: 10);

                Console.WriteLine($"  Total matching: {searchResult.Total}");
                Console.WriteLine($"  Returned      : {searchResult.Issues?.Count ?? 0}");
                Console.WriteLine();

                if (searchResult.Issues != null)
                {
                    foreach (var iss in searchResult.Issues)
                    {
                        Console.WriteLine($"  [{iss.Key}] [{iss.Priority,-8}] {iss.Summary}");
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"  [ERROR] {ex.Message}");
            }

            Console.WriteLine();

            // ------------------------------------------------------------------
            // Example 3: Paginate all issues for a project
            // ------------------------------------------------------------------
            Console.WriteLine($"--- Example 3: Paginate all issues for project {ProjectKey} ---");
            try
            {
                int pageSize = 20;
                int startAt = 0;
                int totalFetched = 0;

                JiraSearchResponse page;
                do
                {
                    page = await client.GetProjectIssuesAsync(
                        ProjectKey, maxResults: pageSize, startAt: startAt);

                    foreach (var iss in page.Issues)
                    {
                        totalFetched++;
                        Console.WriteLine($"  {totalFetched,4}. [{iss.Key,-15}] {iss.Summary}");
                    }

                    startAt += page.Issues.Count;
                }
                while (startAt < page.Total && page.Issues.Count > 0);

                Console.WriteLine($"\n  Done – fetched {totalFetched} / {page.Total} issues.");
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"  [ERROR] {ex.Message}");
            }

            // ------------------------------------------------------------------
            // Example 4: Get high-priority open issues (additionalJql)
            // ------------------------------------------------------------------
            Console.WriteLine($"\n--- Example 4: High-priority open issues in {ProjectKey} ---");
            try
            {
                var result = await client.GetProjectIssuesAsync(
                    ProjectKey,
                    additionalJql: "status != Done AND priority in (Highest, High)",
                    maxResults: 5);

                Console.WriteLine($"  Found {result.Total} high-priority open issues (showing first {result.Issues?.Count})");
                foreach (var iss in result.Issues ?? new List<JiraIssue>())
                {
                    Console.WriteLine($"  [{iss.Key}] {iss.Priority} – {iss.Summary}");
                }
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"  [ERROR] {ex.Message}");
            }

            Console.WriteLine("\n=== Done ===");
        }
    }
}
