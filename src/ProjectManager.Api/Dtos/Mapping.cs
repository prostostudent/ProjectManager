using ProjectManager.Api.Models;

namespace ProjectManager.Api.Dtos;

/// <summary>Перетворення сутностей БД у DTO та навпаки.</summary>
public static class Mapping
{
    /// <summary>Дата без часу та часової зони (у JSON — "2026-12-01T00:00:00").</summary>
    public static DateTime AsDate(this DateTime value) => DateTime.SpecifyKind(value.Date, DateTimeKind.Unspecified);

    public static EmployeeDto ToDto(this Employee e) => Fill(new EmployeeDto(), e);

    public static EmployeeDetailsDto ToDetailsDto(this Employee e)
    {
        var dto = Fill(new EmployeeDetailsDto(), e);
        dto.Projects = e.Assignments
            .OrderBy(a => a.Project?.Name)
            .Select(a => a.ToEmployeeProjectDto())
            .ToList();
        return dto;
    }

    public static EmployeeProjectDto ToEmployeeProjectDto(this ProjectAssignment a) => new()
    {
        ProjectId = a.ProjectId,
        ProjectName = a.Project?.Name ?? string.Empty,
        Status = a.Project?.Status ?? default,
        Role = a.Role,
        AllocationPercent = a.AllocationPercent,
        AssignedDate = a.AssignedDate
    };

    public static void Apply(this EmployeeInputDto dto, Employee e)
    {
        e.FirstName = dto.FirstName.Trim();
        e.LastName = dto.LastName.Trim();
        e.Email = dto.Email.Trim();
        e.Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();
        e.Position = dto.Position.Trim();
        e.Department = dto.Department!.Value;
        e.HireDate = dto.HireDate!.Value.AsDate();
        e.IsActive = dto.IsActive;
    }

    public static ProjectDto ToDto(this Project p) => Fill(new ProjectDto(), p);

    public static ProjectDetailsDto ToDetailsDto(this Project p)
    {
        var dto = Fill(new ProjectDetailsDto(), p);
        dto.Team = p.Assignments.OrderBy(a => a.Employee?.LastName).Select(a => a.ToDto()).ToList();
        return dto;
    }

    public static void Apply(this ProjectInputDto dto, Project p)
    {
        p.Name = dto.Name.Trim();
        p.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        p.StartDate = dto.StartDate!.Value.AsDate();
        p.EndDate = dto.EndDate?.AsDate();
        p.Status = dto.Status!.Value;
        p.Priority = dto.Priority!.Value;
        p.Budget = dto.Budget!.Value;
    }

    public static AssignmentDto ToDto(this ProjectAssignment a) => new()
    {
        EmployeeId = a.EmployeeId,
        EmployeeName = a.Employee is null ? string.Empty : $"{a.Employee.LastName} {a.Employee.FirstName}",
        ProjectId = a.ProjectId,
        ProjectName = a.Project?.Name ?? string.Empty,
        Role = a.Role,
        AssignedDate = a.AssignedDate,
        AllocationPercent = a.AllocationPercent
    };

    private static T Fill<T>(T dto, Employee e) where T : EmployeeDto
    {
        dto.Id = e.Id;
        dto.FirstName = e.FirstName;
        dto.LastName = e.LastName;
        dto.FullName = $"{e.LastName} {e.FirstName}";
        dto.Email = e.Email;
        dto.Phone = e.Phone;
        dto.Position = e.Position;
        dto.Department = e.Department;
        dto.HireDate = e.HireDate;
        dto.IsActive = e.IsActive;
        dto.ProjectsCount = e.Assignments.Count;
        dto.WorkloadPercent = e.Assignments.Sum(a => a.AllocationPercent);
        return dto;
    }

    private static T Fill<T>(T dto, Project p) where T : ProjectDto
    {
        dto.Id = p.Id;
        dto.Name = p.Name;
        dto.Description = p.Description;
        dto.StartDate = p.StartDate;
        dto.EndDate = p.EndDate;
        dto.Status = p.Status;
        dto.Priority = p.Priority;
        dto.Budget = p.Budget;
        dto.TeamSize = p.Assignments.Count;
        return dto;
    }
}
