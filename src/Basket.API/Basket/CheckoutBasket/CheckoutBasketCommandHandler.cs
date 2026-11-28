using Basket.API.Dtos;
using BuildingBlocks.Messaging.Events;
using MassTransit;

namespace Basket.API.Basket.CheckoutBasket;

public record CheckoutBasketCommand(
    string UserId,
    string CustomerName,
    string CustomerEmail,
    BasketCheckoutDto BasketCheckoutDto)
    : ICommand<CheckoutBasketResult>;

public record CheckoutBasketResult(bool IsSuccess);

public class CheckoutBasketCommandValidator
    : AbstractValidator<CheckoutBasketCommand>
{
    public CheckoutBasketCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .Must(id => Guid.TryParse(id, out _))
            .WithMessage("Valid UserId is required");

        RuleFor(x => x.CustomerName)
            .NotEmpty();

        RuleFor(x => x.CustomerEmail)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.BasketCheckoutDto)
            .NotNull()
            .WithMessage("BasketCheckoutDto can't be null");
    }
}

public class CheckoutBasketCommandHandler(
    IBasketRepository repository,
    IPublishEndpoint publishEndpoint)
    : ICommandHandler<CheckoutBasketCommand, CheckoutBasketResult>
{
    public async Task<CheckoutBasketResult> Handle(
        CheckoutBasketCommand command,
        CancellationToken cancellationToken)
    {
        var basket = await repository.GetBasket(
            command.UserId,
            cancellationToken);

        var eventMessage = command.BasketCheckoutDto
            .Adapt<BasketCheckoutEvent>();

        // Always use the authenticated user's identity
        eventMessage.CustomerId = Guid.Parse(command.UserId);
        eventMessage.CustomerName = command.CustomerName;
        eventMessage.CustomerEmail = command.CustomerEmail;

        // Use the actual basket total
        eventMessage.TotalPrice = basket.TotalPrice;

        await publishEndpoint.Publish(
            eventMessage,
            cancellationToken);

        await repository.DeleteBasket(
            command.UserId,
            cancellationToken);

        return new CheckoutBasketResult(true);
    }
}
