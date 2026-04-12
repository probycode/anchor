using Anchor.Api.Models;

namespace Anchor.Api.Handlers;

public interface ILabelHandler
{
    string Prefix { get; }
    Task OnContainerStarted(string hostName, string containerId, IDictionary<string, string> labels);
    Task OnContainerStopped(string hostName, string containerId);
    Task Reconcile(string hostName, IEnumerable<ManagedService> currentState);
}
