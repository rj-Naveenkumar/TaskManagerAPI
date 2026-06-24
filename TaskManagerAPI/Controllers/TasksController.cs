using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Services;

namespace TaskManagerAPI.Controllers;

/// <summary>Task management endpoints</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly ITaskService _tasks;

    public TasksController(ITaskService tasks) => _tasks = tasks;

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string GetRole() => User.FindFirstValue(ClaimTypes.Role)!;

    /// <summary>Get all tasks. Employees see only their assigned tasks. Filter by status, userId, departmentId.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] TaskFilterDto filter)
    {
        var tasks = await _tasks.GetAllAsync(filter, GetUserId(), GetRole());
        return Ok(tasks);
    }

    /// <summary>Get a specific task by ID</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var task = await _tasks.GetByIdAsync(id);
        if (task == null) return NotFound(new { message = "Task not found." });
        return Ok(task);
    }

    /// <summary>Create a new task — Admin only</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateTaskDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var task = await _tasks.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
    }

    /// <summary>Update a task. Admins can update anything. Employees can only update their own task's status.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateTaskDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var task = await _tasks.UpdateAsync(id, dto, GetUserId(), GetRole());
        if (task == null) return NotFound(new { message = "Task not found or access denied." });
        return Ok(task);
    }

    /// <summary>Soft-delete a task — Admin only</summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _tasks.DeleteAsync(id, GetRole());
        if (!deleted) return NotFound(new { message = "Task not found." });
        return Ok(new { message = "Task deleted successfully." });
    }
}
