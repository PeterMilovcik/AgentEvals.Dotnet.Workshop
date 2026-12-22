using Microsoft.Copilot;
using Microsoft.Extensions.AI;

namespace Workshop;

/// <summary>One place to get the two models an eval needs: the agent's and the judge's.</summary>
public static class Models
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static CopilotClient? client;
    private static ScriptedModel? scripted;
    private static DirectoryInfo? home;

    public static Task<IChatClient> AgentAsync() => CreateAsync(ModelSettings.ForAgent());
    public static Task<IChatClient> JudgeAsync() => CreateAsync(ModelSettings.ForJudge());

    private static async Task<IChatClient> CreateAsync(ModelSettings settings)
    {
        await Gate.WaitAsync();
        try
        {
            if (settings.IsScripted) scripted ??= await ScriptedModel.StartAsync();
            if (client is null)
            {
                home = Directory.CreateTempSubdirectory("agent-evals-");
                client = NewClient(settings, home.FullName);
                await client.StartAsync();
                if (settings.IsCopilot && !(await client.GetAuthStatusAsync()).IsAuthenticated)
                    throw new InvalidOperationException("No GitHub Copilot sign-in found. See docs/setup.md.");
            }
            return new CopilotChatClient(client, settings, settings.IsScripted ? scripted!.Endpoint : settings.Endpoint);
        }
        finally { Gate.Release(); }
    }

    /// <summary>Lists the model IDs your GitHub Copilot sign-in may use. Sends no prompt.</summary>
    public static async Task<string[]> ListCopilotModelsAsync()
    {
        await CreateAsync(new("copilot", "list", null, null, "completions"));
        return [.. (await client!.ListModelsAsync())
            .Where(m => m.Policy?.State != Microsoft.Copilot.Rpc.ModelPolicyState.Disabled).Select(m => m.Id)];
    }

    private static CopilotClient NewClient(ModelSettings settings, string home)
    {
        // Pass on only what the runtime needs, so unrelated keys in your shell stay in your shell.
        string[] names = ["SystemRoot", "PATH", "PATHEXT"];
        if (settings.IsCopilot)
            names = [.. names, "LOCALAPPDATA", "APPDATA", "XDG_CONFIG_HOME", "XDG_DATA_HOME", "GH_HOST", "GH_CONFIG_DIR",
                "HOMEDRIVE", "HOMEPATH", "ProgramData", "ProgramFiles", "windir", "COMSPEC", "NODE_EXTRA_CA_CERTS", "SSL_CERT_FILE"];

        var environment = new Dictionary<string, string>
        {
            ["HOME"] = home, ["USERPROFILE"] = home, ["TEMP"] = home, ["TMP"] = home, ["COPILOT_TELEMETRY_DISABLED"] = "true"
        };
        if (settings.IsCopilot) names = [.. names, "HOME", "USERPROFILE"];
        foreach (var name in names)
            if (Environment.GetEnvironmentVariable(name) is { } value) environment[name] = value;

        return new CopilotClient(new CopilotClientOptions
        {
            Mode = CopilotClientMode.Empty, // no built-in coding tools
            Runtime = RuntimeConnection.ForSpawnedStdio(baseDirectory: home, workingDirectory: home, environment: environment),
            GitHub = new() { UseLoggedInUser = settings.IsCopilot }
        });
    }

    public static async Task ShutdownAsync()
    {
        if (client is not null) await client.DisposeAsync();
        if (scripted is not null) await scripted.DisposeAsync();
        (client, scripted) = (null, null);
        try { home?.Delete(recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
