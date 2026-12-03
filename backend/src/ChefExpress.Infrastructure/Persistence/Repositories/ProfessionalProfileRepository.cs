using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Domain.Professionals;

using Microsoft.EntityFrameworkCore;

namespace ChefExpress.Infrastructure.Persistence.Repositories;

internal sealed class ProfessionalProfileRepository(AppDbContext db) : IProfessionalProfileRepository
{
    // Tracked (no AsNoTracking) on purpose: the service changes the profile and then saves it.
    public Task<ProfessionalProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        db.ProfessionalProfiles
            .Include(p => p.User)
            .Include(p => p.Skills)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Skill>> GetSkillsByIdsAsync(
        IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
        await db.Skills.Where(s => ids.Contains(s.Id)).ToListAsync(cancellationToken);

    // Tracked as well: the agenda service changes the days and then saves.
    public Task<ProfessionalProfile?> GetWithAgendaByUserIdAsync(
        Guid userId, DateOnly from, CancellationToken cancellationToken = default) =>
        db.ProfessionalProfiles
            .Include(p => p.AvailableDates.Where(d => d.Date >= from))
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
}
