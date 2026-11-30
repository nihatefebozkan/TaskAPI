using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Helpers;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.Service.Services
{
    public class UserService(
        IUserRepository userRepository,
        IMapper mapper,
        ILogger<UserService> logger,
        IHttpContextAccessor httpContextAccessor,
        IConfiguration configuration,
        IAvatarStore avatarStore) : IUserService
    {
        public async Task<List<UserDto>> GetAll(UserFilterDto filter)
        {
            return await MethodExecutor.ExecuteAsync<List<UserDto>>(
                async () =>
                {
                    UserRules.EnsureFilter(filter);

                    var users = await userRepository.GetAll(filter);
                    var dtos = mapper.Map<List<UserDto>>(users) ?? throw new TaskApiException(ErrorCodes.InternalServerError, "Users could not be mapped to DTO.", 500);
                    var mainAdminUsername = configuration["Admin:Username"];

                    foreach (var dto in dtos)
                        dto.IsMainAdmin = RoleRules.IsMainAdmin(dto.Username, mainAdminUsername);

                    return dtos;

                }, logger, httpContextAccessor, nameof(GetAll));
        }

        // Kendi profil resmini yükler; eski dosya silinir. Dosya adı sürüm içerir (önbellek tazelenir).
        public async Task<bool> UploadAvatar(byte[] content)
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var user = UserAccessRules.RequireExistingUser(await userRepository.GetById(userId));

                    AvatarRules.EnsureSize(content.LongLength);
                    var (_, extension) = AvatarRules.DetectImage(content);
                    var fileName = $"{userId}_{DateTime.UtcNow.Ticks}.{extension}";

                    await avatarStore.Save(fileName, content);
                    await userRepository.SetAvatar(userId, fileName);

                    if (!string.IsNullOrEmpty(user.AvatarFile))
                        avatarStore.Delete(user.AvatarFile);

                    return true;

                }, logger, httpContextAccessor, nameof(UploadAvatar));
        }

        public async Task<bool> DeleteAvatar()
        {
            return await MethodExecutor.ExecuteAsync<bool>(
                async () =>
                {
                    var userId = UserAccessRules.GetPreparedUserId(httpContextAccessor.HttpContext);
                    var user = UserAccessRules.RequireExistingUser(await userRepository.GetById(userId));

                    await userRepository.SetAvatar(userId, null);

                    if (!string.IsNullOrEmpty(user.AvatarFile))
                        avatarStore.Delete(user.AvatarFile);

                    return true;

                }, logger, httpContextAccessor, nameof(DeleteAvatar));
        }

        // Giriş yapmış herkes başka kullanıcının resmini görebilir; resmi yoksa null (204).
        public async Task<AvatarDto?> GetAvatar(string username)
        {
            return await MethodExecutor.ExecuteAsync<AvatarDto?>(
                async () =>
                {
                    var user = await userRepository.GetByUsername(username ?? string.Empty);
                    if (user is null || string.IsNullOrEmpty(user.AvatarFile))
                        return null;

                    var content = await avatarStore.Read(user.AvatarFile);
                    if (content is null)
                        return null;

                    return new AvatarDto { Content = content, ContentType = AvatarRules.ContentTypeOf(user.AvatarFile) };

                }, logger, httpContextAccessor, nameof(GetAvatar));
        }

        public async Task<UserDto> Get(int id)
        {
            return await MethodExecutor.ExecuteAsync<UserDto>(
                async () =>
                {
                    var user = UserRules.RequireUser(await userRepository.GetWithRoles(id));
                    var dto = mapper.Map<UserDto>(user) ?? throw new TaskApiException(ErrorCodes.InternalServerError, "User could not be mapped to DTO.", 500);

                    dto.IsMainAdmin = RoleRules.IsMainAdmin(user.Username, configuration["Admin:Username"]);

                    return dto;

                }, logger, httpContextAccessor, nameof(Get));
        }
    }
}