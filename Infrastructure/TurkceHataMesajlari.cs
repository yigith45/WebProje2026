using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Infrastructure;

// ASP.NET Core'un model bağlama (binding) hata mesajlarının Türkçe karşılıkları.
public static class TurkceHataMesajlari
{
    public static void Uygula(MvcOptions options)
    {
        var m = options.ModelBindingMessageProvider;
        m.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
        m.SetMissingBindRequiredValueAccessor(ad => $"{ad} değeri gereklidir.");
        m.SetMissingKeyOrValueAccessor(() => "Bir değer gereklidir.");
        m.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
        m.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçersiz.");
        m.SetValueMustBeANumberAccessor(ad => $"{ad} alanı sayısal bir değer olmalıdır.");
        m.SetAttemptedValueIsInvalidAccessor((deger, ad) => $"'{deger}' değeri {ad} alanı için geçerli değil.");
        m.SetUnknownValueIsInvalidAccessor(ad => $"{ad} için girilen değer geçersiz.");
        m.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
        m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçersiz.");
        m.SetNonPropertyValueMustBeANumberAccessor(() => "Sayısal bir değer girilmelidir.");
    }
}

// Identity'nin (kayıt, şifre vb.) İngilizce hata mesajlarını Türkçeleştirir.
public class TurkceIdentityHatalari : IdentityErrorDescriber
{
    public override IdentityError DefaultError() => new() { Code = nameof(DefaultError), Description = "Bilinmeyen bir hata oluştu." };
    public override IdentityError DuplicateEmail(string email) => new() { Code = nameof(DuplicateEmail), Description = $"'{email}' e-posta adresi zaten kayıtlı." };
    public override IdentityError DuplicateUserName(string userName) => new() { Code = nameof(DuplicateUserName), Description = $"'{userName}' kullanıcı adı zaten kullanılıyor." };
    public override IdentityError InvalidEmail(string? email) => new() { Code = nameof(InvalidEmail), Description = "Geçerli bir e-posta adresi giriniz." };
    public override IdentityError InvalidUserName(string? userName) => new() { Code = nameof(InvalidUserName), Description = "Kullanıcı adı geçersiz karakterler içeriyor." };
    public override IdentityError PasswordTooShort(int length) => new() { Code = nameof(PasswordTooShort), Description = $"Şifre en az {length} karakter olmalıdır." };
    public override IdentityError PasswordRequiresDigit() => new() { Code = nameof(PasswordRequiresDigit), Description = "Şifre en az bir rakam içermelidir." };
    public override IdentityError PasswordRequiresLower() => new() { Code = nameof(PasswordRequiresLower), Description = "Şifre en az bir küçük harf içermelidir." };
    public override IdentityError PasswordRequiresUpper() => new() { Code = nameof(PasswordRequiresUpper), Description = "Şifre en az bir büyük harf içermelidir." };
    public override IdentityError PasswordRequiresNonAlphanumeric() => new() { Code = nameof(PasswordRequiresNonAlphanumeric), Description = "Şifre en az bir özel karakter içermelidir." };
    public override IdentityError PasswordMismatch() => new() { Code = nameof(PasswordMismatch), Description = "Şifre hatalı." };
    public override IdentityError InvalidToken() => new() { Code = nameof(InvalidToken), Description = "Geçersiz anahtar." };
    public override IdentityError UserAlreadyInRole(string role) => new() { Code = nameof(UserAlreadyInRole), Description = $"Kullanıcı zaten '{role}' rolünde." };
    public override IdentityError ConcurrencyFailure() => new() { Code = nameof(ConcurrencyFailure), Description = "Kayıt başka biri tarafından değiştirilmiş, tekrar deneyin." };
}
