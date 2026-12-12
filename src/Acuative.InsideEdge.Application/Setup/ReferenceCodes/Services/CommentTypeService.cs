using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Services;

public sealed class CommentTypeService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<CommentType> reader,
    IValidator<CreateCommentTypeRequest> createValidator,
    IValidator<UpdateCommentTypeRequest> updateValidator)
    : GenericService<CommentType, CommentTypeDto, CreateCommentTypeRequest, UpdateCommentTypeRequest>(unitOfWork, reader, createValidator, updateValidator), ICommentTypeService
{
    protected override IBusinessDataStore BusinessData => businessData;
}
