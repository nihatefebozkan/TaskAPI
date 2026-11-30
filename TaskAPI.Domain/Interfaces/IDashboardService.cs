using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardSummaryDto> GetSummary(int? projectId, bool managed);
    }
}
