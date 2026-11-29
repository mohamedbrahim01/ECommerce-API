using ECommerce.Core.Constants;
using ECommerce.Core.Entities;
using ECommerce.Infrastructure.Data;
using ECommerce.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ECommerce.Infrastructure.Seed;

/// <summary>
/// Prepares the database on startup:
///  1. applies migrations (when Database:MigrateOnStartup is true),
///  2. ensures the Admin/Customer roles exist,
///  3. creates the demo Admin/Customer users when their emails AND passwords are configured
///     (passwords are never stored in source control: use user-secrets or environment variables),
///  4. inserts sample categories/products when Seed:SampleData is true and the catalog is empty.
/// All steps are idempotent.
/// </summary>
public static class DataSeeder
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("ECommerce.DataSeeder");
        var configuration = provider.GetRequiredService<IConfiguration>();
        var context = provider.GetRequiredService<ApplicationDbContext>();

        if (configuration.GetValue("Database:MigrateOnStartup", true))
            await ApplyMigrationsAsync(context, logger, cancellationToken);

        await SeedRolesAsync(provider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(), logger);

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        await SeedUserAsync(userManager, logger,
            configuration["Seed:AdminEmail"], configuration["Seed:AdminPassword"], "Admin", "User", Roles.Admin);
        await SeedUserAsync(userManager, logger,
            configuration["Seed:CustomerEmail"], configuration["Seed:CustomerPassword"], "Demo", "Customer", Roles.Customer);

        if (configuration.GetValue("Seed:SampleData", false))
            await SeedCatalogAsync(context, logger, cancellationToken);
    }

    private static async Task ApplyMigrationsAsync(ApplicationDbContext context, ILogger logger, CancellationToken cancellationToken)
    {
        if (context.Database.GetMigrations().Any())
        {
            await context.Database.MigrateAsync(cancellationToken);
            return;
        }

        logger.LogWarning(
            "No EF Core migrations were found in ECommerce.Infrastructure. Falling back to EnsureCreated() so the API can start. " +
            "Create the initial migration (see README: 'Database setup') before deploying anywhere beyond local development.");
        await context.Database.EnsureCreatedAsync(cancellationToken);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole<Guid>> roleManager, ILogger logger)
    {
        foreach (var role in Roles.All)
        {
            if (await roleManager.RoleExistsAsync(role))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole<Guid>(role) { Id = Guid.NewGuid() });
            if (!result.Succeeded)
                throw new InvalidOperationException($"Could not create role '{role}': {Describe(result)}");

            logger.LogInformation("Created role {Role}", role);
        }
    }

    private static async Task SeedUserAsync(UserManager<ApplicationUser> userManager, ILogger logger,
        string? email, string? password, string firstName, string lastName, string role)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("Skipping {Role} user seeding: Seed email/password not configured.", role);
            return;
        }

        if (await userManager.FindByEmailAsync(email) is not null)
            return;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogError("Could not seed {Role} user {Email}: {Errors}", role, email, Describe(result));
            return;
        }

        await userManager.AddToRoleAsync(user, role);
        logger.LogInformation("Seeded {Role} user {Email}", role, email);
    }

    private static async Task SeedCatalogAsync(ApplicationDbContext context, ILogger logger, CancellationToken cancellationToken)
    {
        if (await context.Categories.AnyAsync(cancellationToken))
            return;

        var electronics = new Category { Name = "Electronics", Description = "Phones, laptops, audio and accessories." };
        var books = new Category { Name = "Books", Description = "Fiction, non-fiction and technical books." };
        var home = new Category { Name = "Home & Kitchen", Description = "Everything for the home." };
        var clothing = new Category { Name = "Clothing", Description = "Everyday apparel." };

        var products = new List<Product>
        {
            P("ELEC-0001", "Wireless Noise-Cancelling Headphones", "Over-ear Bluetooth headphones with 30h battery.", 149.99m, 40, electronics),
            P("ELEC-0002", "Mechanical Keyboard", "Hot-swappable 75% mechanical keyboard.", 89.90m, 25, electronics),
            P("ELEC-0003", "USB-C Fast Charger 65W", "Compact GaN charger with two ports.", 34.50m, 120, electronics),
            P("ELEC-0004", "27\" 4K Monitor", "IPS panel, 60Hz, USB-C power delivery.", 329.00m, 12, electronics),
            P("BOOK-0001", "Clean Architecture", "A craftsman's guide to software structure and design.", 32.00m, 60, books),
            P("BOOK-0002", "Domain-Driven Design Distilled", "A short, practical introduction to DDD.", 28.75m, 45, books),
            P("BOOK-0003", "The Pragmatic Programmer", "Your journey to mastery.", 41.20m, 30, books),
            P("HOME-0001", "Stainless Steel Water Bottle", "750ml insulated bottle, keeps drinks cold for 24h.", 19.99m, 200, home),
            P("HOME-0002", "Pour-Over Coffee Set", "Glass dripper, carafe and 100 filters.", 44.00m, 35, home),
            P("HOME-0003", "Non-Stick Frying Pan 28cm", "Induction-compatible aluminium pan.", 27.49m, 0, home),
            P("CLTH-0001", "Cotton T-Shirt", "100% organic cotton, regular fit.", 15.00m, 150, clothing),
            P("CLTH-0002", "Waterproof Running Jacket", "Lightweight, breathable, packable.", 79.95m, 18, clothing)
        };

        context.Categories.AddRange(electronics, books, home, clothing);
        context.Products.AddRange(products);
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded {Categories} categories and {Products} products.", 4, products.Count);

        static Product P(string sku, string name, string description, decimal price, int stock, Category category) => new()
        {
            Sku = sku,
            Name = name,
            Description = description,
            Price = price,
            StockQuantity = stock,
            IsActive = true,
            Category = category
        };
    }

    private static string Describe(IdentityResult result) =>
        string.Join("; ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));
}
