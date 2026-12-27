using System.Net.Mail;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Exceptions;

namespace AlgoVision.Business.Validators;

public static class InputValidators
{
    public static void ValidateRegistration(UserRegisterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || dto.Username.Trim().Length < 3)
            throw new ValidationException("Kullanıcı adı en az 3 karakter olmalıdır.");
        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 8)
            throw new ValidationException("Parola en az 8 karakter olmalıdır.");
        if (string.IsNullOrWhiteSpace(dto.Email) || !MailAddress.TryCreate(dto.Email.Trim(), out _))
            throw new ValidationException("Geçerli bir e-posta adresi girilmelidir.");
    }

    public static void ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !MailAddress.TryCreate(email.Trim(), out _))
            throw new ValidationException("Geçerli bir e-posta adresi girilmelidir.");
    }

    public static void ValidateAlgorithmInput(string name, string bestCase, string averageCase, string worstCase, string space)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ValidationException("Algoritma adı boş olamaz.");
        if (string.IsNullOrWhiteSpace(bestCase) || string.IsNullOrWhiteSpace(averageCase) ||
            string.IsNullOrWhiteSpace(worstCase) || string.IsNullOrWhiteSpace(space))
            throw new ValidationException("Karmaşıklık alanları boş bırakılamaz.");
    }

    /// <summary>Reads integers separated by commas, semicolons or whitespace; brackets of a JSON array are accepted.</summary>
    public static int[] ParseIntegerList(string? text)
    {
        var parts = (text ?? string.Empty).Split(new[] { ',', ';', ' ', '\t', '\r', '\n', '[', ']' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            throw new ValidationException("En az bir tam sayı girilmelidir.");

        var values = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], out values[i]))
                throw new ValidationException($"'{parts[i]}' geçerli bir tam sayı değil. Değerleri virgülle ayırın.");
        }
        return values;
    }

    public static void ValidateDataset(string name, string data)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ValidationException("Veri kümesi adı boş olamaz.");
        if (string.IsNullOrWhiteSpace(data))
            throw new ValidationException("Veri kümesi içeriği boş olamaz.");
    }
}
