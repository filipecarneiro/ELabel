using ELabel.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Abstractions;

namespace ELabel.Middleware
{
    /// <summary>
    /// Where the admin answers: on every port, or only on the one of ELABEL_ADMIN_PORT.
    /// </summary>
    public sealed record AdminAccess(int? Port)
    {
        // The port of the connection, as the Host header is the client's to choose.
        public bool IsOpenTo(HttpContext context) => Port == null || context.Connection.LocalPort == Port;
    }

    /// <summary>
    /// Optionally moves the admin, its login and the system info page to a port of their own, to keep off the Internet.
    /// </summary>
    public static class AdminPortExtensions
    {
        /// <summary>Configuration key; the environment variable is ELABEL_ADMIN_PORT.</summary>
        public const string AdminPortKey = "ADMIN_PORT";

        private const string DefaultUrl = "http://localhost:5000";

        public static WebApplicationBuilder AddAdminPort(this WebApplicationBuilder builder)
        {
            int? port = ReadAdminPort(builder.Configuration);

            if (port != null)
                Listen(builder.Configuration, port.Value);

            builder.Services.AddSingleton(new AdminAccess(port));
            return builder;
        }

        public static int? ReadAdminPort(IConfiguration configuration)
        {
            string? value = configuration[AdminPortKey];
            if (string.IsNullOrWhiteSpace(value))
                return null;

            if (!ushort.TryParse(value, out ushort port) || port == 0)
                throw new InvalidOperationException("ELABEL_ADMIN_PORT must be a port number from 1 to 65535.");

            if (PublicUrl.Read(configuration) == null)
                throw new InvalidOperationException("ELABEL_ADMIN_PORT also needs ELABEL_PUBLIC_URL: without it, the QR codes would carry the address of the admin.");

            if (PublicPorts(configuration).Contains(port))
                throw new InvalidOperationException($"ELABEL_ADMIN_PORT must differ from the public port: the app already listens on {port}.");

            return port;
        }

        /// <summary>
        /// Adds the admin port to the addresses the app already listens on.
        /// </summary>
        public static void Listen(IConfiguration configuration, int port)
        {
            string? urls = configuration[WebHostDefaults.ServerUrlsKey];
            string? httpPorts = configuration[WebHostDefaults.HttpPortsKey];

            // Kestrel ignores the port lists when there are URLs, and its default address when there is either.
            if (string.IsNullOrWhiteSpace(urls) && !string.IsNullOrWhiteSpace(httpPorts))
                configuration[WebHostDefaults.HttpPortsKey] = $"{httpPorts};{port}";
            else if (string.IsNullOrWhiteSpace(urls) && !string.IsNullOrWhiteSpace(configuration[WebHostDefaults.HttpsPortsKey]))
                configuration[WebHostDefaults.HttpPortsKey] = port.ToString();
            else
                configuration[WebHostDefaults.ServerUrlsKey] = $"{(string.IsNullOrWhiteSpace(urls) ? DefaultUrl : urls)};http://*:{port}";
        }

        /// <summary>
        /// Answers 404 to the admin outside its port. Goes after UseRouting, which finds the endpoint however the URL is written.
        /// </summary>
        public static IApplicationBuilder UseAdminPort(this IApplicationBuilder app)
        {
            AdminAccess access = app.ApplicationServices.GetRequiredService<AdminAccess>();
            if (access.Port == null)
                return app;

            ILogger logger = app.ApplicationServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AdminPortExtensions));
            logger.LogInformation("The admin answers only on port {AdminPort}", access.Port);

            return app.Use(async (context, next) =>
            {
                if (access.IsOpenTo(context) || context.GetEndpoint() is not Endpoint endpoint || IsPublic(endpoint))
                {
                    await next(context);
                    return;
                }

                logger.LogInformation("Request to the admin from {ClientAddress} refused on port {Port}", context.Connection.RemoteIpAddress, context.Connection.LocalPort);
                context.Response.StatusCode = StatusCodes.Status404NotFound;
            });
        }

        /// <summary>
        /// Public is what anyone may open outside an area, so a new page is off the public port when its author forgets.
        /// </summary>
        public static bool IsPublic(Endpoint endpoint)
        {
            string? area = null;
            endpoint.Metadata.GetMetadata<ActionDescriptor>()?.RouteValues.TryGetValue("area", out area);

            return string.IsNullOrEmpty(area) && endpoint.Metadata.GetMetadata<IAllowAnonymous>() != null;
        }

        private static IEnumerable<int> PublicPorts(IConfiguration configuration)
        {
            const StringSplitOptions Clean = StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;

            string? urls = configuration[WebHostDefaults.ServerUrlsKey];
            if (!string.IsNullOrWhiteSpace(urls))
                return urls.Split(';', Clean).Select(url => BindingAddress.Parse(url).Port);

            string ports = $"{configuration[WebHostDefaults.HttpPortsKey]};{configuration[WebHostDefaults.HttpsPortsKey]}";
            return ports.Split(';', Clean).Select(int.Parse).DefaultIfEmpty(BindingAddress.Parse(DefaultUrl).Port);
        }
    }
}
