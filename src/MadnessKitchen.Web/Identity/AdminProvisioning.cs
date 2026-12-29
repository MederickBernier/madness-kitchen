using Microsoft.AspNetCore.Identity;

namespace MadnessKitchen.Web.Identity;

public static class AdminProvisioning
{
    public static async Task Run(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var email = Environment.GetEnvironmentVariable("KITCHEN_ADMIN_EMAIL");
        if (string.IsNullOrWhiteSpace(email)) throw new InvalidOperationException("Set KITCHEN_ADMIN_EMAIL for the intended administrator.");
        var existing = await users.FindByEmailAsync(email);
        if (existing != null)
        {
            if (!await users.IsInRoleAsync(existing, "Administrator")) throw new InvalidOperationException("The account exists without administrator membership. No permissions were changed.");
            Console.WriteLine("Administrator already exists. Password unchanged.");
            return;
        }
        var password = Environment.GetEnvironmentVariable("KITCHEN_ADMIN_PASSWORD");
        if (string.IsNullOrEmpty(password))
        {
            if (Console.IsInputRedirected) throw new InvalidOperationException("Use a secret environment variable KITCHEN_ADMIN_PASSWORD for noninteractive provisioning.");
            Console.Write("New administrator password (hidden): ");
            password = "";
            ConsoleKeyInfo key;
            while ((key = Console.ReadKey(true)).Key != ConsoleKey.Enter)
            {
                if (key.Key == ConsoleKey.Backspace && password.Length > 0) password = password[..^1];
                else if (!char.IsControl(key.KeyChar)) password += key.KeyChar;
            }
            Console.WriteLine();
        }
        if (!await roles.RoleExistsAsync("Administrator")) Check(await roles.CreateAsync(new("Administrator")));
        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        Check(await users.CreateAsync(user, password));
        Check(await users.AddToRoleAsync(user, "Administrator"));
        Console.WriteLine("Administrator created through ASP.NET Core Identity.");
    }
    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
