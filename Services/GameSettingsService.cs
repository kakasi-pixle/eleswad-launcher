namespace EleswadLauncher.Services;

public static class GameSettingsService
{
    public static void ApplyClientOptions(string instancePath, bool lowGraphics, bool hideChat)
    {
        var optionsFile = Path.Combine(instancePath, "options.txt");
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (File.Exists(optionsFile))
        {
            foreach (var line in File.ReadAllLines(optionsFile))
            {
                var separator = line.IndexOf(':');
                if (separator <= 0)
                    continue;

                var key = line[..separator].Trim();
                var value = line[(separator + 1)..].Trim();
                if (key.Length > 0)
                    options[key] = value;
            }
        }

        // The preset is OFF by default. It only changes the options the user selected.
        if (lowGraphics)
        {
            options["renderDistance"] = "2";
            options["simulationDistance"] = "5";
            options["graphics"] = "fast";
            options["particles"] = "2";
            options["clouds"] = "false";
            options["entityShadows"] = "false";
            options["entityDistanceScaling"] = "0.5";
            options["biomeBlendRadius"] = "0";
        }

        if (hideChat)
            options["chatVisibility"] = "2";

        File.WriteAllLines(optionsFile, options.Select(pair => $"{pair.Key}:{pair.Value}"));
    }
}
