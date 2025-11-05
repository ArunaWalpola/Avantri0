namespace ProductOrderAPI.Domain.ValueObjects;

public record Quantity
{
    public int Value { get; init; }

    public Quantity(int value)
    {
        if (value < 0)
            throw new ArgumentException("Quantity cannot be negative", nameof(value));

        Value = value;
    }

    public static implicit operator int(Quantity quantity) => quantity.Value;
    public static implicit operator Quantity(int value) => new Quantity(value);

    public Quantity Add(Quantity other) => new Quantity(Value + other.Value);
    public Quantity Subtract(Quantity other) => new Quantity(Value - other.Value);

    public bool IsGreaterThan(Quantity other) => Value > other.Value;
    public bool IsGreaterThanOrEqual(Quantity other) => Value >= other.Value;
}
