using System.ComponentModel.DataAnnotations;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.DTOs;

public class CreateTaskDto
{
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(1000)] public string Description { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public int? AssignedUserId { get; set; }
    public int? DepartmentId { get; set; }
}

public class UpdateTaskDto
{
    [MaxLength(200)] public string? Title { get; set; }
    [MaxLength(1000)] public string? Description { get; set; }
    public TaskItemStatus? Status { get; set; }
    public DateTime? DueDate { get; set; }
    public int? AssignedUserId { get; set; }
}

public class TaskResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public string? AssignedUserName { get; set; }
    public string? DepartmentName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class TaskFilterDto
{
    public string? Status { get; set; }
    public int? AssignedUserId { get; set; }
    public int? DepartmentId { get; set; }
    public string? Search { get; set; }
    public string? SortBy { get; set; }
    public string? SortDir { get; set; }
}
