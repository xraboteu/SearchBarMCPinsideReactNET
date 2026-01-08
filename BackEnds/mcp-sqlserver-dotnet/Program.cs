using Mcp.SqlServer.Models;
using Mcp.SqlServer.Services;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseCors();

// Configuration
var sqlServer = Environment.GetEnvironmentVariable("SQL_SERVER") ?? "localhost";
var sqlPort = Environment.GetEnvironmentVariable("SQL_PORT") ?? "1433";
var sqlDatabase = Environment.GetEnvironmentVariable("SQL_DATABASE") ?? "AdventureWorks2022";
var sqlUser = Environment.GetEnvironmentVariable("SQL_USER") ?? "mcp_ro";
var sqlPassword = Environment.GetEnvironmentVariable("SQL_PASSWORD") ?? "ReadOnly@Pass123";

var connectionString = $"Server={sqlServer},{sqlPort};Database={sqlDatabase};User Id={sqlUser};Password={sqlPassword};TrustServerCertificate=True;Connection Timeout=10;Command Timeout=10;";

var queryValidator = new QueryValidator();

// GET /health - Healthcheck avec vérification de connexion SQL
app.MapGet("/health", async Task<IResult> () =>
{
    try
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT 1", connection);
        await command.ExecuteScalarAsync();
        return Results.Ok(new { status = "ok", database = sqlDatabase });
    }
    catch (Exception ex)
    {
        return Results.Json(new { status = "error", message = ex.Message }, statusCode: 500);
    }
});

// GET /tools/getSchema - Retourne le schéma de la base
app.MapGet("/tools/getSchema", async Task<IResult> () =>
{
    try
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        var query = @"
            SELECT 
                TABLE_SCHEMA,
                TABLE_NAME,
                COLUMN_NAME,
                DATA_TYPE,
                IS_NULLABLE
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA IN ('Sales', 'Production', 'Person', 'HumanResources')
            ORDER BY TABLE_SCHEMA, TABLE_NAME, ORDINAL_POSITION";

        await using var command = new SqlCommand(query, connection);
        await using var reader = await command.ExecuteReaderAsync();

        var schema = new List<SchemaColumn>();
        while (await reader.ReadAsync())
        {
            schema.Add(new SchemaColumn
            {
                TABLE_SCHEMA = reader.GetString(0),
                TABLE_NAME = reader.GetString(1),
                COLUMN_NAME = reader.GetString(2),
                DATA_TYPE = reader.GetString(3),
                IS_NULLABLE = reader.GetString(4)
            });
        }

        return Results.Ok(new SchemaResponse { Schema = schema });
    }
    catch (Exception ex)
    {
        return Results.Json(new { error = ex.Message }, statusCode: 500);
    }
});

// POST /tools/query - Exécute une requête SELECT validée
app.MapPost("/tools/query", async Task<IResult> (HttpRequest request) =>
{
    var traceId = request.Headers["x-trace-id"].FirstOrDefault() ?? "unknown";

    try
    {
        var body = await new StreamReader(request.Body).ReadToEndAsync();
        var queryRequest = JsonSerializer.Deserialize<QueryRequest>(body);

        if (queryRequest == null || string.IsNullOrWhiteSpace(queryRequest.Sql))
        {
            return Results.BadRequest(new { error = "Le paramètre 'sql' est requis" });
        }

        // Validation avec guardrails
        var validation = queryValidator.Validate(queryRequest.Sql);
        if (!validation.IsValid)
        {
            return Results.BadRequest(new { error = validation.Error });
        }

        var validatedSql = validation.ValidatedSql!;

        // Remplacer les paramètres si fournis
        if (queryRequest.Parameters != null)
        {
            foreach (var param in queryRequest.Parameters)
            {
                var paramValue = param.Value?.ToString() ?? "NULL";
                validatedSql = validatedSql.Replace($"@{param.Key}", $"'{paramValue.Replace("'", "''")}'");
            }
        }

        // Exécuter la requête
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(validatedSql, connection);
        command.CommandTimeout = 10;

        await using var reader = await command.ExecuteReaderAsync();

        // Lire les colonnes
        var columns = new List<string>();
        for (int i = 0; i < reader.FieldCount; i++)
        {
            columns.Add(reader.GetName(i));
        }

        // Lire les lignes
        var rows = new List<List<object?>>();
        while (await reader.ReadAsync())
        {
            var row = new List<object?>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                row.Add(value);
            }
            rows.Add(row);
        }

        // Logging minimal avec traceId
        Console.WriteLine($"[{traceId}] Query executed: {columns.Count} columns, {rows.Count} rows");

        return Results.Ok(new QueryResponse
        {
            Columns = columns,
            Rows = rows
        });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[{traceId}] Query error: {ex.Message}");
        return Results.Json(new { error = ex.Message }, statusCode: 500);
    }
});

app.Run();
