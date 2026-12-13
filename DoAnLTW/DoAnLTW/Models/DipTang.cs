using System.ComponentModel.DataAnnotations;

namespace DoAnLTW.Models;

public class DipTang
{
    [Key] public int Id { get; set; }
    [Required, StringLength(80)] public string Ten { get; set; } = string.Empty;
    [Required, StringLength(80)] public string Slug { get; set; } = string.Empty;
    public ICollection<TuiXach> TuiXachs { get; set; } = new List<TuiXach>();
}
