using JoiabagurPV.Domain.Constants;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Exceptions;
using JoiabagurPV.Domain.Interfaces.Repositories;

namespace JoiabagurPV.Application.Services;

public static class CashRegisterGate
{
    public static async Task EnsureOpenIfEnabledAsync(
        PointOfSale pointOfSale,
        ICashRegisterRepository cashRegisterRepository)
    {
        if (!pointOfSale.AllowCashRegister)
            return;

        if (!await cashRegisterRepository.IsSessionOpenAsync(pointOfSale.Id))
            throw new DomainException(CashRegisterConstants.ClosedGateMessage);
    }
}