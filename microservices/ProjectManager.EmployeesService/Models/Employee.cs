namespace ProjectManager.EmployeesService.Models;

/// <summary>Відділ компанії.</summary>
public enum Department
{
    Development,
    QualityAssurance,
    Design,
    Analytics,
    DevOps,
    Management
}

/// <summary>Співробітник. Сервіс співробітників — єдиний власник цих даних.</summary>
public class Employee
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Position { get; set; } = string.Empty;
    public Department Department { get; set; }
    public DateTime HireDate { get; set; }
    public bool IsActive { get; set; } = true;
}
