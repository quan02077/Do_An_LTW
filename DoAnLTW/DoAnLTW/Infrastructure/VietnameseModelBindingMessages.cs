using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Infrastructure;

/// <summary>
/// Thông báo lỗi gán dữ liệu (số/ngày/GUID sai kiểu, thiếu giá trị...) mặc định của MVC là tiếng Anh,
/// ví dụ "The value 'abc' is not valid for Ngày hẹn giao." Đặt lại sang tiếng Việt cho mọi form.
/// </summary>
public static class VietnameseModelBindingMessages
{
    public static void Apply(MvcOptions options)
    {
        var p = options.ModelBindingMessageProvider;
        p.SetValueIsInvalidAccessor(v => $"Giá trị '{v}' không hợp lệ.");
        p.SetValueMustBeANumberAccessor(f => $"{f} phải là một số.");
        p.SetAttemptedValueIsInvalidAccessor((v, f) => $"Giá trị '{v}' không hợp lệ cho {f}.");
        p.SetMissingBindRequiredValueAccessor(f => $"Vui lòng nhập {f}.");
        p.SetMissingKeyOrValueAccessor(() => "Vui lòng nhập giá trị.");
        p.SetMissingRequestBodyRequiredValueAccessor(() => "Nội dung yêu cầu không được để trống.");
        p.SetNonPropertyAttemptedValueIsInvalidAccessor(v => $"Giá trị '{v}' không hợp lệ.");
        p.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Giá trị không hợp lệ.");
        p.SetNonPropertyValueMustBeANumberAccessor(() => "Giá trị phải là một số.");
        p.SetUnknownValueIsInvalidAccessor(f => $"Giá trị không hợp lệ cho {f}.");
        p.SetValueMustNotBeNullAccessor(v => $"Vui lòng nhập {v}.");
    }
}
