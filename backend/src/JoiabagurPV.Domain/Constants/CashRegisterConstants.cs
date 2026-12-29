namespace JoiabagurPV.Domain.Constants;

public static class CashRegisterConstants
{
    public const string CashPaymentMethodCode = "CASH";

    public const string ClosedGateMessage = "Hay que abrir la caja antes de continuar.";

    public const string AlreadyOpenMessage = "La caja ya está abierta.";

    public const string MustCloseBeforeOpenMessage = "Hay que cerrar la caja antes de volver a abrirla.";

    public const string CashManagementOffMessage = "La gestión de caja no está activada en este punto de venta.";

    public const string RegisterClosedMessage = "La caja está cerrada.";

    public const string NoAccessMessage = "No tiene acceso a este punto de venta";

    public const string DiscrepancyCommentRequiredMessage = "Debe indicar un comentario para confirmar la discrepancia.";

    public const string InsufficientCashForRefundMessage =
        "No hay suficiente efectivo en caja para realizar el reembolso.";
}