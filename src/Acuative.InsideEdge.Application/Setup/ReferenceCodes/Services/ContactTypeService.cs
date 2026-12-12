using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Services;

public sealed class ContactTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<ContactType> reader,
    IValidator<CreateContactTypeRequest> createValidator,
    IValidator<UpdateContactTypeRequest> updateValidator)
    : GenericService<ContactType, ContactTypeDto, CreateContactTypeRequest, UpdateContactTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IContactTypeService
{
}
