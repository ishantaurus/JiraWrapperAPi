using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using JiraWrapperApi.Models;
using Newtonsoft.Json;

namespace JiraWrapperApi.Services
{
    /// <summary>
    /// Service that communicates with the Jira REST API v3 (Cloud) / v2 (Server).
    /// </summary>
    public class JiraService : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl;
        private bool _disposed;

        public JiraService()
        {
            _baseUrl = ConfigurationManager.AppSettings["JiraBaseUrl"]?.TrimEnd('/');
            var email = ConfigurationManager.AppSettings["JiraUserEmail"];
            var apiToken = ConfigurationManager.AppSettings["JiraApiToken"];

            if (string.IsNullOrWhiteSpace(_baseUrl))
                throw new InvalidOperationException("JiraBaseUrl is not configured in Web.config.");
            if (string.IsNullOrWhiteSpace(email))
                throw new InvalidOperationException("JiraUserEmail is not configured in Web.config.");
            if (string.IsNullOrWhiteSpace(apiToken))
                throw new InvalidOperationException("JiraApiToken is not configured in Web.config.");

            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Accept
                .Add(new MediaTypeWithQualityHeaderValue("application/json"));

            // Basic authentication: Base64(email:apiToken)
            var credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{email}:{apiToken}"));
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", credentials);
        }

        // ------------------------------------------------------------------
        // Public API
        // ------------------------------------------------------------------

        /// <summary>
        /// Retrieves a single Jira issue by its key (e.g., "PROJ-123").
        /// </summary>
        public async Task<JiraIssue> GetIssueAsync(string issueKey)
        {
            if (string.IsNullOrWhiteSpace(issueKey))
                throw new ArgumentException("Issue key must not be empty.", nameof(issueKey));

            var url = $"{_baseUrl}/rest/api/3/issue/{Uri.EscapeDataString(issueKey)}";
            var response = await _httpClient.GetAsync(url);

            await EnsureSuccessAsync(response);

            var json = await response.Content.ReadAsStringAsync();
            var raw = JsonConvert.DeserializeObject<JiraRawIssue>(json);
            return MapIssue(raw);
        }

        /// <summary>
        /// Searches for Jira issues using a JQL query with optional pagination.
        /// </summary>
        public async Task<JiraSearchResponse> SearchIssuesAsync(JiraSearchRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));
            if (string.IsNullOrWhiteSpace(request.Jql))
                throw new ArgumentException("JQL query must not be empty.", nameof(request));

            // Clamp maxResults between 1 and 100
            var maxResults = Math.Max(1, Math.Min(request.MaxResults, 100));
            var startAt = Math.Max(0, request.StartAt);

            // Build query string
            var queryBuilder = new StringBuilder();
            queryBuilder.Append($"{_baseUrl}/rest/api/3/search");
            queryBuilder.Append($"?jql={Uri.EscapeDataString(request.Jql)}");
            queryBuilder.Append($"&maxResults={maxResults}");
            queryBuilder.Append($"&startAt={startAt}");

            if (!string.IsNullOrWhiteSpace(request.Fields))
            {
                queryBuilder.Append($"&fields={Uri.EscapeDataString(request.Fields)}");
            }

            var response = await _httpClient.GetAsync(queryBuilder.ToString());
            await EnsureSuccessAsync(response);

            var json = await response.Content.ReadAsStringAsync();
            var raw = JsonConvert.DeserializeObject<JiraRawSearchResponse>(json);

            return new JiraSearchResponse
            {
                Total = raw.Total,
                StartAt = raw.StartAt,
                MaxResults = raw.MaxResults,
                Issues = raw.Issues?.Select(MapIssue).ToList() ?? new List<JiraIssue>()
            };
        }

        /// <summary>
        /// Retrieves all issues for a given project key with optional JQL filter appended.
        /// </summary>
        public async Task<JiraSearchResponse> GetProjectIssuesAsync(
            string projectKey,
            string additionalJql = null,
            int maxResults = 50,
            int startAt = 0)
        {
            if (string.IsNullOrWhiteSpace(projectKey))
                throw new ArgumentException("Project key must not be empty.", nameof(projectKey));

            var jql = $"project = \"{projectKey}\" ORDER BY created DESC";
            if (!string.IsNullOrWhiteSpace(additionalJql))
                jql = $"project = \"{projectKey}\" AND ({additionalJql}) ORDER BY created DESC";

            return await SearchIssuesAsync(new JiraSearchRequest
            {
                Jql = jql,
                MaxResults = maxResults,
                StartAt = startAt
            });
        }

        // ------------------------------------------------------------------
        // Private helpers
        // ------------------------------------------------------------------

        private static async Task EnsureSuccessAsync(HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                throw new JiraApiException((int)response.StatusCode,
                    $"Jira API returned {(int)response.StatusCode} {response.ReasonPhrase}",
                    body);
            }
        }

        private static JiraIssue MapIssue(JiraRawIssue raw)
        {
            if (raw == null) return null;

            var f = raw.Fields ?? new JiraRawFields();

            // Description can be a plain string (Server) or an ADF object (Cloud).
            // Flatten to plain text for simplicity.
            string description = null;
            if (f.Description is string s)
            {
                description = s;
            }
            else if (f.Description != null)
            {
                // ADF content – extract plain text from top-level "text" nodes
                try
                {
                    description = ExtractAdfText(f.Description.ToString());
                }
                catch
                {
                    description = f.Description.ToString();
                }
            }

            return new JiraIssue
            {
                Id = raw.Id,
                Key = raw.Key,
                Self = raw.Self,
                Summary = f.Summary,
                Description = description,
                Status = f.Status?.Name,
                IssueType = f.IssueType?.Name,
                Priority = f.Priority?.Name,
                ProjectName = f.Project?.Name,
                ProjectKey = f.Project?.Key,
                Reporter = f.Reporter?.DisplayName,
                Assignee = f.Assignee?.DisplayName,
                Labels = f.Labels ?? new List<string>(),
                Created = f.Created,
                Updated = f.Updated,
                DueDate = f.DueDate
            };
        }

        /// <summary>
        /// Naive ADF (Atlassian Document Format) to plain-text extractor.
        /// Recursively collects all "text" leaf nodes.
        /// </summary>
        private static string ExtractAdfText(string adfJson)
        {
            var sb = new StringBuilder();
            try
            {
                dynamic doc = JsonConvert.DeserializeObject(adfJson);
                AppendAdfNodeText(doc, sb);
            }
            catch { /* return empty on parse failure */ }
            return sb.ToString().Trim();
        }

        private static void AppendAdfNodeText(dynamic node, StringBuilder sb)
        {
            if (node == null) return;

            if (node.type?.ToString() == "text" && node.text != null)
            {
                sb.Append(node.text.ToString());
                return;
            }

            if (node.content != null)
            {
                foreach (var child in node.content)
                {
                    AppendAdfNodeText(child, sb);
                }
                if (node.type?.ToString() == "paragraph")
                    sb.AppendLine();
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _httpClient?.Dispose();
                _disposed = true;
            }
        }
    }

    /// <summary>
    /// Exception thrown when the Jira API returns a non-success HTTP status code.
    /// </summary>
    public class JiraApiException : Exception
    {
        public int StatusCode { get; }
        public string Details { get; }

        public JiraApiException(int statusCode, string message, string details = null)
            : base(message)
        {
            StatusCode = statusCode;
            Details = details;
        }
    }
}
