namespace DoAnLTW.Services;

public static class BirthdayOffer
{
    public const string Code = "SINHNHAT";
    public const decimal Percent = 10m;

    public static bool IsBirthdayMonth(DateTime? birthday, DateTime now) =>
        birthday.HasValue && birthday.Value.Month == now.Month;

    public static decimal Discount(decimal amount) =>
        Math.Round(amount * Percent / 100m, 2, MidpointRounding.AwayFromZero);
}
