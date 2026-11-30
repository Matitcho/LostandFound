using System.ComponentModel.DataAnnotations;

namespace LostandFoundWEB.Models;

public class Category
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Name { get; set; } = "";

    public ICollection<Item> Items { get; set; } = new List<Item>();
}
