using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;

namespace VetKlinik.Infrastructure;

// Formlardaki ondalık sayıları hem "3,84" hem "3.84" olarak kabul eder; ikisi de 3,84 olarak kaydedilir.
// (Varsayılan bağlayıcı Türkçe kültürde "3.84" yazısını binlik ayracı sayıp 384 yapıyordu.)
public class OndalikModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext ctx)
    {
        var sonuc = ctx.ValueProvider.GetValue(ctx.ModelName);
        if (sonuc == ValueProviderResult.None) return Task.CompletedTask;

        ctx.ModelState.SetModelValue(ctx.ModelName, sonuc);
        var metin = sonuc.FirstValue?.Trim();
        var alanAdi = ctx.ModelMetadata.DisplayName ?? ctx.ModelMetadata.Name ?? ctx.ModelName;
        var mesajlar = ctx.ModelMetadata.ModelBindingMessageProvider;

        if (string.IsNullOrEmpty(metin))
        {
            if (ctx.ModelMetadata.IsReferenceOrNullableType)
            {
                ctx.Result = ModelBindingResult.Success(null);
            }
            else
            {
                ctx.ModelState.TryAddModelError(ctx.ModelName, mesajlar.ValueMustNotBeNullAccessor(sonuc.ToString()));
                ctx.Result = ModelBindingResult.Failed();
            }
            return Task.CompletedTask;
        }

        if (Cevir(metin, out var sayi))
        {
            ctx.Result = ModelBindingResult.Success(sayi);
        }
        else
        {
            ctx.ModelState.TryAddModelError(ctx.ModelName, mesajlar.ValueMustBeANumberAccessor(alanAdi));
            ctx.Result = ModelBindingResult.Failed();
        }
        return Task.CompletedTask;
    }

    // Hem virgül hem nokta varsa sonuncusu ondalık ayracıdır ("1.200,50" ve "1,200.50" -> 1200.50).
    // Tek ayraç varsa (virgül veya nokta) ondalık ayracı kabul edilir.
    private static bool Cevir(string metin, out decimal sayi)
    {
        metin = metin.Replace(" ", "");
        var sonVirgul = metin.LastIndexOf(',');
        var sonNokta = metin.LastIndexOf('.');
        if (sonVirgul >= 0 && sonNokta >= 0)
        {
            var ondalik = sonVirgul > sonNokta ? ',' : '.';
            var binlik = ondalik == ',' ? '.' : ',';
            metin = metin.Replace(binlik.ToString(), "").Replace(ondalik, '.');
        }
        else
        {
            metin = metin.Replace(',', '.');
        }
        return decimal.TryParse(metin, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out sayi);
    }
}

public class OndalikModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(decimal) ? new OndalikModelBinder() : null;
}
