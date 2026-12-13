namespace DoAnLTW.Constants;

public static class DeliverySchedule
{
    public const string Morning = "08-12";
    public const string Afternoon = "13-17";
    public const string Evening = "18-21";

    public const int MinDaysAhead = 1;
    public const int MaxDaysAhead = 30;
    public const int MaxGiftMessageLength = 200;

    public static readonly IReadOnlyDictionary<string, string> Slots = new Dictionary<string, string>
    {
        [Morning] = "08:00 – 12:00 (Sáng)",
        [Afternoon] = "13:00 – 17:00 (Chiều)",
        [Evening] = "18:00 – 21:00 (Tối)"
    };

    public static bool IsValidSlot(string? slot) =>
        !string.IsNullOrWhiteSpace(slot) && Slots.ContainsKey(slot.Trim());

    public static string GetSlotLabel(string? slot) =>
        !string.IsNullOrWhiteSpace(slot) && Slots.TryGetValue(slot.Trim(), out var label)
            ? label
            : string.Empty;

    public static void Validate(DateTime? ngayHenGiao, string? khungGioGiao, DateTime nowVietnam)
    {
        var hasDate = ngayHenGiao.HasValue;
        var hasSlot = !string.IsNullOrWhiteSpace(khungGioGiao);

        if (!hasDate && !hasSlot) return;

        if (!hasDate && hasSlot)
            throw new InvalidOperationException("Vui lòng chọn ngày hẹn giao khi đã chọn khung giờ giao hàng.");

        var selectedDate = ngayHenGiao!.Value.Date;
        var minDate = nowVietnam.Date.AddDays(MinDaysAhead);
        var maxDate = nowVietnam.Date.AddDays(MaxDaysAhead);

        if (selectedDate < minDate)
            throw new InvalidOperationException("Ngày hẹn giao phải từ ngày mai trở đi, không thể chọn hôm nay hoặc ngày trong quá khứ.");

        if (selectedDate > maxDate)
            throw new InvalidOperationException($"Ngày hẹn giao chỉ được đặt trước tối đa {MaxDaysAhead} ngày.");

        if (!IsValidSlot(khungGioGiao))
            throw new InvalidOperationException("Vui lòng chọn khung giờ giao hợp lệ (08–12, 13–17 hoặc 18–21).");
    }
}
