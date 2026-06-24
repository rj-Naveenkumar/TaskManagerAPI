using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;
using TaskManagerAPI.Services;

namespace TaskManagerAPI.Tests;

public class TaskServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly TaskService _tasks;
    private int _adminId;
    private int _empId;
    private int _deptId;

    public TaskServiceTests()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new AppDbContext(opts);
        var logger = Mock.Of<ILogger<TaskService>>();
        _tasks = new TaskService(_db, logger);

        var dept = new Department { Name = "Engineering", CreatedAt = DateTime.UtcNow };
        _db.Departments.Add(dept);
        _db.SaveChanges();
        _deptId = dept.Id;

        var admin = new User { Name = "Admin", Email = "admin@t.com", PasswordHash = "hash", Role = "Admin", DepartmentId = _deptId, CreatedAt = DateTime.UtcNow, IsActive = true };
        var emp = new User { Name = "Emp", Email = "emp@t.com", PasswordHash = "hash", Role = "Employee", DepartmentId = _deptId, CreatedAt = DateTime.UtcNow, IsActive = true };
        _db.Users.AddRange(admin, emp);
        _db.SaveChanges();
        _adminId = admin.Id;
        _empId = emp.Id;
    }

    public void Dispose() => _db.Dispose();

    private async Task<int> CreateTask(string title = "Test Task")
    {
        var dto = new CreateTaskDto
        {
            Title = title,
            Description = "Description",
            DepartmentId = _deptId,
            AssignedUserId = _empId
        };
        var result = await _tasks.CreateAsync(dto);
        return result.Id;
    }

    [Fact]
    public async Task CreateAsync_ValidDto_ReturnsTask()
    {
        var result = await _tasks.CreateAsync(new CreateTaskDto
        {
            Title = "New Task",
            DepartmentId = _deptId
        });

        Assert.NotNull(result);
        Assert.Equal("New Task", result.Title);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingTask_ReturnsTask()
    {
        var id = await CreateTask("Find Me");

        var result = await _tasks.GetByIdAsync(id);

        Assert.NotNull(result);
        Assert.Equal("Find Me", result.Title);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingTask_ReturnsNull()
    {
        var result = await _tasks.GetByIdAsync(999);
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllAsync_Admin_SeesAll()
    {
        await CreateTask("Task 1");
        await CreateTask("Task 2");

        var tasks = await _tasks.GetAllAsync(new TaskFilterDto(), null, "Admin");

        Assert.Equal(2, tasks.Count());
    }

    [Fact]
    public async Task GetAllAsync_Employee_SeesOnlyOwn()
    {
        await CreateTask("Mine");

        var tasks = await _tasks.GetAllAsync(new TaskFilterDto(), _empId, "Employee");

        Assert.Single(tasks);
    }

    [Fact]
    public async Task GetAllAsync_Employee_SeesNoOtherTasks()
    {
        await CreateTask("Not Yours");
        var otherEmp = new User
        {
            Name = "Other", Email = "other@t.com", PasswordHash = "hash",
            Role = "Employee", DepartmentId = _deptId, CreatedAt = DateTime.UtcNow, IsActive = true
        };
        _db.Users.Add(otherEmp);
        await _db.SaveChangesAsync();

        var tasks = await _tasks.GetAllAsync(new TaskFilterDto(), _empId, "Employee");

        Assert.Single(tasks);
    }

    [Fact]
    public async Task UpdateAsync_ChangesFields()
    {
        var id = await CreateTask("Original");
        var dto = new UpdateTaskDto
        {
            Title = "Updated Title",
            Status = TaskItemStatus.Done
        };

        var result = await _tasks.UpdateAsync(id, dto, _adminId, "Admin");

        Assert.NotNull(result);
        Assert.Equal("Updated Title", result.Title);
        Assert.Equal("Done", result.Status);
    }

    [Fact]
    public async Task DeleteAsync_Admin_SoftDeletes()
    {
        var id = await CreateTask("To Delete");

        var deleted = await _tasks.DeleteAsync(id, "Admin");

        Assert.True(deleted);
        var task = await _db.Tasks.FindAsync(id);
        Assert.NotNull(task);
        Assert.True(task.IsDeleted);
    }

    [Fact]
    public async Task DeleteAsync_NonAdmin_Throws()
    {
        var id = await CreateTask("Blocked");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _tasks.DeleteAsync(id, "Employee"));
    }

    [Fact]
    public async Task GetAllAsync_Search_FiltersByTitle()
    {
        await CreateTask("Fix login bug");
        await CreateTask("Add new feature");

        var filter = new TaskFilterDto { Search = "bug" };
        var tasks = await _tasks.GetAllAsync(filter, null, "Admin");

        Assert.Single(tasks);
        Assert.Contains("bug", tasks.First().Title.ToLower());
    }

    [Fact]
    public async Task GetAllAsync_Search_FiltersByDescription()
    {
        var dto = new CreateTaskDto
        {
            Title = "Chore",
            Description = "This is about database optimization"
        };
        var created = await _tasks.CreateAsync(dto);

        var filter = new TaskFilterDto { Search = "database" };
        var tasks = await _tasks.GetAllAsync(filter, null, "Admin");

        Assert.Single(tasks);
    }

    [Fact]
    public async Task GetAllAsync_SortByDueDate_Works()
    {
        var t1 = await _tasks.CreateAsync(new CreateTaskDto { Title = "Later", DueDate = DateTime.UtcNow.AddDays(5) });
        var t2 = await _tasks.CreateAsync(new CreateTaskDto { Title = "Soon", DueDate = DateTime.UtcNow.AddDays(1) });

        var asc = await _tasks.GetAllAsync(new TaskFilterDto { SortBy = "dueDate", SortDir = "asc" }, null, "Admin");
        var desc = await _tasks.GetAllAsync(new TaskFilterDto { SortBy = "dueDate", SortDir = "desc" }, null, "Admin");

        Assert.Equal("Soon", asc.First().Title);
        Assert.Equal("Later", desc.First().Title);
    }
}
