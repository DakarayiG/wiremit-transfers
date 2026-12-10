using Npgsql;
using Wiremit.Transfers.Core;
using Wiremit.Transfers.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();   // errors are returned as RFC 9457 ProblemDetails JSON
builder.Services.AddOpenApi();          // API description at /openapi/v1.json

// One shared connection pool for the whole app. The connection string comes from configuration,
// which reads the ConnectionStrings__Default environment variable (set by docker compose).
builder.Services.AddSingleton(services =>
{
    var connectionString = services.GetRequiredService<IConfiguration>().GetConnectionString("Default");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Connection string 'Default' is missing. Set the ConnectionStrings__Default environment variable.");
    }
    return NpgsqlDataSource.Create(connectionString);
});

// Dependency injection: "when a class asks for ICustomerRepository, give it a CustomerRepository".
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IRecipientRepository, RecipientRepository>();
builder.Services.AddScoped<ITransferRepository, TransferRepository>();
builder.Services.AddScoped<IDatabaseHealth, DatabaseHealth>();
builder.Services.AddScoped<TransferService>();

var app = builder.Build();

// Fail at startup, not on the first request, if the connection string is missing.
app.Services.GetRequiredService<NpgsqlDataSource>();

app.UseExceptionHandler();   // unexpected errors become a 500 ProblemDetails without leaking a stack trace
app.UseStatusCodePages();    // unknown routes get a ProblemDetails 404 body too

app.MapOpenApi();
app.MapControllers();

app.Run();

// Lets the integration tests start this app in memory with WebApplicationFactory<Program>.
public partial class Program;