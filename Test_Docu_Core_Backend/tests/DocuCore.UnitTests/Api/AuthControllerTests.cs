using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DocuCore.Api.Configuration;
using DocuCore.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace DocuCore.UnitTests.Api;

public sealed class AuthControllerTests
{
    private readonly AuthController _controller;
    private readonly JwtOptions _jwtOptions;

    public AuthControllerTests()
    {
        _jwtOptions = new JwtOptions
        {
            Secret = "DocuCore_TestOnly_Secret_Key_Min32Chars!!",
            Issuer = "DocuCore.Test",
            Audience = "DocuCore.Test.Api",
            ExpirationMinutes = 60
        };
        _controller = new AuthController(Options.Create(_jwtOptions));
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    [Fact]
    public void Login_ValidAdmin_ReturnsOkWithToken()
    {
        var request = new LoginRequest("admin", "Admin1234!");

        var result = _controller.Login(request);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<LoginResponse>().Subject;
        response.Token.Should().NotBeNullOrWhiteSpace();
        response.Role.Should().Be("Admin");
        response.ExpiresInMinutes.Should().Be(60);
    }

    [Fact]
    public void Login_ValidEditor_ReturnsOkWithEditorRole()
    {
        var request = new LoginRequest("editor", "Editor1234!");

        var result = _controller.Login(request);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<LoginResponse>().Subject;
        response.Role.Should().Be("Editor");
    }

    [Fact]
    public void Login_ValidReader_ReturnsOkWithReaderRole()
    {
        var request = new LoginRequest("reader", "Reader1234!");

        var result = _controller.Login(request);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<LoginResponse>().Subject;
        response.Role.Should().Be("Reader");
    }

    [Fact]
    public void Login_InvalidUsername_ReturnsUnauthorized()
    {
        var request = new LoginRequest("nonexistent", "password");

        var result = _controller.Login(request);

        var unauthorizedResult = result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        var problem = unauthorizedResult.Value.Should().BeOfType<ProblemDetails>().Subject;
        problem.Status.Should().Be(401);
        problem.Title.Should().Be("Invalid Credentials");
    }

    [Fact]
    public void Login_WrongPassword_ReturnsUnauthorized()
    {
        var request = new LoginRequest("admin", "WrongPassword!");

        var result = _controller.Login(request);

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void Login_CaseInsensitiveUsername_ReturnsOk()
    {
        var request = new LoginRequest("ADMIN", "Admin1234!");

        var result = _controller.Login(request);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public void Login_TokenContainsExpectedClaims()
    {
        var request = new LoginRequest("admin", "Admin1234!");

        var result = _controller.Login(request);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<LoginResponse>().Subject;

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(response.Token);
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == "admin");
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Email && c.Value == "admin@docucore.dev");
        jwt.Claims.Should().Contain(c => c.Type == "role" && c.Value == "Admin");
        jwt.Issuer.Should().Be("DocuCore.Test");
    }

    [Fact]
    public void Me_WithAuthenticatedUser_ReturnsOk()
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, "testuser"),
            new Claim(ClaimTypes.Role, "Admin")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(identity);

        var result = _controller.Me();

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<MeResponse>().Subject;
        response.Username.Should().Be("testuser");
        response.Role.Should().Be("Admin");
    }

    [Fact]
    public void Me_WithNoSubClaim_UsesNameIdentifier()
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "fallbackuser"),
            new Claim(ClaimTypes.Role, "Reader")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(identity);

        var result = _controller.Me();

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<MeResponse>().Subject;
        response.Username.Should().Be("fallbackuser");
    }

    [Fact]
    public void Me_WithNoClaims_ReturnsUnknown()
    {
        var identity = new ClaimsIdentity();
        _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(identity);

        var result = _controller.Me();

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<MeResponse>().Subject;
        response.Username.Should().Be("unknown");
        response.Role.Should().Be("unknown");
    }
}
