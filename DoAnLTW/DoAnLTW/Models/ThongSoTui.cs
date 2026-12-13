using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnLTW.Models;

public class ThongSoTui
{
    [Key, ForeignKey(nameof(TuiXach))] public int MaTui { get; set; }
    public TuiXach TuiXach { get; set; } = null!;
    [StringLength(100)] public string? ChatLieu { get; set; }
    [StringLength(80)] public string? MauSac { get; set; }
    [Column(TypeName = "decimal(8,1)")] public decimal? RongCm { get; set; }
    [Column(TypeName = "decimal(8,1)")] public decimal? CaoCm { get; set; }
    [Column(TypeName = "decimal(8,1)")] public decimal? SauCm { get; set; }
    public int? TrongLuongGram { get; set; }
}
