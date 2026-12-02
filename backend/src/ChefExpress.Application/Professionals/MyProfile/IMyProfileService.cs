using ChefExpress.Application.Common;

namespace ChefExpress.Application.Professionals.MyProfile;

/// <summary>Use cases of the "Meu Perfil" screen (task 6). Always about the logged-in professional.</summary>
public interface IMyProfileService
{
    Task<Result<MyProfileResponse>> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<MyProfileResponse>> UpdateAsync(Guid userId, UpdateMyProfileRequest request, CancellationToken cancellationToken = default);
}
