using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

using ChatAppServer.Models.Dtos;
using ChatAppServer.Models.Dtos.Auth;
using ChatAppServer.Services.AuthService;
using ChatAppServer.Services.FileService;

namespace ChatAppServer.Controllers;

[ApiController]
[Route("Api/[controller]/[action]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IFileService _fileService;

    public AuthController(IAuthService authService, IFileService fileService)
    {
        _authService = authService;
        _fileService = fileService;
    }

    [HttpPost]
    [ProducesResponseType<AuthActionResponse>(201)]
    [ProducesResponseType<JustMessageResponse>(400)]
    public async Task<IActionResult> Signup([FromForm] UserSignupDto userSignup)
    {
        if (_authService.UserExists(userSignup.Email, userSignup.Alias))
            return BadRequest(new JustMessageResponse("User already exists"));

        string? imageUrl = userSignup.Avatar is not null
                                     ? await _fileService.UploadImageAsync(userSignup.Avatar) 
                                     : null;

        var (hashedPassword, salt) = _authService.HashPassword(userSignup.Password);

        var user = await _authService.CreateUser(userSignup.UserName, userSignup.Email,
                                                 userSignup.Language, userSignup.Alias,
                                                 userSignup.PhoneNumber, imageUrl,
                                                 userSignup.Description, hashedPassword, salt);

        if (user is null)
            return BadRequest(new JustMessageResponse("User not created"));
        
        var accessToken = _authService.CreateToken(user);
        var (refreshToken, tokenExp) = await _authService.GenerateAndSaveRefreshToken(user);

        Response.Cookies.Append("X-Refresh-Token", refreshToken, new() { HttpOnly = true, Expires = tokenExp, Secure = true, SameSite = SameSiteMode.None });

        var routesValue = new { userId = user.Id };
        
        return CreatedAtRoute("GetUserById", routesValue, new AuthActionResponse("Succesfully signed up!", accessToken));
    }

    [HttpPost]
    [ProducesResponseType<AuthActionResponse>(200)]
    [ProducesResponseType<JustMessageResponse>(400)]
    public async Task<IActionResult> Login([FromBody] UserLoginDto userLogin)
    {
        const string COOKIE_KEY = "X-Refresh-Token";

        var user = await _authService.GetUserByEmail(userLogin.Email);

        if (user == null || !_authService.VerifyPassword(userLogin.Password, user!.Password, user!.PasswordSalt))
            return BadRequest(new JustMessageResponse("Invalid credentials"));

        var token = _authService.CreateToken(user);
        var (refreshToken, tokenExp) = await _authService.GenerateAndSaveRefreshToken(user);

        Response.Cookies.Append(COOKIE_KEY, refreshToken, new() { HttpOnly = true, Expires = tokenExp, Secure = true, SameSite = SameSiteMode.None });

        return Ok(new AuthActionResponse("Successfully logged in!", token));
    }

    [HttpGet]
    [ProducesResponseType<AuthActionResponse>(200)]
    [ProducesResponseType<JustMessageResponse>(404)]
    [ProducesResponseType<JustMessageResponse>(400)]
    public async Task<IActionResult> UpdateRefreshToken()
    {
        const string COOKIE_KEY = "X-Refresh-Token";
        Console.WriteLine($"Cookies: {string.Join(", ", Request.Cookies)}");
        if (!Request.Cookies.TryGetValue(COOKIE_KEY, out var refreshToken) && string.IsNullOrEmpty(refreshToken))
            return NotFound(new JustMessageResponse("Updating refresh token failed"));
        var user = await _authService.GetUserByRefershToken(refreshToken);

        if (user is null)
            return BadRequest(new JustMessageResponse("Updating refresh token failed"));

        var accessToken = _authService.CreateToken(user);
        var (newRefreshToken, newTokenExp) = await _authService.GenerateAndSaveRefreshToken(user);

        Response.Cookies.Append(COOKIE_KEY, newRefreshToken, new() { HttpOnly = true, Expires = newTokenExp, Secure = true, SameSite = SameSiteMode.None });

        return Ok(new AuthActionResponse("Refresh token updated successfully", accessToken));
    }

    [Authorize]
    [HttpPost]
    [ProducesResponseType(204)]
    [ProducesResponseType<JustMessageResponse>(400)]
    public async Task<IActionResult> Logout()
    {
        const string COOKIE_KEY = "X-Refresh-Token";
        var token = Request.Cookies.FirstOrDefault(c => c.Key == COOKIE_KEY).Value;

        if (string.IsNullOrEmpty(token) || !await _authService.DeleteRefreshToken(token))
            return BadRequest(new JustMessageResponse("Logging out failed"));

        Response.Cookies.Delete(COOKIE_KEY, new() { HttpOnly = true, Secure = true, SameSite = SameSiteMode.None });
        return NoContent();
    }
}


