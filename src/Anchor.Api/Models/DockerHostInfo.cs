namespace Anchor.Api.Models;

public class DockerHostInfo
{
    public string Name { get; set; } = string.Empty;
    public bool Connected { get; set; }
    public int ContainerCount { get; set; }
    public DateTime? LastSeen { get; set; }
}
