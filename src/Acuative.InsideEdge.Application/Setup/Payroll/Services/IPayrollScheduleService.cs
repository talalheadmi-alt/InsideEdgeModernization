using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Payroll.Contracts;
using Acuative.InsideEdge.Domain.Setup.Payroll;

namespace Acuative.InsideEdge.Application.Setup.Payroll.Services;

public interface IPayrollScheduleService : IGenericService<PayrollSchedule, PayrollScheduleDto, CreatePayrollScheduleRequest, UpdatePayrollScheduleRequest>
{
}
