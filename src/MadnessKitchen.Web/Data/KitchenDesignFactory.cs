using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MadnessKitchen.Web.Data;

public sealed class KitchenDesignFactory : IDesignTimeDbContextFactory<KitchenDb>
{
    public KitchenDb CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Kitchen") ??
            "Host=localhost;Port=54329;Database=madness_kitchen_dev;Username=madness";
        return new(new DbContextOptionsBuilder<KitchenDb>().UseNpgsql(connection).Options);
    }
}
