namespace DoAnLTW.ViewModels;

/// <summary>
/// Quy tắc email dùng chung cho đăng ký, hồ sơ, quên mật khẩu.
/// [EmailAddress] của .NET quá lỏng (nhận "a b@c.com", "a@b", "&lt;a&gt;@c.com", "a@b..com") nên email sai vẫn vào CSDL
/// và làm hỏng thư xác nhận đơn/đặt lại mật khẩu. Mẫu này yêu cầu: phần trước @ gồm chữ, số và _ % + - (dấu chấm chỉ nằm giữa,
/// không liền nhau), phần tên miền gồm các nhãn chữ-số-gạch nối kết thúc bằng đuôi chữ từ 2 ký tự. Không dùng lookbehind để
/// trình duyệt cũ (validate phía client bằng cùng mẫu) vẫn chạy được. Chỉ nhận chữ Latin (không dấu, không Unicode).
/// </summary>
public static class EmailRules
{
    public const string Pattern = @"^[A-Za-z0-9_%+\-]+(?:\.[A-Za-z0-9_%+\-]+)*@(?:[A-Za-z0-9](?:[A-Za-z0-9\-]*[A-Za-z0-9])?\.)+[A-Za-z]{2,}$";
}
