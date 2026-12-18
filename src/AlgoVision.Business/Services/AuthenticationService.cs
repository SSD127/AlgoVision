using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Exceptions;
using AlgoVision.Core.Interfaces;
using AlgoVision.Core.Security;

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
        return PasswordHasher.Hash(password);
    }

    public async Task<UserDto> LoginAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            throw new ValidationException("Kullanıcı adı ve parola boş olamaz.");
        }

        var normalizedUsername = username.Trim().ToUpperInvariant();
        var users = await _uow.Users.FindAsync(u => u.Username.ToUpper() == normalizedUsername);
        var user = users.FirstOrDefault();

        if (user == null)
        {
            throw new ValidationException("Geçersiz kullanıcı adı veya parola.");
        }

        if (!PasswordHasher.Verify(password, user.PasswordHash))
        {
            throw new ValidationException("Geçersiz kullanıcı adı veya parola.");
        }

        if (PasswordHasher.NeedsRehash(user.PasswordHash))
        {
            user.PasswordHash = HashPassword(password);
            _uow.Users.Update(user);
            await _uow.SaveChangesAsync();
        }

        return new UserDto(user.Id, user.Username, user.Email, user.DisplayName, user.CreatedAt);
    }

    public async Task<UserDto> RegisterAsync(UserRegisterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || dto.Username.Trim().Length < 3)
        {
            throw new ValidationException("Kullanıcı adı en az 3 karakter olmalıdır.");
        }

        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 8)
        {
            throw new ValidationException("Parola en az 8 karakter olmalıdır.");
        }

        var usernameExists = await _uow.Users.ExistsAsync(u => u.Username.ToLower() == dto.Username.Trim().ToLower());
        if (usernameExists)
        {
            throw new ValidationException("Bu kullanıcı adı zaten kullanılmaktadır.");
        }

        if (string.IsNullOrWhiteSpace(dto.Email) || !System.Net.Mail.MailAddress.TryCreate(dto.Email.Trim(), out _))
            throw new ValidationException("Geçerli bir e-posta adresi girilmelidir.");

        var emailExists = await _uow.Users.ExistsAsync(u => u.Email.ToUpper() == dto.Email.Trim().ToUpperInvariant());
        if (emailExists)
        {
            throw new ValidationException("Bu e-posta adresi zaten kullanılmaktadır.");
        }

        var user = new User(dto.Username.Trim(), dto.Email.Trim(), HashPassword(dto.Password), dto.DisplayName);
        await _uow.Users.AddAsync(user);
        await _uow.SaveChangesAsync();

        return new UserDto(user.Id, user.Username, user.Email, user.DisplayName, user.CreatedAt);
    }

    public async Task<UserDto> UpdateProfileAsync(int userId, string email, string? displayName)
    {
        if (string.IsNullOrWhiteSpace(email) || !System.Net.Mail.MailAddress.TryCreate(email.Trim(), out _))
            throw new ValidationException("Geçerli bir e-posta adresi girilmelidir.");

        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new EntityNotFoundException(nameof(User), userId);
        var normalizedEmail = email.Trim().ToUpperInvariant();
        if (await _uow.Users.ExistsAsync(u => u.Id != userId && u.Email.ToUpper() == normalizedEmail))
            throw new ValidationException("Bu e-posta adresi başka bir hesapta kullanılıyor.");

        user.Email = email.Trim();
        user.DisplayName = string.IsNullOrWhiteSpace(displayName) ? user.Username : displayName.Trim();
        _uow.Users.Update(user);
        await _uow.SaveChangesAsync();
        return new UserDto(user.Id, user.Username, user.Email, user.DisplayName, user.CreatedAt);
    }

    public async Task ChangePasswordAsync(int userId, string currentPassword, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
            throw new ValidationException("Mevcut ve yeni parola zorunludur.");
        if (newPassword.Length < 8)
            throw new ValidationException("Yeni parola en az 8 karakter olmalıdır.");
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new EntityNotFoundException(nameof(User), userId);
        if (!PasswordHasher.Verify(currentPassword, user.PasswordHash))
            throw new ValidationException("Mevcut parola doğru değil.");
        user.PasswordHash = HashPassword(newPassword);
        _uow.Users.Update(user);
        await _uow.SaveChangesAsync();
    }
}
