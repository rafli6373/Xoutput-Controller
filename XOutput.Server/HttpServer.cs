using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using XOutput.Configuration;
using XOutput.DependencyInjection;

namespace XOutput
{
    public class HttpServer
    {
        private static readonly ILogger logger = LogManager.GetCurrentClassLogger();
        private readonly ServerConfig config;

        [ResolverMethod]
        public HttpServer(ConfigurationManager configurationManager) {
            config = configurationManager.Load(() => new ServerConfig {
                Urls = new List<string> { "*:8000" },
            });
            logger.Info($"Server config loaded with urls: {string.Join(", ", config.Urls)}");
        }

        public void Run() {
            var normalizedUrls = (config.Urls ?? new List<string>())
                .Where(url => !string.IsNullOrWhiteSpace(url))
                .Select(url => url.Contains("://") ? url : "http://" + url)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (normalizedUrls.Length == 0)
            {
                normalizedUrls = new[] { "http://*:8000" };
            }
            using var host = Host.CreateDefaultBuilder(Array.Empty<string>())
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseUrls(normalizedUrls);
                    webBuilder.UseStartup<Startup>();
                })
                .Build();
            host.Run();
        }
    }
}
