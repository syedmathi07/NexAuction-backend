using DotNetEnv;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Models;
using NexAuction.API.GraphQL;
using NexAuction.API.Middleware;
using NexAuction.API.WebSockets;
using NexAuction.Core.Entites;
using NexAuction.Core.Interfaces;
using NexAuction.Core.Validators;
using NexAuction.Extensions;
using NexAuction.Infrastructure.BackgroundServices;
using NexAuction.Infrastructure.Identity;
using NexAuction.Infrastructure.Logging;
using NexAuction.Infrastructure.Messaging;
using NexAuction.Infrastructure.Persistence;
using NexAuction.Infrastructure.Services;
using NexAuction.Worker.Consumers;
using System.Text;

DotNetEnv.Env.Load();  //build se pehle env file likhte 
var builder = WebApplication.CreateBuilder(args);

// --- A. CUSTOM IN-MEMORY LOGGING ---
//builder.Logging.ClearProviders();
builder.Logging.AddProvider(new InMemoryLoggerProvider());


builder.Configuration.AddEnvironmentVariables();

var connectionstring = Environment.GetEnvironmentVariable("dbcon");

builder.Services.AddAuthenticationCus(builder.Configuration);
builder.Services.AddRateLimitingCus(builder.Configuration);
//cors yahan register he 
builder.Services.AddCustomCORS(builder.Configuration);

builder.Services.AddMemoryCache();
builder.Services.AddGraphQLServer()
                .AddQueryType<Query>()
                .AddFiltering()
                .AddSorting();
// Add services to the container.
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi


builder.Services.AddFluentValidationAutoValidation(); // Automatic validation enable karta hai
builder.Services.AddValidatorsFromAssemblyContaining<RegisterDTOValidator>();
builder.Services.AddEndpointsApiExplorer();
// 1. Swagger Services Register karein
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "NexAuction API", Version = "v1" });

    // JWT Security Definition
    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "JWT Authentication",
        Description = "Enter JWT Bearer token only",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Id = JwtBearerDefaults.AuthenticationScheme,
            Type = ReferenceType.SecurityScheme
        }
    };

    c.AddSecurityDefinition(securityScheme.Reference.Id, securityScheme);

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, new string[] { } }
    });
});
//services:
builder.Services.AddScoped<IPasswordHasher,PasswordHasher>();
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IProductService, ProductService>();

builder.Services.AddSingleton<WebSocketHandler>();// Is service Singleton rakhna lazmi hai takay rooms/timers/sockets ki state loss na ho
// Singleton hona chahiye takay saare connected clients aik hi memory-store (ConcurrentDictionary) share karein.


builder.Services.AddDbContext<AppDbContext>(option => option.UseNpgsql(connectionstring,npgsqlOptionsAction=>
{//yeh line  exception khatam karege jo (Transient Failure aur TimeoutException) aapke OutboxPollerWorker mein is wajah se aa rahi hai kyunki
 //aapka Background Service database se connect nahi kar paa raha ya database respond karne mein bohat zyada waqt le raha hai.
    npgsqlOptionsAction.EnableRetryOnFailure(
        maxRetryCount: 5,
        maxRetryDelay: TimeSpan.FromSeconds(10),
        errorCodesToAdd: null);
    npgsqlOptionsAction.CommandTimeout(30); //agar server busy hua to query ko thora extra time ilega 
}));
//poller me db state change ke is lie adddbcontext ke baad lkhnanhe, AddHostedService hamesha AddDbContext ke baad likhte ehn
builder.Services.AddSingleton<IMessageBus, RabbitMQProducer>();// Message Producer (Singleton kyunki connection reuse karna hai)
builder.Services.AddHostedService<OutboxPollerWorker>();// Background Worker jo DB se Signal  dhoondega aur RabbitMQ (producer) pe bhejega
builder.Services.AddHostedService<AuctionEventConsumer>();// Consumers jo RabbitMQ se sunenge (Invoices/Notifications)

var app = builder.Build();

// 2. Swagger Middleware ko pipeline mein shamil karein
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "NexAuction API v1");
    });
}

app.UseMiddleware<LoggingMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();

app.UseRouting();
app.UseCors("frontend");
app.UseWebSockets(); //websocket enable kia he 

app.UseHttpsRedirection();

//app.UseMiddleware<CSRFMiddleware>();
app.UseMiddleware<WebSocketAuthMiddleware>(); //yeh websocket middleware authentication se pehle likhenge 
app.UseAuthentication();
app.UseMiddleware<RateLimitingMiddleware>(); 
app.UseAuthorization();

app.MapControllers(); //refresh token yahan se milta he q ke 
app.MapGraphQL();

app.Map("/ws/auction/{productId:guid}", async (HttpContext context, Guid productId,
    WebSocketHandler handler) =>
{
    if(context.WebSockets.IsWebSocketRequest) //agar user is endpoint pe jo request deraha he woh websocket ke nahi he to 429 dega 
    {
        await handler.HandleConnection(context, productId);  //yahan context ke value context.User = principle; he jo WebSocketAuthMiddleware me set ke the 
    }
    else
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
    }
});
app.Run();
