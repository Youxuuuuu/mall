using System.ComponentModel.DataAnnotations;
using Mall.Api.Entities;
using Mall.Api.Infrastructure.Auth;
using Mall.Contracts.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Mall.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(UserManager<AppUser> userManager, TokenService tokenService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "用户名、邮箱和密码均不能为空。" });
        }

        if (!new EmailAddressAttribute().IsValid(request.Email))
        {
            return BadRequest(new { message = "邮箱格式不正确。" });
        }

        var existingUser = await userManager.FindByEmailAsync(request.Email.Trim());
        if (existingUser is not null)
        {
            return Conflict(new { message = "该邮箱已经注册。" });
        }

        var user = new AppUser
        {
            UserName = request.UserName.Trim(),
            Email = request.Email.Trim(),
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return BadRequest(new { message = string.Join(" ", result.Errors.Select(x => x.Description)) });
        }

        return Ok(tokenService.CreateToken(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "邮箱和密码不能为空。" });
        }

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            return Unauthorized(new { message = "邮箱或密码错误。" });
        }

        return Ok(tokenService.CreateToken(user));
    }
}
