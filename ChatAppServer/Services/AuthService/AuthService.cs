using System.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;

using ChatAppServer.Data;
using ChatAppServer.Models;
using ProfileModel = ChatAppServer.Models.Profile;

namespace ChatAppServer.Services.AuthService;

public class AuthService : IAuthService
{
    private readonly IConfiguration _config;
    private readonly ChatAppDbContext _context;

    public AuthService(IConfiguration config, ChatAppDbContext context)
    {
        _config = config;
        _context = context;
    }

    public string CreateToken(User user)
    {
        List<Claim> claims = [
            new (ClaimTypes.Name, user.Username),
            new (ClaimTypes.Email, user.Email),
            new (ClaimTypes.NameIdentifier, user.Id.ToString()),
        ];

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config.GetValue<string>("JwtSettings:Token")!));

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512);

        var tokenDescriptor = new JwtSecurityToken(
            expires: DateTime.Now.AddMinutes(15),
            signingCredentials: creds,
            claims: claims);

        var token = new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);

        return token;
    }
    public async Task<User?> CreateUser(string userName, string email, string lang, 
                            string? alias, string? phoneNumber, string? avatarUrl, 
                            string? description, byte[] hashedPassword, byte[] salt)
    {
        var user = new User
        {
            Email = email,
            Username = userName,
            Language = lang,
            Password = hashedPassword,
            PasswordSalt = salt,
            Alias = alias,
            PhoneNumber = phoneNumber,
            AvatarUrl = avatarUrl,
            Description = description,
            CreatedAt = DateTime.UtcNow,
        };

        _context.Users.Add(user);

        var profile = new ProfileModel
        {
            UserId = user.Id
        };

        _context.Profiles.Add(profile);

        int result = await _context.SaveChangesAsync();

        return result > 0 ? user : null;
    }
    public bool UserExists(string email, string? alias = null) => _context.Users.Any(u => u.Email == email || alias != null && string.Equals(alias, u.Alias));
    public (byte[] hashedPassword, byte[] salt) HashPassword(string password)
    {
        byte[] salt = new byte[128 / 8];

        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetNonZeroBytes(salt);
        }

        var hashedPassword = GetHashedPassword(password, salt);

        return (hashedPassword, salt);
    }
    public Task<User?> GetUserByEmail(string email) => _context.Users.FirstOrDefaultAsync(u => u.Email == email);
    public bool VerifyPassword(string password, byte[] hashedPassword, byte[] salt)
    {
        var newHashedPassword = GetHashedPassword(password, salt);

        return newHashedPassword.SequenceEqual(hashedPassword);
    }
    public async Task<(string token, DateTime tokenExp)> GenerateAndSaveRefreshToken(User user)
    {
        await RemoveExpiredRefreshTokens(user);

        RefreshToken refreshToken;

        var existingRefreshToken = await GetRefreshToken(user);

        if (existingRefreshToken != null)
        {
            refreshToken = existingRefreshToken;
            refreshToken.ExpiryDate = DateTime.UtcNow;
            refreshToken.Body = GenerateRefreshToken();

            _context.RefreshTokens.Update(refreshToken);
        } else
        {
            refreshToken = new RefreshToken
            {
                Body = GenerateRefreshToken(),
                ExpiryDate = DateTime.UtcNow.AddDays(7),
                UserId = user.Id
            };

            _context.RefreshTokens.Add(refreshToken);
        }

        await _context.SaveChangesAsync();

        return (refreshToken.Body, refreshToken.ExpiryDate);
    }
    public async Task<bool> DeleteRefreshToken(string token)
    {
        var rt = await _context.RefreshTokens.FirstOrDefaultAsync(rt => rt.Body == token);

        if (rt is null)
            return false;

        _context.RefreshTokens.Remove(rt);

        int result = await _context.SaveChangesAsync();

        return result > 0;
    }
    public async Task<User?> GetUserByRefershToken(string token)
    {
        var rt = await _context.RefreshTokens.FirstOrDefaultAsync(rt => rt.Body == token);
        var user = await _context.Users.FirstOrDefaultAsync(u => rt != null && u.Id == rt.UserId);
        return user;
    }

    private byte[] GetHashedPassword(string password, byte[] salt)
    {
        var tokenKeyString = _config.GetSection("AppSettings:PasswordKey")!.Value;

        var saltAndKeyString = Encoding.ASCII.GetBytes(tokenKeyString + Convert.ToBase64String(salt));

        return KeyDerivation.Pbkdf2(
            password: password,
            salt: saltAndKeyString,
            prf: KeyDerivationPrf.HMACSHA256,
            iterationCount: 100000,
            numBytesRequested: 256 / 8);
    }
    private Task<RefreshToken?> GetRefreshToken(User user) => _context
            .RefreshTokens
            .FirstOrDefaultAsync(rt => rt.UserId == user.Id);
    private async Task RemoveExpiredRefreshTokens(User user)
    {
        IEnumerable<RefreshToken> expiredRefreshTokens = _context
            .RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.ExpiryDate > DateTime.UtcNow);

        if(expiredRefreshTokens.Any())
        {
            _context.RefreshTokens.RemoveRange(expiredRefreshTokens);
            await _context.SaveChangesAsync();
        }
    }
    private static string GenerateRefreshToken()
    {
        byte[] randomNumber = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }
}
