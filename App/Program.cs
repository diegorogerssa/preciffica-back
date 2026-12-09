using System.Text;
using System.Text.Json;
using App.Services;
using Application.Handlers.Auth;
using Domain.Repository;
using Domain.Results;
using Domain.Services;
using Infrastructure.Data;
using Infrastructure.Repository;
using Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Configure o DbContext com SQLite
builder.Services.AddDbContext<DataContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"))
           .AddInterceptors(new SqlitePragmaInterceptor()));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();
builder.Services.AddScoped<AuthService>();

builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IRecipeRepository, RecipeRepository>();
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<Application.Services.IRecipePricingService, Application.Services.RecipePricingService>();
builder.Services.AddScoped<IImageStorageService, CloudinaryService>();
builder.Services.AddScoped<ISpreadsheetInspectorService, ClosedXmlSpreadsheetInspector>();
builder.Services.AddScoped<TolerantCsvParser>();
builder.Services.AddHttpClient<IEmailService, BrevoEmailService>();

// Configure JWT Bearer Authentication
var jwtSecret = builder.Configuration["JWT_SECRET"]
    ?? Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? builder.Configuration["Jwt:Secret"]
    ?? "preciffica-dev-jwt-secret-key-change-in-production-32chars!";
var jwtIssuer = builder.Configuration["JWT_ISSUER"]
    ?? Environment.GetEnvironmentVariable("JWT_ISSUER")
    ?? builder.Configuration["Jwt:Issuer"]
    ?? "preciffica-api";
var jwtAudience = builder.Configuration["JWT_AUDIENCE"]
    ?? Environment.GetEnvironmentVariable("JWT_AUDIENCE")
    ?? builder.Configuration["Jwt:Audience"]
    ?? "preciffica-front";

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                var payload = JsonSerializer.Serialize(
                    ResultsData<object>.Error("Não autorizado. Faça login para continuar."),
                    new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
                await context.Response.WriteAsync(payload);
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var rawErrors = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .ToList();

            var isNumericOverflow = rawErrors.Any(m =>
                m.Contains("Int32", StringComparison.OrdinalIgnoreCase)
                || m.Contains("Decimal", StringComparison.OrdinalIgnoreCase)
                || m.Contains("could not be converted", StringComparison.OrdinalIgnoreCase)
                || m.Contains("overflow", StringComparison.OrdinalIgnoreCase));

            var message = isNumericOverflow
                ? "Um ou mais valores numéricos informados são inválidos ou excedem o limite permitido."
                : "Dados inválidos. Verifique os campos informados e tente novamente.";

            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(ResultsData<object>.Error(message));
        };
    });
builder.Services.AddOpenApi();

// Register Application Handlers directly (without MediatR)
builder.Services.AddScoped<Application.Handlers.GetAllProductsHandler>();
builder.Services.AddScoped<Application.Handlers.Products.GetProductByIdHandler>();
builder.Services.AddScoped<Application.Handlers.Products.CreateProductHandler>();
builder.Services.AddScoped<Application.Handlers.Products.UpdateProductHandler>();
builder.Services.AddScoped<Application.Handlers.Products.DeleteProductHandler>();
builder.Services.AddScoped<Application.Handlers.Products.BulkDeleteProductsHandler>();
builder.Services.AddScoped<Application.Handlers.Products.GetProductPriceHistoryHandler>();
builder.Services.AddScoped<Application.Handlers.Products.AddProductPurchaseHandler>();
builder.Services.AddScoped<Application.Handlers.Orders.GetOrdersHandler>();
builder.Services.AddScoped<Application.Handlers.Orders.GetOrderByIdHandler>();
builder.Services.AddScoped<Application.Handlers.Orders.CreateOrderHandler>();
builder.Services.AddScoped<Application.Handlers.Orders.UpdateOrderHandler>();
builder.Services.AddScoped<Application.Handlers.Orders.UpdateOrderStatusHandler>();
builder.Services.AddScoped<Application.Handlers.Orders.DeleteOrderHandler>();
builder.Services.AddScoped<Application.Handlers.Recipes.GetRecipesHandler>();
builder.Services.AddScoped<Application.Handlers.Recipes.GetRecipeByIdHandler>();
builder.Services.AddScoped<Application.Handlers.Recipes.GetRecipePriceHistoryHandler>();
builder.Services.AddScoped<Application.Handlers.Recipes.CreateRecipeHandler>();
builder.Services.AddScoped<Application.Handlers.Recipes.UpdateRecipeHandler>();
builder.Services.AddScoped<Application.Handlers.Recipes.UpdateRecipeCatalogVisibilityHandler>();
builder.Services.AddScoped<Application.Handlers.Recipes.DeleteRecipeHandler>();
builder.Services.AddScoped<Application.Handlers.Recipes.BulkDeleteRecipesHandler>();
builder.Services.AddScoped<Application.Handlers.Recipes.CalculateRecipePricingHandler>();
builder.Services.AddScoped<Application.Handlers.Clients.GetClientsHandler>();
builder.Services.AddScoped<Application.Handlers.Clients.GetClientByIdHandler>();
builder.Services.AddScoped<Application.Handlers.Clients.CreateClientHandler>();
builder.Services.AddScoped<Application.Handlers.Clients.UpdateClientHandler>();
builder.Services.AddScoped<Application.Handlers.Clients.DeleteClientHandler>();
builder.Services.AddScoped<Application.Handlers.Dashboard.GetDashboardSummaryHandler>();
builder.Services.AddScoped<Application.Handlers.Dashboard.GetFinancialPerformanceHandler>();
builder.Services.AddScoped<Application.Handlers.Dashboard.GetTopSellingProductsHandler>();
builder.Services.AddScoped<Application.Handlers.Settings.GetGlobalSettingsHandler>();
builder.Services.AddScoped<Application.Handlers.Settings.UpdateGlobalSettingsHandler>();
builder.Services.AddScoped<Application.Handlers.Import.ConfirmSpreadsheetImportHandler>();
builder.Services.AddScoped<Application.Handlers.CashFlow.GetCashFlowEntriesHandler>();
builder.Services.AddScoped<Application.Handlers.CashFlow.GetCashFlowSummaryHandler>();
builder.Services.AddScoped<Application.Handlers.CashFlow.CreateCashFlowEntryHandler>();
builder.Services.AddScoped<Application.Handlers.CashFlow.UpdateCashFlowEntryHandler>();
builder.Services.AddScoped<Application.Handlers.CashFlow.DeleteCashFlowEntryHandler>();
builder.Services.AddScoped<Application.Handlers.CashFlow.BulkImportCashFlowHandler>();

// Configure CORS for frontend
var allowedOrigins = (builder.Configuration["CORS_ORIGINS"] ?? Environment.GetEnvironmentVariable("CORS_ORIGINS"))
    ?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        if (allowedOrigins != null && allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            policy.WithOrigins("http://localhost:5173")
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DataContext>();
    db.Database.Migrate();

    if (db.Database.IsSqlite())
    {
        db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
        db.Database.ExecuteSqlRaw("PRAGMA synchronous=NORMAL;");
        db.Database.ExecuteSqlRaw("PRAGMA busy_timeout=5000;");
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
