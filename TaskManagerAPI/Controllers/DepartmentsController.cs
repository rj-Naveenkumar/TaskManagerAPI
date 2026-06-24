using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Services;

namespace TaskManagerAPI.Controllers;

/// <summary>Department management — Admin only</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class DepartmentsController : ControllerBase
{
    private readonly IDepartmentService _dept;

    public DepartmentsController(IDepartmentService dept) => _dept = dept;

    /// <summary>Get all departments with user and task counts</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll() => Ok(await _dept.GetAllAsync());

    /// <summary>Get a specific department</summary>
    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(int id)
    {
        var dept = await _dept.GetByIdAsync(id);
        if (dept == null) return NotFound(new { message = "Department not found." });
        return Ok(dept);
    }

    /// <summary>Create a new department</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateDepartmentDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var dept = await _dept.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = dept.Id }, dept);
    }

    /// <summary>Update a department name</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateDepartmentDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var dept = await _dept.UpdateAsync(id, dto);
        if (dept == null) return NotFound(new { message = "Department not found." });
        return Ok(dept);
    }

    /// <summary>Delete a department</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _dept.DeleteAsync(id);
        if (!deleted) return NotFound(new { message = "Department not found." });
        return Ok(new { message = "Department deleted." });
    }
}
