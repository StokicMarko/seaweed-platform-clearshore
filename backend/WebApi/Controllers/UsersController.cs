using ApiContracts.Users;
using Microsoft.AspNetCore.Mvc;
using Services;
using WebApi.Mappers;

namespace WebApi.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(IConfiguredUsers configuredUsers) : ControllerBase
{
    [HttpGet]
    public ActionResult<List<UserDto>> GetAll()
    {
        return configuredUsers.GetAll().Select(DtoMapper.ToDto).ToList();
    }
}
