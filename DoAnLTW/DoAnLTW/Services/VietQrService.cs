using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using DoAnLTW.ViewModels;
using QRCoder;

namespace DoAnLTW.Services;

public static class VietQrPayloadBuilder
{
    private const string NapasGuid = "A000000727";
    private const string ServiceCodeAccount = "QRIBFTTA";
    private const string CurrencyVnd = "704";

    private static readonly IReadOnlyDictionary<string, string> BankCodeToBin =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["VCB"] = "970436",
            ["VIETCOMBANK"] = "970436",
            ["TCB"] = "970407",
            ["TECHCOMBANK"] = "970407",
            ["MB"] = "970422",
            ["MBB"] = "970422",
            ["MBBANK"] = "970422",
            ["ACB"] = "970416",
            ["BIDV"] = "970418",
            ["ICB"] = "970415",
            ["CTG"] = "970415",
            ["VIETINBANK"] = "970415",
            ["VPB"] = "970432",
            ["VPBANK"] = "970432",
            ["TPB"] = "970423",
            ["TPBANK"] = "970423",
            ["STB"] = "970403",
            ["SACOMBANK"] = "970403",
            ["VIB"] = "970441",
            ["SHB"] = "970443",
            ["HDB"] = "970437",
            ["HDBANK"] = "970437",
            ["OCB"] = "970448",
            ["MSB"] = "970426",
            ["VBA"] = "970405",
            ["AGRIBANK"] = "970405",
            ["SCB"] = "970429",
            ["EIB"] = "970431",
            ["EXIMBANK"] = "970431",
            ["LPB"] = "970449",
            ["SEAB"] = "970440",
            ["TIMO"] = "963388",
            ["CAKE"] = "546034",
            ["UBANK"] = "546035"
        };

    public static string? ResolveBankBin(string? bankIdOrCode)
    {
        if (string.IsNullOrWhiteSpace(bankIdOrCode)) return null;
        var trimmed = bankIdOrCode.Trim();
        if (Regex.IsMatch(trimmed, @"^\d{6}$")) return trimmed;
        return BankCodeToBin.TryGetValue(trimmed, out var bin) ? bin : null;
    }

    public static string BuildPayload(string bankIdOrCode, string accountNo, decimal amount, string? addInfo = null)
    {
        var bin = ResolveBankBin(bankIdOrCode)
            ?? throw new ArgumentException("Mã ngân hàng / BIN VietQR không hợp lệ.", nameof(bankIdOrCode));

        var cleanAccount = (accountNo ?? string.Empty).Trim();
        if (cleanAccount.Length is < 1 or > 32 || !Regex.IsMatch(cleanAccount, @"^[A-Za-z0-9]+$"))
            throw new ArgumentException("Số tài khoản VietQR không hợp lệ.", nameof(accountNo));

        if (!PaymentViewModel.SoTienHopLe(amount))
            throw new ArgumentOutOfRangeException(nameof(amount), "Số tiền VietQR không hợp lệ.");

        var amountText = amount.ToString("0", CultureInfo.InvariantCulture);
        var cleanAddInfo = SanitizeAscii(addInfo, 50);

        var beneficiaryOrg = Tlv("00", bin) + Tlv("01", cleanAccount);
        var merchantAccount = Tlv("00", NapasGuid) + Tlv("01", beneficiaryOrg) + Tlv("02", ServiceCodeAccount);

        var sb = new StringBuilder();
        sb.Append(Tlv("00", "01"));
        sb.Append(Tlv("01", "12"));
        sb.Append(Tlv("38", merchantAccount));
        sb.Append(Tlv("53", CurrencyVnd));
        sb.Append(Tlv("54", amountText));
        sb.Append(Tlv("58", "VN"));

        if (!string.IsNullOrEmpty(cleanAddInfo))
            sb.Append(Tlv("62", Tlv("08", cleanAddInfo)));

        sb.Append("6304");
        var crc = ComputeCrc16Ccitt(sb.ToString());
        sb.Append(crc);
        return sb.ToString();
    }

    public static string ComputeCrc16Ccitt(string input)
    {
        var bytes = Encoding.ASCII.GetBytes(input);
        ushort crc = 0xFFFF;
        foreach (var b in bytes)
        {
            crc ^= (ushort)(b << 8);
            for (var i = 0; i < 8; i++)
            {
                crc = (crc & 0x8000) != 0
                    ? (ushort)((crc << 1) ^ 0x1021)
                    : (ushort)(crc << 1);
            }
        }
        return crc.ToString("X4", CultureInfo.InvariantCulture);
    }

    public static bool VerifyCrc(string? payload)
    {
        if (string.IsNullOrEmpty(payload) || payload.Length < 8) return false;
        if (payload[^8..^4] != "6304") return false;
        var expected = ComputeCrc16Ccitt(payload[..^4]);
        return string.Equals(payload[^4..], expected, StringComparison.OrdinalIgnoreCase);
    }

    private static string Tlv(string tag, string value)
    {
        if (value.Length > 99)
            throw new ArgumentException($"Giá trị thẻ EMV {tag} vượt quá 99 ký tự.");
        return $"{tag}{value.Length:D2}{value}";
    }

    private static string SanitizeAscii(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var decomposed = value.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        var lastWasSpace = true;
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
                continue;
            if (ch is >= ' ' and <= '~')
            {
                if (ch == ' ')
                {
                    if (!lastWasSpace)
                    {
                        sb.Append(' ');
                        lastWasSpace = true;
                    }
                }
                else
                {
                    sb.Append(ch);
                    lastWasSpace = false;
                }
            }
            if (sb.Length >= maxLength) break;
        }
        return sb.ToString().Trim();
    }
}

