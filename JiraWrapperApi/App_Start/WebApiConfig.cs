using System.Web.Http;
using System.Net.Http.Headers;
using JiraWrapperApi.Filters;

namespace JiraWrapperApi
{
    public static class WebApiConfig
    {
        public static void Register(HttpConfiguration config)
        {
            // Enable attribute-based routing
            config.MapHttpAttributeRoutes();

            // Conventional route fallback
            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );

            // Return JSON by default
            config.Formatters.JsonFormatter.SupportedMediaTypes
                .Add(new MediaTypeHeaderValue("text/html"));

            // Register the API key authentication filter globally
            config.Filters.Add(new ApiKeyAuthFilter());
        }
    }
}
