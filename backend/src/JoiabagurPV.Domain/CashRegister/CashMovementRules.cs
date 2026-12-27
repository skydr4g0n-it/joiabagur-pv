using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Domain.CashRegister;

public static class CashMovementRules
{
    public static bool IsOpenState(CashMovementType type)
    {
        return type is CashMovementType.Opening or CashMovementType.CashIn or CashMovementType.CashOut;
    }
}