namespace Workshop;

/// <summary>
/// Which model to call, read from environment variables. Nothing is ever read from a file,
/// so there is no key to commit by accident. See docs/setup.md for every option.
/// </summary>
public sealed record ModelSettings(string Provider, string Model, string? Endpoint, string? ApiKey, string WireApi)
{
    public const string Providers = "scripted, copilot, azure, openai, anthropic, ollama, lmstudio, gateway";

    public bool IsScripted => Provider == "scripted";
    public bool IsCopilot => Provider == "copilot";
    public string Label => IsScripted ? "scripted (no AI, canned answers)" : $"{Provider}/{Model}";

    public static ModelSettings ForAgent() => Load(Env("EVALS_MODEL"));

    /// <summary>The judge uses the same provider, optionally with a different model.</summary>
    public static ModelSettings ForJudge() => Load(Env("EVALS_JUDGE_MODEL") ?? Env("EVALS_MODEL"));

    private static ModelSettings Load(string? model)
    {
        // Same variables as the Agent Framework workshop, so an existing setup just works.
        string? azureEndpoint = Env("AZURE_OPENAI_ENDPOINT");
        string provider = (Env("EVALS_PROVIDER") ?? (azureEndpoint is null ? "scripted" : "azure")).ToLowerInvariant();
        string? endpoint = Env("EVALS_ENDPOINT");
        string? key = Env("EVALS_API_KEY");
        string wire = Env("EVALS_WIRE_API") ?? "completions";

        if (provider == "scripted")
            return new(provider, ScriptedModel.ModelName, null, null, "completions");

        if (provider == "azure")
        {
            endpoint = AzureV1(endpoint ?? azureEndpoint ?? throw Missing("AZURE_OPENAI_ENDPOINT"));
            key ??= Env("AZURE_OPENAI_API_KEY") ?? throw Missing("AZURE_OPENAI_API_KEY");
            model ??= Env("AZURE_OPENAI_DEPLOYMENT") ?? throw Missing("AZURE_OPENAI_DEPLOYMENT");
        }

        // No default, not even Copilot's "auto": a result only means something if you know which model produced it.
        if (model is null) throw Missing("EVALS_MODEL");
        endpoint ??= provider switch
        {
            "copilot" => null,
            "openai" => "https://api.openai.com/v1",
            "anthropic" => "https://api.anthropic.com",
            "ollama" => "http://127.0.0.1:11434/v1",
            "lmstudio" => "http://127.0.0.1:1234/v1",
            "gateway" => throw Missing("EVALS_ENDPOINT"),
            _ => throw new InvalidOperationException($"Unknown EVALS_PROVIDER '{provider}'. Use one of: {Providers}.")
        };
        if (provider is "openai" or "anthropic" && key is null) throw Missing("EVALS_API_KEY");
        return new(provider, model, endpoint, key, wire);
    }

    private static string AzureV1(string endpoint)
    {
        string url = endpoint.TrimEnd('/');
        return url.EndsWith("/openai/v1", StringComparison.OrdinalIgnoreCase) ? url : url + "/openai/v1";
    }

    private static string? Env(string name) =>
        Environment.GetEnvironmentVariable(name) is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    private static InvalidOperationException Missing(string name) =>
        new($"Environment variable {name} is not set. Set it, or use EVALS_PROVIDER=scripted to run without AI.");

    // Records print every property by default. Never print the key.
    public override string ToString() => Label;
}
