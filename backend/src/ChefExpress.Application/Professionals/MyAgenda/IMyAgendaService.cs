using ChefExpress.Application.Common;

namespace ChefExpress.Application.Professionals.MyAgenda;

/// <summary>Agenda of free days of the logged-in professional (task 7).</summary>
public interface IMyAgendaService
{
    /// <summary>Days from today on, in date order, booked ones included.</summary>
    Task<Result<IReadOnlyList<AvailableDateResponse>>> ListAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Puts the day in the agenda, or changes its periods.</summary>
    Task<Result<AvailableDateResponse>> SetAsync(Guid userId, DateOnly date, SetAvailableDateRequest request, CancellationToken cancellationToken = default);

    /// <summary>Removes the day. Returns null on success.</summary>
    Task<Error?> RemoveAsync(Guid userId, DateOnly date, CancellationToken cancellationToken = default);
}
