using MediatR;
using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.CQRS;

public interface IQueryHandler<in TQuery, TResponse> : IRequestHandler<TQuery, Result<TResponse>>
    where TQuery : IQuery<TResponse>
{
}
