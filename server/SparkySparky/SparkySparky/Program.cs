using SparkySparky.Services;
using SparkySparky.DTOs;
using SparkySparky.Models;
using MongoDB.Driver;
using MetalLimb;
using TheThirdEye;
using SozinComet.Models;
using SozinComet.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.Configure<NeedleOptions>(builder.Configuration.GetSection("Needle"));

var mongoConnectionString = builder.Configuration["MongoDb:ConnectionString"]
    ?? throw new InvalidOperationException(
        "MongoDb:ConnectionString is missing.");

builder.Services.AddSingleton<IMongoClient>(
    new MongoClient(mongoConnectionString));
builder.Services.AddSingleton<IMongoHealthChecker, MongoHealthChecker>();

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "Frontend",
        policy =>
        {
            policy
                .SetIsOriginAllowed(origin =>
                    Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                    && uri.IsLoopback
                    && (uri.Scheme == Uri.UriSchemeHttp
                        || uri.Scheme == Uri.UriSchemeHttps))
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
});

builder.Services.AddSingleton<IPolygonService, PolygonService>();
builder.Services.AddSingleton<IMapObjectService, MapObjectService>();
builder.Services.AddSingleton<INeedleService, NeedleService>();
builder.Services.AddSingleton<IFullMetalFingerMock, FullMetalFingerMock>();
builder.Services.AddSingleton<IMetalLimbService, MetalLimbService>();
builder.Services.AddSingleton(AgentTeamOptions.CreateDefault());
builder.Services.AddSingleton<IAgenticTeamPolicy, AgenticTeamPolicy>();
builder.Services.AddSingleton<IAgenticTeamPromptBuilder, AgenticTeamPromptBuilder>();
builder.Services.AddSingleton<ILocalAgentExecutor, OllamaAgentExecutor>();
builder.Services.AddSingleton<IAgenticTeamRuntime, AgenticTeamRuntime>();
builder.Services.AddSingleton(AgentToolHarnessOptions.CreateDefault());
builder.Services.AddSingleton<IAgentToolApprovalVerifier, DenyAgentToolApprovalVerifier>();
builder.Services.AddSingleton<IAgentTeamCollaborationStore, InMemoryAgentTeamCollaborationStore>();
builder.Services.AddSingleton<IAgentToolHandler, AgentTeamMessageToolHandler>();
builder.Services.AddSingleton<IAgentToolHandler, AgentTeamDelegationToolHandler>();
builder.Services.AddSingleton<IAgentToolHandler, AgentTeamAlertToolHandler>();
builder.Services.AddSingleton<IAgentToolHandler, AgentTeamInboxToolHandler>();
builder.Services.AddSingleton<IAgenticTeamToolHarness, AgenticTeamToolHarness>();
builder.Services.AddScoped<IAgenticTeamService, AgenticTeamService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

//app.UseHttpsRedirection();

app.UseCors("Frontend");
app.MapControllers();

app.Run();

public partial class Program { }
