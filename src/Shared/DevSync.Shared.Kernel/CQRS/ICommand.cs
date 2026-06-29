using MediatR;
using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.CQRS;

public interface ICommand : IRequest<Result>
{
}

public interface ICommand<TResponse> : IRequest<Result<TResponse>>
{
}
