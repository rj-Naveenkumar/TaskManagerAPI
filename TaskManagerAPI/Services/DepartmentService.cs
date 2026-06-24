using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Services;

public interface IDepartmentService
{
    Task<IEnumerable<DepartmentResponseDto>> GetAllAsync();
    Task<DepartmentResponseDto?> GetByIdAsync(int id);
    Task<DepartmentResponseDto> CreateAsync(CreateDepartmentDto dto);
    Task<DepartmentResponseDto?> UpdateAsync(int id, CreateDepartmentDto dto);
    Task<bool> DeleteAsync(int id);
}

public class DepartmentService : IDepartmentService
{
    private readonly AppDbContext _db;

    public DepartmentService(AppDbContext db) => _db = db;

    public async Task<IEnumerable<DepartmentResponseDto>> GetAllAsync() =>
        await _db.Departments
            .Include(d => d.Users)
            .Include(d => d.Tasks)
            .Select(d => new DepartmentResponseDto
            {
                Id = d.Id,
                Name = d.Name,
                UserCount = d.Users.Count(u => u.IsActive),
                TaskCount = d.Tasks.Count(t => !t.IsDeleted),
                CreatedAt = d.CreatedAt
            }).ToListAsync();

    public async Task<DepartmentResponseDto?> GetByIdAsync(int id)
    {
        var d = await _db.Departments.Include(d => d.Users).Include(d => d.Tasks).FirstOrDefaultAsync(d => d.Id == id);
        if (d == null) return null;
        return new DepartmentResponseDto
        {
            Id = d.Id, Name = d.Name,
            UserCount = d.Users.Count(u => u.IsActive),
            TaskCount = d.Tasks.Count(t => !t.IsDeleted),
            CreatedAt = d.CreatedAt
        };
    }

    public async Task<DepartmentResponseDto> CreateAsync(CreateDepartmentDto dto)
    {
        var dept = new Department { Name = dto.Name };
        _db.Departments.Add(dept);
        await _db.SaveChangesAsync();
        return new DepartmentResponseDto { Id = dept.Id, Name = dept.Name, CreatedAt = dept.CreatedAt };
    }

    public async Task<DepartmentResponseDto?> UpdateAsync(int id, CreateDepartmentDto dto)
    {
        var dept = await _db.Departments.FindAsync(id);
        if (dept == null) return null;
        dept.Name = dto.Name;
        await _db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var dept = await _db.Departments.FindAsync(id);
        if (dept == null) return false;
        _db.Departments.Remove(dept);
        await _db.SaveChangesAsync();
        return true;
    }
}
