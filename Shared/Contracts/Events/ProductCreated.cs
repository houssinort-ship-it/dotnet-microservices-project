namespace Contracts.Events;

/// <summary>
/// Integration event published by the Products service when a new product is created.
/// Both the publisher and the consumer reference this single contract: MassTransit resolves
/// the destination exchange from the message type name, so a duplicated local copy would
/// silently never be delivered.
/// </summary>
public sealed record ProductCreated
{
    public int ProductId { get; init; }

    public string Name { get; init; } = string.Empty;

    public int StockQuantity { get; init; }

    public decimal Price { get; init; }
}
