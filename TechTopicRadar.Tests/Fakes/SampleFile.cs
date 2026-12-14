namespace TechTopicRadar.Tests.Fakes;

public static class SampleFile
{
    public static string Read(string fileName)
    {
        // The build copies the samples next to the test assembly.
        var path = Path.Combine(AppContext.BaseDirectory, "Fakes", "Samples", fileName);

        return File.ReadAllText(path);
    }
}
