using System.Security.Cryptography;
using System.Text;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Exceptions;
using AlgoVision.Core.Interfaces;

namespace AlgoVision.Business.Services;

public class AuthenticationService
{
    private readonly IUnitOfWork _uow;

    public AuthenticationService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public async Task<UserDto> LoginAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            throw new ValidationException("Kullanıcı adı ve parola boş olamaz.");
        }

        var users = await _uow.Users.FindAsync(u => u.Username.ToLower() == username.Trim().ToLower());
        var user = users.FirstOrDefault();

        if (user == null)
        {
            throw new ValidationException("Geçersiz kullanıcı adı veya parola.");
        }

        var hash = HashPassword(password);
        if (user.PasswordHash != hash)
        {
            throw new ValidationException("Geçersiz kullanıcı adı veya parola.");
        }

        return new UserDto(user.Id, user.Username, user.Email, user.DisplayName, user.CreatedAt);
    }

    public async Task<UserDto> RegisterAsync(UserRegisterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || dto.Username.Length < 3)
        {
            throw new ValidationException("Kullanıcı adı en az 3 karakter olmalıdır.");
        }

        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
        {
            throw new ValidationException("Parola en az 6 karakter olmalıdır.");
        }

        var usernameExists = await _uow.Users.ExistsAsync(u => u.Username.ToLower() == dto.Username.Trim().ToLower());
        if (usernameExists)
        {
            throw new ValidationException("Bu kullanıcı adı zaten kullanılmaktadır.");
        }

        var emailExists = await _uow.Users.ExistsAsync(u => u.Email.ToLower() == dto.Email.Trim().ToLower());
        if (emailExists)
        {
            throw new ValidationException("Bu e-posta adresi zaten kullanılmaktadır.");
        }

        var user = new User(dto.Username.Trim(), dto.Email.Trim(), HashPassword(dto.Password), dto.DisplayName);
        await _uow.Users.AddAsync(user);
        await _uow.SaveChangesAsync();

        return new UserDto(user.Id, user.Username, user.Email, user.DisplayName, user.CreatedAt);
    }
}
