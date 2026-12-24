namespace SipatOnline.IntegrationTests.Support;

/// <summary>Needs a running Docker engine (PostgreSQL).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class DockerFactAttribute : FactAttribute
{
    public DockerFactAttribute() => Skip = ExternalPrograms.WithoutDocker;
}
