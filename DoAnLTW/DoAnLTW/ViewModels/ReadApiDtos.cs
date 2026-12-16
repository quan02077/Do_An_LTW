namespace DoAnLTW.ViewModels;

public record PageDto<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);
public record ProductDto(int Id, string Name, int CategoryId, int BrandId, decimal ListPrice, decimal EffectivePrice, int Stock);
public record LookupDto(int Id, string Name);
public record OrderDto(int Id, DateTime PlacedAt, decimal Total, string Status, string PaymentStatus);
