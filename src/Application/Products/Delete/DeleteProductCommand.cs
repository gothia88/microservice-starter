using MicroserviceStarter.Application.Abstractions.Messaging;

namespace MicroserviceStarter.Application.Products.Delete;

public sealed record DeleteProductCommand(Guid ProductId) : ICommand;
