using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ContactTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<ContactType> reader,
    IValidator<CreateContactTypeRequest> createValidator,
    IValidator<UpdateContactTypeRequest> updateValidator)
    : GenericService<ContactType, ContactTypeDto, CreateContactTypeRequest, UpdateContactTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IContactTypeService
{
}
