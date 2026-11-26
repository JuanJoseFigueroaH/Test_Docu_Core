using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DocuCore.Api.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DocuCore.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Tags("Authentication")]
public sealed class AuthController(IOptions<JwtOptions> jwtOptions) : ControllerBase
{
    private static readonly Dictionary<string, UserInfo> Users = new(StringComparer.OrdinalIgnoreCase)
    {
        ["admin"] = new("admin", "Admin1234!", "Admin", "admin@docucore.dev"),
        ["editor"] = new("editor", "Editor1234!", "Editor", "editor@docucore.dev"),
        ["reader"] = new("reader", "Reader1234!", "Reader", "reader@docucore.dev"),
    };

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        if (!Users.TryGetValue(request.Username, out var user) || user.Password != request.Password)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Invalid Credentials",
                Detail = "The username or password is incorrect.",
                Instance = HttpContext.Request.Path
            });
        }

        var opts = jwtOptions.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opts.Secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Username),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("role", user.Role),
        };

        var token = new JwtSecurityToken(
            issuer: opts.Issuer,
            audience: opts.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(opts.ExpirationMinutes),
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        return Ok(new LoginResponse(tokenString, user.Role, opts.ExpirationMinutes));
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(MeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Me()
    {
        var username = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                    ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? "unknown";
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "unknown";
        return Ok(new MeResponse(username, role));
    }

    private sealed record UserInfo(string Username, string Password, string Role, string Email);
}

public sealed record LoginRequest(string Username, string Password);
public sealed record LoginResponse(string Token, string Role, int ExpiresInMinutes);
public sealed record MeResponse(string Username, string Role);
