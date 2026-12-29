using System.Diagnostics;
using System.Text.Json;
using MadnessKitchen.Core;
using Xunit;

namespace MadnessKitchen.Core.Tests;

public sealed class PortionParityTests
{
    [Fact]
    public async Task BrowserDecimalMatchesCSharpArithmeticAndLocalizedDisplay()
    {
        var parsing = new List<object>();
        var scaling = new List<object>();
        var adding = new List<object>();
        static string Text(decimal value) => QuantityScaling.YieldNumber(value, "en");
        void Parse(string input, string locale)
        {
            var valid = QuantityScaling.TryReadYield(input, locale, out var number);
            parsing.Add(new { input, locale, valid, value = valid ? QuantityScaling.YieldNumber(number, locale) : null, yieldValid = valid && QuantityScaling.ValidYield(number) });
        }
        void Scale(decimal amount, decimal selected, decimal baseYield)
        {
            var line = new PublicIngredient(Guid.Empty, QuantityKind.Exact, amount, null, "g", ScalingRule.Proportional, false, "", "", "");
            var panel = new IngredientPanel(baseYield, "servings", true, null, null, "en", "", []);
            var number = QuantityScaling.Scale(line, panel, selected).Lower!.Value;
            scaling.Add(new { amount = Text(amount), selected = Text(selected), baseYield = Text(baseYield), value = Text(number), en = QuantityScaling.Number(number, "en"), fr = QuantityScaling.Number(number, "fr-CA") });
        }
        var specialInputs = new[] { "", "+", "-", ".", ",", " 4", "4 ", "1e2", "NaN", ".5", "5.", "+4.004", "-4.004", "0.000001", "10000", "10001", "0.0000001", "1,000", "1\u00a0000", "79228162514264337593543950335", "79228162514264337593543950336", "0.12345678901234567890123456785", "0.12345678901234567890123456795", "4." + new string('0', 300) + "1", "0." + new string('0', 300) + "9" };
        foreach (var input in specialInputs) { Parse(input, "en"); Parse(input.Replace('.', ','), "fr-CA"); }
        foreach (var amount in new[] { 0.000001m, 0.0049m, 0.005m, 0.1m, 0.333333m, 1.005m, 1.235m, 1000000m })
            foreach (var selected in new[] { 0.000001m, 3m, 4.004m, 7m, 10000m, 3.0000000000000000000000000001m })
                foreach (var baseYield in new[] { 0.000001m, 3m, 10000m }) Scale(amount, selected, baseYield);

        var random = new Random(20261229);
        for (var i = 0; i < 1000; i++)
        {
            var number = new decimal(random.Next(), random.Next(), random.Next(), i % 2 == 0, (byte)random.Next(0, 29));
            var input = Text(number);
            Parse(input, "en"); Parse(input.Replace('.', ','), "fr-CA");
            Parse(input + random.Next(10), "en");
        }
        for (var i = 0; i < 6000; i++)
        {
            var amount = new decimal(random.Next(), random.Next(), 0, false, (byte)random.Next(14, 23));
            amount = decimal.Max(0.000001m, amount);
            var selected = new decimal(random.Next(), random.Next(), 0, false, (byte)random.Next(16, 25));
            selected = decimal.Clamp(selected, 0.000001m, 10000m);
            var baseYield = i % 3 == 0 ? 0.000001m : random.Next(1, 10000) / 10m;
            Scale(amount, selected, baseYield);
            Parse(Text(selected), "en"); Parse(QuantityScaling.YieldNumber(selected, "fr-CA"), "fr-CA");
            var step = i % 2 == 0 ? 1m : -1m;
            adding.Add(new { a = Text(selected), b = Text(step), value = Text(selected + step) });
        }

        var start = new ProcessStartInfo("node")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        start.ArgumentList.Add("portions-parity.mjs");
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Install Node.js 22+ to run browser decimal parity checks. See README.md.");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.StandardInput.WriteAsync(JsonSerializer.Serialize(new { parsing, scaling, adding }));
        process.StandardInput.Close();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException) { process.Kill(entireProcessTree: true); throw; }
        Assert.True(process.ExitCode == 0, await errors + await output);
    }
}
