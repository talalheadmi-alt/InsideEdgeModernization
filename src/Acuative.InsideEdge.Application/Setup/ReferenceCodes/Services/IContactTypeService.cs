using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Services;

public interface IContactTypeService : IGenericService<ContactType, ContactTypeDto, CreateContactTypeRequest, UpdateContactTypeRequest>
{
}
