
using System.ComponentModel.DataAnnotations;

namespace NewProject.UI.Models;

public class FaqDto
{
    public int Id { get; set; }
    public string Question { get; set; } = "";
    public string Answer { get; set; } = "";
    public string Category { get; set; } = "General";
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
}

public class FaqInput
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Question { get; set; } = "";

    [Required, StringLength(3000)]
    public string Answer { get; set; } = "";

    [Required, StringLength(100)]
    public string Category { get; set; } = "General";

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
