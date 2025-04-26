using Infrastructure.Context;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using DigitalDefender.Frontend.Helpers;
using DigitalDefender.Application.Logging;
using DigitalDefender.Application.Services;
using DigitalDefender.Infrastructure;
using DigitalDefender.Infrastructure.Core;
using Microsoft.AspNetCore.Http;
using static MongoDB.Libmongocrypt.CryptContext;
using static System.Formats.Asn1.AsnWriter;
using DigitalDefender.Application;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Http.Features;
using DigitalDefender.Frontend.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.HttpOverrides;
using System.IO;

namespace DigitalDefender.Frontend
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            ConfigurationManager configuration = builder.Configuration;

            // Configure Kestrel for HTTP only - Nginx will handle HTTPS
            builder.WebHost.ConfigureKestrel(serverOptions =>
            {
                // Listen on HTTP port
                serverOptions.ListenAnyIP(80);
                Console.WriteLine("Configured to run in HTTP mode behind Nginx");
            });

            builder.Services.Configure<RegexSetting>(builder.Configuration.GetSection("Regex"));

            builder.Services.AddControllers(); // Add support for API controllers
            builder.Services.AddEndpointsApiExplorer();

            // Configure forwarded headers for Nginx reverse proxy
            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | 
                                         ForwardedHeaders.XForwardedProto | 
                                         ForwardedHeaders.XForwardedHost;
                // Allow trusted networks - since only Nginx will communicate with the app
                options.KnownNetworks.Clear();
                options.KnownProxies.Clear();
            });

            // Add services to the container.
            builder.Services.AddControllersWithViews();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromHours(365);
                options.IOTimeout = TimeSpan.FromHours(365);
            });
            builder.Services.AddScoped<MongoUrl>(x =>
            {
                string connectionString = configuration.GetConnectionString(nameof(DigitalDefenderDBContext));
                return new MongoUrl(connectionString);
            });
            builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
            builder.Services.AddScoped<IMongoClient, MongoClient>();
            builder.Services.AddScoped<IMongoContext, DigitalDefenderDBContext>();
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork<DigitalDefenderDBContext>>(service =>
            {
                DigitalDefenderDBContext context = (DigitalDefenderDBContext)service.GetRequiredService<IMongoContext>();
                return new UnitOfWork<DigitalDefenderDBContext>(context);
            });
            builder.Services.AddScoped<ILogEngine, LogEngine>();
            builder.Services.AddScoped<IPasswordService, PasswordService>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IPostService, PostService>();
            builder.Services.AddScoped<IStorageService, StorageService>();
            builder.Services.AddScoped<IMediaService, MediaService>();
            builder.Services.AddScoped<IActivityService, ActivityService>();
            builder.Services.AddScoped<IDataHelper, DataHelper>();
            builder.Services.AddScoped<ISessionHelper, SessionHelper>();
            builder.Services.AddScoped<IViewHelper, ViewHelper>();
            builder.Services.AddScoped<ISocialEmbedHelper, SocialEmbedHelper>();
            builder.Services.AddScoped<ISocialUrlValidator, SocialUrlValidator>();
            builder.Services.AddSingleton<IMemoryCache, MemoryCache>();
            builder.Services.AddSingleton<ICache, InMemoryCache>();
            builder.Services.Configure<KestrelServerOptions>(options =>
            {
                options.Limits.MaxRequestBodySize = 2147483648;
            });
            builder.Services.Configure<IISServerOptions>(options =>
            {
                options.MaxRequestBodySize = 2147483648;
            });
            builder.Services.Configure<FormOptions>(options =>
            {
                options.ValueLengthLimit = int.MaxValue;
                options.MultipartBodyLengthLimit = int.MaxValue;
                options.MultipartHeadersLengthLimit = int.MaxValue;
            });

            var app = builder.Build();

            await app.SeedData((scope) => {
                StorageService storageService = (StorageService)scope.ServiceProvider.GetRequiredService<IStorageService>();
                return storageService.StorageDirectory;
            });

            // Apply forwarded headers early in the pipeline
            app.UseForwardedHeaders();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseStatusCodePagesWithReExecute("/Home/Error", "?statusCode={0}");
                // Removed HSTS since Nginx will handle HTTPS
            }

            // No HTTPS redirection needed since Nginx handles that
            
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();
            app.UseSession();
            app.UseAntiforgery();

            app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Use(async (context, next) =>
            {
                await next();
                /*if (context.Response.StatusCode == 404)
                {
                    //context.Request.Path = "/Home";
                    context.Response.Redirect(context.Request.PathBase + "/Home", permanent: true);
                    await next();
                }*/
            });

            app.Run();
        }
    }
}
