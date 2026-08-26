namespace SmartTaskManagement.Application.Interfaces;

public interface ITaskDescriptionAiService
{
    Task<string> ImproveDescriptionAsync(string rawDescription, CancellationToken ct = default);
}
