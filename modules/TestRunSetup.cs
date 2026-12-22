/// <summary>Runs once per module: says which model is used and stops the model runtime at the end.</summary>
[SetUpFixture]
public sealed class TestRunSetup
{
    [OneTimeSetUp]
    public void ShowModels() => TestContext.Progress.WriteLine($"Agent model: {ModelSettings.ForAgent()} | Judge model: {ModelSettings.ForJudge()}");

    [OneTimeTearDown]
    public Task StopModels() => Models.ShutdownAsync();
}
