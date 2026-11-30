using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    public interface ILabelService
    {
        Task<List<ProjectLabelDto>> GetAll(int projectId);
        Task<List<ProjectLabelDto>> Add(ProjectLabelDto dto);
        Task<List<ProjectLabelDto>> Update(int id, ProjectLabelDto dto);
        Task<List<ProjectLabelDto>> Delete(int id);
        Task<List<int>> SetTaskLabels(int taskId, List<int> labelIds);
    }
}
