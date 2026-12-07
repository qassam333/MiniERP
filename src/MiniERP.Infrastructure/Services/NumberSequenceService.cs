using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities.System;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.Infrastructure.Services;

public sealed class NumberSequenceService : INumberSequenceService
{
    private readonly MiniErpDbContext _db;
    private readonly ICurrentCompanyContext _companyContext;

    public NumberSequenceService(MiniErpDbContext db, ICurrentCompanyContext companyContext)
    {
        _db = db;
        _companyContext = companyContext;
    }

    public async Task<string> NextAsync(string sequenceCode, CancellationToken cancellationToken = default)
    {
        if (!_companyContext.CompanyId.HasValue)
            throw new InvalidOperationException("No active company selected.");

        var companyId = _companyContext.CompanyId.Value;
        var normalized = sequenceCode.Trim().ToUpperInvariant();

        // For SQL Server we use a transaction to keep allocation atomic.
        // For non-relational providers (tests), we fall back to a simple tracked update.
        if (_db.Database.IsRelational())
        {
            await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
            var sequence = await _db.NumberSequences
                .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.SequenceCode == normalized, cancellationToken);

            if (sequence is null)
            {
                var company = await _db.Companies.SingleAsync(c => c.RecId == companyId, cancellationToken);
                sequence = new NumberSequence(companyId, company.DataAreaId, normalized, normalized + "-", 1, 6);
                _db.NumberSequences.Add(sequence);
                await _db.SaveChangesAsync(cancellationToken);
            }

            var value = sequence.AllocateNext();
            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return value;
        }
        else
        {
            var sequence = await _db.NumberSequences
                .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.SequenceCode == normalized, cancellationToken);
            if (sequence is null)
            {
                var company = await _db.Companies.SingleAsync(c => c.RecId == companyId, cancellationToken);
                sequence = new NumberSequence(companyId, company.DataAreaId, normalized, normalized + "-", 1, 6);
                _db.NumberSequences.Add(sequence);
                await _db.SaveChangesAsync(cancellationToken);
            }
            var value = sequence.AllocateNext();
            await _db.SaveChangesAsync(cancellationToken);
            return value;
        }
    }
}
