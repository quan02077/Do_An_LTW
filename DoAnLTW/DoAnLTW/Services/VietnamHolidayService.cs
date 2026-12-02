using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services;

public record VietnamHoliday(DateOnly Date, string Name);

public interface IVietnamHolidayService
{
    Task<IReadOnlyList<VietnamHoliday>> GetAsync(int year, CancellationToken ct = default);
}

public class VietnamHolidayService(HttpClient http, IMemoryCache cache, ILogger<VietnamHolidayService> logger) : IVietnamHolidayService
{
    public async Task<IReadOnlyList<VietnamHoliday>> GetAsync(int year, CancellationToken ct = default)
    {
        // Tallyfy hiện chỉ công bố dữ liệu 2026–2030; không gửi năm tùy ý ra ngoài.
        if (year is < 2026 or > 2030) return [];
        var key = $"vietnam-holidays-{year}";
        if (cache.TryGetValue(key, out IReadOnlyList<VietnamHoliday>? cached) && cached != null) return cached;

        try
        {
            using var response = await http.GetAsync($"national-holidays/api/VN/{year}.json", ct);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (json.RootElement.GetProperty("year").GetInt32() != year) throw new JsonException("Năm trong phản hồi không khớp.");
            var result = new List<VietnamHoliday>();
            foreach (var item in json.RootElement.GetProperty("holidays").EnumerateArray())
            {
                if (!DateOnly.TryParseExact(item.GetProperty("date").GetString(), "yyyy-MM-dd", out var date) || date.Year != year)
                    continue;
                var name = item.TryGetProperty("local_name", out var local) ? local.GetString() : null;
                if (string.IsNullOrWhiteSpace(name)) name = item.GetProperty("name").GetString();
                if (!string.IsNullOrWhiteSpace(name)) result.Add(new VietnamHoliday(date, name));
            }
            IReadOnlyList<VietnamHoliday> holidays = result.OrderBy(x => x.Date).ToArray();
            cache.Set(key, holidays, TimeSpan.FromHours(12));
            return holidays;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không tải được lịch ngày lễ Việt Nam năm {Year}", year);
            IReadOnlyList<VietnamHoliday> empty = [];
            cache.Set(key, empty, TimeSpan.FromMinutes(5));
            return empty;
        }
    }
}