public interface IVietQrService
{
    bool IsConfigured { get; }
    Task<byte[]?> GetPaymentQrPngAsync(PaymentViewModel payment, CancellationToken ct = default);
}

public sealed class VietQrService(
    IConfiguration config,
    IApiCacheService apiCache,
    ILogger<VietQrService> logger,
    IStoreSettingsService? storeSettings = null) : IVietQrService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromDays(7);

    public bool IsConfigured =>
        VietQrPayloadBuilder.ResolveBankBin(config["BankTransfer:BankId"]) is not null
        && !string.IsNullOrWhiteSpace(config["BankTransfer:AccountNo"])
        && !string.IsNullOrWhiteSpace(config["BankTransfer:AccountName"]);

    public async Task<byte[]?> GetPaymentQrPngAsync(PaymentViewModel payment, CancellationToken ct = default)
    {
        if (payment is null || !PaymentViewModel.SoTienHopLe(payment.TongTien))
            return null;

        string? bankId;
        string? accountNo;
        if (storeSettings is not null)
        {
            var settings = await storeSettings.GetAsync(ct);
            bankId = settings.BankId?.Trim();
            accountNo = settings.BankAccountNo?.Trim();
        }
        else
        {
            bankId = config["BankTransfer:BankId"]?.Trim();
            accountNo = config["BankTransfer:AccountNo"]?.Trim();
        }
        var bin = VietQrPayloadBuilder.ResolveBankBin(bankId);
        if (bin is null || string.IsNullOrWhiteSpace(accountNo))
            return null;

        string payload;
        try
        {
            payload = VietQrPayloadBuilder.BuildPayload(bin, accountNo, payment.TongTien, payment.NoiDung);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không dựng được payload VietQR cho đơn {MaDH}.", payment.MaDH);
            return null;
        }

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)))[..24].ToLowerInvariant();
        var cacheKey = $"vietqr:{payment.MaDH}:{hash}";

        var item = await apiCache.GetOrFetchAsync(
            cacheKey,
            ApiCacheSources.VietQr,
            CacheTtl,
            _ => Task.FromResult<ApiCacheFetchResult?>(new ApiCacheFetchResult(RenderPng(payload), "image/png")),
            ct);

        return item?.Data;
    }

    internal static byte[] RenderPng(string payload)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(data);
        return png.GetGraphic(8);
    }
}
