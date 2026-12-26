using AgenticCommerce.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgenticCommerce.Infra.Seeding;

public static class CustomerSeeder
{
    public static readonly Guid DevelopmentCustomerId = new("5555EEAF-5F5F-4016-8198-9F0645421637");
    public const string DevelopmentCustomerEmail = "customer@example.com";

    public static async Task SeedAsync(AgenticCommerceDbContext context, CancellationToken cancellationToken = default)
    {
        if (await context.Customers.AnyAsync(customer => customer.Email == DevelopmentCustomerEmail, cancellationToken))
            return;

        var customer = new Customer("Development", "Customer", DevelopmentCustomerEmail);
        context.Entry(customer).Property(existing => existing.Id).CurrentValue = DevelopmentCustomerId;
        context.Customers.Add(customer);
        await context.SaveChangesAsync(cancellationToken);
    }
}
