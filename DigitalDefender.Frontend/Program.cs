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
using Amazon.S3;
using Amazon.Extensions.NETCore.Setup;
using Amazon.Runtime;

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
                serverOptions.ListenAnyIP(8080);
                Console.WriteLine("Configured to run in HTTP mode on port 8080");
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
            
            // Configure AWS S3 with proper credentials and debugging
            Console.WriteLine("[AWS DEBUG] Configuring AWS S3...");
            
            var awsOptions = new AWSOptions
            {
                Region = Amazon.RegionEndpoint.GetBySystemName(configuration["S3:Region"] ?? "eu-north-1")
            };
            
            Console.WriteLine($"[AWS DEBUG] Region: {awsOptions.Region}");
            
            // Try to get credentials from configuration first
            var accessKey = configuration["AWS:AccessKey"];
            var secretKey = configuration["AWS:SecretKey"];
            var profile = configuration["AWS:Profile"];
            
            if (!string.IsNullOrEmpty(accessKey) && !string.IsNullOrEmpty(secretKey))
            {
                awsOptions.Credentials = new BasicAWSCredentials(accessKey, secretKey);
                Console.WriteLine("[AWS DEBUG] Using configured AWS credentials from appsettings");
            }
            else if (!string.IsNullOrEmpty(profile))
            {
                awsOptions.Profile = profile;
                Console.WriteLine($"[AWS DEBUG] Using AWS profile: {profile}");
            }
            else
            {
                Console.WriteLine("[AWS DEBUG] Using default credential chain:");
                Console.WriteLine("[AWS DEBUG] - Environment variables (AWS_ACCESS_KEY_ID, AWS_SECRET_ACCESS_KEY)");
                Console.WriteLine("[AWS DEBUG] - ~/.aws/credentials file");
                Console.WriteLine("[AWS DEBUG] - IAM roles (if running on EC2)");
            }
            
            builder.Services.AddAWSService<IAmazonS3>();
            builder.Services.AddDefaultAWSOptions(awsOptions);
            
            // Use S3 Storage Service exclusively
            builder.Services.AddScoped<IStorageService, S3StorageService>();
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
                IStorageService storageService = scope.ServiceProvider.GetRequiredService<IStorageService>();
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
