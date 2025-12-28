using ChatAppServer.Models;

namespace ChatAppServer.Services.AuthService;

public interface IAuthService
{
    bool UserExists(string email, string? alias = null);
    Task<User?> GetUserByEmail(string email);
    (byte[] hashedPassword, byte[] salt) HashPassword(string password);
    bool VerifyPassword(string password, byte[] hashedPassword, byte[] salt);
    Task<User?> CreateUser(string userName, string email, string lang,
                            string? alias, string? phoneNumber, string? avatarUrl,
                            string? description, byte[] hashedPassword, byte[] salt);
    string CreateToken(User user);
    Task<(string token, DateTime tokenExp)> GenerateAndSaveRefreshToken(User user);
    Task<bool> DeleteRefreshToken(string token);
    Task<User?> GetUserByRefershToken(string token);
}
