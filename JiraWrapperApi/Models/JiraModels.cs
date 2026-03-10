using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace JiraWrapperApi.Models
{
    // -------------------------------------------------------------------------
    // Request / Query models
    // -------------------------------------------------------------------------

    /// <summary>
    /// Parameters for searching Jira issues via JQL.
    /// </summary>
    public class JiraSearchRequest
    {
        /// <summary>
        /// JQL (Jira Query Language) query string.
        /// Example: "project = MYPROJ AND status = Open ORDER BY created DESC"
        /// </summary>
        public string Jql { get; set; }

        /// <summary>
        /// Maximum number of results to return (1–100). Defaults to 50.
        /// </summary>
        public int MaxResults { get; set; } = 50;

        /// <summary>
        /// Zero-based index of the first result to return (for pagination). Defaults to 0.
        /// </summary>
        public int StartAt { get; set; } = 0;

        /// <summary>
        /// Comma-separated list of fields to include in the response.
        /// Leave empty to return all standard fields.
        /// Example: "summary,status,assignee,priority"
        /// </summary>
        public string Fields { get; set; }
    }

    // -------------------------------------------------------------------------
    // Response / wrapper models returned by this API
    // -------------------------------------------------------------------------

    /// <summary>
    /// Paginated list of Jira issues returned by a search query.
    /// </summary>
    public class JiraSearchResponse
    {
        /// <summary>Total number of issues matching the JQL query.</summary>
        public int Total { get; set; }

        /// <summary>Zero-based start index of the returned page.</summary>
        public int StartAt { get; set; }

        /// <summary>Number of issues in this page.</summary>
        public int MaxResults { get; set; }

        /// <summary>The list of issues in this page.</summary>
        public List<JiraIssue> Issues { get; set; }
    }

    /// <summary>
    /// A single Jira issue (ticket).
    /// </summary>
    public class JiraIssue
    {
        /// <summary>Internal Jira issue ID (numeric string).</summary>
        public string Id { get; set; }

        /// <summary>Issue key in the format PROJECT-123.</summary>
        public string Key { get; set; }

        /// <summary>Direct URL to the issue in Jira.</summary>
        public string Self { get; set; }

        /// <summary>Summary / title of the issue.</summary>
        public string Summary { get; set; }

        /// <summary>Full description of the issue.</summary>
        public string Description { get; set; }

        /// <summary>Current status of the issue (e.g., Open, In Progress, Done).</summary>
        public string Status { get; set; }

        /// <summary>Issue type (e.g., Bug, Story, Task, Epic).</summary>
        public string IssueType { get; set; }

        /// <summary>Priority of the issue (e.g., Highest, High, Medium, Low, Lowest).</summary>
        public string Priority { get; set; }

        /// <summary>Name of the project this issue belongs to.</summary>
        public string ProjectName { get; set; }

        /// <summary>Key of the project this issue belongs to.</summary>
        public string ProjectKey { get; set; }

        /// <summary>Display name of the reporter.</summary>
        public string Reporter { get; set; }

        /// <summary>Display name of the assignee (null if unassigned).</summary>
        public string Assignee { get; set; }

        /// <summary>List of labels attached to the issue.</summary>
        public List<string> Labels { get; set; }

        /// <summary>Date and time when the issue was created (UTC).</summary>
        public DateTime? Created { get; set; }

        /// <summary>Date and time of the last update (UTC).</summary>
        public DateTime? Updated { get; set; }

        /// <summary>Due date of the issue (if set).</summary>
        public DateTime? DueDate { get; set; }
    }

    /// <summary>
    /// Standard error response envelope.
    /// </summary>
    public class ApiErrorResponse
    {
        /// <summary>HTTP status code.</summary>
        public int StatusCode { get; set; }

        /// <summary>Human-readable error message.</summary>
        public string Message { get; set; }

        /// <summary>Additional details, e.g., the original Jira error payload.</summary>
        public string Details { get; set; }
    }

    // -------------------------------------------------------------------------
    // Internal raw Jira REST API response shapes (used by JiraService)
    // -------------------------------------------------------------------------

    internal class JiraRawSearchResponse
    {
        [JsonProperty("total")]
        public int Total { get; set; }

        [JsonProperty("startAt")]
        public int StartAt { get; set; }

        [JsonProperty("maxResults")]
        public int MaxResults { get; set; }

        [JsonProperty("issues")]
        public List<JiraRawIssue> Issues { get; set; }
    }

    internal class JiraRawIssue
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("key")]
        public string Key { get; set; }

        [JsonProperty("self")]
        public string Self { get; set; }

        [JsonProperty("fields")]
        public JiraRawFields Fields { get; set; }
    }

    internal class JiraRawFields
    {
        [JsonProperty("summary")]
        public string Summary { get; set; }

        [JsonProperty("description")]
        public object Description { get; set; }   // Can be plain string or ADF object

        [JsonProperty("status")]
        public JiraRawNamedObject Status { get; set; }

        [JsonProperty("issuetype")]
        public JiraRawNamedObject IssueType { get; set; }

        [JsonProperty("priority")]
        public JiraRawNamedObject Priority { get; set; }

        [JsonProperty("project")]
        public JiraRawProject Project { get; set; }

        [JsonProperty("reporter")]
        public JiraRawUser Reporter { get; set; }

        [JsonProperty("assignee")]
        public JiraRawUser Assignee { get; set; }

        [JsonProperty("labels")]
        public List<string> Labels { get; set; }

        [JsonProperty("created")]
        public DateTime? Created { get; set; }

        [JsonProperty("updated")]
        public DateTime? Updated { get; set; }

        [JsonProperty("duedate")]
        public DateTime? DueDate { get; set; }
    }

    internal class JiraRawNamedObject
    {
        [JsonProperty("name")]
        public string Name { get; set; }
    }

    internal class JiraRawProject
    {
        [JsonProperty("key")]
        public string Key { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }
    }

    internal class JiraRawUser
    {
        [JsonProperty("displayName")]
        public string DisplayName { get; set; }

        [JsonProperty("emailAddress")]
        public string EmailAddress { get; set; }
    }
}
