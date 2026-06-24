using System.ComponentModel.DataAnnotations;

namespace TaskManagerAPI.DTOs;

public class CreateDepartmentDto
{
    [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;
}

public class DepartmentResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int UserCount { get; set; }
    public int TaskCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
