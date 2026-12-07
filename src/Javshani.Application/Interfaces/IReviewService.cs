namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Reviews;
using Javshani.Common.Models;

public interface IReviewService
{
    Task CreateAndNotifyAsync(int appointmentId);
    Task<PublicReviewDto> GetByTokenAsync(string token);
    Task<bool> SubmitAsync(string token, SubmitReviewRequest request);
    Task<PagedResult<AdminReviewDto>> GetSubmittedAsync(ReviewFilterRequest filter);
}
