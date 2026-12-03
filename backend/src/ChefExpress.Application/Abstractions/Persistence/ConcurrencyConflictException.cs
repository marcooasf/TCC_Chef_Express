namespace ChefExpress.Application.Abstractions.Persistence;

/// <summary>
/// Thrown by <see cref="IUnitOfWork.SaveChangesAsync"/> when a row changed since it was read (a concurrency token
/// no longer matches), so nothing was saved. Lets services answer with a Portuguese conflict without knowing EF.
/// Example: two clients paying for the same professional, day and period at the same time (task 15).
/// </summary>
public sealed class ConcurrencyConflictException(Exception innerException)
    : Exception("The data changed since it was read; nothing was saved.", innerException);
