using System.Configuration;
using System.Net;
using System.Net.Http;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;

namespace JiraWrapperApi.Filters
{
    /// <summary>
    /// Action filter that enforces API key authentication via the X-Api-Key request header.
    /// The expected key is read from the ApiKey app setting in Web.config.
    /// </summary>
    public class ApiKeyAuthFilter : ActionFilterAttribute
    {
        private const string ApiKeyHeaderName = "X-Api-Key";

        public override void OnActionExecuting(HttpActionContext actionContext)
        {
            var expectedKey = ConfigurationManager.AppSettings["ApiKey"];

            // If no key is configured, skip enforcement (useful in development)
            if (string.IsNullOrWhiteSpace(expectedKey))
            {
                base.OnActionExecuting(actionContext);
                return;
            }

            // Check for the header
            if (!actionContext.Request.Headers.TryGetValues(ApiKeyHeaderName, out var values))
            {
                actionContext.Response = actionContext.Request.CreateResponse(
                    HttpStatusCode.Unauthorized,
                    new { StatusCode = 401, Message = $"Missing required header: {ApiKeyHeaderName}" });
                return;
            }

            var providedKey = System.Linq.Enumerable.FirstOrDefault(values);
            if (providedKey != expectedKey)
            {
                actionContext.Response = actionContext.Request.CreateResponse(
                    HttpStatusCode.Forbidden,
                    new { StatusCode = 403, Message = "Invalid API key." });
                return;
            }

            base.OnActionExecuting(actionContext);
        }
    }
}
