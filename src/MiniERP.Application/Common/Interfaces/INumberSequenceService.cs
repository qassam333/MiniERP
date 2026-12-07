namespace MiniERP.Application.Common.Interfaces;

public interface INumberSequenceService
{
    /// <summary>
    /// Generates the next document number for the given sequence within the active company.
    /// Must be safe under concurrency.
    /// </summary>
    Task<string> NextAsync(string sequenceCode, CancellationToken cancellationToken = default);
}
