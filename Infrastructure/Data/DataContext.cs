using Domain.Entities;
using Infrastructure.Data.Mappings;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public class DataContext : DbContext
{
    public DataContext(DbContextOptions<DataContext> options) : base(options)
    { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new AccountMap());
        modelBuilder.ApplyConfiguration(new StoreCategoryMap());
        modelBuilder.ApplyConfiguration(new ExternalLoginMap());
        modelBuilder.ApplyConfiguration(new RefreshTokenMap());
        modelBuilder.ApplyConfiguration(new AccountTokenMap());
        modelBuilder.ApplyConfiguration(new UserMap());
        modelBuilder.ApplyConfiguration(new RecipeMap());
        modelBuilder.ApplyConfiguration(new RecipeImageMap());
        modelBuilder.ApplyConfiguration(new ProductMap());
        modelBuilder.ApplyConfiguration(new PriceMap());
        modelBuilder.ApplyConfiguration(new PlatformFeeMap());
        modelBuilder.ApplyConfiguration(new OrderMap());
        modelBuilder.ApplyConfiguration(new OrderItemMap());
        modelBuilder.ApplyConfiguration(new AddressMap());
        modelBuilder.ApplyConfiguration(new HistoricalProductPriceMap());
        modelBuilder.ApplyConfiguration(new RecipeProductMap());
        modelBuilder.ApplyConfiguration(new GlobalSettingsMap());
        modelBuilder.ApplyConfiguration(new PriceHistoryMap());
        modelBuilder.ApplyConfiguration(new RecipePriceHistoryMap());
        modelBuilder.ApplyConfiguration(new RecipeSubRecipeMap());
        modelBuilder.ApplyConfiguration(new CashFlowEntryMap());

        base.OnModelCreating(modelBuilder);
    }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<StoreCategory> StoreCategories => Set<StoreCategory>();
    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AccountToken> AccountTokens => Set<AccountToken>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<RecipeImage> RecipeImages => Set<RecipeImage>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Price> Prices => Set<Price>();
    public DbSet<PlatformFee> PlatformFees => Set<PlatformFee>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<HistoricalProductPrice> HistoricalProductPrices => Set<HistoricalProductPrice>();
    public DbSet<GlobalSettings> GlobalSettings => Set<GlobalSettings>();
    public DbSet<PriceHistory> PriceHistories => Set<PriceHistory>();
    public DbSet<RecipePriceHistory> RecipePriceHistories => Set<RecipePriceHistory>();
    public DbSet<RecipeSubRecipe> RecipeSubRecipes => Set<RecipeSubRecipe>();
    public DbSet<RecipeProduct> RecipeProducts => Set<RecipeProduct>();
    public DbSet<CashFlowEntry> CashFlowEntries => Set<CashFlowEntry>();
}