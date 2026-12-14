namespace ProjectManager.AssignmentsService.Models;

/// <summary>
/// Призначення співробітника до проєкту. Співробітники та проєкти зберігаються в інших сервісах,
/// тому тут лише їхні ідентифікатори (без зовнішніх ключів між різними БД).
/// Існування співробітника й проєкту перевіряється HTTP-запитами до відповідних сервісів.
/// </summary>
public class ProjectAssignment
{
    public int EmployeeId { get; set; }
    public int ProjectId { get; set; }
    public string Role { get; set; } = string.Empty;
    public DateTime AssignedDate { get; set; }
    public int AllocationPercent { get; set; }
}
