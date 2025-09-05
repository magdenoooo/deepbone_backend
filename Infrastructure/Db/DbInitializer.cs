using deepbone_backend.Infrastructure.Db;
using Microsoft.EntityFrameworkCore;

namespace deepbone_backend.Infrastructure.Db;

public static class DbInitializer
{
    public static async Task InitializeAsync(ApplicationDbContext context)
    {
        try
        {
            // Ensure database is created
            await context.Database.EnsureCreatedAsync();
            
            // Add any seed data here if needed
            if (!context.Users.Any())
            {
                // Add default admin user or seed data
                Console.WriteLine("Database initialized successfully.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"An error occurred while initializing the database: {ex.Message}");
        }
    }
}