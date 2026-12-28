using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyBGList;
using MyBGList.Constants;
using MyBGList.Models;
using MyBGList.Swagger;
using Serilog;
using Serilog.Sinks.MSSqlServer;
using Serilog.Events;

// WebApplication.CreateBuilder adds the default logging providers
// (Console, Debug, EventSource, and EventLog on Windows)
var builder = WebApplication.CreateBuilder(args);

// Remove all default providers, then add back only Console and Debug
builder.Logging
    .ClearProviders()
    // .AddSimpleConsole()
    .AddJsonConsole(options =>
    {
        options.TimestampFormat = "HH:mm";
        options.UseUtcTimestamp = true;
    })
    .AddDebug();
    // .AddApplicationInsights(
    //     telemetry => telemetry.ConnectionString = 
    //     builder.Configuration["Azure:ApplicationInsights:ConnectionString"],
    //     loggerOptions => {});

/*builder.Logging
    .ClearProviders()
    .AddSimpleConsole(options =>
    {
        options.SingleLine = true;
        options.TimestampFormat = "HH:mm:ss ";
        options.UseUtcTimestamp = true;
    })
    .AddDebug();*/

// builder.Services.AddApplicationInsightsTelemetry();
var fileTemplate = "{Timestamp:HH:mm:ss} [{Level:u3}] " +
        "[{MachineName} #{ThreadId} {ThreadName}] " +
        "{Message:lj}{NewLine}{Exception}";

builder.Host.UseSerilog((ctx, lc) => {
    lc.ReadFrom.Configuration(ctx.Configuration);
    lc.Enrich.WithMachineName();
    lc.Enrich.WithThreadId();
    lc.Enrich.WithThreadName();
    lc.WriteTo.File("Logs/log.txt", 
        outputTemplate:  //optional output template
        fileTemplate,
        rollingInterval: RollingInterval.Day);  // the length of time between new log files
    lc.WriteTo.File("Logs/errors.txt", 
        outputTemplate:
        fileTemplate,
        restrictedToMinimumLevel: LogEventLevel.Error,
        rollingInterval: RollingInterval.Day);
    lc.WriteTo.MSSqlServer(
        connectionString:
          ctx.Configuration.GetConnectionString("DefaultConnection"),
        sinkOptions: new MSSqlServerSinkOptions
        {
            TableName = "LogEvents",
            AutoCreateSqlTable = true
        },
        columnOptions: new ColumnOptions()
        {
            AdditionalColumns = new SqlColumn[]
            {
                new SqlColumn()
                {
                    ColumnName = "SourceContext",
                    PropertyName = "SourceContext",
                    DataType = System.Data.SqlDbType.NVarChar
                }
            }
        });
},
writeToProviders: true);

// Add services to the container.

//builder.Services.AddControllers();
builder.Services.AddControllers(options => {
    options.ModelBindingMessageProvider.SetValueIsInvalidAccessor(
        (x) => $"The value '{x}' is invalid.");
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(
        (x) => $"The field {x} must be a number.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
        (x, y) => $"The value '{x}' is not valid for {y}.");
    options.ModelBindingMessageProvider.SetMissingKeyOrValueAccessor(
        () => $"A value is required.");

    options.CacheProfiles.Add("NoCache",
        new CacheProfile() { NoStore = true });

    options.CacheProfiles.Add("Any-60", new CacheProfile()
    {
        Location = ResponseCacheLocation.Any,
        Duration = 60
    });
    
    options.CacheProfiles.Add("Client-120", new CacheProfile()
    {
        Location = ResponseCacheLocation.Client,
        Duration = 120
    });
});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));


// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen();
builder.Services.AddSwaggerGen(options => {
    options.ParameterFilter<SortColumnFilter>();
    options.ParameterFilter<SortOrderFilter>();
});

builder.Services.AddCors(options => {
    options.AddDefaultPolicy(cfg => {
        cfg.WithOrigins(builder.Configuration["AllowedOrigins"]);
        cfg.AllowAnyHeader();
        cfg.AllowAnyMethod();
    });
    options.AddPolicy(name: "AnyOrigin",
        cfg => {
            cfg.AllowAnyOrigin();
            cfg.AllowAnyHeader();
            cfg.AllowAnyMethod();
        });
    options.AddPolicy(name: "AnyOrigin_GetOnly",
        cfg => {
            cfg.AllowAnyOrigin();
            cfg.AllowAnyHeader();
            cfg.WithMethods("GET");     // or WithMethods(HttpMethods.Get)
        });
});

//Server Caching configuration
builder.Services.AddResponseCaching(options =>
{
    options.MaximumBodySize = 128 * 1024 * 1024;
    options.SizeLimit = 200 * 1024 * 1024;
    options.UseCaseSensitivePaths = true;
});

