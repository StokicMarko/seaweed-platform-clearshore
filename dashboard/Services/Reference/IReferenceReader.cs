using ApiContracts.Reference;

namespace Dashboard.Services.Reference;

public interface IReferenceReader
{
    Task<ReferenceTotalDto> GetTotalAsync(CancellationToken cancellationToken = default);
}