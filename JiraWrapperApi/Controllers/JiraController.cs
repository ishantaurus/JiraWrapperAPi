using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Http;
using JiraWrapperApi.Models;
using JiraWrapperApi.Services;

namespace JiraWrapperApi.Controllers
{
    /// <summary>
    /// Wrapper controller for the Jira REST API.
    /// All endpoints require the <c>X-Api-Key</c> header for authentication.
    /// </summary>
    [RoutePrefix("api/jira")]
    public class JiraController : ApiController
    {
        // ------------------------------------------------------------------
        // GET /api/jira/issues/{issueKey}
        // ------------------------------------------------------------------

        /// <summary>
        /// Retrieves a single Jira issue by its key.
        /// </summary>
        /// <param name="issueKey">
        /// The Jira issue key in the format PROJECT-NUMBER (e.g., MYPROJ-42).
        /// </param>
        /// <returns>A <see cref="JiraIssue"/> object with full issue details.</returns>
        /// <response code="200">Issue found and returned.</response>
        /// <response code="400">Invalid or missing issue key.</response>
        /// <response code="401">Missing X-Api-Key header.</response>
        /// <response code="403">Invalid X-Api-Key.</response>
        /// <response code="404">Issue not found in Jira.</response>
        /// <response code="502">Jira API returned an error.</response>
        [HttpGet]
        [Route("issues/{issueKey}")]
        public async Task<IHttpActionResult> GetIssue(string issueKey)
        {
            if (string.IsNullOrWhiteSpace(issueKey))
                return BadRequest("Issue key is required.");

            using (var service = new JiraService())
            {
                try
                {
                    var issue = await service.GetIssueAsync(issueKey);
                    return Ok(issue);
                }
                catch (JiraApiException ex) when (ex.StatusCode == 404)
                {
                    return NotFound();
                }
                catch (JiraApiException ex)
                {
                    return ResponseMessage(Request.CreateResponse(
                        HttpStatusCode.BadGateway,
                        new ApiErrorResponse
                        {
                            StatusCode = 502,
                            Message = ex.Message,
                            Details = ex.Details
                        }));
                }
                catch (InvalidOperationException ex)
                {
                    return ResponseMessage(Request.CreateResponse(
                        HttpStatusCode.InternalServerError,
                        new ApiErrorResponse { StatusCode = 500, Message = ex.Message }));
                }
            }
        }

        // ------------------------------------------------------------------
        // GET /api/jira/issues/search
        // ------------------------------------------------------------------

        /// <summary>
        /// Searches for Jira issues using a JQL query.
        /// </summary>
        /// <param name="jql">
        /// JQL query string, e.g. <c>project = MYPROJ AND status = "In Progress"</c>.
        /// </param>
        /// <param name="maxResults">
        /// Maximum number of results per page (1–100). Defaults to 50.
        /// </param>
        /// <param name="startAt">
        /// Zero-based offset for pagination. Defaults to 0.
        /// </param>
        /// <param name="fields">
        /// Optional comma-separated list of field names to include.
        /// Example: <c>summary,status,assignee</c>.
        /// </param>
        /// <returns>A paginated <see cref="JiraSearchResponse"/> containing matching issues.</returns>
        /// <response code="200">Search completed successfully.</response>
        /// <response code="400">Missing or invalid JQL query.</response>
        /// <response code="401">Missing X-Api-Key header.</response>
        /// <response code="403">Invalid X-Api-Key.</response>
        /// <response code="502">Jira API returned an error.</response>
        [HttpGet]
        [Route("issues/search")]
        public async Task<IHttpActionResult> SearchIssues(
            [FromUri] string jql,
            [FromUri] int maxResults = 50,
            [FromUri] int startAt = 0,
            [FromUri] string fields = null)
        {
            if (string.IsNullOrWhiteSpace(jql))
                return BadRequest("The 'jql' query parameter is required.");

            var searchRequest = new JiraSearchRequest
            {
                Jql = jql,
                MaxResults = maxResults,
                StartAt = startAt,
                Fields = fields
            };

            using (var service = new JiraService())
            {
                try
                {
                    var result = await service.SearchIssuesAsync(searchRequest);
                    return Ok(result);
                }
                catch (JiraApiException ex)
                {
                    return ResponseMessage(Request.CreateResponse(
                        HttpStatusCode.BadGateway,
                        new ApiErrorResponse
                        {
                            StatusCode = 502,
                            Message = ex.Message,
                            Details = ex.Details
                        }));
                }
                catch (InvalidOperationException ex)
                {
                    return ResponseMessage(Request.CreateResponse(
                        HttpStatusCode.InternalServerError,
                        new ApiErrorResponse { StatusCode = 500, Message = ex.Message }));
                }
            }
        }

        // ------------------------------------------------------------------
        // GET /api/jira/projects/{projectKey}/issues
        // ------------------------------------------------------------------

        /// <summary>
        /// Retrieves all issues belonging to a specific Jira project.
        /// </summary>
        /// <param name="projectKey">
        /// The Jira project key (e.g., <c>MYPROJ</c>).
        /// </param>
        /// <param name="additionalJql">
        /// Optional JQL fragment appended to the project filter.
        /// Example: <c>status = "In Progress"</c> or <c>assignee = currentUser()</c>.
        /// </param>
        /// <param name="maxResults">Maximum number of results per page (1–100). Defaults to 50.</param>
        /// <param name="startAt">Zero-based offset for pagination. Defaults to 0.</param>
        /// <returns>A paginated <see cref="JiraSearchResponse"/> of issues in the project.</returns>
        /// <response code="200">Issues returned successfully.</response>
        /// <response code="400">Missing or invalid project key.</response>
        /// <response code="401">Missing X-Api-Key header.</response>
        /// <response code="403">Invalid X-Api-Key.</response>
        /// <response code="502">Jira API returned an error.</response>
        [HttpGet]
        [Route("projects/{projectKey}/issues")]
        public async Task<IHttpActionResult> GetProjectIssues(
            string projectKey,
            [FromUri] string additionalJql = null,
            [FromUri] int maxResults = 50,
            [FromUri] int startAt = 0)
        {
            if (string.IsNullOrWhiteSpace(projectKey))
                return BadRequest("Project key is required.");

            using (var service = new JiraService())
            {
                try
                {
                    var result = await service.GetProjectIssuesAsync(
                        projectKey, additionalJql, maxResults, startAt);
                    return Ok(result);
                }
                catch (JiraApiException ex)
                {
                    return ResponseMessage(Request.CreateResponse(
                        HttpStatusCode.BadGateway,
                        new ApiErrorResponse
                        {
                            StatusCode = 502,
                            Message = ex.Message,
                            Details = ex.Details
                        }));
                }
                catch (InvalidOperationException ex)
                {
                    return ResponseMessage(Request.CreateResponse(
                        HttpStatusCode.InternalServerError,
                        new ApiErrorResponse { StatusCode = 500, Message = ex.Message }));
                }
            }
        }
    }
}
