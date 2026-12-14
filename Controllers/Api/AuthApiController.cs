using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly JwtTokenService _jwt;

    public AuthApiController(UserManager<ApplicationUser> users, JwtTokenService jwt)
    {
        _users = users;
        _jwt = jwt;
    }

    // POST api/auth/token : e-posta + şifre ile giriş, JWT döner
    [HttpPost("token")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenYanitDto>> Token(TokenIstekDto istek)
    {
        var kullanici = await _users.FindByEmailAsync(istek.Email);
        if (kullanici == null || !await _users.CheckPasswordAsync(kullanici, istek.Sifre))
            return Unauthorized(new { hata = "E-posta veya şifre hatalı." }); // 401

        var roller = (await _users.GetRolesAsync(kullanici)).ToArray();
        var (token, bitis) = _jwt.Uret(kullanici, roller);
        return Ok(new TokenYanitDto(token, bitis, roller)); // 200
    }
}
