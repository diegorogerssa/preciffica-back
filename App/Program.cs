using System.Reflection;
using Infrastructure;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Domain.Repository;
using Infrastructure.Repository;

var builder = WebApplication.CreateBuilder(args);

// Configure o DbContext com SQLite
builder.Services.AddDbContext<DataContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IRecipeRepository, RecipeRepository>();
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<Application.Services.IRecipePricingService, Application.Services.RecipePricingService>();
builder.Services.AddScoped<Domain.Services.IImageStorageService, Infrastructure.Services.CloudinaryService>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Register Application Handlers directly (without MediatR)
builder.Services.AddScoped<Application.Handlers.GetAllProductsHandler>();
builder.Services.AddScoped<Application.Handlers.Products.GetProductByIdHandler>();
builder.Services.AddScoped<Application.Handlers.Products.CreateProductHandler>();
builder.Services.AddScoped<Application.Handlers.Products.UpdateProductHandler>();
builder.Services.AddScoped<Application.Handlers.Products.DeleteProductHandler>();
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
builder.Services.AddScoped<Application.Handlers.Recipes.CreateRecipeHandler>();
builder.Services.AddScoped<Application.Handlers.Recipes.UpdateRecipeHandler>();
builder.Services.AddScoped<Application.Handlers.Recipes.DeleteRecipeHandler>();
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

// Configure CORS for frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173") // Vite default port
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DataContext>();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseAuthorization();

app.MapControllers();

app.Run();