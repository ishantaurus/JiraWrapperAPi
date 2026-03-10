using System.Web.Http;
using Swashbuckle.Application;
using System;
using System.IO;
using System.Reflection;

namespace JiraWrapperApi
{
    public class SwaggerConfig
    {
        public static void Register(HttpConfiguration config)
        {
            config.EnableSwagger(c =>
            {
                c.SingleApiVersion("v1", "Jira Wrapper API")
                    .Description(
                        "A .NET 4.8 REST API wrapper around the Jira REST API. " +
                        "Provides simplified endpoints for retrieving Jira issues/tickets. " +
                        "All requests require an X-Api-Key header for authentication.")
                    .Contact(x => x
                        .Name("Your Team Name")
                        .Email("your-team@example.com"))
                    .License(x => x
                        .Name("MIT"));

                // Include XML comments for Swagger documentation
                var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bin", xmlFile);
                if (File.Exists(xmlPath))
                {
                    c.IncludeXmlComments(xmlPath);
                }

                // Describe the X-Api-Key header requirement in Swagger UI
                c.ApiKey("X-Api-Key")
                    .Description("API Key for accessing the Jira Wrapper API")
                    .Name("X-Api-Key")
                    .In("header");
            })
            .EnableSwaggerUi(u =>
            {
                u.EnableApiKeySupport("X-Api-Key", "header");
                u.DocumentTitle("Jira Wrapper API - Swagger UI");
            });
        }
    }
}
