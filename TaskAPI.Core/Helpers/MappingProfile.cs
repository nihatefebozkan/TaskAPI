using AutoMapper;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;

namespace TaskAPI.Core.Helpers
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<Domain.Entities.Task, TaskDto>()
                .ForMember(dto => dto.AssigneeUsername,
                    option => option.Ignore())
                .ForMember(dto => dto.CreatedByUsername,
                    option => option.Ignore())
                .ForMember(dto => dto.UpdatedByUsername,
                    option => option.Ignore())
                .ForMember(dto => dto.CanEdit,
                    option => option.Ignore())
                .ForMember(dto => dto.CandidateIds,
                    option => option.Ignore())
                .ForMember(dto => dto.CanTake,
                    option => option.Ignore())
                .ForMember(dto => dto.CanRelease,
                    option => option.Ignore())
                .ForMember(dto => dto.DeletedByUsername,
                    option => option.Ignore())
                .ForMember(dto => dto.LabelIds,
                    option => option.Ignore())
                .ForMember(dto => dto.CommentCount,
                    option => option.Ignore())
                .ForMember(dto => dto.AttachmentCount,
                    option => option.Ignore())
                .ForMember(dto => dto.SubTaskCount,
                    option => option.Ignore())
                .ForMember(dto => dto.SubTaskDoneCount,
                    option => option.Ignore())
                .ForMember(dto => dto.DeletedAt,
                    option => option.MapFrom(task => task.DeletedAt.HasValue
                        ? task.DeletedAt.Value.UtcDateTime
                        : (DateTime?)null));
            CreateMap<RolePermission, RolePermissionDto>();

            CreateMap<TaskDto, TaskAPI.Domain.Entities.Task>()
                .ConstructUsing(dto => new TaskAPI.Domain.Entities.Task(
                    dto.Title ?? string.Empty,
                    dto.Description ?? string.Empty,
                    DateTime.UtcNow,
                    dto.DueDate))
                .ForMember(task => task.Title,
                    option => option.NullSubstitute(string.Empty))
                .ForMember(task => task.Description,
                    option => option.NullSubstitute(string.Empty))
                .ForMember(task => task.Id,
                    option => option.Ignore())
                // Numara sunucuda verilir, istemciden gelen değer yok sayılır.
                .ForMember(task => task.Number,
                    option => option.Ignore())
                .ForMember(task => task.CreatedAt,
                    option => option.Ignore())
                .ForMember(task => task.State,
                    option => option.Ignore())
                .ForMember(task => task.DeletedAt,
                    option => option.Ignore())
                .ForMember(task => task.AssigneeId,
                    option => option.Ignore())
                .ForMember(task => task.CreatedById,
                    option => option.Ignore())
                .ForMember(task => task.UpdatedById,
                    option => option.Ignore())
                .ForMember(task => task.DeletedById,
                    option => option.Ignore())
                .ForMember(task => task.UpdatedAt,
                    option => option.Ignore())
                .ForMember(task => task.CompletedAt,
                    option => option.Ignore());

            CreateMap<Role, RoleDto>()
                .ForMember(dto => dto.Permissions,
                    option => option.MapFrom(role => role.Permissions.OrderBy(permission => permission.Module)))
                .ForMember(dto => dto.UserCount,
                    option => option.Ignore());

            CreateMap<Role, RoleSummaryDto>();

            CreateMap<User, UserDto>()
                .ForMember(dto => dto.Roles,
                    option => option.MapFrom(user => user.Roles.OrderBy(role => role.Id)))
                .ForMember(dto => dto.IsAdmin,
                    option => option.MapFrom(user => user.Roles.Any(role => role.Id == RoleRules.AdminRoleId)))
                .ForMember(dto => dto.IsMainAdmin,
                    option => option.Ignore());

            CreateMap<Project, ProjectDto>()
                .ForMember(dto => dto.ManagerUsername,
                    option => option.Ignore())
                .ForMember(dto => dto.IsClosed,
                    option => option.Ignore())
                .ForMember(dto => dto.CanManage,
                    option => option.Ignore())
                .ForMember(dto => dto.IsMember,
                    option => option.Ignore())
                .ForMember(dto => dto.TaskCount,
                    option => option.Ignore())
                .ForMember(dto => dto.CompletedCount,
                    option => option.Ignore())
                .ForMember(dto => dto.MyPermissions,
                    option => option.Ignore());
        }
    }
}