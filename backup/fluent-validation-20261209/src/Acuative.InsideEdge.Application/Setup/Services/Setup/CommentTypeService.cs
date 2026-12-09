using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class CommentTypeService(IUnitOfWork unitOfWork, IReadRepository<CommentType> reader)
    : GenericService<CommentType, CommentTypeDto, CreateCommentTypeRequest, UpdateCommentTypeRequest>(unitOfWork, reader), ICommentTypeService
{
}
