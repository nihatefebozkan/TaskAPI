using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    public interface IProjectService
    {
        Task<ProjectDto> Add(ProjectDto dto);
        Task<ProjectDto> Update(int id, ProjectDto dto, bool adjustTasks);
        Task<ProjectDto> Get(int id);
        Task<List<ProjectDto>> GetAll();
        Task<List<ProjectMemberDto>> GetMembers(int id);
        Task<ProjectMemberDto> FindUser(int id, int userId);
        Task<List<ProjectMemberDto>> SearchUsers(int id, string? search);
        Task<ProjectSummaryDto> GetSummary(int id);
        Task<List<ProjectColumnDto>> GetColumns(int id);
        Task<List<ProjectColumnDto>> AddColumn(ProjectColumnDto dto);
        Task<List<ProjectColumnDto>> RenameColumn(int columnId, string? name);
        Task<List<ProjectColumnDto>> ReorderColumns(ColumnOrderDto dto);
        Task<List<ProjectColumnDto>> DeleteColumn(int columnId);
        Task<List<ProjectMemberDto>> AddMember(int id, int userId);
        Task<bool> Leave(int id);
        Task<List<ProjectMemberDto>> RemoveMember(int id, int userId);
        Task<ProjectDto> Close(int id);
        Task<ProjectDto> Reopen(int id);
        Task<List<UserProjectDto>> GetUserProjects(int userId);
        Task<ProjectDto> TransferManager(int id, int userId);
    }
}