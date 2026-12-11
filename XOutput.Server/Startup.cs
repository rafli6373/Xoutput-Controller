using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using System;
using System.IO;
using System.Threading;
using XOutput.DependencyInjection;
using XOutput.Websocket;

namespace XOutput
{
    public class Startup
    {
        private readonly ApplicationContext applicationContext;
        private readonly WebSocketService webSocketService;

        public Startup()
        {
            applicationContext = ApplicationContext.Global;
            webSocketService = applicationContext.Resolve<WebSocketService>();
        }

        public void ConfigureServices(IServiceCollection services)
        {
            applicationContext.ResolveAll<Controller>().ForEach(c => services.AddSingleton(c.GetType(), c));
            services.AddSwaggerGen();
            services.AddMvc().AddControllersAsServices();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            var contentRoot = Directory.GetCurrentDirectory();
            var baseDirWebRoot = Path.Join(AppContext.BaseDirectory, "webapp");
            var cwdWebRoot = Path.Join(contentRoot, "webapp");
            var webRoot = File.Exists(Path.Join(baseDirWebRoot, "index.html")) ? baseDirWebRoot : cwdWebRoot;
            if (!Directory.Exists(webRoot))
            {
                Directory.CreateDirectory(webRoot);
            }

            env.ContentRootPath = contentRoot;
            env.ContentRootFileProvider = new PhysicalFileProvider(contentRoot);
            env.WebRootPath = webRoot;
            env.WebRootFileProvider = new PhysicalFileProvider(webRoot);

            app.UseRouting();
            RegisterWebsocket(app);
            app.UseFileServer(new FileServerOptions
            {
                FileProvider = env.WebRootFileProvider,
                EnableDirectoryBrowsing = false,
            });

            app.UseSwagger();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapFallback(async context =>
                {
                    var reqPath = context.Request.Path.Value ?? string.Empty;
                    if (reqPath.StartsWith("/api", StringComparison.OrdinalIgnoreCase) ||
                        reqPath.StartsWith("/websocket", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Response.StatusCode = 404;
                        return;
                    }
                    var indexPath = Path.Join(webRoot, "index.html");
                    if (File.Exists(indexPath))
                    {
                        context.Response.ContentType = "text/html; charset=utf-8";
                        await Microsoft.AspNetCore.Http.SendFileResponseExtensions.SendFileAsync(context.Response, indexPath);
                        return;
                    }
                    context.Response.StatusCode = 404;
                });
            });
        }

        private void RegisterWebsocket(IApplicationBuilder app)
        {
            app.UseWebSockets(new WebSocketOptions()
            {
                KeepAliveInterval = TimeSpan.FromSeconds(300),
            });
            app.Use(async (context, next) =>
            {
                if (context.WebSockets.IsWebSocketRequest)
                {
                    await webSocketService.HandleWebSocketAsync(context, context.RequestAborted);
                }
                else
                {
                    await next();
                }

            });
        }
    }
}
