using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Services;

public interface ITaskService
{
    Task<TaskResponseDto> CreateAsync(CreateTaskDto dto);
    Task<IEnumerable<TaskResponseDto>> GetAllAsync(TaskFilterDto filter, int? userId, string role);
    Task<TaskResponseDto?> GetByIdAsync(int id);
    Task<TaskResponseDto?> UpdateAsync(int id, UpdateTaskDto dto, int requestingUserId, string role);
    Task<bool> DeleteAsync(int id, string role);
}

public class TaskService : ITaskService
{
    private readonly AppDbContext _db;
    private readonly ILogger<TaskService> _logger;

    public TaskService(AppDbContext db, ILogger<TaskService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<TaskResponseDto> CreateAsync(CreateTaskDto dto)
    {
        var task = new TaskItem
        {
            Title = dto.Title,
            Description = dto.Description,
            DueDate = dto.DueDate,
            AssignedUserId = dto.AssignedUserId,
            DepartmentId = dto.DepartmentId
        };
        _db.Tasks.Add(task);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Task created: {Title}", task.Title);
        return await MapToDto(task.Id);
    }

    public async Task<IEnumerable<TaskResponseDto>> GetAllAsync(TaskFilterDto filter, int? userId, string role)
    {
        var query = _db.Tasks
            .Include(t => t.AssignedUser)
            .Include(t => t.Department)
            .AsQueryable();

        // Employees only see their own tasks
        if (role == "Employee" && userId.HasValue)
            query = query.Where(t => t.AssignedUserId == userId);

        if (!string.IsNullOrEmpty(filter.Status) && Enum.TryParse<TaskItemStatus>(filter.Status, true, out var status))
            query = query.Where(t => t.Status == status);

        if (filter.AssignedUserId.HasValue)
            query = query.Where(t => t.AssignedUserId == filter.AssignedUserId);

        if (filter.DepartmentId.HasValue)
            query = query.Where(t => t.DepartmentId == filter.DepartmentId);

        if (!string.IsNullOrEmpty(filter.Search))
            query = query.Where(t =>
                t.Title.Contains(filter.Search) ||
                t.Description.Contains(filter.Search));

        query = (filter.SortBy?.ToLower()) switch
        {
            "duedate" => filter.SortDir == "desc" ? query.OrderByDescending(t => t.DueDate) : query.OrderBy(t => t.DueDate),
            "status" => filter.SortDir == "desc" ? query.OrderByDescending(t => t.Status) : query.OrderBy(t => t.Status),
            "createdat" => filter.SortDir == "desc" ? query.OrderByDescending(t => t.CreatedAt) : query.OrderBy(t => t.CreatedAt),
            _ => filter.SortDir == "desc" ? query.OrderByDescending(t => t.CreatedAt) : query.OrderBy(t => t.CreatedAt)
        };

        return await query.Select(t => new TaskResponseDto
        {
            Id = t.Id,
            Title = t.Title,
            Description = t.Description,
            Status = t.Status.ToString(),
            DueDate = t.DueDate,
            AssignedUserName = t.AssignedUser != null ? t.AssignedUser.Name : null,
            DepartmentName = t.Department != null ? t.Department.Name : null,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt
        }).ToListAsync();
    }

    public async Task<TaskResponseDto?> GetByIdAsync(int id)
    {
        var task = await _db.Tasks.FindAsync(id);
        if (task == null) return null;
        return await MapToDto(id);
    }

    public async Task<TaskResponseDto?> UpdateAsync(int id, UpdateTaskDto dto, int requestingUserId, string role)
    {
        var task = await _db.Tasks.FindAsync(id);
        if (task == null) return null;

        // Employees can only update their own tasks and cannot reassign
        if (role == "Employee")
        {
            if (task.AssignedUserId != requestingUserId) return null;
            if (dto.AssignedUserId.HasValue)
                throw new UnauthorizedAccessException("Employees cannot reassign tasks.");
        }

        if (dto.Title != null) task.Title = dto.Title;
        if (dto.Description != null) task.Description = dto.Description;
        if (dto.Status.HasValue) task.Status = dto.Status.Value;
        if (dto.DueDate.HasValue) task.DueDate = dto.DueDate;
        if (dto.AssignedUserId.HasValue) task.AssignedUserId = dto.AssignedUserId;
        task.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        _logger.LogInformation("Task updated: {Id}", id);
        return await MapToDto(id);
    }

    public async Task<bool> DeleteAsync(int id, string role)
    {
        if (role != "Admin") throw new UnauthorizedAccessException("Only admins can delete tasks.");
        var task = await _db.Tasks.FindAsync(id);
        if (task == null) return false;
        task.IsDeleted = true; // soft delete
        await _db.SaveChangesAsync();
        _logger.LogInformation("Task soft-deleted: {Id}", id);
        return true;
    }

    private async Task<TaskResponseDto> MapToDto(int id)
    {
        return await _db.Tasks
            .Include(t => t.AssignedUser)
            .Include(t => t.Department)
            .Where(t => t.Id == id)
            .Select(t => new TaskResponseDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status.ToString(),
                DueDate = t.DueDate,
                AssignedUserName = t.AssignedUser != null ? t.AssignedUser.Name : null,
                DepartmentName = t.Department != null ? t.Department.Name : null,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt
            }).FirstAsync();
    }
}
