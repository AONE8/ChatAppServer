using ChatAppServer.Data;
using ChatAppServer.HubFilters;
using ChatAppServer.Hubs;
using ChatAppServer.Middlewares;
using ChatAppServer.RouteConstraints;
using ChatAppServer.Services.AuthService;
using ChatAppServer.Services.ChatService;
using ChatAppServer.Services.FileService;
using ChatAppServer.Services.GroupService;
using ChatAppServer.Services.MemoryDbService;
using ChatAppServer.Services.MessageService;
using ChatAppServer.Services.TranslatorService;
using ChatAppServer.Services.UserPresenceService;
using ChatAppServer.Services.UserService;
using ChatAppServer.Settings;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.Text;
using CloudinaryDotNet;

var builder = WebApplication.CreateBuilder(args);

var mongoSettings = builder.Configuration.GetSection("MongoDbSettings").Get<MongoDbSettings>()!;
var frontendDomain = builder.Configuration.GetSection("Frontend").GetValue<string>("Domain")!;
var cloudinarySettings = builder.Configuration.GetSection("CloudinarySettings");

var cloudinaryAccount = new Account(
  cloudinarySettings.GetValue<string>("CloudName"),
  cloudinarySettings.GetValue<string>("ApiKey"),
  cloudinarySettings.GetValue<string>("ApiSecret")
);

var cloudinary = new Cloudinary(cloudinaryAccount);


builder.Services.AddControllers()
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

builder.Services.PostConfigure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray()
            );

        var errorResponse = new
        {
            Message = "Invalid data",
            Details = errors
        };

        var internalServerErrorResult = new ObjectResult(errorResponse)
        {
            StatusCode = StatusCodes.Status500InternalServerError
        };

        return internalServerErrorResult;
    };

    options.SuppressModelStateInvalidFilter = false;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.Configure<RouteOptions>(options =>
{
    options.ConstraintMap.Add("objectId", typeof(ObjectIdContstraint));
});
builder.Services.AddValidatorsFromAssemblyContaining<ChatHub>();
builder.Services.AddSingleton<ValidationHubFilter>();
builder.Services.AddSignalR()
    .AddHubOptions<ChatHub>(options => options.AddFilter<ValidationHubFilter>());

builder.Services.AddDbContext<ChatAppDbContext>(opt => opt.UseMongoDB(mongoSettings.ConnectionString, mongoSettings.DatabaseName));
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        builder =>
        {
            builder.WithOrigins(frontendDomain)
                   .AllowAnyMethod()
                   .AllowAnyHeader()
                   .AllowCredentials();
        });
});

string? tokenKeyString = builder.Configuration.GetSection("JwtSettings:Token").Value;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];

                if (!string.IsNullOrEmpty(accessToken) &&
                    context.HttpContext.Request.Path.StartsWithSegments("/Hubs/Chat"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                    tokenKeyString ?? ""
                )),
            ValidateIssuer = false,
            ValidateAudience = false
        };
    });

builder.Services.AddSingleton(cloudinary);
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddScoped<IMessageService, MessageService>();
builder.Services.AddScoped<ITranslatorService, TranslatorService>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<IGroupService, GroupService>();
builder.Services.AddSingleton<ConnectionDictionary>();
builder.Services.AddSingleton<UserPresenceDb>();
builder.Services.AddScoped<IMemoryDbService, MemoryDbService>();
builder.Services.AddScoped<IUserPresenceService, UserPresenceService>();
builder.Services.AddTransient<ExceptionHandlingMiddleware>();

Log.Logger = new LoggerConfiguration().ReadFrom.Configuration(builder.Configuration).CreateLogger();

builder.Host.UseSerilog();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();

    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        var exception = httpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
        if (exception != null)
        {
            diagnosticContext.Set("Exception", exception.ToString());
        }
    };
});

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseCors("AllowFrontend");

app.UseAuthentication();

app.UseAuthorization();

app.MapGet("/health", () => "Health check passed!");

app.MapPost("/test/file-upload", async (IFormFile? file, IFileService fileService) =>
{
    if (file is null || file.Length == 0)
        return Results.BadRequest(new { Message = "File is required" });

    var imageUrl = await fileService.UploadImageAsync(file);

    return string.IsNullOrWhiteSpace(imageUrl)
        ? Results.BadRequest(new { Message = "File upload failed" })
        : Results.Ok(new { Url = imageUrl });
}).DisableAntiforgery();

app.MapControllers();

app.MapHub<ChatHub>("/Hubs/Chat").RequireCors("AllowFrontend");

app.Run();
