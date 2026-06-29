using MediatR;
using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.CQRS;

public interface IQuery<TResponse> : IRequest<Result<TResponse>>
{
}
