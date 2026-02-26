using DigContMngtAndSubsPtfrmApi.Dtos.Library;

namespace DigContMngtAndSubsPtfrmApi.Services.Interfaces
{
    public interface IAdminMediaLibraryService
    {
        /// <summary>
        /// Returns a unified, paged list of Videos, Articles, and Podcasts
        /// uploaded by the specified admin user.
        /// </summary>
        Task<PagedAdminLibraryDto> GetLibraryAsync(Guid adminUserId, AdminLibraryFilter filter, CancellationToken ct = default);
    }
}