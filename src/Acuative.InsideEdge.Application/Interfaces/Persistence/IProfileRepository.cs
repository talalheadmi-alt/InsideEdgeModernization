using Acuative.InsideEdge.Application.Identity.Profile;

namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

public interface IProfileRepository
{
    /// <summary>The active employee with title, department, address and phones; null when not found or inactive.</summary>
    Task<EmployeeProfile?> GetAsync(int employeeId, CancellationToken ct = default);

    /// <summary>
    /// Stages the changes on the employee's own phone rows (saved by the unit of work).
    /// Returns false when a phone id does not belong to the employee.
    /// </summary>
    Task<bool> StagePhoneChangesAsync(int employeeId, IReadOnlyList<PhoneChange> changes, CancellationToken ct = default);
}
