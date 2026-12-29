using MadnessKitchen.Core;
using Microsoft.EntityFrameworkCore;

namespace MadnessKitchen.Web.Data;

public static class DevelopmentContent
{
    public static RecipeContent Example(int example = 0)
    {
        var c = new RecipeContent
        {
            BaseYield = example == 2 ? 750 : 4,
            YieldUnit = example == 2 ? "ml" : "servings",
            PreparationMinutes = 10,
            CookingMinutes = example == 2 ? 0 : 15,
            WaitingMinutes = example == 2 ? 480 : null,
            TotalMinutes = example == 2 ? 490 : 25,
            Cuisine = "unspecified",
            DishType = example == 2 ? "drink" : "main",
            Method = example == 2 ? "cold infusion" : "stovetop",
            Source = "Original illustrative development fixture. No source-collection content imported.",
            InternalNotes = "Illustrative and explicitly not cooking-tested. No validation evidence exists.",
            Illustrative = true
        };
        var group = new IngredientGroup { Id = Guid.Parse("20000000-0000-0000-0000-000000000001") };
        group.Lines.Add(new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000001"), Lower = example == 2 ? 750 : 400, Unit = example == 2 ? "ml" : "g" });
        group.Lines.Add(new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000002"), Kind = QuantityKind.Range, Lower = 1, Upper = 2, Unit = "tbsp" });
        group.Lines.Add(new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000003"), Kind = QuantityKind.Text, Rule = ScalingRule.TextOnly, Unit = "item" });
        c.Groups.Add(group);
        if (example == 1) c.Groups.Add(new()
        {
            Id = Guid.Parse("20000000-0000-0000-0000-000000000002"),
            Lines = [new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000004"), Lower = 200, Unit = "g" },
                new() { Id = Guid.Parse("30000000-0000-0000-0000-000000000005"), Lower = 1, Unit = "item", Rule = ScalingRule.Fixed }]
        });
        c.Steps = [Guid.Parse("40000000-0000-0000-0000-000000000001"), Guid.Parse("40000000-0000-0000-0000-000000000002")];
        foreach (var locale in RecipeRules.Locales)
        {
            var t = c.Translations[locale];
            t.EnsureStructure(c);
            if (locale == "fr-CA" && example != 0) continue;
            bool fr = locale == "fr-CA";
            t.Title = example switch { 0 => fr ? "Haricots blancs au citron" : "Lemony white beans", 1 => "Vegetable & couscous bowl", _ => "Overnight mint infusion" };
            t.Slug = example switch { 0 => fr ? "haricots-blancs-citron" : "lemony-white-beans", 1 => "vegetable-couscous-bowl", _ => "overnight-mint-infusion" };
            t.Description = fr ? "Une préparation simple et citronnée pour illustrer notre carnet de recettes." :
                example switch { 0 => "A bright little bowl of beans, lemon, and herbs for an everyday table.", 1 => "A simple bowl with separate vegetable and couscous components.", _ => "A cold mint infusion demonstrating a fixed volume and a long waiting time." };
            t.Equipment = fr ? "Poêle et cuillère" : example == 2 ? "Covered jug; refrigerator" : "Saucepan; spoon; serving bowl";
            t.AllergenChecks = fr ? "Vérifier les étiquettes de tous les ingrédients et les risques de contact croisé. Aucune garantie d’absence d’allergènes." : "Check all ingredient labels and compound ingredients for allergens and cross-contact. No allergy-safety guarantee is made.";
            t.Notes = fr ? "Exemple non testé en cuisine. Aucune recommandation de conservation n’est fournie." : "Not cooking-tested. No leftovers or storage guidance is offered by this demonstration.";
            t.BatchGuidance = fr ? "Le calcul des portions ne modifie ni le temps de cuisson ni la capacité du matériel." : "Scaling is arithmetic only. Check equipment capacity and adjust seasoning deliberately; times and temperatures do not change.";
            t.GroupNames[group.Id] = fr ? "Haricots" : example == 2 ? "Infusion" : "Vegetables";
            t.Ingredients[group.Lines[0].Id].Name = fr ? "haricots blancs cuits" : example == 2 ? "drinking water" : "cooked white beans";
            t.Ingredients[group.Lines[0].Id].Preparation = fr ? "égouttés" : example == 2 ? "chilled" : "drained";
            t.Ingredients[group.Lines[1].Id].Name = fr ? "jus de citron" : example == 2 ? "fresh mint leaves" : "lemon juice";
            t.Ingredients[group.Lines[2].Id].Name = fr ? "sel" : example == 2 ? "additional mint" : "salt";
            t.Ingredients[group.Lines[2].Id].QuantityText = fr ? "au goût" : "to taste";
            if (example == 1)
            {
                var g = c.Groups[1]; t.GroupNames[g.Id] = "Couscous";
                t.Ingredients[g.Lines[0].Id].Name = "couscous";
                t.Ingredients[g.Lines[1].Id].Name = "bay leaf";
            }
            t.Instructions[c.Steps[0]] = fr ? "Réchauffer les haricots à feu doux en remuant, jusqu’à ce qu’ils soient chauds." :
                example == 2 ? "Combine the drinking water and mint in the covered jug. Refrigerate for the waiting period." :
                "Warm the beans gently over low heat, stirring until hot. For the couscous variation, prepare the couscous according to its package directions in a separate saucepan.";
            t.Instructions[c.Steps[1]] = fr ? "Ajouter le jus de citron. Goûter, assaisonner et servir." : example == 2 ? "Strain the infusion and serve chilled. This is an untested development illustration." : "Stir in the lemon juice. Taste, season, and serve in a bowl.";
        }
        return c;
    }

    public static async Task Seed(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<KitchenDb>>();
        for (int index = 0; index < 3; index++)
        {
            await using var db = await factory.CreateDbContextAsync();
            var id = Guid.Parse($"10000000-0000-0000-0000-{index + 1:000000000000}");
            if (await db.Recipes.AnyAsync(r => r.Id == id)) continue;
            await using var tx = await db.Database.BeginTransactionAsync();
            var c = Example(index);
            var record = new RecipeRecord { Id = id };
            var revision = new RevisionRecord
            {
                RecipeId = id,
                Number = 1,
                ContentJson = c.ToJson(),
                Frozen = true,
                PublishedLocales = index == 0 ? ["en", "fr-CA"] : ["en"],
                ReviewedLocales = index == 0 ? ["en", "fr-CA"] : ["en"]
            };
            db.Recipes.Add(record); db.Revisions.Add(revision);
            await db.SaveChangesAsync();
            record.PublishedRevisionId = revision.Id;
            foreach (var l in revision.PublishedLocales) db.Slugs.Add(new() { RecipeId = id, Locale = l, Slug = c.Translations[l].Slug });
            db.Publications.Add(new() { RecipeId = id, RevisionId = revision.Id, Action = "Development fixture", AdministratorId = "development-seed", ReviewedVersion = record.Version, Locales = revision.PublishedLocales });
            if (index == 1)
            {
                var newer = c.Copy(); newer.Groups[0].Lines[0].Lower = 500;
                newer.Translations["en"].Title += " · draft update";
                db.Revisions.Add(new() { RecipeId = id, Number = 2, ContentJson = newer.ToJson() });
            }
            await db.SaveChangesAsync(); await tx.CommitAsync();
        }
        Console.WriteLine("Development fixtures loaded. Existing records were left unchanged.");
    }
}
