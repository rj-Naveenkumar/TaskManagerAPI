namespace TaskManagerAPI.Models;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Employee"; // "Admin" or "Employee"
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public ICollection<TaskItem> AssignedTasks { get; set; } = new List<TaskItem>();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}
