namespace JoiabagurPV.Domain.Exceptions;

public class CashRegisterDiscrepancyException : Exception
{
    public CashRegisterDiscrepancyException(decimal expectedAmount, decimal countedAmount)
        : base("Discrepancia de caja")
    {
        ExpectedAmount = expectedAmount;
        CountedAmount = countedAmount;
    }

    public decimal ExpectedAmount { get; }

    public decimal CountedAmount { get; }
}