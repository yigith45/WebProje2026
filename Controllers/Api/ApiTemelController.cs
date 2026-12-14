using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// Tüm API controller'larının tabanı: JWT zorunlu, hatalı doğrulamada otomatik 400 döner.
[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public abstract class ApiTemelController : ControllerBase
{
    protected Kullanici Kullanici => User.ToKullanici();
}