builder.Services.AddMemoryCache();

/*builder.Services.AddDistributedSqlServerCache(options =>
{
    options.ConnectionString =
        builder.Configuration.GetConnectionString("DefaultConnection");
    options.SchemaName = "dbo";
    options.TableName = "AppCache";
});*/
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration =
        builder.Configuration["Redis:ConnectionString"];
});


//builder.Services.Configure<ApiBehaviorOptions>(options =>
//options.SuppressModelStateInvalidFilter = true);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    //app.UseSwagger();
    //app.UseSwaggerUI();
}

if(app.Environment.IsStaging() || app.Environment.IsEnvironment("testing"))
{
    //app.UseSwagger();
    //app.UseSwaggerUI();
}

if (app.Configuration.GetValue<bool>("UseSwagger"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (app.Configuration.GetValue<bool>("UseDeveloperExceptionPage"))
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/error");
}

app.UseHttpsRedirection();

app.UseCors();

app.UseAuthorization();

app.UseResponseCaching();

//Custom Default cache middleware
/*app.Use((context, next) =>
{
    context.Response.Headers["cache-control"] = "no-cache, no-store";
    return next.Invoke();
});*/

//Custom Default cache middleware, strongly typed
app.Use((context, next) =>
{
    context.Response.GetTypedHeaders().CacheControl =
        new Microsoft.Net.Http.Headers.CacheControlHeaderValue()
        {  
            NoCache = true,
            NoStore = true
        };
    return next.Invoke();
});

//app.MapGet("/error", () => Results.Problem());

//app.MapGet("/error/test", () => { throw new Exception("test"); });

app.MapGet("/cache/test/1",
    [EnableCors("AnyOrigin")]
    (HttpContext context) =>
    {
        context.Response.Headers["cache-control"] = "no-cache, no-store";
        return Results.Ok();
    });

app.MapGet("/cache/test/2",
   [EnableCors("AnyOrigin")]
   (HttpContext context) =>
   {
       return Results.Ok();
   });

app.MapGet("/error",
    [EnableCors("AnyOrigin")]
    [ResponseCache(NoStore = true)]
    (HttpContext context) =>
    {
        var exceptionHandler = context.Features
            .Get<IExceptionHandlerPathFeature>();
        var error = exceptionHandler?.Error;

        var details = new ProblemDetails();
        details.Detail = error?.Message;
        details.Extensions["traceId"] =
            System.Diagnostics.Activity.Current?.Id
              ?? context.TraceIdentifier;

        switch (error)
        {
            case NotImplementedException:
                details.Type = "https://tools.ietf.org/html/rfc7231#section-6.6.2";
                details.Status = StatusCodes.Status501NotImplemented;
                break;
            case TimeoutException:
                details.Type = "https://tools.ietf.org/html/rfc7231#section-6.6.5";
                details.Status = StatusCodes.Status504GatewayTimeout;
                break;
            default:
                details.Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1";
                details.Status = StatusCodes.Status500InternalServerError;
                break;
        }

        app.Logger.LogError(CustomLogEvents.Error_Get, error,
            "An unhandled exception occurred. {errorMessage}", error?.Message);
        return Results.Problem(details);
    });

app.MapGet("/error/test/501",
    [EnableCors("AnyOrigin")]
    [ResponseCache(NoStore = true)] () =>
    { throw new NotImplementedException("test 501"); });

app.MapGet("/error/test/504",
    [EnableCors("AnyOrigin")]
    [ResponseCache(NoStore = true)] () =>
    { throw new TimeoutException("test 504"); });

app.MapGet("/error/test",
    [EnableCors("AnyOrigin")]
    [ResponseCache(NoStore = true)] () =>
    { throw new Exception("test"); });

app.MapGet("/cod/test",
      [EnableCors("AnyOrigin_GetOnly")]
      [ResponseCache(NoStore = true)] () =>
      Results.Text("<script>" +
        "window.alert('Your client supports JavaScript!" +
        "\\r\\n\\r\\n" +
        $"Server time (UTC): {DateTime.UtcNow.ToString("o")}" +
        "\\r\\n" +
        "Client time (UTC): ' + new Date().toISOString());" +
        "</script>" +
        "<noscript>Your client does not support JavaScript</noscript>",
        "text/html"));

//minimal API to replace the BoardGames controller
/*app.MapGet("/BoardGames", () => new[]
{
    new BoardGame() {
        Id = 1,
        Name = "Axis & Allies",
        Year = 1981
    },
    new BoardGame() {
        Id = 2,
        Name = "Citadels",
        Year = 2000
    },
    new BoardGame() {
        Id = 3,
        Name = "Transforming Mars",
        Year = 2016
    },
});*/

app.MapControllers();
//app.MapControllers()
//     .RequireCors("AnyOrigin");

app.Run();
